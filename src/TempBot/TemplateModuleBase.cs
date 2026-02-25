using System;
using System.Threading.Tasks;

using Serilog;

using Discord;
using Discord.Net;
using Discord.Commands;
using Discord.WebSocket;

namespace TempBot
{
    // Base class for all command modules. Inherits from Discord.Net's ModuleBase.
    // Fergun.Interactive is registered in DI as a singleton InteractiveService if you
    // need paginator/selection/next-message functionality in a specific module.
    //
    // Helper methods for styled embeds and timed deletion are available to all modules.
    public abstract class TemplateModuleBase : ModuleBase<SocketCommandContext>
    {
        // Sends a message then deletes it after the given timespan.
        protected async Task TimedDeletionAsync(string contents, bool isTTS, Embed embed, TimeSpan timeSpan)
        {
            try
            {
                var message = await Context.Channel.SendMessageAsync(contents, isTTS, embed);
                await Task.Delay(timeSpan);
                await message.DeleteAsync();
            }
            catch (HttpException e)
            {
                Log.Warning("TimedDeletionAsync caught {ExType}\n\nMessage: {Msg}\n\nInner Exception: {Inner}",
                    typeof(HttpException), e.Message, e.InnerException);
            }
        }

        protected async Task SendSuccessEmbedAsync(string contents, bool isTTS, bool isEmbed = true)
        {
            if (isEmbed)
            {
                await Create("Success")
                    .WithSuccessColor()
                    .WithDescription(contents)
                    .SendToChannelAsync(Context.Channel);
                return;
            }

            await Context.Channel.SendMessageAsync($"Success: {contents}", isTTS, null);
        }

        protected async Task SendErrorEmbedAsync(string contents, bool isTTS, bool isEmbed = true)
        {
            if (isEmbed)
            {
                await Create("Error")
                    .WithErrorColor()
                    .WithDescription(contents)
                    .SendToChannelAsync(Context.Channel);
                return;
            }

            await Context.Channel.SendMessageAsync($"Error: {contents}", isTTS, null);
        }

        protected EmbedBuilder Create(string title) => DefaultEmbedBuilder.Create(title);
        protected EmbedBuilder Create() => DefaultEmbedBuilder.Create();
    }

    public static class DefaultEmbedBuilder
    {
        public static EmbedBuilder Create(string title) => new EmbedBuilder().WithTitle(title);
        public static EmbedBuilder Create() => new EmbedBuilder();

        public static EmbedBuilder WithDefaultColor(this EmbedBuilder builder)
        {
            builder.WithColor(Color.Blue);
            return builder;
        }

        public static EmbedBuilder WithSuccessColor(this EmbedBuilder builder)
        {
            builder.WithColor(Color.Green);
            return builder;
        }

        public static EmbedBuilder WithErrorColor(this EmbedBuilder builder)
        {
            builder.WithColor(Color.DarkRed);
            return builder;
        }

        public static async Task SendToChannelAsync(this EmbedBuilder builder, IChannel channel)
        {
            await (channel as ISocketMessageChannel).SendMessageAsync(string.Empty, false, builder.Build());
        }
    }
}
