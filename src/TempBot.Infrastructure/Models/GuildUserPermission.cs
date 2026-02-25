using System.ComponentModel.DataAnnotations;

namespace TempBot.Infrastructure.Models
{
    public class GuildUserPermission
    {
        [Key]
        public int Id { get; set; }
        public ulong GuildId { get; set; }
        public ulong UserId { get; set; }
        public BotPermission Permission { get; set; }
    }
}
