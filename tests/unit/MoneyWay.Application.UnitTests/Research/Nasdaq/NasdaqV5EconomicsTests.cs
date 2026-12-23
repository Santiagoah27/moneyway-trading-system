using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Research.Statistics;
using static MoneyWay.Application.Research.Nasdaq.NasdaqResearchTradeStatus;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqV5EconomicsTests
{
    private static readonly DateOnly Start = new(2026, 7, 6);
    private static V5EconomicRow Row(string label, int day, NasdaqResearchTradeStatus? status,
        decimal? gross = null, decimal stop = 99, decimal target = 102)
    {
        var date = Start.AddDays(day);
        var entry = new DateTimeOffset(date.ToDateTime(new(14, 1)), TimeSpan.Zero);
        var exit = entry.AddMinutes(3);
        var closed = status is StopLoss or TakeProfit;
        var trade = status == null ? null : new NasdaqResearchSimulationOutcome("r", exit, M5FvgDirection.Bullish,
            1, stop, target, status.Value, "fixture", entry, 100, closed ? exit : null,
            closed ? status == StopLoss ? stop : target : null, gross) { EntryEvidenceCloseUtc = entry.AddMinutes(1) };
        var slot = new ContinuationSlot(trade == null ? null : entry.AddMinutes(-1), trade == null ? [] : ["k"], "fixture", trade);
        var basis = new V4EconomicDay(date, "packet", exit, NasdaqV4Window.AuditedWindow,
            NasdaqV4Objective.B, 1, 1, null, slot, false, []);
        return new(label, basis, "k", "IFVG", trade == null ? null :
            new(exit, 3, 2, 1, 2, 1, 2, 1, null, null, null, null, null, null, null, null), null);
    }

    private static V5EconomicSeries Measure(string label, params V5EconomicRow[] rows) =>
        NasdaqV5Economics.Measure(new("digest", label, "clock", "AuditedWindow", "B", "seal"),
            Enumerable.Range(0, rows.Length).Select(Start.AddDays).ToArray(), rows, []);

    [Fact]
    public void OnlyObservedAbstentionsAreZeroAndUnpricedTradesNeverAcquireNet()
    {
        var unavailable = Row("a", 5, null);
        var arm = Measure("a", Row("a", 0, null), Row("a", 1, TakeProfit, 2), Row("a", 2, Incomplete),
            Row("a", 3, StopLoss, -1), Row("a", 4, Unresolved),
            unavailable with { Source = unavailable.Source with { Unavailable = "MissingM1" } });
        Assert.Equal(new decimal?[] { 0, 2, null, -1, null, null }, arm.Returns);
        var m = arm.Summary.Metrics;
        Assert.Equal((1, 1, 1, 1, 2), (m.DataUnavailable, m.ObservableNoTrade, m.Incomplete, m.Ambiguous, m.Resolved));
        Assert.Equal(1m / 3, m.Gross.SessionExpectancyR);
        Assert.Equal(0.5m, m.Gross.OutcomeExpectancyR);
        Assert.Equal(1, m.Gross.MaximumDrawdownR);
        Assert.Equal(2, m.Gross.ProfitFactor);
        Assert.Null(m.Net);
        Assert.Equal(0.9m, arm.Summary.Sensitivity[0].AdjustedSumR);
    }

    [Fact]
    public void PairPreservesRiskAndExcludesCensoredReturns()
    {
        var a = Measure("a", Row("a", 0, TakeProfit, 2), Row("a", 1, Incomplete, target: 103), Row("a", 2, null));
        var b = Measure("b", Row("b", 0, TakeProfit, 1, target: 101), Row("b", 1, TakeProfit, 2), Row("b", 2, StopLoss, -1));
        var pairs = NasdaqV5Economics.Match(a, b);
        Assert.True(pairs[0].SameEntry);
        Assert.Equal(new decimal?[] { 1, null, 1 }, pairs.Select(p => p.Difference));
        var different = Measure("c", Row("c", 0, TakeProfit, 1, 98), Row("c", 1, null), Row("c", 2, null));
        Assert.False(NasdaqV5Economics.Match(a, different)[0].SameEntry);
        var row = b.Rows[0];
        var changed = Measure("b", row with { Source = row.Source with { Packet = "other" } }, b.Rows[1], b.Rows[2]);
        Assert.Throws<ArgumentException>(() => NasdaqV5Economics.Match(a, changed));
        Assert.Throws<ArgumentException>(() => NasdaqV5Economics.Match(a, a));
    }

    [Fact]
    public void RejectsFutureEvidenceWrongDateMixedConfigurationAndContradiction()
    {
        var r = Row("a", 0, TakeProfit, 2);
        Assert.Throws<ArgumentException>(() => Measure("a", r with { Source = r.Source with { Horizon = r.Source.Horizon.AddMinutes(-1) } }));
        Assert.Throws<ArgumentException>(() => Measure("a", r, r));
        Assert.Throws<ArgumentException>(() => Measure("a", r, Row("b", 1, null)));
        Assert.Throws<ArgumentException>(() => NasdaqV5Economics.Match(Measure("a", r), Measure("b", Row("b", 0, StopLoss, -1))));
    }

    [Fact]
    public void BootstrapSharesV4StartsAndMissingnessWithoutImputingReturns()
    {
        var rows = new[] { Row("a", 0, null), Row("a", 1, Incomplete), Row("a", 2, Incomplete),
            Row("a", 3, StopLoss, -1), Row("a", 4, TakeProfit, 2) };
        var plan = ResearchBlockPlan.Generate(new(2, 499, 17, 0.01m, 0), rows.Select(r => r.Source.Day));
        var a = Measure("a", rows);
        var baseline = QuantitativeBlockBootstrap.Evaluate(a.Summary.Metrics.Identity, rows.Select(r => r.Session()), plan);
        var bounds = NasdaqV5Economics.Bounds(a.Returns, plan);
        Assert.Equal(baseline.Gross.SessionExpectancy, bounds);
        Assert.True(bounds.UndefinedReplicates > 0);
        Assert.True(NasdaqV5Economics.Bounds([0, 0, 0, 0, 0], plan).Degenerate);
        Assert.Null(NasdaqV5Economics.Bounds([null, null, null, null, null], plan).Point);
    }
}
