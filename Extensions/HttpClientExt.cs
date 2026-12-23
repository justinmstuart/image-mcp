using System.Text.Json;

namespace image_mcp.Extensions;

/// <summary>
/// Provides extension methods for <see cref="HttpClient"/> to simplify common operations.
/// </summary>
internal static class HttpClientExt
{
    /// <summary>
    /// Sends the specified request and parses the response as a <see cref="JsonDocument"/>.
    /// </summary>
    /// <param name="client">The <see cref="HttpClient"/> instance.</param>
    /// <param name="request">The HTTP request to send.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A <see cref="Task{JsonDocument}"/> representing the asynchronous operation.</returns>
    /// <exception cref="HttpRequestException">Thrown if the HTTP response is unsuccessful.</exception>
    public static async Task<JsonDocument> ReadJsonDocumentAsync(
        this HttpClient client,
        HttpRequestMessage request,
        CancellationToken cancellationToken = default)
    {
        using var response = await client.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
    }
}
