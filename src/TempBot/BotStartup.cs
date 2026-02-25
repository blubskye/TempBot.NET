using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using Discord;
using Discord.Commands;
using Discord.WebSocket;
using Discord.Addons.Hosting;
using Fergun.Interactive;  // registered for optional paginator/selection use in modules

using Microsoft.Extensions.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using TempBot.Services;

using Serilog;
using Serilog.Events;
using TempBot.Infrastructure;
using TempBot.Infrastructure.Models.Impl;
using GuildPermRepo = TempBot.Infrastructure.Models.Impl.GuildPermissions;

namespace TempBot
{
    internal static class TemplateBot
    {
        public static async Task<int> RunAsync()
        {
            await MigrateAsync();

            var path = Path.Combine("logs", "log.txt");

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Information()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Error)
                .WriteTo.Async(cf =>
                {
                    cf.Console();
                    cf.File(path, LogEventLevel.Verbose, rollingInterval: RollingInterval.Day);
                })
                .CreateLogger();

            try
            {
                Log.Information("Starting TempBot");
                await CreateDefaultBuilder().Build().RunAsync();
                return 0;
            }
            catch (Exception exception)
            {
                Log.Fatal(exception, "Host terminated unexpectedly");
                return 1;
            }
            finally
            {
                await Log.CloseAndFlushAsync();
            }
        }

        private static IHostBuilder CreateDefaultBuilder()
        {
            return Host.CreateDefaultBuilder()
                .UseSerilog()
                .ConfigureAppConfiguration(x =>
                {
                    var configuration = new ConfigurationBuilder()
                        .SetBasePath(Directory.GetCurrentDirectory())
                        .AddJsonFile("appsettings.json", false, true)
                        .Build();

                    x.AddConfiguration(configuration);
                })
                .ConfigureServices((context, services) =>
                {
                    // Hosting 6.x: both AddDiscordHost and AddCommandService are IServiceCollection extensions
                    services.AddDiscordHost((config, _) =>
                    {
                        config.SocketConfig = new DiscordSocketConfig
                        {
                            LogLevel = LogSeverity.Verbose,
                            AlwaysDownloadUsers = true,
                            MessageCacheSize = 200,
                            // Privileged intents — enable MessageContent and Server Members
                            // in the Discord Developer Portal under your bot's settings.
                            GatewayIntents = GatewayIntents.AllUnprivileged
                                           | GatewayIntents.MessageContent
                                           | GatewayIntents.GuildMembers,
                        };

                        config.Token = context.Configuration["token"];
                    });

                    services.AddCommandService((config, _) =>
                    {
                        config.CaseSensitiveCommands = false;
                        config.LogLevel = LogSeverity.Verbose;
                        config.DefaultRunMode = RunMode.Async;
                    });

                    services
                        .AddHostedService<CommandHandler>()
                        .AddHostedService<StartupService>();

                    // Use DbContextFactory so singleton services can safely create short-lived contexts
                    services.AddDbContextFactory<TemplateBotContext>();

                    // Singleton repositories and services
                    services
                        .AddSingleton<GuildConfigs>()
                        .AddSingleton<GuildPermRepo>()
                        .AddSingleton<GuildRules>()
                        .AddSingleton<UserRecords>()
                        .AddSingleton<RulesCacheService>()
                        .AddSingleton<InteractiveService>();
                })
                .UseConsoleLifetime();
        }

        public static async Task MigrateAsync()
        {
            await using var context = new TemplateBotContext();
            var migrations = await context.Database.GetPendingMigrationsAsync();
            if (migrations.Any())
            {
                await context.Database.MigrateAsync();
            }
        }
    }
}
