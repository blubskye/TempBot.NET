using System;
using System.ComponentModel.DataAnnotations;

namespace TempBot.Infrastructure.Models
{
    public class UserRecord
    {
        [Key]
        public int Id { get; set; }
        public ulong GuildId { get; set; }
        public ulong UserId { get; set; }
        public ulong ModeratorId { get; set; }
        public RecordType Type { get; set; }
        public string Reason { get; set; } = string.Empty;
        public DateTimeOffset Timestamp { get; set; }
    }
}
