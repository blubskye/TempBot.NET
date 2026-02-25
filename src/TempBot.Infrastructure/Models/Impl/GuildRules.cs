using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TempBot.Infrastructure.Models;
using TempBot.Infrastructure.Repositories;

namespace TempBot.Infrastructure.Models.Impl
{
    public class GuildRules : IRulesRepository
    {
        private readonly IDbContextFactory<TemplateBotContext> _contextFactory;

        public GuildRules(IDbContextFactory<TemplateBotContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<IReadOnlyList<GuildRule>> GetRulesAsync(ulong guildId)
        {
            await using var context = _contextFactory.CreateDbContext();
            return await context.GuildRules
                .Where(r => r.GuildId == guildId)
                .OrderBy(r => r.RuleNumber)
                .ToListAsync();
        }

        public async Task<GuildRule> AddRuleAsync(ulong guildId, string content)
        {
            await using var context = _contextFactory.CreateDbContext();

            var maxNumber = await context.GuildRules
                .Where(r => r.GuildId == guildId)
                .Select(r => (int?)r.RuleNumber)
                .MaxAsync() ?? 0;

            var rule = new GuildRule
            {
                GuildId = guildId,
                RuleNumber = maxNumber + 1,
                Content = content
            };

            context.GuildRules.Add(rule);
            await context.SaveChangesAsync();
            return rule;
        }

        public async Task<bool> RemoveRuleAsync(ulong guildId, int ruleNumber)
        {
            await using var context = _contextFactory.CreateDbContext();

            var rule = await context.GuildRules
                .FirstOrDefaultAsync(r => r.GuildId == guildId && r.RuleNumber == ruleNumber);

            if (rule == null)
                return false;

            context.GuildRules.Remove(rule);
            await context.SaveChangesAsync();

            // Re-number remaining rules contiguously
            var remaining = await context.GuildRules
                .Where(r => r.GuildId == guildId && r.RuleNumber > ruleNumber)
                .OrderBy(r => r.RuleNumber)
                .ToListAsync();

            foreach (var r in remaining)
                r.RuleNumber--;

            await context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> UpdateRuleAsync(ulong guildId, int ruleNumber, string newContent)
        {
            await using var context = _contextFactory.CreateDbContext();

            var rule = await context.GuildRules
                .FirstOrDefaultAsync(r => r.GuildId == guildId && r.RuleNumber == ruleNumber);

            if (rule == null)
                return false;

            rule.Content = newContent;
            await context.SaveChangesAsync();
            return true;
        }
    }
}
