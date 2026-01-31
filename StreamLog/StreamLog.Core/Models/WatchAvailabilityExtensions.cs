using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Core.Models;

public static class WatchAvailabilityExtensions
{
    public static IReadOnlyList<RankedWatchProvider> ToRankedList(this WatchAvailability availability)
    {
        var ranked = new List<RankedWatchProvider>();

        // --- priority order: Free -> Subscription -> Rent -> Buy
        AppendProvidersWithType(ranked, availability.Free, ProviderOfferType.Free);
        AppendProvidersWithType(ranked, availability.Subscription, ProviderOfferType.Subscription);
        AppendProvidersWithType(ranked, availability.Rent, ProviderOfferType.Rent);
        AppendProvidersWithType(ranked, availability.Buy, ProviderOfferType.Buy);

        return ranked;
    }

    private static void AppendProvidersWithType(List<RankedWatchProvider> target, IReadOnlyList<WatchProvider> providers, ProviderOfferType type)
    {
        for (int i = 0; i < providers.Count; i++)
        {
            target.Add(new RankedWatchProvider
            {
                OfferType = type,
                Provider = providers[i]
            });
        }
    }
}