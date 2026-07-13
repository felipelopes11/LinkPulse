namespace LinkPulse.Client.Models;

public record CreateShortLinkRequest(string Url);

public record ShortLinkResponse(string Code, string OriginalUrl, string ShortUrl, DateTime CreatedAtUtc);

public record ShortLinkSummaryResponse(string Code, string OriginalUrl, string ShortUrl, DateTime CreatedAtUtc, int ClickCount);

public record DailyClickCountResponse(string Date, int Count);

public record LinkStatsResponse(string Code, int TotalClicks, IReadOnlyList<DailyClickCountResponse> DailySeries);

public record ApiErrorResponse(string Error);
