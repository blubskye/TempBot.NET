using System.Text;
using System.Threading.Tasks;
using Discord.Commands;
using TempBot.Infrastructure.Models;
using TempBot.Preconditions;
using TempBot.Services;

namespace TempBot.Modules
{
    [Group("rules")]
    [Summary("View and manage server rules.")]
    public class RulesModule : TemplateModuleBase
    {
        private readonly RulesCacheService _rules;

        public RulesModule(RulesCacheService rules)
        {
            _rules = rules;
        }

        [Command]
        [Summary("List all rules for this server.")]
        public async Task ListRulesAsync()
        {
            var rules = await _rules.GetRulesAsync(Context.Guild.Id);

            if (rules.Count == 0)
            {
                await ReplyAsync("No rules have been set for this server.");
                return;
            }

            var sb = new StringBuilder();
            foreach (var rule in rules)
                sb.AppendLine($"**{rule.RuleNumber}.** {rule.Content}");

            await Create("Server Rules")
                .WithDefaultColor()
                .WithDescription(sb.ToString())
                .SendToChannelAsync(Context.Channel);
        }

        [Command("add")]
        [RequirePermissionLevel(BotPermission.Moderator)]
        [Summary("Add a new rule. Usage: !rules add <text>")]
        public async Task AddRuleAsync([Remainder] string content)
        {
            var rule = await _rules.AddRuleAsync(Context.Guild.Id, content);
            await SendSuccessEmbedAsync($"Rule **#{rule.RuleNumber}** added.", false);
        }

        [Command("remove")]
        [RequirePermissionLevel(BotPermission.Moderator)]
        [Summary("Remove a rule by number. Usage: !rules remove <number>")]
        public async Task RemoveRuleAsync(int ruleNumber)
        {
            var removed = await _rules.RemoveRuleAsync(Context.Guild.Id, ruleNumber);
            if (!removed)
            {
                await SendErrorEmbedAsync($"Rule **#{ruleNumber}** does not exist.", false);
                return;
            }

            await SendSuccessEmbedAsync($"Rule **#{ruleNumber}** removed and remaining rules renumbered.", false);
        }

        [Command("edit")]
        [RequirePermissionLevel(BotPermission.Moderator)]
        [Summary("Edit an existing rule. Usage: !rules edit <number> <new text>")]
        public async Task EditRuleAsync(int ruleNumber, [Remainder] string newContent)
        {
            var updated = await _rules.UpdateRuleAsync(Context.Guild.Id, ruleNumber, newContent);
            if (!updated)
            {
                await SendErrorEmbedAsync($"Rule **#{ruleNumber}** does not exist.", false);
                return;
            }

            await SendSuccessEmbedAsync($"Rule **#{ruleNumber}** updated.", false);
        }
    }
}
