using System.Net;
using System.Net.Http.Headers;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

using image_mcp.Options;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace image_mcp.Utils;

/// <summary>
/// Shared program setup utilities for configuring logging and common services.
/// </summary>
/// <remarks>
/// These helpers are used to align CLI and MCP server startup so both paths
/// register the same core dependencies.
/// </remarks>
public static class ProgramUtils
{
    /// <summary>
    /// Gets the JSON serializer options used for MCP tool parameter and result marshalling.
    /// </summary>
    /// <remarks>
    /// The MCP SDK defaults to camelCase property names and omits null values; those are
    /// preserved here. Relaxed escaping is enabled so URL ampersands are written as
    /// <c>&amp;</c> instead of <c>\u0026</c>, which measurably reduces the byte and token
    /// size of <c>search_images</c> results without changing their schema.
    /// </remarks>
    public static JsonSerializerOptions ToolSerializerOptions { get; } = CreateToolSerializerOptions();

    /// <summary>
    /// Creates the JSON serializer options used for MCP tool marshalling.
    /// </summary>
    /// <returns>A read-only <see cref="JsonSerializerOptions"/> instance.</returns>
    public static JsonSerializerOptions CreateToolSerializerOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
        };

        options.MakeReadOnly();
        return options;
    }

    /// <summary>
    /// Creates the <see cref="HttpClient"/> used to call the image API.
    /// </summary>
    /// <param name="options">The configured image API options.</param>
    /// <returns>An <see cref="HttpClient"/> with the API base address, product User-Agent, and automatic response decompression.</returns>
    /// <remarks>
    /// Automatic decompression is enabled because the image API supports Brotli/gzip; a
    /// representative search response is roughly 46 KB uncompressed and 7 KB compressed,
    /// which reduces transfer time and bandwidth on slower connections. The timeout is
    /// set to 15 seconds to keep requests responsive for interactive MCP tool calls.
    /// </remarks>
    public static HttpClient CreateHttpClient(ImageApiOptions options)
    {
        var handler = new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.All,
        };

        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri(options.BaseUrl),
            Timeout = TimeSpan.FromSeconds(15),
        };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("image-search", "1.0"));
        return client;
    }

    /// <summary>
    /// Configures logging for the application host.
    /// </summary>
    /// <param name="builder">The host builder to configure.</param>
    /// <remarks>
    /// Console logging is routed to stderr to avoid interfering with MCP stdio.
    /// </remarks>
    public static void ConfigureLogging(HostApplicationBuilder builder)
    {
        // Disable console logging to prevent interference with MCP stdio protocol
        // But keep logging to stderr for debugging
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole(options =>
        {
            options.LogToStandardErrorThreshold = LogLevel.Trace;
        });
    }

    /// <summary>
    /// Registers shared services required by both CLI and MCP server modes.
    /// </summary>
    /// <param name="builder">The host builder to configure.</param>
    /// <remarks>
    /// This binds <see cref="ImageApiOptions"/> from configuration and validates
    /// values on startup, then configures an <see cref="HttpClient"/> with the
    /// image API base address and User-Agent header.
    /// </remarks>
    public static void ConfigureSharedServices(HostApplicationBuilder builder)
    {
        builder.Services.AddOptions<ImageApiOptions>()
            .Bind(builder.Configuration.GetSection("ImageApi"))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddSingleton<HttpClient>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<ImageApiOptions>>().Value;
            return CreateHttpClient(options);
        });
    }
}