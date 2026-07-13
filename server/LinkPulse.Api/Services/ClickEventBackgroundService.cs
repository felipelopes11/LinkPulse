using LinkPulse.Api.Data;
using LinkPulse.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LinkPulse.Api.Services;

/// <summary>
/// Background worker that drains the click event queue and persists each
/// click asynchronously, so that redirects (GET /{code}) never block on a
/// database write.
/// </summary>
public class ClickEventBackgroundService : BackgroundService
{
    private readonly IClickEventQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ClickEventBackgroundService> _logger;

    public ClickEventBackgroundService(
        IClickEventQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<ClickEventBackgroundService> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var pendingClick in _queue.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<LinkPulseDbContext>();

                var linkId = await db.ShortLinks
                    .Where(l => l.Code == pendingClick.Code)
                    .Select(l => (int?)l.Id)
                    .FirstOrDefaultAsync(stoppingToken);

                if (linkId is null)
                {
                    continue;
                }

                db.ClickEvents.Add(new ClickEvent
                {
                    ShortLinkId = linkId.Value,
                    TimestampUtc = pendingClick.TimestampUtc,
                    Referrer = pendingClick.Referrer,
                });

                await db.SaveChangesAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                _logger.LogError(ex, "Falha ao registrar clique para o código {Code}", pendingClick.Code);
            }
        }
    }
}
