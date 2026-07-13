namespace LinkPulse.Api.Models;

/// <summary>
/// Represents a shortened URL created by a user.
/// </summary>
public class ShortLink
{
    public int Id { get; set; }

    /// <summary>
    /// Unique short code (e.g. base62, 6 characters) used in the redirect path.
    /// </summary>
    public required string Code { get; set; }

    /// <summary>
    /// The original, long URL the short code redirects to.
    /// </summary>
    public required string OriginalUrl { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<ClickEvent> Clicks { get; set; } = new();
}
