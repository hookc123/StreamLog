using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Text.Json;
using StreamLog.Core.Models;

namespace StreamLog.Core.Services;

public class TmdbMetadataApiClient : IMetadataApiClient
{
    private readonly HttpClient _http;
    private readonly string _apiKey;
    private const string ImageBaseUrl = "https://image.tmdb.org/t/p/";
    private const string PosterSize = "w342";

    public TmdbMetadataApiClient(HttpClient http, string apiKey)
    {
        _http = http;
        _apiKey = apiKey;
        _http.BaseAddress ??= new Uri("https://api.themoviedb.org/3/");
    }

    public async Task<IReadOnlyList<TitleSummary>> SearchTitlesAsync(string query, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(query))
            return Array.Empty<TitleSummary>();

        EnsureApiKey();

        var url = $"search/multi?api_key={_apiKey}&query={Uri.EscapeDataString(query)}&include_adult=false";
        var response = await _http.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();

        var stream = await response.Content.ReadAsStreamAsync(ct);
        var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        if (!doc.RootElement.TryGetProperty("results", out var results))
            return Array.Empty<TitleSummary>();

        var summaries = new List<TitleSummary>();

        foreach (var item in results.EnumerateArray())
        {
            var mediaType = item.GetProperty("media_type").GetString();
            if (mediaType != "movie" && mediaType != "tv")
                continue;

            var tmdbId = item.GetProperty("id").GetInt32();
            var title = mediaType == "movie" ? item.GetProperty("title").GetString() : item.GetProperty("name").GetString();
            var dateString = mediaType == "movie" ? item.GetProperty("release_date").GetString() : item.GetProperty("first_air_date").GetString();
            var year = !string.IsNullOrWhiteSpace(dateString) && dateString.Length >= 4 ? dateString.Substring(0, 4) : "N/A";
            var posterPath = item.GetProperty("poster_path").GetString();
            var posterUrl = string.IsNullOrWhiteSpace(posterPath) ? null : $"{ImageBaseUrl}{PosterSize}{posterPath}";

            summaries.Add(new TitleSummary
            {
                TmdbId = tmdbId,
                MediaType = mediaType!,
                Title = title!,
                Year = year,
                PosterUrl = posterUrl
            });
        }
        return summaries;
    }

    public async Task<TitleDetails> GetTitleDetailsAsync(int tmdbId, string mediaType, CancellationToken ct)
    {
        EnsureApiKey();

        if (tmdbId<=0)
            throw new ArgumentOutOfRangeException(nameof(tmdbId));

        if(mediaType != "movie" && mediaType != "tv")
            throw new ArgumentException("mediaType must be either 'movie' or 'tv'", nameof(mediaType));

        var url = $"{mediaType}/{tmdbId}?language=en-US&api_key={_apiKey}";

        var resp = await _http.GetAsync(url, ct);
        resp.EnsureSuccessStatusCode();

        var stream = await resp.Content.ReadAsStreamAsync(ct);
        var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var root = doc.RootElement;

        var title = mediaType == "movie" ? root.GetProperty("title").GetString() : root.GetProperty("name").GetString();
        var overview = root.GetProperty("overview").GetString();
        var dateString = mediaType == "movie" ? root.GetProperty("release_date").GetString() : root.GetProperty("first_air_date").GetString();
        var year = !string.IsNullOrWhiteSpace(dateString) && dateString.Length >= 4 ? dateString.Substring(0, 4) : "N/A";
        var posterPath = root.GetProperty("poster_path").GetString();
        var posterUrl = string.IsNullOrWhiteSpace(posterPath) ? null : $"{ImageBaseUrl}{PosterSize}{posterPath}";

        return new TitleDetails
        {
            TmdbId = tmdbId,
            MediaType = mediaType,
            Title = title!,
            Overview = overview!,
            Year = year,
            PosterUrl = posterUrl
        };
    }

    public async Task<WatchAvailability> GetWatchAvailabilityAsync(int tmdbId, string mediaType, string region, CancellationToken ct)
    {
        return await Task.FromResult<WatchAvailability>(new WatchAvailability
        {
            Region = region,
            TmdbLink = null,
            Free = Array.Empty<WatchProvider>(),
            Subscription = Array.Empty<WatchProvider>(),
            Rent = Array.Empty<WatchProvider>(),
            Buy = Array.Empty<WatchProvider>()
        });
    }

    private void EnsureApiKey()
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
            throw new InvalidOperationException("Missing STREAMLOG_TMDB_API_KEY environment variable.");
    }
}

