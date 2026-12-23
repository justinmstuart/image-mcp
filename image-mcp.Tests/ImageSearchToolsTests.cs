using System.Net;

using image_mcp.Options;
using image_mcp.Tests.Helpers;
using image_mcp.Tools;

using Xunit;

using Microsoft.Extensions.Options;

namespace image_mcp.Tests;

public class ImageSearchToolsTests
{
    private static HttpClient CreateFakeHttpClient(string jsonResponse, Uri? baseAddress = null)
    {
        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(jsonResponse, System.Text.Encoding.UTF8, "application/json")
            });
        return new HttpClient(handler) { BaseAddress = baseAddress ?? new Uri("https://api.unsplash.com/") };
    }

    private static IOptions<ImageApiOptions> CreateOptions(string clientId = "test_client_id") =>
        Microsoft.Extensions.Options.Options.Create(new ImageApiOptions
        {
            BaseUrl = "https://api.unsplash.com/",
            ClientId = clientId
        });

    private const string SingleResultJson = """
        {
          "results": [
            {
              "id": "abc123",
              "urls": {
                "raw": "https://example.com/raw",
                "full": "https://example.com/full",
                "regular": "https://example.com/regular",
                "small": "https://example.com/small",
                "thumb": "https://example.com/thumb"
              },
              "description": "A test image",
              "alt_description": "Test alt",
              "width": 800,
              "height": 600,
              "created_at": "2024-01-01T00:00:00Z",
              "updated_at": "2024-01-01T00:00:00Z"
            }
          ]
        }
        """;

    [Fact]
    public async Task SearchImages_ReturnsResults_WhenApiResponseHasResults()
    {
        var client = CreateFakeHttpClient(SingleResultJson);
        var options = CreateOptions();

        var results = await ImageSearchTools.SearchImages(client, options, "nature");

        var list = results.ToList();
        Assert.Single(list);
        Assert.Equal("A test image", list[0].Description);
        Assert.Equal("Test alt", list[0].AltDescription);
        Assert.Equal("https://example.com/regular", list[0].Urls!.Regular);
        Assert.Equal("https://example.com/thumb", list[0].Urls!.Thumb);
        Assert.Null(list[0].Error);
    }

    [Fact]
    public async Task SearchImages_TrimsUrlVariants_ByDefault()
    {
        var client = CreateFakeHttpClient(SingleResultJson);
        var options = CreateOptions();

        var results = await ImageSearchTools.SearchImages(client, options, "nature");

        var urls = Assert.Single(results).Urls;
        Assert.NotNull(urls);
        Assert.Null(urls!.Raw);
        Assert.Null(urls.Full);
        Assert.Null(urls.Small);
        Assert.Equal("https://example.com/regular", urls.Regular);
        Assert.Equal("https://example.com/thumb", urls.Thumb);
    }

    [Fact]
    public async Task SearchImages_ReturnsAllUrlVariants_WhenIncludeAllUrls()
    {
        var client = CreateFakeHttpClient(SingleResultJson);
        var options = CreateOptions();

        var results = await ImageSearchTools.SearchImages(client, options, "nature", includeAllUrls: true);

        var urls = Assert.Single(results).Urls;
        Assert.NotNull(urls);
        Assert.Equal("https://example.com/raw", urls!.Raw);
        Assert.Equal("https://example.com/full", urls.Full);
        Assert.Equal("https://example.com/regular", urls.Regular);
        Assert.Equal("https://example.com/small", urls.Small);
        Assert.Equal("https://example.com/thumb", urls.Thumb);
    }

    [Fact]
    public async Task SearchImages_SerializesTrimmedUrls_WithoutEmptyPlaceholders()
    {
        var client = CreateFakeHttpClient(SingleResultJson);
        var options = CreateOptions();

        var results = (await ImageSearchTools.SearchImages(client, options, "nature")).ToList();
        var json = System.Text.Json.JsonSerializer.Serialize(results, image_mcp.Utils.ProgramUtils.ToolSerializerOptions);

        Assert.Contains("\"regular\":\"https://example.com/regular\"", json);
        Assert.Contains("\"thumb\":\"https://example.com/thumb\"", json);
        Assert.DoesNotContain("raw", json);
        Assert.DoesNotContain("full", json);
        Assert.DoesNotContain("small", json);
    }

    [Fact]
    public async Task SearchImages_ForwardsPerPage_ToApiQuery()
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new FakeHttpMessageHandler(req =>
        {
            capturedRequest = req;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"results": []}""", System.Text.Encoding.UTF8, "application/json")
            };
        });
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions();

        await ImageSearchTools.SearchImages(client, options, "nature", perPage: 3);

        Assert.NotNull(capturedRequest);
        Assert.Contains("per_page=3", capturedRequest!.RequestUri!.Query);
    }

    [Fact]
    public async Task SearchImages_UsesDefaultPerPage_Ten()
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new FakeHttpMessageHandler(req =>
        {
            capturedRequest = req;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"results": []}""", System.Text.Encoding.UTF8, "application/json")
            };
        });
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions();

        await ImageSearchTools.SearchImages(client, options, "nature");

        Assert.NotNull(capturedRequest);
        Assert.Contains($"per_page={ImageSearchTools.DefaultPerPage}", capturedRequest!.RequestUri!.Query);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(31)]
    public async Task SearchImages_ReturnsError_WhenPerPageOutOfRange(int perPage)
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new FakeHttpMessageHandler(req =>
        {
            capturedRequest = req;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"results": []}""", System.Text.Encoding.UTF8, "application/json")
            };
        });
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions();

        var list = (await ImageSearchTools.SearchImages(client, options, "nature", perPage)).ToList();

        var result = Assert.Single(list);
        Assert.StartsWith("Error:", result.Error);
        Assert.Contains($"between 1 and {ImageSearchTools.MaxPerPage}", result.Error);
        Assert.Null(result.Urls);
        Assert.Null(capturedRequest);
    }

    [Fact]
    public async Task SearchImages_ReturnsMultipleResults_WhenApiResponseHasMultipleResults()
    {
        const string json = """
            {
              "results": [
                {
                  "id": "img1",
                  "urls": { "raw": "", "full": "", "regular": "https://a.com/1", "small": "", "thumb": "" },
                  "description": "First image",
                  "alt_description": null,
                  "width": 100, "height": 100,
                  "created_at": "2024-01-01T00:00:00Z", "updated_at": "2024-01-01T00:00:00Z"
                },
                {
                  "id": "img2",
                  "urls": { "raw": "", "full": "", "regular": "https://a.com/2", "small": "", "thumb": "" },
                  "description": null,
                  "alt_description": "Second alt",
                  "width": 200, "height": 200,
                  "created_at": "2024-01-01T00:00:00Z", "updated_at": "2024-01-01T00:00:00Z"
                }
              ]
            }
            """;

        var client = CreateFakeHttpClient(json);
        var options = CreateOptions();

        var results = await ImageSearchTools.SearchImages(client, options, "test");

        var list = results.ToList();
        Assert.Equal(2, list.Count);
        Assert.Equal("First image", list[0].Description);
        Assert.Null(list[0].AltDescription);
        Assert.Null(list[1].Description);
        Assert.Equal("Second alt", list[1].AltDescription);
    }

    [Fact]
    public async Task SearchImages_ReturnsEmpty_WhenApiResponseHasNoResults()
    {
        const string json = """{"results": []}""";

        var client = CreateFakeHttpClient(json);
        var options = CreateOptions();

        var results = await ImageSearchTools.SearchImages(client, options, "xyzzy");

        Assert.Empty(results);
    }

    [Fact]
    public async Task SearchImages_ReturnsErrorResult_WhenApiFails()
    {
        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.Unauthorized));
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions();

        var results = await ImageSearchTools.SearchImages(client, options, "nature");

        var list = results.ToList();
        Assert.Single(list);
        Assert.NotNull(list[0].Error);
        Assert.StartsWith("Error:", list[0].Error);
        Assert.Contains("authentication", list[0].Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SearchImages_ReturnsRateLimitError_WhenApiReturnsForbidden()
    {
        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.Forbidden));
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions();

        var results = await ImageSearchTools.SearchImages(client, options, "nature");

        var result = Assert.Single(results);
        Assert.NotNull(result.Error);
        Assert.Contains("rate limit", result.Error, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("client ID", result.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Null(result.Urls);
    }

    [Fact]
    public async Task SearchImages_ReturnsErrorResult_WhenServerReturns500()
    {
        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.InternalServerError));
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions();

        var results = await ImageSearchTools.SearchImages(client, options, "cars");

        var list = results.ToList();
        Assert.Single(list);
        Assert.NotNull(list[0].Error);
        Assert.Null(list[0].Urls);
    }

    [Fact]
    public async Task SearchImages_SendsClientIdInAuthorizationHeader_NotInUrl()
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new FakeHttpMessageHandler(req =>
        {
            capturedRequest = req;
            const string emptyResults = """{"results": []}""";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(emptyResults, System.Text.Encoding.UTF8, "application/json")
            };
        });
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions("my_custom_client_id");

        await ImageSearchTools.SearchImages(client, options, "test");

        Assert.NotNull(capturedRequest);
        Assert.NotNull(capturedRequest!.Headers.Authorization);
        Assert.Equal("Client-ID", capturedRequest.Headers.Authorization!.Scheme);
        Assert.Equal("my_custom_client_id", capturedRequest.Headers.Authorization.Parameter);
        Assert.DoesNotContain("my_custom_client_id", capturedRequest.RequestUri!.ToString());
        Assert.DoesNotContain("client_id", capturedRequest.RequestUri.Query);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\n")]
    public async Task SearchImages_ReturnsError_WhenQueryIsEmptyOrWhitespace(string query)
    {
        var requestMade = false;
        var handler = new FakeHttpMessageHandler(_ =>
        {
            requestMade = true;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"results": []}""", System.Text.Encoding.UTF8, "application/json")
            };
        });
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions();

        var list = (await ImageSearchTools.SearchImages(client, options, query)).ToList();

        var result = Assert.Single(list);
        Assert.StartsWith("Error:", result.Error);
        Assert.Contains("query", result.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Null(result.Urls);
        Assert.False(requestMade);
    }

    [Fact]
    public async Task SearchImages_TrimsQuery_BeforeSendingRequest()
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new FakeHttpMessageHandler(req =>
        {
            capturedRequest = req;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"results": []}""", System.Text.Encoding.UTF8, "application/json")
            };
        });
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions();

        await ImageSearchTools.SearchImages(client, options, "  nature  ");

        Assert.NotNull(capturedRequest);
        Assert.Contains("query=nature", capturedRequest!.RequestUri!.Query);
        Assert.DoesNotContain("%20", capturedRequest.RequestUri.Query);
    }

    [Fact]
    public async Task SearchImages_PropagatesCancellation_WhenCancellationRequested()
    {
        using var cts = new CancellationTokenSource();
        var handler = new FakeHttpMessageHandler((_, cancellationToken) =>
        {
            cts.Cancel();
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"results": []}""", System.Text.Encoding.UTF8, "application/json")
            });
        });
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ImageSearchTools.SearchImages(client, options, "nature", cancellationToken: cts.Token));
    }

    [Fact]
    public async Task SearchImages_ReturnsTimeoutError_WhenHttpClientTimesOut()
    {
        var handler = new FakeHttpMessageHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.unsplash.com/"),
            Timeout = TimeSpan.FromMilliseconds(100),
        };
        var options = CreateOptions();

        var list = (await ImageSearchTools.SearchImages(client, options, "nature")
            .WaitAsync(TimeSpan.FromSeconds(5))).ToList();

        var result = Assert.Single(list);
        Assert.StartsWith("Error:", result.Error);
        Assert.Contains("timed out", result.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Null(result.Urls);
    }

    [Fact]
    public async Task SearchImages_EnforcesOwnTimeout_WhenHttpClientHasNoTimeout()
    {
        var handler = new FakeHttpMessageHandler(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.unsplash.com/"),
            Timeout = Timeout.InfiniteTimeSpan,
        };
        var options = CreateOptions();

        var list = (await ImageSearchTools.SearchImagesCore(
                client,
                options,
                "nature",
                ImageSearchTools.DefaultPerPage,
                false,
                TimeSpan.FromMilliseconds(50),
                CancellationToken.None)
            .WaitAsync(TimeSpan.FromSeconds(5))).ToList();

        var result = Assert.Single(list);
        Assert.StartsWith("Error:", result.Error);
        Assert.Contains("timed out", result.Error, StringComparison.OrdinalIgnoreCase);
        Assert.Null(result.Urls);
    }

    [Fact]
    public async Task SearchImages_ReturnsSanitizedError_WhenUnexpectedExceptionOccurs()
    {
        const string sensitiveDetail = "secret-token-/home/user/appsettings.json";
        var handler = new FakeHttpMessageHandler(_ => throw new InvalidOperationException(sensitiveDetail));
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions("my_custom_client_id");

        var list = (await ImageSearchTools.SearchImages(client, options, "nature")).ToList();

        var result = Assert.Single(list);
        Assert.StartsWith("Error:", result.Error);
        Assert.DoesNotContain(sensitiveDetail, result.Error);
        Assert.DoesNotContain("secret-token", result.Error);
        Assert.DoesNotContain("appsettings", result.Error);
        Assert.DoesNotContain("my_custom_client_id", result.Error);
        Assert.Null(result.Urls);
    }

    [Fact]
    public async Task SearchImages_UrlEncodesQuery()
    {
        HttpRequestMessage? capturedRequest = null;
        var handler = new FakeHttpMessageHandler(req =>
        {
            capturedRequest = req;
            const string emptyResults = """{"results": []}""";
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(emptyResults, System.Text.Encoding.UTF8, "application/json")
            };
        });
        var client = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var options = CreateOptions();

        await ImageSearchTools.SearchImages(client, options, "cat & dog");

        Assert.NotNull(capturedRequest);
        Assert.Contains("cat", capturedRequest!.RequestUri!.Query);
        Assert.DoesNotContain(" ", capturedRequest.RequestUri.Query);
    }
}
