using System.IO.Compression;
using System.Net;
using System.Text;
using System.Text.Json;

using image_mcp.Models;
using image_mcp.Options;
using image_mcp.Tests.Helpers;
using image_mcp.Utils;

using Xunit;

namespace image_mcp.Tests.Utils;

/// <summary>
/// Tests for <see cref="ProgramUtils"/> shared configuration helpers.
/// </summary>
public class ProgramUtilsTests
{
    private static List<ImageResult> SampleResults() =>
    [
        new ImageResult
        {
            Urls = new ImageUrls
            {
                Raw = "https://example.com/raw?a=1&b=2",
                Full = "https://example.com/full?a=1&b=2",
                Regular = "https://example.com/regular?a=1&b=2",
                Small = "https://example.com/small?a=1&b=2",
                Thumb = "https://example.com/thumb?a=1&b=2",
            },
            Description = null,
            AltDescription = "a test image",
        },
    ];

    [Fact]
    public void ToolSerializerOptions_UsesCamelCase_AndRelaxedEscaping_AndOmitsNulls()
    {
        var json = JsonSerializer.Serialize(SampleResults(), ProgramUtils.ToolSerializerOptions);

        Assert.Contains("\"raw\":\"https://example.com/raw?a=1&b=2\"", json);
        Assert.DoesNotContain(@"\u0026", json);
        Assert.Contains("\"altDescription\":\"a test image\"", json);
        Assert.DoesNotContain("\"description\"", json);
        Assert.DoesNotContain("\"error\"", json);
    }

    [Fact]
    public void ToolSerializerOptions_ProducesSmallerPayload_ThanDefaultWebEscaping()
    {
        var results = SampleResults();
        var relaxed = JsonSerializer.Serialize(results, ProgramUtils.ToolSerializerOptions);

        var defaultOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        };
        var escaped = JsonSerializer.Serialize(results, defaultOptions);

        Assert.True(
            Encoding.UTF8.GetByteCount(relaxed) < Encoding.UTF8.GetByteCount(escaped),
            $"relaxed={Encoding.UTF8.GetByteCount(relaxed)} escaped={Encoding.UTF8.GetByteCount(escaped)}");
    }

    [Fact]
    public void CreateHttpClient_SetsBaseAddressAndUserAgent()
    {
        using var client = ProgramUtils.CreateHttpClient(new ImageApiOptions
        {
            BaseUrl = "https://example.com/api/",
            ClientId = "test_client_id",
        });

        Assert.Equal(new Uri("https://example.com/api/"), client.BaseAddress);
        Assert.Contains("image-search", client.DefaultRequestHeaders.UserAgent.ToString());
    }

    [Fact]
    public void CreateHttpClient_SetsInteractiveTimeout()
    {
        using var client = ProgramUtils.CreateHttpClient(new ImageApiOptions
        {
            BaseUrl = "https://example.com/api/",
            ClientId = "test_client_id",
        });

        Assert.Equal(TimeSpan.FromSeconds(15), client.Timeout);
    }

    [Fact]
    public async Task CreateHttpClient_RequestsCompression_AndDecompressesBrotliResponse()
    {
        const string json = """{"results":[]}""";
        var compressed = await BrotliCompressAsync(Encoding.UTF8.GetBytes(json));

        await using var server = new OneShotHttpServer(HttpStatusCode.OK, compressed, "application/json", "br");
        using var client = ProgramUtils.CreateHttpClient(new ImageApiOptions
        {
            BaseUrl = server.BaseAddress.ToString(),
            ClientId = "test_client_id",
        });

        var body = await client.GetStringAsync("search/photos?query=nature");

        Assert.Equal(json, body);
        await server.Completed;
        Assert.Contains("Accept-Encoding:", server.RequestHeaders, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("br", server.RequestHeaders, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateHttpClient_DecompressesGzipResponse()
    {
        const string json = """{"results":[{"id":"abc"}]}""";
        var compressed = await GzipCompressAsync(Encoding.UTF8.GetBytes(json));

        await using var server = new OneShotHttpServer(HttpStatusCode.OK, compressed, "application/json", "gzip");
        using var client = ProgramUtils.CreateHttpClient(new ImageApiOptions
        {
            BaseUrl = server.BaseAddress.ToString(),
            ClientId = "test_client_id",
        });

        var body = await client.GetStringAsync("search/photos?query=nature");

        Assert.Equal(json, body);
    }

    private static async Task<byte[]> BrotliCompressAsync(byte[] data)
    {
        using var output = new MemoryStream();
        await using (var brotli = new BrotliStream(output, CompressionLevel.Fastest, leaveOpen: true))
        {
            await brotli.WriteAsync(data);
        }
        return output.ToArray();
    }

    private static async Task<byte[]> GzipCompressAsync(byte[] data)
    {
        using var output = new MemoryStream();
        await using (var gzip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true))
        {
            await gzip.WriteAsync(data);
        }
        return output.ToArray();
    }
}
