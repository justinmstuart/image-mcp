using System.IO.Pipelines;
using System.Net;

using image_mcp.Options;
using image_mcp.Utils;

using Xunit;

using image_mcp.Tests.Helpers;
using image_mcp.Tools;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace image_mcp.Tests;

public class McpServerIntegrationTests : IAsyncDisposable
{
    private readonly Pipe _clientToServer = new();
    private readonly Pipe _serverToClient = new();
    private readonly CancellationTokenSource _cts = new();
    private Task? _serverTask;
    private McpClient? _client;
    private ServiceProvider? _serviceProvider;

    private async Task<McpClient> SetupAsync(HttpClient httpClient)
    {
        var services = new ServiceCollection();
        services.AddMcpServer()
            .WithToolsFromAssembly(typeof(ImageSearchTools).Assembly, ProgramUtils.ToolSerializerOptions);
        services.AddSingleton(httpClient);
        services.AddOptions<ImageApiOptions>()
            .Configure(opts =>
            {
                opts.BaseUrl = "https://api.unsplash.com/";
                opts.ClientId = "test_client_id";
            });

        _serviceProvider = services.BuildServiceProvider();
        var mcpOptions = _serviceProvider.GetRequiredService<IOptions<McpServerOptions>>().Value;

        var serverTransport = new StreamServerTransport(
            _clientToServer.Reader.AsStream(),
            _serverToClient.Writer.AsStream(),
            "test-session",
            null);

        var server = McpServer.Create(serverTransport, mcpOptions, null, _serviceProvider);
        _serverTask = server.RunAsync(_cts.Token);

        var clientTransport = new StreamClientTransport(
            _clientToServer.Writer.AsStream(),
            _serverToClient.Reader.AsStream(),
            null);

        _client = await McpClient.CreateAsync(
            clientTransport,
            new McpClientOptions
            {
                ClientInfo = new Implementation { Name = "test-client", Version = "1.0" }
            });

        return _client;
    }

    [Fact]
    public async Task ListTools_ReturnsSearchImagesTool()
    {
        var httpClient = new HttpClient { BaseAddress = new Uri("https://api.unsplash.com/") };
        var client = await SetupAsync(httpClient);

        var tools = await client.ListToolsAsync();

        Assert.Contains(tools, t => t.Name == "search_images");
    }

    [Fact]
    public async Task CallSearchImages_ReturnsImageResults_ViaProtocol()
    {
        const string json = """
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
                  "description": "Nature photo",
                  "alt_description": "Green forest",
                  "width": 1200,
                  "height": 800,
                  "created_at": "2024-01-01T00:00:00Z",
                  "updated_at": "2024-01-01T00:00:00Z"
                }
              ]
            }
            """;

        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            });
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var client = await SetupAsync(httpClient);

        var result = await client.CallToolAsync(
            "search_images",
            new Dictionary<string, object?> { ["query"] = "nature" });

        Assert.NotNull(result);
        Assert.NotEqual(true, result.IsError);
        Assert.NotEmpty(result.Content);
    }

    [Fact]
    public async Task CallSearchImages_ReturnsCompactPayload_WithoutHtmlEscapingOrNulls()
    {
        const string json = """
            {
              "results": [
                {
                  "id": "abc123",
                  "urls": {
                    "raw": "https://example.com/raw?a=1&b=2",
                    "full": "https://example.com/full?a=1&b=2",
                    "regular": "https://example.com/regular?a=1&b=2",
                    "small": "https://example.com/small?a=1&b=2",
                    "thumb": "https://example.com/thumb?a=1&b=2"
                  },
                  "description": null,
                  "alt_description": "Nature photo",
                  "width": 1200,
                  "height": 800,
                  "created_at": "2024-01-01T00:00:00Z",
                  "updated_at": "2024-01-01T00:00:00Z"
                }
              ]
            }
            """;

        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            });
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var client = await SetupAsync(httpClient);

        var result = await client.CallToolAsync(
            "search_images",
            new Dictionary<string, object?> { ["query"] = "nature" });

        var text = result.Content.OfType<TextContentBlock>().Single().Text;

        Assert.Contains("\"regular\":\"https://example.com/regular?a=1&b=2\"", text);
        Assert.Contains("\"thumb\":\"https://example.com/thumb?a=1&b=2\"", text);
        Assert.DoesNotContain(@"\u0026", text);
        Assert.DoesNotContain("\"raw\"", text);
        Assert.DoesNotContain("\"full\"", text);
        Assert.DoesNotContain("\"small\"", text);
        Assert.Contains("\"altDescription\":\"Nature photo\"", text);
        Assert.DoesNotContain("\"description\"", text);
        Assert.DoesNotContain("\"error\"", text);
    }

    [Fact]
    public async Task CallSearchImages_ReturnsAllUrlVariants_WhenIncludeAllUrls_ViaProtocol()
    {
        const string json = """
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
                  "description": "Nature photo",
                  "alt_description": "Green forest",
                  "width": 1200,
                  "height": 800,
                  "created_at": "2024-01-01T00:00:00Z",
                  "updated_at": "2024-01-01T00:00:00Z"
                }
              ]
            }
            """;

        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json")
            });
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var client = await SetupAsync(httpClient);

        var result = await client.CallToolAsync(
            "search_images",
            new Dictionary<string, object?> { ["query"] = "nature", ["includeAllUrls"] = true });

        var text = result.Content.OfType<TextContentBlock>().Single().Text;

        Assert.Contains("\"raw\":\"https://example.com/raw\"", text);
        Assert.Contains("\"full\":\"https://example.com/full\"", text);
        Assert.Contains("\"small\":\"https://example.com/small\"", text);
    }

    [Fact]
    public async Task CallSearchImages_ForwardsPerPage_ViaProtocol()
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
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var client = await SetupAsync(httpClient);

        await client.CallToolAsync(
            "search_images",
            new Dictionary<string, object?> { ["query"] = "nature", ["perPage"] = 2 });

        Assert.NotNull(capturedRequest);
        Assert.Contains("per_page=2", capturedRequest!.RequestUri!.Query);
    }

    [Fact]
    public async Task CallSearchImages_ReturnsErrorContent_WhenPerPageOutOfRange_ViaProtocol()
    {
        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"results": []}""", System.Text.Encoding.UTF8, "application/json")
            });
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var client = await SetupAsync(httpClient);

        var result = await client.CallToolAsync(
            "search_images",
            new Dictionary<string, object?> { ["query"] = "nature", ["perPage"] = 99 });

        var text = result.Content.OfType<TextContentBlock>().Single().Text;

        Assert.Contains("perPage must be between 1 and 30", text);
    }

    [Fact]
    public async Task CallSearchImages_ReturnsErrorContent_WhenApiFails_ViaProtocol()
    {
        var handler = new FakeHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.Unauthorized));
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.unsplash.com/") };
        var client = await SetupAsync(httpClient);

        var result = await client.CallToolAsync(
            "search_images",
            new Dictionary<string, object?> { ["query"] = "nature" });

        Assert.NotNull(result);
        Assert.NotEmpty(result.Content);
    }

    public async ValueTask DisposeAsync()
    {
        await _cts.CancelAsync();

        if (_client is not null)
            await _client.DisposeAsync();

        if (_serverTask is not null)
        {
            try { await _serverTask; }
            catch (OperationCanceledException) { }
        }

        if (_serviceProvider is not null)
            await _serviceProvider.DisposeAsync();

        _cts.Dispose();
    }
}
