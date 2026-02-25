using Microsoft.EntityFrameworkCore;
using TempBot.Infrastructure.Models;

namespace TempBot.Infrastructure
{
    public static class TemplateBotContextFactory
    {
        public static void Create(this DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder
                .EnableServiceProviderCaching()
                .UseSqlite("Data Source=database.db");
        }
    }

    public class TemplateBotContext : DbContext
    {
        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.Create();
        }

        // Existing
        public DbSet<GuildConfig> GuildConfigs { get; set; }

        // Permissions
        public DbSet<GuildRolePermission> GuildRolePermissions { get; set; }
        public DbSet<GuildUserPermission> GuildUserPermissions { get; set; }

        // Rules
        public DbSet<GuildRule> GuildRules { get; set; }

        // Moderation records
        public DbSet<UserRecord> UserRecords { get; set; }
    }
}
