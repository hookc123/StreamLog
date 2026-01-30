using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Core.Models;

public class RankedWatchProvider
{
    public ProviderOfferType OfferType { get; set; }
    public WatchProvider Provider { get; set; } = new WatchProvider();
}