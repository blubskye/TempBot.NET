using System.Collections.Generic;
using System.Threading.Tasks;
using TempBot.Infrastructure.Models;

namespace TempBot.Infrastructure.Repositories
{
    public interface IRulesRepository
    {
        Task<IReadOnlyList<GuildRule>> GetRulesAsync(ulong guildId);
        Task<GuildRule> AddRuleAsync(ulong guildId, string content);
        Task<bool> RemoveRuleAsync(ulong guildId, int ruleNumber);
        Task<bool> UpdateRuleAsync(ulong guildId, int ruleNumber, string newContent);
    }
}
