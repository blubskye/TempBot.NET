using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TempBot.Infrastructure.Models;
using TempBot.Infrastructure.Repositories;

namespace TempBot.Infrastructure.Models.Impl
{
    public class GuildPermissions : IPermissionsRepository
    {
        private readonly IDbContextFactory<TemplateBotContext> _contextFactory;

        public GuildPermissions(IDbContextFactory<TemplateBotContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<BotPermission> GetHighestPermissionAsync(ulong guildId, IEnumerable<ulong> roleIds, ulong userId)
        {
            await using var context = _contextFactory.CreateDbContext();

            // User-level override takes precedence
            var userPerm = await context.GuildUserPermissions
                .Where(p => p.GuildId == guildId && p.UserId == userId)
                .Select(p => (BotPermission?)p.Permission)
                .FirstOrDefaultAsync();

            if (userPerm.HasValue)
                return userPerm.Value;

            // Fall back to highest role-level permission
            var roleIds_ = roleIds.ToList();
            var rolePerms = await context.GuildRolePermissions
                .Where(p => p.GuildId == guildId && roleIds_.Contains(p.RoleId))
                .Select(p => p.Permission)
                .ToListAsync();

            return rolePerms.Count > 0 ? rolePerms.Max() : BotPermission.None;
        }

        public async Task GrantRolePermissionAsync(ulong guildId, ulong roleId, BotPermission permission)
        {
            await using var context = _contextFactory.CreateDbContext();

            var existing = await context.GuildRolePermissions
                .FirstOrDefaultAsync(p => p.GuildId == guildId && p.RoleId == roleId);

            if (existing != null)
            {
                existing.Permission = permission;
            }
            else
            {
                context.GuildRolePermissions.Add(new GuildRolePermission
                {
                    GuildId = guildId,
                    RoleId = roleId,
                    Permission = permission
                });
            }

            await context.SaveChangesAsync();
        }

        public async Task GrantUserPermissionAsync(ulong guildId, ulong userId, BotPermission permission)
        {
            await using var context = _contextFactory.CreateDbContext();

            var existing = await context.GuildUserPermissions
                .FirstOrDefaultAsync(p => p.GuildId == guildId && p.UserId == userId);

            if (existing != null)
            {
                existing.Permission = permission;
            }
            else
            {
                context.GuildUserPermissions.Add(new GuildUserPermission
                {
                    GuildId = guildId,
                    UserId = userId,
                    Permission = permission
                });
            }

            await context.SaveChangesAsync();
        }

        public async Task RevokeRolePermissionAsync(ulong guildId, ulong roleId)
        {
            await using var context = _contextFactory.CreateDbContext();

            var entry = await context.GuildRolePermissions
                .FirstOrDefaultAsync(p => p.GuildId == guildId && p.RoleId == roleId);

            if (entry != null)
            {
                context.GuildRolePermissions.Remove(entry);
                await context.SaveChangesAsync();
            }
        }

        public async Task RevokeUserPermissionAsync(ulong guildId, ulong userId)
        {
            await using var context = _contextFactory.CreateDbContext();

            var entry = await context.GuildUserPermissions
                .FirstOrDefaultAsync(p => p.GuildId == guildId && p.UserId == userId);

            if (entry != null)
            {
                context.GuildUserPermissions.Remove(entry);
                await context.SaveChangesAsync();
            }
        }

        public async Task<(IReadOnlyList<GuildRolePermission> Roles, IReadOnlyList<GuildUserPermission> Users)> ListPermissionsAsync(ulong guildId)
        {
            await using var context = _contextFactory.CreateDbContext();

            var roles = await context.GuildRolePermissions
                .Where(p => p.GuildId == guildId)
                .ToListAsync();

            var users = await context.GuildUserPermissions
                .Where(p => p.GuildId == guildId)
                .ToListAsync();

            return (roles, users);
        }
    }
}
