using System.Text.Json.Serialization;

namespace image_mcp.Models;

/// <summary>
/// Represents the result of an image search, including image URLs and metadata.
/// </summary>
public class ImageResult
{
    /// <summary>
    /// Gets or sets the URLs for different image sizes.
    /// </summary>
    /// <remarks>
    /// Omitted from serialized output when <c>null</c> (for example on error results), and
    /// may contain only the URL variants requested by the caller.
    /// </remarks>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ImageUrls? Urls { get; set; } = new();

    /// <summary>
    /// Gets or sets the description of the image.
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Gets or sets the alternative description of the image.
    /// </summary>
    public string? AltDescription { get; set; }

    /// <summary>
    /// Gets or sets the error message, if any occurred during the search.
    /// </summary>
    public string? Error { get; set; }
}
