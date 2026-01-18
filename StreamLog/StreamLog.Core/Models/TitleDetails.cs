using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace StreamLog.Core.Models;

public class TitleDetails
{
    public int TmdbId { get; init; }
    public string MediaType { get; init; } = "";
    public string Title { get; init; } = "";
    public string Overview { get; init; } = "";
    public string Year { get; init; } = "";
    public string? PosterUrl { get; init; }
}