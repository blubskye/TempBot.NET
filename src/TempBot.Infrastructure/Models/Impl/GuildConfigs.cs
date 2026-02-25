using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TempBot.Infrastructure.Extensions;
using TempBot.Infrastructure.Repositories;

namespace TempBot.Infrastructure.Models.Impl
{
    public class GuildConfigs : IGuildConfigsRepository
    {
        private readonly IDbContextFactory<TemplateBotContext> _contextFactory;

        public GuildConfigs(IDbContextFactory<TemplateBotContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task UpdatePrefixAsync(ulong guildId, string prefix)
        {
            await using var context = _contextFactory.CreateDbContext();
            var guild = await context.GetOrAddGuildAsync(guildId);
            guild.Prefix = prefix;
            await context.SaveChangesAsync();
        }

        public async Task<string> GetPrefixAsync(ulong guildId)
        {
            await using var context = _contextFactory.CreateDbContext();
            var guild = await context.GetOrAddGuildAsync(guildId);
            return guild.Prefix;
        }

        public async Task UpdateLogChannelAsync(ulong guildId, ulong channelId)
        {
            await using var context = _contextFactory.CreateDbContext();
            var guild = await context.GetOrAddGuildAsync(guildId);
            guild.LogChannelId = channelId;
            await context.SaveChangesAsync();
        }

        public async Task<ulong> GetLogChannelAsync(ulong guildId)
        {
            await using var context = _contextFactory.CreateDbContext();
            var guild = await context.GetOrAddGuildAsync(guildId);
            return guild.LogChannelId;
        }
    }
}
