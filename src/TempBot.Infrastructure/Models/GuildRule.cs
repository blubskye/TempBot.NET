using System.ComponentModel.DataAnnotations;

namespace TempBot.Infrastructure.Models
{
    public class GuildRule
    {
        [Key]
        public int Id { get; set; }
        public ulong GuildId { get; set; }
        public int RuleNumber { get; set; }
        public string Content { get; set; } = string.Empty;
    }
}
