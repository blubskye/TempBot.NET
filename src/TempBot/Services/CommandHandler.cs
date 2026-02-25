using System;
using System.Threading;
using System.Threading.Tasks;
using Discord;
using Discord.Addons.Hosting;
using Discord.Commands;
using Discord.WebSocket;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TempBot.Infrastructure.Models.Impl;

namespace TempBot.Services
{
    public class CommandHandler : DiscordClientService
    {
        private readonly IServiceProvider _provider;
        private readonly CommandService _commandService;
        private readonly GuildConfigs _guildConfigs;
        private readonly IConfiguration _config;

        public CommandHandler(DiscordSocketClient client,
                              ILogger<DiscordClientService> logger,
                              IServiceProvider provider) : base(client, logger)
        {
            _provider = provider;
            _guildConfigs = provider.GetRequiredService<GuildConfigs>();
            _commandService = provider.GetRequiredService<CommandService>();
            _config = provider.GetRequiredService<IConfiguration>();
        }

        protected override async Task ExecuteAsync(CancellationToken cancellationToken)
        {
            await Task.Run(() =>
            {
                Client.MessageReceived += async (message) => await OnMessageReceivedAsync(message);
                _commandService.CommandExecuted += async (command, context, result) => await OnCommandExecutedAsync(command, context, result);
            }, cancellationToken);
        }

        private async Task OnMessageReceivedAsync(IDeletable msg)
        {
            if (msg is not SocketUserMessage message)
                return;

            // A default prefix for DMs; DMs don't have an associated guild config
            var prefix = "!";

            if (message.Channel is IGuildChannel guildChannel)
            {
                prefix = await _guildConfigs.GetPrefixAsync(guildChannel.GuildId);
                if (string.IsNullOrWhiteSpace(prefix))
                {
                    prefix = "!";
                    await _guildConfigs.UpdatePrefixAsync(guildChannel.GuildId, "!");
                }
            }

            var argPos = 0;
            if (!message.HasStringPrefix(prefix, ref argPos) &&
                !message.HasMentionPrefix(Client.CurrentUser, ref argPos))
            {
                return;
            }

            var context = new SocketCommandContext(Client, message);
            await _commandService.ExecuteAsync(context, argPos, _provider);
        }

        private async Task OnCommandExecutedAsync(Optional<CommandInfo> command, ICommandContext context, IResult result)
        {
            if (result.IsSuccess)
                return;

            switch (result.Error)
            {
                case CommandError.UnknownCommand:
                    // Silently ignore unknown commands so the bot doesn't spam errors
                    break;

                case CommandError.BadArgCount:
                    if (command.IsSpecified)
                        await context.Channel.SendMessageAsync(
                            $"Wrong number of arguments. Usage: `{command.Value.Summary}`");
                    break;

                case CommandError.ParseFailed:
                    await context.Channel.SendMessageAsync("Could not parse the provided arguments.");
                    break;

                case CommandError.ObjectNotFound:
                    await context.Channel.SendMessageAsync($"Could not find the specified object: {result.ErrorReason}");
                    break;

                case CommandError.MultipleMatches:
                    await context.Channel.SendMessageAsync("Multiple matching commands found; please be more specific.");
                    break;

                case CommandError.UnmetPrecondition:
                    await context.Channel.SendMessageAsync($"Access denied: {result.ErrorReason}");
                    break;

                case CommandError.Exception:
                    Logger.LogError("Command '{Command}' threw an exception: {Reason}",
                        command.IsSpecified ? command.Value.Name : "unknown", result.ErrorReason);
                    await context.Channel.SendMessageAsync("An internal error occurred while running that command.");
                    break;

                case CommandError.Unsuccessful:
                    await context.Channel.SendMessageAsync($"Command failed: {result.ErrorReason}");
                    break;

                case null:
                    break;

                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}
