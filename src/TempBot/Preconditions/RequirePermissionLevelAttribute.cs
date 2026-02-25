using System;
using System.Linq;
using System.Threading.Tasks;
using Discord;
using Discord.Commands;
using Discord.WebSocket;
using Microsoft.Extensions.DependencyInjection;
using TempBot.Infrastructure.Models;
using GuildPermRepo = TempBot.Infrastructure.Models.Impl.GuildPermissions;

namespace TempBot.Preconditions
{
    /// <summary>
    /// Requires the invoking user to hold at least the specified BotPermission level.
    /// Guild owners always satisfy any permission check.
    /// User-level grants take precedence over role-level grants.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false)]
    public class RequirePermissionLevelAttribute : PreconditionAttribute
    {
        private readonly BotPermission _required;

        public RequirePermissionLevelAttribute(BotPermission required)
        {
            _required = required;
        }

        public override async Task<PreconditionResult> CheckPermissionsAsync(
            ICommandContext context,
            CommandInfo command,
            IServiceProvider services)
        {
            if (context.Guild == null)
                return PreconditionResult.FromError("This command can only be used in a server.");

            if (context.User is not SocketGuildUser guildUser)
                return PreconditionResult.FromError("Could not resolve guild user.");

            // Guild owner always has Admin
            if (guildUser.Guild.OwnerId == guildUser.Id)
                return PreconditionResult.FromSuccess();

            var permissions = services.GetRequiredService<GuildPermRepo>();
            var roleIds = guildUser.Roles.Select(r => r.Id);
            var resolved = await permissions.GetHighestPermissionAsync(context.Guild.Id, roleIds, guildUser.Id);

            if (resolved >= _required)
                return PreconditionResult.FromSuccess();

            return PreconditionResult.FromError(
                $"You need at least **{_required}** bot permission to use this command.");
        }
    }
}
