using System.Threading.Channels;

namespace LinkPulse.Api.Services;

public record PendingClick(string Code, DateTime TimestampUtc, string? Referrer);

/// <summary>
/// A lightweight in-memory queue used to record click events without blocking
/// the redirect response. A background service drains the queue and persists
/// the events to the database.
/// </summary>
public interface IClickEventQueue
{
    void Enqueue(PendingClick click);

    IAsyncEnumerable<PendingClick> ReadAllAsync(CancellationToken cancellationToken);
}

public class ClickEventQueue : IClickEventQueue
{
    private readonly Channel<PendingClick> _channel = Channel.CreateUnbounded<PendingClick>(new UnboundedChannelOptions
    {
        SingleReader = true,
        SingleWriter = false,
    });

    public void Enqueue(PendingClick click)
    {
        // Unbounded channel: TryWrite never blocks and only fails if the channel is completed.
        _channel.Writer.TryWrite(click);
    }

    public IAsyncEnumerable<PendingClick> ReadAllAsync(CancellationToken cancellationToken)
        => _channel.Reader.ReadAllAsync(cancellationToken);
}
