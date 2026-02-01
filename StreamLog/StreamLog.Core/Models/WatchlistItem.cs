using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Core.Models;

public class WatchlistItem
{
    public long Id { get; set; }
    public int TmdbId { get; set; }
    public string MediaType { get; set; } = ""; // "movie" | "tv"

    public string Title { get; set; } = "";
    public int? Year { get; set; }
    public string? PosterUrl { get; set; }

    public int SortIndex { get; set; }
    public DateTimeOffset AddedAt { get; set; } = DateTimeOffset.UtcNow;
}