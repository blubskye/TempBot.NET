# TempBot.NET

A modern, production-ready Discord bot boilerplate built with **Discord.Net 3.x** and **.NET 8**. Designed to be cloned and extended — all the plumbing is already wired up so you can focus on writing commands.

---

## Features

| Category | Details |
|---|---|
| **Framework** | .NET 8, Discord.Net 3.18 |
| **Hosting** | Discord.Addons.Hosting 6.x — bot runs as a generic `IHostedService` |
| **Logging** | Serilog 4.x — async file sink (daily rolling) + colored console |
| **Database** | Entity Framework Core 9 + SQLite — migrations run automatically on startup |
| **DI** | Full Microsoft.Extensions.DependencyInjection with `IDbContextFactory` for safe singleton→DB access |
| **Permissions** | Two-tier bot permission system (role-based + user overrides) |
| **Rules Cache** | Per-guild server rules stored in SQLite, cached in memory |
| **Moderation** | User record log — warnings, mutes, kicks, bans with moderator attribution |
| **Interactive** | Fergun.Interactive registered as a singleton for paginators and selections |

---

## Quick Start

### 1. Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- A Discord bot application — create one at the [Discord Developer Portal](https://discord.com/developers/applications)

### 2. Enable Privileged Gateway Intents

This bot uses two privileged intents that **must** be turned on in the Developer Portal:

1. Open your application → **Bot** tab
2. Under **Privileged Gateway Intents**, enable:
   - ✅ **Server Members Intent** — required for `AlwaysDownloadUsers`
   - ✅ **Message Content Intent** — required to read message text

Without these the bot will fail to connect.

### 3. Configure the bot

Edit `appsettings.json` in the project root:

```json
{
  "token": "YOUR_BOT_TOKEN_HERE"
}
```

### 4. Run

```bash
dotnet run --project src/TempBot
```

The database (`database.db`) is created and migrated automatically on first run.

---

## Project Structure

```
TempBot.NET/
├── appsettings.json                     ← bot token
├── database.db                          ← SQLite database (auto-created)
└── src/
    ├── TempBot/                         ← executable bot project
    │   ├── Program.cs
    │   ├── BotStartup.cs                ← host builder, DI, GatewayIntents
    │   ├── TemplateModuleBase.cs        ← base class for all command modules
    │   ├── Modules/
    │   │   ├── ExampleModule.cs         ← ping, echo, math
    │   │   ├── ConfigurationModule.cs   ← prefix & log channel
    │   │   ├── PermissionsModule.cs     ← permit / revoke / permissions
    │   │   ├── RulesModule.cs           ← rules / rules add/remove/edit
    │   │   └── ModerationModule.cs      ← warn / history / clearwarnings
    │   ├── Preconditions/
    │   │   └── RequirePermissionLevelAttribute.cs
    │   └── Services/
    │       ├── CommandHandler.cs        ← message routing, error handling
    │       ├── StartupService.cs        ← module discovery
    │       └── RulesCacheService.cs     ← in-memory rules cache
    └── TempBot.Infrastructure/          ← data access library
        ├── TemplateBotContext.cs        ← EF Core DbContext
        ├── Models/
        │   ├── GuildConfig.cs
        │   ├── BotPermission.cs         ← enum: None / Moderator / Admin
        │   ├── GuildRolePermission.cs
        │   ├── GuildUserPermission.cs
        │   ├── GuildRule.cs
        │   ├── RecordType.cs            ← enum: Warning / Mute / Kick / Ban …
        │   ├── UserRecord.cs
        │   └── Impl/                   ← repository implementations
        ├── Repositories/               ← repository interfaces
        ├── Extensions/
        │   └── ContextExtensions.cs
        └── Migrations/
```

---

## Commands

All commands respect the per-guild prefix (default `!`). You can also mention the bot instead of using the prefix.

### General

| Command | Description |
|---|---|
| `!ping` | Responds with `Pong!` |
| `!echo <text>` | Echoes the provided text |
| `!math <expression>` | Evaluates a mathematical expression |

### Configuration *(requires Discord Administrator)*

| Command | Description |
|---|---|
| `!prefix` | Show the current command prefix |
| `!prefix <new>` | Change the command prefix for this server |
| `!logs` | Show the current logging channel |
| `!logs #channel` | Set the logging channel |

### Permissions *(requires Discord Administrator)*

The bot has its own two-level permission system on top of Discord's native permissions:

| Level | Value |
|---|---|
| `Moderator` | Can manage rules and issue/view warnings |
| `Admin` | All Moderator permissions + clear warnings |

The **guild owner always has Admin**, regardless of any grants.
**User-level grants override role-level grants** for the same user.

| Command | Description |
|---|---|
| `!permit role @role <Moderator\|Admin>` | Grant a bot permission level to a role |
| `!permit user @user <Moderator\|Admin>` | Grant a bot permission level to a specific user |
| `!revoke role @role` | Remove the bot permission grant from a role |
| `!revoke user @user` | Remove the bot permission grant from a user |
| `!permissions` | List all current role and user permission grants |

### Rules *(write commands require Moderator+)*

| Command | Description |
|---|---|
| `!rules` | Display all server rules (public) |
| `!rules add <text>` | Add a new rule |
| `!rules remove <number>` | Remove a rule; remaining rules are renumbered |
| `!rules edit <number> <text>` | Edit an existing rule |

### Moderation *(requires Moderator+)*

These commands log actions to the database — they do **not** automatically mute/ban users in Discord. Use them to keep a moderation audit trail.

| Command | Permission | Description |
|---|---|---|
| `!warn @user <reason>` | Moderator | Record a warning |
| `!history @user` | Moderator | Show full moderation history for a user |
| `!clearwarnings @user` | Admin | Delete all warnings for a user |

---

## Extending the Bot

### Adding a new command module

1. Create a new file in `src/TempBot/Modules/`
2. Inherit from `TemplateModuleBase` (or plain `ModuleBase<SocketCommandContext>`)
3. Decorate methods with `[Command("name")]`

```csharp
public class MyModule : TemplateModuleBase
{
    [Command("hello")]
    public async Task HelloAsync()
    {
        await ReplyAsync("Hello!");
    }
}
```

No registration needed — modules are discovered automatically via reflection in `StartupService`.

### Using the permission system in a command

```csharp
[Command("sensitiveaction")]
[RequirePermissionLevel(BotPermission.Moderator)]
public async Task SensitiveActionAsync()
{
    // Only Moderators, Admins, and the guild owner can reach here
}
```

### Using interactive features (paginators / selections)

Inject `InteractiveService` from `Fergun.Interactive` in your module constructor:

```csharp
public class MyModule : TemplateModuleBase
{
    private readonly InteractiveService _interactive;

    public MyModule(InteractiveService interactive)
    {
        _interactive = interactive;
    }

    [Command("choose")]
    public async Task ChooseAsync()
    {
        var result = await _interactive.NextMessageAsync(Context, timeout: TimeSpan.FromSeconds(30));
        if (result.IsSuccess)
            await ReplyAsync($"You said: {result.Value.Content}");
    }
}
```

### Adding a new database table

1. Create a model class in `src/TempBot.Infrastructure/Models/`
2. Add a `DbSet<YourModel>` to `TemplateBotContext`
3. Create a repository interface in `Repositories/` and implementation in `Models/Impl/`
4. Register as `AddSingleton<YourRepository>()` in `BotStartup.cs`
5. Generate a migration:

```bash
dotnet ef migrations add YourMigrationName \
  --project src/TempBot.Infrastructure \
  --startup-project src/TempBot
```

---

## Database Schema

| Table | Purpose |
|---|---|
| `GuildConfigs` | Per-guild command prefix and log channel |
| `GuildRolePermissions` | Role → BotPermission level mappings |
| `GuildUserPermissions` | User → BotPermission level overrides |
| `GuildRules` | Numbered server rules per guild |
| `UserRecords` | Moderation action log (warnings, mutes, bans, etc.) |

---

## Package Reference

| Package | Version | Purpose |
|---|---|---|
| Discord.Net | 3.18.0 | Core Discord API client |
| Discord.Net.Commands | 3.18.0 | Prefix command framework |
| Discord.Addons.Hosting | 6.1.0 | IHostedService integration |
| Fergun.Interactive | 1.9.1 | Paginator / selection / next-message helpers |
| EF Core + SQLite | 9.0.2 | ORM and database |
| Serilog | 4.3.1 | Structured logging |

---

## License

MIT
