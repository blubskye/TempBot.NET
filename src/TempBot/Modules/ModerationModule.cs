using System.Text;
using System.Threading.Tasks;
using Discord;
using Discord.Commands;
using TempBot.Infrastructure.Models;
using TempBot.Infrastructure.Models.Impl;
using TempBot.Preconditions;

namespace TempBot.Modules
{
    [Summary("Moderation commands for logging user actions.")]
    public class ModerationModule : TemplateModuleBase
    {
        private readonly UserRecords _records;

        public ModerationModule(UserRecords records)
        {
            _records = records;
        }

        [Command("warn")]
        [RequirePermissionLevel(BotPermission.Moderator)]
        [Summary("Record a warning for a user. Usage: !warn @user <reason>")]
        public async Task WarnAsync(IGuildUser user, [Remainder] string reason)
        {
            var record = await _records.AddRecordAsync(
                Context.Guild.Id, user.Id, Context.User.Id, RecordType.Warning, reason);

            await Create("Warning Issued")
                .WithErrorColor()
                .AddField("User", user.Mention, true)
                .AddField("Moderator", Context.User.Mention, true)
                .AddField("Reason", reason)
                .WithFooter($"Record ID: {record.Id}")
                .SendToChannelAsync(Context.Channel);
        }

        [Command("history")]
        [RequirePermissionLevel(BotPermission.Moderator)]
        [Summary("Show the moderation history for a user. Usage: !history @user")]
        public async Task HistoryAsync(IGuildUser user)
        {
            var records = await _records.GetRecordsAsync(Context.Guild.Id, user.Id);

            if (records.Count == 0)
            {
                await ReplyAsync($"{user.Mention} has no moderation history in this server.");
                return;
            }

            var sb = new StringBuilder();
            foreach (var r in records)
            {
                var mod = Context.Guild.GetUser(r.ModeratorId);
                var modName = mod?.Mention ?? $"<{r.ModeratorId}>";
                sb.AppendLine($"`#{r.Id}` **{r.Type}** on {r.Timestamp:yyyy-MM-dd} by {modName}");
                sb.AppendLine($"> {r.Reason}");
                sb.AppendLine();
            }

            await Create($"Moderation History — {user.Username}")
                .WithDefaultColor()
                .WithDescription(sb.ToString())
                .SendToChannelAsync(Context.Channel);
        }

        [Command("clearwarnings")]
        [RequirePermissionLevel(BotPermission.Admin)]
        [Summary("Clear all warnings for a user. Usage: !clearwarnings @user")]
        public async Task ClearWarningsAsync(IGuildUser user)
        {
            var count = await _records.ClearWarningsAsync(Context.Guild.Id, user.Id);
            await SendSuccessEmbedAsync($"Cleared **{count}** warning(s) for {user.Mention}.", false);
        }
    }
}
