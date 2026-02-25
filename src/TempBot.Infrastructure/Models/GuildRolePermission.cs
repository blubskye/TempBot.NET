using System.ComponentModel.DataAnnotations;

namespace TempBot.Infrastructure.Models
{
    public class GuildRolePermission
    {
        [Key]
        public int Id { get; set; }
        public ulong GuildId { get; set; }
        public ulong RoleId { get; set; }
        public BotPermission Permission { get; set; }
    }
}
