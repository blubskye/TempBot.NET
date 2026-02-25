using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using TempBot.Infrastructure.Models;
using TempBot.Infrastructure.Models.Impl;

namespace TempBot.Services
{
    /// <summary>
    /// In-memory cache for guild rules. Populated lazily on first access per guild,
    /// and invalidated whenever rules are written so the next read fetches fresh data.
    /// </summary>
    public class RulesCacheService
    {
        private readonly GuildRules _repository;
        private readonly ConcurrentDictionary<ulong, IReadOnlyList<GuildRule>> _cache = new();

        public RulesCacheService(GuildRules repository)
        {
            _repository = repository;
        }

        public async Task<IReadOnlyList<GuildRule>> GetRulesAsync(ulong guildId)
        {
            if (_cache.TryGetValue(guildId, out var cached))
                return cached;

            var rules = await _repository.GetRulesAsync(guildId);
            _cache[guildId] = rules;
            return rules;
        }

        public async Task<GuildRule> AddRuleAsync(ulong guildId, string content)
        {
            var rule = await _repository.AddRuleAsync(guildId, content);
            Invalidate(guildId);
            return rule;
        }

        public async Task<bool> RemoveRuleAsync(ulong guildId, int ruleNumber)
        {
            var removed = await _repository.RemoveRuleAsync(guildId, ruleNumber);
            if (removed)
                Invalidate(guildId);
            return removed;
        }

        public async Task<bool> UpdateRuleAsync(ulong guildId, int ruleNumber, string newContent)
        {
            var updated = await _repository.UpdateRuleAsync(guildId, ruleNumber, newContent);
            if (updated)
                Invalidate(guildId);
            return updated;
        }

        private void Invalidate(ulong guildId) => _cache.TryRemove(guildId, out _);
    }
}
