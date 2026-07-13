using LinkPulse.Api.Services;

namespace LinkPulse.Api.Tests;

public class LinkStatsCalculatorTests
{
    private static readonly DateOnly Today = new(2026, 7, 13);

    [Fact]
    public void BuildDailySeries_WithNoClicks_ReturnsZeroedSeriesOfRequestedLength()
    {
        var result = LinkStatsCalculator.BuildDailySeries(Enumerable.Empty<DateTime>(), Today, days: 30);

        Assert.Equal(0, result.TotalClicks);
        Assert.Equal(30, result.DailySeries.Count);
        Assert.All(result.DailySeries, d => Assert.Equal(0, d.Count));
    }

    [Fact]
    public void BuildDailySeries_SeriesIsChronologicalAndEndsToday()
    {
        var result = LinkStatsCalculator.BuildDailySeries(Enumerable.Empty<DateTime>(), Today, days: 30);

        Assert.Equal(Today.AddDays(-29), result.DailySeries.First().Date);
        Assert.Equal(Today, result.DailySeries.Last().Date);

        for (var i = 1; i < result.DailySeries.Count; i++)
        {
            Assert.Equal(result.DailySeries[i - 1].Date.AddDays(1), result.DailySeries[i].Date);
        }
    }

    [Fact]
    public void BuildDailySeries_CountsClicksOnCorrectDay()
    {
        var clicks = new[]
        {
            Today.ToDateTime(new TimeOnly(9, 0)),
            Today.ToDateTime(new TimeOnly(23, 59)),
            Today.AddDays(-1).ToDateTime(new TimeOnly(12, 0)),
        };

        var result = LinkStatsCalculator.BuildDailySeries(clicks, Today, days: 30);

        Assert.Equal(3, result.TotalClicks);

        var todayEntry = result.DailySeries.Single(d => d.Date == Today);
        var yesterdayEntry = result.DailySeries.Single(d => d.Date == Today.AddDays(-1));

        Assert.Equal(2, todayEntry.Count);
        Assert.Equal(1, yesterdayEntry.Count);
    }

    [Fact]
    public void BuildDailySeries_IgnoresClicksOutsideTheWindowForTheSeries_ButCountsThemInTotal()
    {
        var clicks = new[]
        {
            Today.AddDays(-100).ToDateTime(new TimeOnly(0, 0)), // outside the 30-day window
            Today.ToDateTime(new TimeOnly(0, 0)),
        };

        var result = LinkStatsCalculator.BuildDailySeries(clicks, Today, days: 30);

        // Total reflects every click passed in, regardless of the series window.
        Assert.Equal(2, result.TotalClicks);

        // The old click should not appear anywhere in the 30-day series.
        Assert.Equal(1, result.DailySeries.Sum(d => d.Count));
    }

    [Fact]
    public void BuildDailySeries_ThrowsForNonPositiveDays()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => LinkStatsCalculator.BuildDailySeries(Enumerable.Empty<DateTime>(), Today, days: 0));
    }

    [Fact]
    public void BuildDailySeries_RespectsCustomWindowSize()
    {
        var result = LinkStatsCalculator.BuildDailySeries(Enumerable.Empty<DateTime>(), Today, days: 7);

        Assert.Equal(7, result.DailySeries.Count);
        Assert.Equal(Today.AddDays(-6), result.DailySeries.First().Date);
    }
}
