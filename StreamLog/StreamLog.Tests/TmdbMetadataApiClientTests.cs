using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Net;
using System.Net.Http;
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

    private static HttpClient CreateHttpClient(string json, HttpStatusCode statusCode = HttpStatusCode.OK)
    {
        var handler = new StubHttpMessageHandler(_ =>
        {
            var resp = new HttpResponseMessage(statusCode);
            resp.Content = new StringContent(json, Encoding.UTF8, "application/json");
            return resp;
        });

        return new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.themoviedb.org/3/")
        };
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

        var http = CreateHttpClient(json);
        var client = new TmdbMetadataApiClient(http, "fake_key");

        var results = await client.SearchTitlesAsync("x", CancellationToken.None);

        Assert.Equal(2, results.Count);
        Assert.All(results, r => Assert.True(r.MediaType == "movie" || r.MediaType == "tv"));
    }

    [Fact]
    public async Task SearchTitlesAsync_WhenResultsMissing_ReturnsEmpty()
    {
        var json = @"{ ""page"": 1 }";

        var http = CreateHttpClient(json);
        var client = new TmdbMetadataApiClient(http, "fake_key");

        var results = await client.SearchTitlesAsync("x", CancellationToken.None);

        Assert.Empty(results);
    }

    [Fact]
    public async Task SearchTitlesAsync_WhenApiKeyMissing_Throws()
    {
        var json = @"{ ""results"": [] }";

        var http = CreateHttpClient(json);
        var client = new TmdbMetadataApiClient(http, "");

        await Assert.ThrowsAsync<InvalidOperationException>(() => client.SearchTitlesAsync("x", CancellationToken.None));
    }
}
