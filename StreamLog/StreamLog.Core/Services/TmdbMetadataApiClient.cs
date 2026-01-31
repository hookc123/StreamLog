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
    private const string ProviderLogoSize = "w92";
    private const string ProfileSize = "w185";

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

        if (tmdbId <= 0)
            throw new ArgumentOutOfRangeException(nameof(tmdbId));

        if (mediaType != "movie" && mediaType != "tv")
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
        EnsureApiKey();

        if (tmdbId <= 0)
            throw new ArgumentOutOfRangeException(nameof(tmdbId));

        if (mediaType != "movie" && mediaType != "tv")
            throw new ArgumentException("mediaType must be either 'movie' or 'tv'", nameof(mediaType));

        if (string.IsNullOrWhiteSpace(region))
            region = "US";

        region = region.Trim().ToUpperInvariant();

        // TMDB endpoint:
        // movie/{id}/watch/providers  OR  tv/{id}/watch/providers
        var url = $"{mediaType}/{tmdbId}/watch/providers?api_key={_apiKey}";

        var resp = await _http.GetAsync(url, ct);
        resp.EnsureSuccessStatusCode();

        var stream = await resp.Content.ReadAsStreamAsync(ct);
        var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        // Default “empty” availability for that region
        var availability = new WatchAvailability
        {
            Region = region,
            TmdbLink = null,
            Free = Array.Empty<WatchProvider>(),
            Subscription = Array.Empty<WatchProvider>(),
            Rent = Array.Empty<WatchProvider>(),
            Buy = Array.Empty<WatchProvider>()
        };

        var root = doc.RootElement;

        if (!root.TryGetProperty("results", out var results))
            return availability;

        // results has country codes
        if (!results.TryGetProperty(region, out var regionObj))
            return availability;

        // regionObj
        if (regionObj.TryGetProperty("link", out var linkEl))
            availability.TmdbLink = linkEl.GetString();

        availability.Subscription = ParseProviderList(regionObj, "flatrate");
        availability.Rent = ParseProviderList(regionObj, "rent");
        availability.Buy = ParseProviderList(regionObj, "buy");

        // Some regions may not have "free" but might have "ads"
        var free = ParseProviderList(regionObj, "free");
        if (free.Count == 0)
            free = ParseProviderList(regionObj, "ads");

        availability.Free = free;

        return availability;
    }

    public async Task<Credits> GetCreditsAsync(int tmdbId, string mediaType, CancellationToken ct)
    {
        EnsureApiKey();

        if (tmdbId <= 0)
            throw new ArgumentOutOfRangeException(nameof(tmdbId));

        if (mediaType != "movie" && mediaType != "tv")
            throw new ArgumentException("mediaType must be either 'movie' or 'tv'", nameof(mediaType));

        var url = $"{mediaType}/{tmdbId}/credits?api_key={_apiKey}";

        var resp = await _http.GetAsync(url, ct);
        resp.EnsureSuccessStatusCode();

        var stream = await resp.Content.ReadAsStreamAsync(ct);
        var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var root = doc.RootElement;

        if (!root.TryGetProperty("cast", out var castEl) || castEl.ValueKind != JsonValueKind.Array)
        {
            return new Credits { Cast = Array.Empty<CastMember>() };
        }

        System.Diagnostics.Debug.WriteLine($"[CreditsRaw] cast array length = {castEl.GetArrayLength()}");


        var cast = new List<CastMember>();

        foreach (var c in castEl.EnumerateArray())
        {
            var id = c.TryGetProperty("id", out var idEl) ? idEl.GetInt32() : 0;
            var name = c.TryGetProperty("name", out var nameEl) ? nameEl.GetString() : null;
            var character = c.TryGetProperty("character", out var charEl) ? charEl.GetString() : null;
            var order = c.TryGetProperty("order", out var orderEl) ? orderEl.GetInt32() : int.MaxValue;
            var profilePath = c.TryGetProperty("profile_path", out var profEl) ? profEl.GetString() : null;

            if (id <= 0 || string.IsNullOrWhiteSpace(name))
                continue;

            var profileUrl = string.IsNullOrWhiteSpace(profilePath)
                ? null
                : $"{ImageBaseUrl}{ProfileSize}{profilePath}";

            cast.Add(new CastMember
            {
                PersonId = id,
                Name = name!,
                Character = string.IsNullOrWhiteSpace(character) ? null : character,
                ProfileUrl = profileUrl,
                Order = order
            });
        }

        System.Diagnostics.Debug.WriteLine($"[CreditsParsed] after filtering = {cast.Count}");


        // Top cast first
        var sorted = cast
            .OrderBy(c => c.Order)
            .Take(12)
            .ToList();

        return new Credits { Cast = sorted };
    }

    private void EnsureApiKey()
    {
        if (string.IsNullOrWhiteSpace(_apiKey))
            throw new InvalidOperationException("Missing STREAMLOG_TMDB_API_KEY environment variable.");
    }

    private List<WatchProvider> ParseProviderList(JsonElement regionObj, string propertyName)
    {
        if (!regionObj.TryGetProperty(propertyName, out var listEl) || listEl.ValueKind != JsonValueKind.Array)
            return new List<WatchProvider>();

        var providers = new List<WatchProvider>();

        foreach (var p in listEl.EnumerateArray())
        {
            // TMDB fields: provider_id, provider_name, logo_path
            var id = p.TryGetProperty("provider_id", out var idEl) ? idEl.GetInt32() : 0;
            var name = p.TryGetProperty("provider_name", out var nameEl) ? nameEl.GetString() : null;
            var logoPath = p.TryGetProperty("logo_path", out var logoEl) ? logoEl.GetString() : null;

            if (id <= 0 || string.IsNullOrWhiteSpace(name))
                continue;

            var logoUrl = string.IsNullOrWhiteSpace(logoPath) ? null : $"{ImageBaseUrl}{ProviderLogoSize}{logoPath}";

            providers.Add(new WatchProvider
            {
                ProviderId = id,
                ProviderName = name!,
                LogoUrl = logoUrl
            });
        }

        // Deterministic ordering inside each bucket
        return providers.OrderBy(p => p.ProviderName).ToList();
    }
}

