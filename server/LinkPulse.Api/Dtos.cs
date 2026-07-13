using LinkPulse.Api.Services;

namespace LinkPulse.Api;

public record CreateShortLinkRequest(string Url);

public record ShortLinkResponse(string Code, string OriginalUrl, string ShortUrl, DateTime CreatedAtUtc);

public record ShortLinkSummaryResponse(string Code, string OriginalUrl, string ShortUrl, DateTime CreatedAtUtc, int ClickCount);

public record DailyClickCountResponse(string Date, int Count);

public record LinkStatsResponse(string Code, int TotalClicks, IReadOnlyList<DailyClickCountResponse> DailySeries);

public static class UrlValidator
{
    /// <summary>
    /// Validates that the given string is an absolute, well-formed http(s) URL.
    /// </summary>
    public static bool IsValidHttpUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return false;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {
            return false;
        }

        return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
    }
}
