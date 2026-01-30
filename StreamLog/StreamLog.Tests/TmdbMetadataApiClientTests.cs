using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using StreamLog.Core.Services;
using Xunit;

namespace StreamLog.Tests;

public class TmdbMetadataApiClientTests
{
    private sealed class StubHttpMessageHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, HttpResponseMessage> _handler;

        public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(_handler(request));
        }
    }

    private static HttpClient CreateHttpClient(Func<HttpRequestMessage, HttpResponseMessage> handler)
    {
        return new HttpClient(new StubHttpMessageHandler(handler))
        {
            BaseAddress = new Uri("https://api.themoviedb.org/3/")
        };
    }

    private static HttpResponseMessage JsonResponse(string json, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var resp = new HttpResponseMessage(statusCode);
        resp.Content = new StringContent(json, Encoding.UTF8, "application/json");
        return resp;
    }

    // -----------------------------
    // SearchTitlesAsync tests
    // -----------------------------

    [Fact]
    public async Task SearchTitlesAsync_WhenQueryIsBlank_DoesNotCallHttp_AndReturnsEmpty()
    {
        var http = CreateHttpClient(_ => throw new InvalidOperationException("HTTP should not be called for blank query."));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        var results1 = await client.SearchTitlesAsync("", CancellationToken.None);
        var results2 = await client.SearchTitlesAsync("   ", CancellationToken.None);

        Assert.Empty(results1);
        Assert.Empty(results2);
    }

    [Fact]
    public async Task SearchTitlesAsync_BuildsExpectedUrl_AndEncodesQuery()
    {
        HttpRequestMessage? captured = null;

        var http = CreateHttpClient(req =>
        {
            captured = req;
            return JsonResponse(@"{ ""results"": [] }");
        });

        var client = new TmdbMetadataApiClient(http, "fake_key");

        await client.SearchTitlesAsync("a b", CancellationToken.None);

        Assert.NotNull(captured);
        var url = captured!.RequestUri!.ToString();

        Assert.Contains("search/multi", url);
        Assert.Contains("api_key=fake_key", url);
        Assert.Contains("include_adult=false", url);
        Assert.Contains("query=a%20b", url); // Uri.EscapeDataString uses %20 for spaces
    }

    [Fact]
    public async Task SearchTitlesAsync_FiltersToMovieAndTvOnly()
    {
        var json = @"{
            ""results"": [
                { ""media_type"": ""movie"", ""id"": 1, ""title"": ""A"", ""release_date"": ""2020-01-01"", ""poster_path"": ""/a.jpg"" },
                { ""media_type"": ""tv"",    ""id"": 2, ""name"":  ""B"", ""first_air_date"": ""2019-01-01"", ""poster_path"": ""/b.jpg"" },
                { ""media_type"": ""person"", ""id"": 3, ""name"": ""C"" }
            ]
        }";

        var http = CreateHttpClient(_ => JsonResponse(json));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        var results = await client.SearchTitlesAsync("x", CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.All(results, r => Assert.True(r.MediaType == "movie" || r.MediaType == "tv"));
    }

    [Fact]
    public async Task SearchTitlesAsync_ParsesYear_AndPosterUrl()
    {
        var json = @"{
            ""results"": [
                { ""media_type"": ""movie"", ""id"": 10, ""title"": ""My Movie"", ""release_date"": ""2021-12-25"", ""poster_path"": ""/p.jpg"" }
            ]
        }";

        var http = CreateHttpClient(_ => JsonResponse(json));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        var results = await client.SearchTitlesAsync("x", CancellationToken.None);

        Assert.Single(results);
        Assert.Equal(10, results[0].TmdbId);
        Assert.Equal("movie", results[0].MediaType);
        Assert.Equal("My Movie", results[0].Title);
        Assert.Equal("2021", results[0].Year);
        Assert.Equal("https://image.tmdb.org/t/p/w342/p.jpg", results[0].PosterUrl);
    }

    [Fact]
    public async Task SearchTitlesAsync_WhenPosterPathNull_ReturnsNullPosterUrl()
    {
        var json = @"{
            ""results"": [
                { ""media_type"": ""tv"", ""id"": 11, ""name"": ""Show"", ""first_air_date"": ""2022-01-01"", ""poster_path"": null }
            ]
        }";

        var http = CreateHttpClient(_ => JsonResponse(json));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        var results = await client.SearchTitlesAsync("x", CancellationToken.None);

        Assert.Single(results);
        Assert.Null(results[0].PosterUrl);
    }

    [Fact]
    public async Task SearchTitlesAsync_WhenResultsMissing_ReturnsEmpty()
    {
        var http = CreateHttpClient(_ => JsonResponse(@"{ ""page"": 1 }"));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        var results = await client.SearchTitlesAsync("x", CancellationToken.None);

        Assert.Empty(results);
    }

    [Fact]
    public async Task SearchTitlesAsync_WhenApiKeyMissing_Throws()
    {
        var http = CreateHttpClient(_ => JsonResponse(@"{ ""results"": [] }"));
        var client = new TmdbMetadataApiClient(http, "");

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.SearchTitlesAsync("x", CancellationToken.None));
    }

    [Fact]
    public async Task SearchTitlesAsync_WhenHttpStatusNotSuccess_ThrowsHttpRequestException()
    {
        var http = CreateHttpClient(_ => JsonResponse(@"{ }", HttpStatusCode.Unauthorized));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        await Assert.ThrowsAsync<HttpRequestException>(() => client.SearchTitlesAsync("x", CancellationToken.None));
    }

    // -----------------------------
    // GetTitleDetailsAsync tests
    // -----------------------------

    [Fact]
    public async Task GetTitleDetailsAsync_WhenTmdbIdInvalid_Throws()
    {
        var http = CreateHttpClient(_ => JsonResponse(@"{ }"));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.GetTitleDetailsAsync(0, "movie", CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.GetTitleDetailsAsync(-5, "tv", CancellationToken.None));
    }

    [Fact]
    public async Task GetTitleDetailsAsync_WhenMediaTypeInvalid_Throws()
    {
        var http = CreateHttpClient(_ => JsonResponse(@"{ }"));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        await Assert.ThrowsAsync<ArgumentException>(() => client.GetTitleDetailsAsync(1, "person", CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => client.GetTitleDetailsAsync(1, "", CancellationToken.None));
    }

    [Fact]
    public async Task GetTitleDetailsAsync_WhenApiKeyMissing_Throws()
    {
        var http = CreateHttpClient(_ => JsonResponse(@"{ }"));
        var client = new TmdbMetadataApiClient(http, "");

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.GetTitleDetailsAsync(1, "movie", CancellationToken.None));
    }

    [Fact]
    public async Task GetTitleDetailsAsync_BuildsExpectedUrl()
    {
        HttpRequestMessage? captured = null;

        var http = CreateHttpClient(req =>
        {
            captured = req;
            return JsonResponse(@"{ ""title"": ""X"", ""overview"": ""O"", ""release_date"": ""2020-01-01"", ""poster_path"": ""/p.jpg"" }");
        });

        var client = new TmdbMetadataApiClient(http, "fake_key");

        await client.GetTitleDetailsAsync(123, "movie", CancellationToken.None);

        Assert.NotNull(captured);
        var url = captured!.RequestUri!.ToString();

        Assert.Contains("movie/123", url);
        Assert.Contains("language=en-US", url);
        Assert.Contains("api_key=fake_key", url);
    }

    [Fact]
    public async Task GetTitleDetailsAsync_ParsesMovieDetails()
    {
        var json = @"{
            ""title"": ""Interstellar"",
            ""overview"": ""Space stuff"",
            ""release_date"": ""2014-11-07"",
            ""poster_path"": ""/abc.jpg""
        }";

        var http = CreateHttpClient(_ => JsonResponse(json));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        var details = await client.GetTitleDetailsAsync(42, "movie", CancellationToken.None);

        Assert.Equal(42, details.TmdbId);
        Assert.Equal("movie", details.MediaType);
        Assert.Equal("Interstellar", details.Title);
        Assert.Equal("Space stuff", details.Overview);
        Assert.Equal("2014", details.Year);
        Assert.Equal("https://image.tmdb.org/t/p/w342/abc.jpg", details.PosterUrl);
    }

    [Fact]
    public async Task GetTitleDetailsAsync_ParsesTvDetails()
    {
        var json = @"{
            ""name"": ""Breaking Good"",
            ""overview"": ""Not bad"",
            ""first_air_date"": ""2010-01-20"",
            ""poster_path"": ""/tv.jpg""
        }";

        var http = CreateHttpClient(_ => JsonResponse(json));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        var details = await client.GetTitleDetailsAsync(77, "tv", CancellationToken.None);

        Assert.Equal(77, details.TmdbId);
        Assert.Equal("tv", details.MediaType);
        Assert.Equal("Breaking Good", details.Title);
        Assert.Equal("Not bad", details.Overview);
        Assert.Equal("2010", details.Year);
        Assert.Equal("https://image.tmdb.org/t/p/w342/tv.jpg", details.PosterUrl);
    }

    [Fact]
    public async Task GetTitleDetailsAsync_WhenPosterPathNull_ReturnsNullPosterUrl()
    {
        var json = @"{
            ""title"": ""No Poster"",
            ""overview"": ""-"",
            ""release_date"": ""2021-01-01"",
            ""poster_path"": null
        }";

        var http = CreateHttpClient(_ => JsonResponse(json));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        var details = await client.GetTitleDetailsAsync(9, "movie", CancellationToken.None);

        Assert.Null(details.PosterUrl);
    }

    [Fact]
    public async Task GetTitleDetailsAsync_WhenDateEmpty_ReturnsNAYear()
    {
        var json = @"{
            ""title"": ""No Date"",
            ""overview"": ""-"",
            ""release_date"": """",
            ""poster_path"": ""/p.jpg""
        }";

        var http = CreateHttpClient(_ => JsonResponse(json));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        var details = await client.GetTitleDetailsAsync(10, "movie", CancellationToken.None);

        Assert.Equal("N/A", details.Year);
    }

    [Fact]
    public async Task GetTitleDetailsAsync_WhenHttpStatusNotSuccess_ThrowsHttpRequestException()
    {
        var http = CreateHttpClient(_ => JsonResponse(@"{ }", HttpStatusCode.NotFound));
        var client = new TmdbMetadataApiClient(http, "fake_key");

        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetTitleDetailsAsync(999, "movie", CancellationToken.None));
    }
}
