using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Core.Models;

public sealed class WatchProvider
{
    public int ProviderId { get; set; }
    public string ProviderName { get; set; } = "";
    public string? LogoUrl { get; set; }
}