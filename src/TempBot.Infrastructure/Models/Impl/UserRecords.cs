using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TempBot.Infrastructure.Models;
using TempBot.Infrastructure.Repositories;

namespace TempBot.Infrastructure.Models.Impl
{
    public class UserRecords : IUserRecordsRepository
    {
        private readonly IDbContextFactory<TemplateBotContext> _contextFactory;

        public UserRecords(IDbContextFactory<TemplateBotContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<UserRecord> AddRecordAsync(ulong guildId, ulong userId, ulong moderatorId, RecordType type, string reason)
        {
            await using var context = _contextFactory.CreateDbContext();

            var record = new UserRecord
            {
                GuildId = guildId,
                UserId = userId,
                ModeratorId = moderatorId,
                Type = type,
                Reason = reason,
                Timestamp = DateTimeOffset.UtcNow
            };

            context.UserRecords.Add(record);
            await context.SaveChangesAsync();
            return record;
        }

        public async Task<IReadOnlyList<UserRecord>> GetRecordsAsync(ulong guildId, ulong userId)
        {
            await using var context = _contextFactory.CreateDbContext();
            return await context.UserRecords
                .Where(r => r.GuildId == guildId && r.UserId == userId)
                .OrderByDescending(r => r.Timestamp)
                .ToListAsync();
        }

        public async Task<int> ClearWarningsAsync(ulong guildId, ulong userId)
        {
            await using var context = _contextFactory.CreateDbContext();

            var warnings = await context.UserRecords
                .Where(r => r.GuildId == guildId && r.UserId == userId && r.Type == RecordType.Warning)
                .ToListAsync();

            context.UserRecords.RemoveRange(warnings);
            await context.SaveChangesAsync();
            return warnings.Count;
        }
    }
}
