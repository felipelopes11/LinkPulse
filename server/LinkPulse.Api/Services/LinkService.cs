using LinkPulse.Api.Data;
using LinkPulse.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LinkPulse.Api.Services;

public class LinkService
{
    private readonly LinkPulseDbContext _db;
    private const int MaxGenerationAttempts = 10;

    public LinkService(LinkPulseDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Creates a new short link for the given original URL, generating a unique
    /// short code. Retries generation on the rare chance of a collision.
    /// </summary>
    public async Task<ShortLink> CreateShortLinkAsync(string originalUrl, CancellationToken cancellationToken = default)
    {
        for (var attempt = 0; attempt < MaxGenerationAttempts; attempt++)
        {
            var code = ShortCodeGenerator.Generate();
            var exists = await _db.ShortLinks.AnyAsync(l => l.Code == code, cancellationToken);
            if (exists)
            {
                continue;
            }

            var link = new ShortLink
            {
                Code = code,
                OriginalUrl = originalUrl,
                CreatedAtUtc = DateTime.UtcNow,
            };

            _db.ShortLinks.Add(link);
            await _db.SaveChangesAsync(cancellationToken);
            return link;
        }

        throw new InvalidOperationException("Não foi possível gerar um código curto único após várias tentativas.");
    }

    /// <summary>
    /// Looks up the original URL for a given short code. This is a fast,
    /// read-only lookup used to perform the redirect; the click itself is
    /// recorded asynchronously by the caller via <see cref="IClickEventQueue"/>
    /// so the redirect response never blocks on a database write.
    /// </summary>
    public async Task<string?> GetTargetUrlAsync(string code, CancellationToken cancellationToken = default)
    {
        return await _db.ShortLinks.AsNoTracking()
            .Where(l => l.Code == code)
            .Select(l => l.OriginalUrl)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
