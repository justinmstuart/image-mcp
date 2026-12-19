using System.ComponentModel.DataAnnotations;

using image_mcp.Options;

using Xunit;

namespace image_mcp.Tests.Options;

/// <summary>
/// Tests for <see cref="ImageApiOptions"/> defaults and validation.
/// </summary>
public class ImageApiOptionsTests
{
    [Fact]
    public void BaseUrl_Defaults_To_Unsplash_Endpoint()
    {
        var options = new ImageApiOptions();

        Assert.Equal(ImageApiOptions.DefaultBaseUrl, options.BaseUrl);
        Assert.Equal("https://api.unsplash.com/", options.BaseUrl);
    }

    [Fact]
    public void BaseUrl_Can_Be_Overridden_By_Configuration()
    {
        var options = new ImageApiOptions { BaseUrl = "https://images.example.com/" };

        Assert.Equal("https://images.example.com/", options.BaseUrl);
    }

    [Fact]
    public void Empty_BaseUrl_Fails_Data_Annotation_Validation()
    {
        var options = new ImageApiOptions { BaseUrl = string.Empty };
        var results = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true);

        Assert.False(valid);
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(ImageApiOptions.BaseUrl)));
    }

    [Fact]
    public void Empty_ClientId_Fails_Data_Annotation_Validation()
    {
        var options = new ImageApiOptions { ClientId = string.Empty };
        var results = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(options, new ValidationContext(options), results, validateAllProperties: true);

        Assert.False(valid);
        Assert.Contains(results, result => result.MemberNames.Contains(nameof(ImageApiOptions.ClientId)));
    }
}
