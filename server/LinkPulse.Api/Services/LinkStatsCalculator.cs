namespace LinkPulse.Api.Services;

public record DailyClickCount(DateOnly Date, int Count);

public record LinkStatsResult(int TotalClicks, IReadOnlyList<DailyClickCount> DailySeries);

/// <summary>
/// Pure calculation logic for turning a set of click timestamps into a daily
/// time series. Kept free of EF Core / database concerns so it can be unit
/// tested in isolation.
/// </summary>
public static class LinkStatsCalculator
{
    /// <summary>
    /// Builds a daily click time series covering the last <paramref name="days"/> days
    /// (inclusive of today), based on the reference date <paramref name="today"/>.
    /// Days without any clicks are included with a count of zero, so the resulting
    /// series always has exactly <paramref name="days"/> entries in chronological order.
    /// </summary>
    public static LinkStatsResult BuildDailySeries(
        IEnumerable<DateTime> clickTimestampsUtc,
        DateOnly today,
        int days = 30)
    {
        if (days <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(days), "days must be greater than zero.");
        }

        var startDate = today.AddDays(-(days - 1));

        var counts = new Dictionary<DateOnly, int>();
        for (var d = startDate; d <= today; d = d.AddDays(1))
        {
            counts[d] = 0;
        }

        var total = 0;
        foreach (var timestamp in clickTimestampsUtc)
        {
            total++;
            var day = DateOnly.FromDateTime(timestamp);
            if (day >= startDate && day <= today)
            {
                counts[day]++;
            }
        }

        var series = counts
            .OrderBy(kvp => kvp.Key)
            .Select(kvp => new DailyClickCount(kvp.Key, kvp.Value))
            .ToList();

        return new LinkStatsResult(total, series);
    }
}
