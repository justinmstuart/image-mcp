using System.Text.Json.Serialization;

namespace image_mcp.Models;

/// <summary>
/// Represents the URLs for different sizes of an image.
/// </summary>
/// <remarks>
/// Properties are omitted from serialized output when <c>null</c>, so callers can return a
/// trimmed set of URL variants (for example only <c>regular</c> and <c>thumb</c>) without
/// paying for empty placeholder fields in the model context.
/// </remarks>
public class ImageUrls
{
    /// <summary>
    /// Gets or sets the URL for the raw (original) image.
    /// </summary>
    [JsonPropertyName("raw")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Raw { get; set; }

    /// <summary>
    /// Gets or sets the URL for the full-size image.
    /// </summary>
    [JsonPropertyName("full")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Full { get; set; }

    /// <summary>
    /// Gets or sets the URL for the regular-size image.
    /// </summary>
    [JsonPropertyName("regular")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Regular { get; set; }

    /// <summary>
    /// Gets or sets the URL for the small-size image.
    /// </summary>
    [JsonPropertyName("small")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Small { get; set; }

    /// <summary>
    /// Gets or sets the URL for the thumbnail image.
    /// </summary>
    [JsonPropertyName("thumb")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Thumb { get; set; }
}
