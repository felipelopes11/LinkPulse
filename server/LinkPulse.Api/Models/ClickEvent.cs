namespace LinkPulse.Api.Models;

/// <summary>
/// Represents a single click/visit recorded against a short link.
/// </summary>
public class ClickEvent
{
    public int Id { get; set; }

    public int ShortLinkId { get; set; }

    public ShortLink? ShortLink { get; set; }

    public DateTime TimestampUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Optional HTTP referrer header sent by the client that clicked the link.
    /// </summary>
    public string? Referrer { get; set; }
}
