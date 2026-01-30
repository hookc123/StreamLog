using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Core.Models;

public sealed class WatchAvailability
{
    public string Region { get; set; } = "US";

    // TMDB includes a general link for “where to watch” pages per region
    public string? TmdbLink { get; set; }

    // Grouped buckets (this is what the UI will bind to later)
    public IReadOnlyList<WatchProvider> Free { get; set; } = new List<WatchProvider>();
    public IReadOnlyList<WatchProvider> Subscription { get; set; } = new List<WatchProvider>();
    public IReadOnlyList<WatchProvider> Rent { get; set; } = new List<WatchProvider>();
    public IReadOnlyList<WatchProvider> Buy { get; set; } = new List<WatchProvider>();
}