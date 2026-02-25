using System.Collections.Generic;
using System.Threading.Tasks;
using TempBot.Infrastructure.Models;

namespace TempBot.Infrastructure.Repositories
{
    public interface IPermissionsRepository
    {
        /// <summary>
        /// Resolves the highest BotPermission for a guild member.
        /// User-level overrides take precedence over role-level grants.
        /// </summary>
        Task<BotPermission> GetHighestPermissionAsync(ulong guildId, IEnumerable<ulong> roleIds, ulong userId);

        Task GrantRolePermissionAsync(ulong guildId, ulong roleId, BotPermission permission);
        Task GrantUserPermissionAsync(ulong guildId, ulong userId, BotPermission permission);
        Task RevokeRolePermissionAsync(ulong guildId, ulong roleId);
        Task RevokeUserPermissionAsync(ulong guildId, ulong userId);
        Task<(IReadOnlyList<GuildRolePermission> Roles, IReadOnlyList<GuildUserPermission> Users)> ListPermissionsAsync(ulong guildId);
    }
}
