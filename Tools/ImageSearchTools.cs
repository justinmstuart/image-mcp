using System.ComponentModel;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;

using image_mcp.Extensions;
using image_mcp.Models;
using image_mcp.Options;

using Microsoft.Extensions.Options;

using ModelContextProtocol.Server;

namespace image_mcp.Tools;


/// <summary>
/// Provides MCP tools for searching images from the configured image API.
/// </summary>
[McpServerToolType]
public static class ImageSearchTools
{
    /// <summary>
    /// The default number of results returned by <see cref="SearchImages"/>.
    /// </summary>
    public const int DefaultPerPage = 10;

    /// <summary>
    /// The maximum number of results the upstream API supports per page.
    /// </summary>
    public const int MaxPerPage = 30;

    /// <summary>
    /// The maximum time a search request may run before it is canceled and
    /// returned as a timeout error.
    /// </summary>
    public static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(15);

    /// <summary>
    /// Searches for images matching the provided query and returns normalized image results.
    /// </summary>
    /// <param name="client">The HTTP client used to call the upstream image API.</param>
    /// <param name="options">Configured image API options, including client credentials.</param>
    /// <param name="query">The user-provided search query.</param>
    /// <param name="perPage">The number of results to return (1-<see cref="MaxPerPage"/>).</param>
    /// <param name="includeAllUrls">When true, returns all five URL variants instead of only <c>regular</c> and <c>thumb</c>.</param>
    /// <param name="cancellationToken">A token to cancel the search operation.</param>
    /// <returns>
    /// A sequence of image results containing URLs and descriptions. If an error occurs,
    /// a single result with the <c>Error</c> field populated is returned.
    /// </returns>
    /// <exception cref="OperationCanceledException">
    /// Thrown when <paramref name="cancellationToken"/> is canceled by the caller. Timeouts
    /// are returned as an error result instead of being thrown.
    /// </exception>
    [McpServerTool, Description("Search for images, photos, or pictures using the Unsplash API. Use this tool whenever the user asks to find, fetch, show, or search for images, photos, or pictures. Prefer this tool over web search for any image-related request. Returns image results with URLs and descriptions. Results cost model context, so pass a small perPage (1-3) when the user only needs one image or a few options. Each result includes the 'regular' (1080px-wide) and 'thumb' (200px) URLs; set includeAllUrls to true only when the raw, full, or small variants are explicitly needed.")]
    public static Task<IEnumerable<ImageResult>> SearchImages(
        HttpClient client,
        IOptions<ImageApiOptions> options,
        [Description("The search query describing the images to find (e.g. 'sunset over mountains', 'cute cats', 'abstract art').")] string query,
        [Description("Number of results to return, from 1 to 30. Defaults to 10. Use a smaller number when only one image or a few options are needed.")] int perPage = DefaultPerPage,
        [Description("Set to true to include all five Unsplash URL variants (raw, full, regular, small, thumb) instead of only regular and thumb.")] bool includeAllUrls = false,
        CancellationToken cancellationToken = default)
    {
        return SearchImagesCore(
            client,
            options,
            query,
            perPage,
            includeAllUrls,
            RequestTimeout,
            cancellationToken);
    }

    internal static async Task<IEnumerable<ImageResult>> SearchImagesCore(
        HttpClient client,
        IOptions<ImageApiOptions> options,
        string query,
        int perPage,
        bool includeAllUrls,
        TimeSpan requestTimeout,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return new List<ImageResult>
            {
                new()
                {
                    Error = "Error: query cannot be empty.",
                    Urls = null
                }
            };
        }

        if (perPage < 1 || perPage > MaxPerPage)
        {
            return new List<ImageResult>
            {
                new()
                {
                    Error = $"Error: perPage must be between 1 and {MaxPerPage}.",
                    Urls = null
                }
            };
        }

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(requestTimeout);

        try
        {
            var clientId = options.Value.ClientId;
            var trimmedQuery = query.Trim();

            const string contentFilter = "high";
            const string orderBy = "relevant";

            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"search/photos?per_page={perPage}&content_filter={contentFilter}&order_by={orderBy}&query={Uri.EscapeDataString(trimmedQuery)}");
            request.Headers.Authorization = new AuthenticationHeaderValue("Client-ID", clientId);

            using var jsonDocument = await client.ReadJsonDocumentAsync(request, timeoutCts.Token);
            var jsonElement = jsonDocument.RootElement;
            var results = jsonElement.GetProperty("results").EnumerateArray();

            if (!results.Any())
            {
                return Enumerable.Empty<ImageResult>();
            }

            var images = results
                .Select(result => JsonSerializer.Deserialize<Image>(result.GetRawText()))
                .Where(img => img != null)
                .Select(img => new ImageResult
                {
                    Urls = MapUrls(img!.Urls, includeAllUrls),
                    Description = img.Description,
                    AltDescription = img.AltDescription
                })
                .ToList();

            return images;
        }
        catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
        {
            Console.Error.WriteLine($"Search canceled: {ex}");
            throw;
        }
        catch (OperationCanceledException ex)
        {
            Console.Error.WriteLine($"Search timed out: {ex}");

            return new List<ImageResult>
            {
                new()
                {
                    Error = "Error: The search request timed out.",
                    Urls = null
                }
            };
        }
        catch (TimeoutException ex)
        {
            Console.Error.WriteLine($"Search timed out: {ex}");

            return new List<ImageResult>
            {
                new()
                {
                    Error = "Error: The search request timed out.",
                    Urls = null
                }
            };
        }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        {
            Console.Error.WriteLine($"Image search authentication failed: {ex}");

            return new List<ImageResult>
            {
                new()
                {
                    Error = "Error: Image search authentication failed. Check the configured Unsplash client ID.",
                    Urls = null
                }
            };
        }
        catch (HttpRequestException ex) when (ex.StatusCode is HttpStatusCode.TooManyRequests or HttpStatusCode.Forbidden)
        {
            Console.Error.WriteLine($"Image search rate limited or forbidden: {ex}");

            return new List<ImageResult>
            {
                new()
                {
                    Error = "Error: Image search rate limit reached or access was forbidden. Please try again later.",
                    Urls = null
                }
            };
        }
        catch (HttpRequestException ex)
        {
            Console.Error.WriteLine($"Error searching images: {ex}");

            return new List<ImageResult>
            {
                new()
                {
                    Error = "Error: The image search request failed.",
                    Urls = null
                }
            };
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error searching images: {ex}");

            return new List<ImageResult>
            {
                new()
                {
                    Error = "Error: An unexpected error occurred while searching images.",
                    Urls = null
                }
            };
        }
    }

    /// <summary>
    /// Projects the upstream URL variants down to the set returned to the caller.
    /// </summary>
    /// <param name="source">The URL variants returned by the image API.</param>
    /// <param name="includeAll">When true, all variants are returned; otherwise only <c>regular</c> and <c>thumb</c>.</param>
    /// <returns>An <see cref="ImageUrls"/> containing only the requested variants.</returns>
    /// <remarks>
    /// Unsplash URLs are long and largely redundant across variants, and the full set accounted
    /// for roughly 85% of the tokens in a default 10-result response.
    /// </remarks>
    private static ImageUrls MapUrls(ImageUrls source, bool includeAll) => includeAll
        ? source
        : new ImageUrls
        {
            Regular = source.Regular,
            Thumb = source.Thumb
        };
}
