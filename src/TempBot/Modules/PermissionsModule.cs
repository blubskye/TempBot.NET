using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Discord;
using Discord.Commands;
using TempBot.Infrastructure.Models;
using TempBot.Preconditions;
using GuildPermRepo = TempBot.Infrastructure.Models.Impl.GuildPermissions;

namespace TempBot.Modules
{
    [Group("permit")]
    [RequireUserPermission(GuildPermission.Administrator)]
    [Summary("Manage bot permission grants for roles and users.")]
    public class PermitModule : TemplateModuleBase
    {
        private readonly GuildPermRepo _permissions;

        public PermitModule(GuildPermRepo permissions)
        {
            _permissions = permissions;
        }

        [Command("role")]
        [Summary("Grant a bot permission to a role. Usage: !permit role @role <Moderator|Admin>")]
        public async Task PermitRoleAsync(IRole role, BotPermission permission)
        {
            if (permission == BotPermission.None)
            {
                await SendErrorEmbedAsync("Cannot explicitly grant `None`. Use `!revoke role` to remove permissions.", false);
                return;
            }

            await _permissions.GrantRolePermissionAsync(Context.Guild.Id, role.Id, permission);
            await SendSuccessEmbedAsync($"Granted **{permission}** to {role.Mention}.", false);
        }

        [Command("user")]
        [Summary("Grant a bot permission to a specific user. Usage: !permit user @user <Moderator|Admin>")]
        public async Task PermitUserAsync(IGuildUser user, BotPermission permission)
        {
            if (permission == BotPermission.None)
            {
                await SendErrorEmbedAsync("Cannot explicitly grant `None`. Use `!revoke user` to remove permissions.", false);
                return;
            }

            await _permissions.GrantUserPermissionAsync(Context.Guild.Id, user.Id, permission);
            await SendSuccessEmbedAsync($"Granted **{permission}** to {user.Mention}.", false);
        }
    }

    [Group("revoke")]
    [RequireUserPermission(GuildPermission.Administrator)]
    [Summary("Remove bot permission grants for roles and users.")]
    public class RevokeModule : TemplateModuleBase
    {
        private readonly GuildPermRepo _permissions;

        public RevokeModule(GuildPermRepo permissions)
        {
            _permissions = permissions;
        }

        [Command("role")]
        [Summary("Remove bot permissions from a role. Usage: !revoke role @role")]
        public async Task RevokeRoleAsync(IRole role)
        {
            await _permissions.RevokeRolePermissionAsync(Context.Guild.Id, role.Id);
            await SendSuccessEmbedAsync($"Revoked bot permissions from {role.Mention}.", false);
        }

        [Command("user")]
        [Summary("Remove bot permission override from a user. Usage: !revoke user @user")]
        public async Task RevokeUserAsync(IGuildUser user)
        {
            await _permissions.RevokeUserPermissionAsync(Context.Guild.Id, user.Id);
            await SendSuccessEmbedAsync($"Revoked bot permission override from {user.Mention}.", false);
        }
    }

    public class PermissionsListModule : TemplateModuleBase
    {
        private readonly GuildPermRepo _permissions;

        public PermissionsListModule(GuildPermRepo permissions)
        {
            _permissions = permissions;
        }

        [Command("permissions")]
        [RequireUserPermission(GuildPermission.Administrator)]
        [Summary("List all bot permission grants in this server.")]
        public async Task ListPermissionsAsync()
        {
            var (roles, users) = await _permissions.ListPermissionsAsync(Context.Guild.Id);

            var sb = new StringBuilder();

            if (roles.Count > 0)
            {
                sb.AppendLine("**Role Grants**");
                foreach (var rp in roles.OrderByDescending(r => r.Permission))
                {
                    var role = Context.Guild.GetRole(rp.RoleId);
                    var name = role?.Mention ?? $"<unknown role {rp.RoleId}>";
                    sb.AppendLine($"{name} — **{rp.Permission}**");
                }
            }

            if (users.Count > 0)
            {
                if (sb.Length > 0)
                    sb.AppendLine();
                sb.AppendLine("**User Overrides**");
                foreach (var up in users.OrderByDescending(u => u.Permission))
                {
                    var user = Context.Guild.GetUser(up.UserId);
                    var name = user?.Mention ?? $"<unknown user {up.UserId}>";
                    sb.AppendLine($"{name} — **{up.Permission}**");
                }
            }

            if (sb.Length == 0)
            {
                await ReplyAsync("No bot permissions have been granted in this server.");
                return;
            }

            await Create("Bot Permissions")
                .WithDefaultColor()
                .WithDescription(sb.ToString())
                .SendToChannelAsync(Context.Channel);
        }
    }
}
