using StreamLog.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Core.Services;

public interface IWatchlistRepository
{
    Task InitializeAsync(CancellationToken ct);

    Task<IReadOnlyList<WatchlistItem>> GetAllAsync(CancellationToken ct);
    Task<WatchlistItem> AddOrGetExistingAsync(WatchlistItem item, CancellationToken ct);
    Task RemoveAsync(long id, CancellationToken ct);

    Task<IReadOnlyList<WatchlistItem>> MoveUpAsync(long id, CancellationToken ct);
    Task<IReadOnlyList<WatchlistItem>> MoveDownAsync(long id, CancellationToken ct);
}