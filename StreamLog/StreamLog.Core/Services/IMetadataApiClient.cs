using StreamLog.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Core.Services;

public interface IMetadataApiClient
{
    Task<IReadOnlyList<TitleSummary>> SearchTitlesAsync(string query, CancellationToken ct);
    Task<TitleDetails> GetTitleDetailsAsync(int tmdbId, string mediaType, CancellationToken ct);
    Task<WatchAvailability> GetWatchAvailabilityAsync(int tmdbId, string mediaType, string region, CancellationToken ct);
    Task<Credits> GetCreditsAsync(int tmdbId, string mediaType, CancellationToken ct);
}