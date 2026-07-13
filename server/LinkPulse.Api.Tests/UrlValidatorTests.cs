namespace LinkPulse.Api.Tests;

public class UrlValidatorTests
{
    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://example.com/path?query=1")]
    [InlineData("https://sub.example.com:8080/a/b/c")]
    public void IsValidHttpUrl_AcceptsAbsoluteHttpUrls(string url)
    {
        Assert.True(UrlValidator.IsValidHttpUrl(url));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("not a url")]
    [InlineData("ftp://example.com/file.txt")]
    [InlineData("javascript:alert(1)")]
    [InlineData("/relative/path")]
    public void IsValidHttpUrl_RejectsInvalidOrNonHttpUrls(string? url)
    {
        Assert.False(UrlValidator.IsValidHttpUrl(url));
    }
}
