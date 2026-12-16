using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqLiquidityTakeEligibilityTests
{
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly DateTimeOffset Opening = new(2026, 12, 15, 13, 30, 0, TimeSpan.Zero);

    [Fact]
    public void December15RetainedEvidenceDistinguishesPreWindowExcessAndAsiaRecross()
    {
        // Publication b2ba4f21c5b48a1eea323e063c8fa8ed253f1b07e1873259089ff664d2d3b0e5,
        // frontier 15687. Values at the published instrument precision, not a new replay.
        var rows = new[]
        {
            Bar(-378, 1, 26186.5m, 26194.6m, 26184m, 26194.6m, "15303", 6278),
            Bar(-21, 1, 26251.2m, 26260m, 26250.2m, 26259.9m, "15662", 4918),
            Bar(-3, 1, 26253.7m, 26264.7m, 26253.7m, 26259.2m, "15680", 4831),
            Bar(-1, 1, 26262.6m, 26273.6m, 26262.6m, 26271.1m, "15682", 6883),
            Bar(0, 1, 26272.1m, 26292.8m, 26229.1m, 26237.9m, "15683", 5612),
            Bar(1, 1, 26236.4m, 26248.7m, 26230.5m, 26236.5m, "15684", 7535),
            Bar(2, 1, 26235.1m, 26237m, 26177.2m, 26177.2m, "15685", 6657),
            Bar(3, 1, 26178.2m, 26213.9m, 26178.2m, 26208.2m, "15686", 6905),
            Bar(4, 1, 26206.9m, 26207.2m, 26185.9m, 26192.1m, "15687", 6470),
            Bar(0, 5, 26272.1m, 26292.8m, 26177.2m, 26192.1m, "15687", 6470)
        };
        var trigger = Trigger();
        var report = Run(rows, [new("AH", 26191.7m, true), new("LH", 26258.4m, true)],
            [trigger, trigger with { Id = "IFVG", Kind = M5ConfirmationKind.IFVG }], At(5).AddMilliseconds(6470));
        Assert.True(report.CompleteWindowCoverage);
        Assert.True(report.M1M5AggregationMatches);
        Assert.False(report.GrantsTradeEligibility);
        var asia = report.Levels[0];
        var london = report.Levels[1];
        Assert.All(report.Levels, level =>
        {
            Assert.Equal("15687", level.FirstE2M5Penetration!.EvidenceId);
            Assert.Contains(level.Observations, row => row.Relation == NasdaqLiquidityPriceRelation.OpeningAlreadyBeyond);
        });
        Assert.Equal("15303", asia.Observations[0].Evidence.EvidenceId);
        Assert.Equal("15662", london.Observations[0].Evidence.EvidenceId);
        Assert.Contains(asia.Observations, row => row.Relation == NasdaqLiquidityPriceRelation.ContinuedPenetration);
        Assert.Collection(asia.Observations.Where(row => row.Relation == NasdaqLiquidityPriceRelation.ReturnAndNewCrossing),
            row => Assert.Equal("15686", row.Evidence.EvidenceId), row => Assert.Equal("15687", row.Evidence.EvidenceId));
        Assert.Equal(2, asia.Ordering.Count(row => row.Observation.Evidence.EvidenceId == "15686" &&
            row.Ordering == NasdaqLiquidityOrdering.CrossingBeforeM5Confirmation));
        Assert.Equal(2, asia.Ordering.Count(row => row.Observation.Evidence.EvidenceId == "15687" &&
            row.Ordering == NasdaqLiquidityOrdering.IntervalOrderUnresolved));
        Assert.Contains(london.Ordering, row => row.Ordering == NasdaqLiquidityOrdering.IntervalOrderUnresolved);
        Assert.DoesNotContain(london.Observations, row => row.Relation == NasdaqLiquidityPriceRelation.ReturnAndNewCrossing);
        Assert.All(report.Levels.SelectMany(level => level.Ordering),
            row => Assert.Equal(At(5).AddMilliseconds(6470), row.Confirmation.AvailableAtUtc));
        // The preserved publication records UnresolvedTakeTriggerOrder in both lanes.
        // This positive diagnostic relationship does not promote the 08:33 recross to a V2/V3 take.
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OrdersStrictCrossingsOnEitherSideAndPreservesBoundaryAmbiguity(bool high)
    {
        var rows = Synthetic(high).ToArray();
        var comparison = Assert.Single(Run(rows, [new("level", 100, high)], [Trigger(high)], At(10)).Levels);
        Assert.Contains(comparison.Ordering, row => row.Ordering == NasdaqLiquidityOrdering.CrossingBeforeM5Confirmation);
        Assert.Contains(comparison.Ordering, row => row.Ordering == NasdaqLiquidityOrdering.M5ConfirmationBeforeCrossing);
        Assert.Contains(comparison.Ordering, row => row.Observation.Evidence.Candle.OpenTimeUtc == At(4) &&
            row.Ordering == NasdaqLiquidityOrdering.IntervalOrderUnresolved);
        Assert.Contains(comparison.Observations, row => row.Relation == NasdaqLiquidityPriceRelation.NewCrossing);
    }

    [Fact]
    public void MissingLateOrContradictoryBarsCannotProveOrder()
    {
        var all = Synthetic(true).ToArray();
        var level = new NasdaqLiquidityLevel("level", 100, true);
        var missing = Run(all.Where(row => row.Candle.OpenTimeUtc != At(2)), [level], [Trigger()], At(10));
        Assert.False(missing.CompleteWindowCoverage);
        Assert.All(missing.Levels[0].Ordering, row => Assert.Equal(NasdaqLiquidityOrdering.InsufficientEvidence, row.Ordering));
        var mismatch = Run(all.Where(row => row.Candle.Timeframe.Amount != 5 || row.Candle.OpenTimeUtc != At(0))
            .Append(Bar(0, 5, 99, 110, 99, 101, "mismatch")), [level], [Trigger()], At(10));
        Assert.False(mismatch.M1M5AggregationMatches);
        var late = all.Select(row => row.Candle.OpenTimeUtc == At(2) ? row with { AvailableAtUtc = At(11) } : row);
        Assert.Equal(JsonSerializer.Serialize(missing), JsonSerializer.Serialize(Run(late, [level], [Trigger()], At(10))));
        var suffix = all.Append(Bar(10, 1, 90, 120, 90, 110, "future"));
        Assert.Equal(JsonSerializer.Serialize(Run(all, [level], [Trigger()], At(10))),
            JsonSerializer.Serialize(Run(suffix, [level], [Trigger()], At(10))));
        Assert.Empty(Run(all, [level], [Trigger() with { AvailableAtUtc = At(11) }], At(10)).Levels[0].Ordering);
    }

    private static IEnumerable<NasdaqObservedCandle> Synthetic(bool high)
    {
        for (var i = 0; i < 10; i++)
        {
            var close = i is 1 or 4 or 7 ? 101 : 99;
            yield return Mirror(Bar(i, 1, 99, close, 99, close, $"m1-{i}"), high);
        }
        yield return Mirror(Bar(0, 5, 99, 101, 99, 101, "m5-0"), high);
        yield return Mirror(Bar(5, 5, 99, 101, 99, 99, "m5-5"), high);
    }

    private static NasdaqObservedCandle Mirror(NasdaqObservedCandle row, bool high)
    {
        var c = row.Candle;
        return high ? row : row with { Candle = new(Provider, Symbol, c.Timeframe, c.OpenTimeUtc, c.CloseTimeUtc,
            200 - c.Open, 200 - c.Low, 200 - c.High, 200 - c.Close, null) };
    }

    private static NasdaqLiquidityEligibilityReport Run(IEnumerable<NasdaqObservedCandle> rows, IReadOnlyList<NasdaqLiquidityLevel> levels,
        IEnumerable<NasdaqObservedM5Confirmation> triggers, DateTimeOffset cut) =>
        NasdaqLiquidityTakeEligibility.Compare(Provider, Symbol, Opening, At(180), cut, levels, rows, triggers);

    private static NasdaqObservedM5Confirmation Trigger(bool high = true) =>
        new("SC", M5ConfirmationKind.StructuralChange, high ? M5FvgDirection.Bearish : M5FvgDirection.Bullish,
            At(5), At(5).AddMilliseconds(6470));

    private static DateTimeOffset At(int minute) => Opening.AddMinutes(minute);

    private static NasdaqObservedCandle Bar(int minute, int duration, decimal open, decimal high, decimal low, decimal close,
        string id, int observedDelayMs = 0) =>
        new(new(Provider, Symbol, new(duration, TimeframeUnit.Minute), At(minute), At(minute + duration), open, high, low, close, null),
            At(minute + duration).AddMilliseconds(observedDelayMs), id);
}
