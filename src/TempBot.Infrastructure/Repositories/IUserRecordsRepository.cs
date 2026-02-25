using System.Collections.Generic;
using System.Threading.Tasks;
using TempBot.Infrastructure.Models;

namespace TempBot.Infrastructure.Repositories
{
    public interface IUserRecordsRepository
    {
        Task<UserRecord> AddRecordAsync(ulong guildId, ulong userId, ulong moderatorId, RecordType type, string reason);
        Task<IReadOnlyList<UserRecord>> GetRecordsAsync(ulong guildId, ulong userId);
        Task<int> ClearWarningsAsync(ulong guildId, ulong userId);
    }
}
