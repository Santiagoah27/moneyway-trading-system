using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqRangeBreakoutTests
{
    private static readonly DateOnly Day = new(2026, 7, 7);
    private static readonly DateTimeOffset Open = new(2026, 7, 7, 13, 30, 0, TimeSpan.Zero);
    private static DateTimeOffset At(int i) => Open.AddMinutes(i);
    private static Candle Bar(int i, decimal high = 105, decimal low = 95, decimal close = 100, decimal open = 100, int length = 1)
        => new(new("oanda-global-markets-mt5-demo"), new("US100"), new(length, TimeframeUnit.Minute),
            At(i), At(i + length), open, high, low, close, null);

    private static ContextualLiquidityReference[] Levels() =>
        new[] { ("AH", 120), ("AL", 80), ("LH", 110), ("LL", 90) }.Select(x =>
            new ContextualLiquidityReference(x.Item1, x.Item1, x.Item2, x.Item1.EndsWith('H'), Day,
                "oanda-global-markets-mt5-demo", "US100", "H1", [Bar(-60, 120, 80, length: 60)], Open, Open,
                "Complete", "fixture | session")).ToArray();

    private static NasdaqObservedCandle[] Rows(params Candle[] changes)
    {
        var minutes = Enumerable.Range(0, 10).Select(i => changes.SingleOrDefault(c => c.OpenTimeUtc == At(i)) ?? Bar(i)).ToArray();
        return minutes.Concat(minutes.Chunk(5).Select((c, i) =>
                Bar(i * 5, c.Max(x => x.High), c.Min(x => x.Low), c[^1].Close, c[0].Open, 5)))
            .Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc, c.Timeframe + "/" + c.OpenTimeUtc.ToUnixTimeSeconds()))
            .ToArray();
    }

    private static BreakoutDecision Inspect(int cut, params Candle[] changes) =>
        NasdaqRangeBreakout.Inspect(Day, At(cut), Levels(), Rows(changes), "fixture");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CloseAndCrossMayBeObservedTogetherButNeverBeforeFiveCloses(bool buy)
    {
        var cross = buy ? Bar(4, 115, close: 112) : Bar(4, low: 85, close: 89);
        Assert.Null(Inspect(4, cross).Signal);
        var decision = Inspect(5, cross);
        var signal = decision.Signal!;
        Assert.Equal(buy, signal.Buy);
        Assert.Equal(At(5), signal.CrossAvailable);
        Assert.Equal(At(5), signal.At);
        Assert.Equal(buy ? "LH" : "LL", signal.Reference);
        Assert.Equal(signal.Key, Inspect(5, cross, Bar(6, 200, 50)).Signal!.Key);
        Assert.Equal("NoProtection", NasdaqRangeBreakout.Bind(decision, new("NoEligibleLevel")).State);
    }

    [Fact]
    public void NoCarryFromEarlierBarOrPreWindowExcessAndNoEquality()
    {
        Assert.Null(Inspect(5, Bar(4, 113, close: 110)).Signal);
        Assert.Null(Inspect(5, Bar(0, 113)).Signal);
        var beyond = Enumerable.Range(0, 10).Select(i => Bar(i, 115, 111, 113, 112)).ToArray();
        Assert.Null(Inspect(10, beyond).Signal);
        beyond[0] = Bar(0, 114);
        Assert.Null(Inspect(10, beyond).Signal);
        var prior = new NasdaqObservedCandle(Bar(-1, 111), At(0), "prior");
        var rows = Rows(beyond).Append(prior).ToArray();
        var result = NasdaqRangeBreakout.Inspect(Day, At(10), Levels(), rows, "fixture");
        Assert.Equal("LH", Assert.Single(result.PreWindow));
        Assert.Null(result.Signal);
        beyond[9] = Bar(9, 115, 108, 114, 112);
        Assert.Equal(NasdaqLiquidityPriceRelation.ReturnAndNewCrossing, Inspect(10, beyond).Signal!.Relation);
    }

    [Fact]
    public void NoAmbiguousSideOrIncompleteEvidence()
    {
        Assert.Equal("AmbiguousBreakout", Inspect(5, Bar(4, 114, 88, 112)).State);
        var rows = Rows(Bar(4, 114, close: 112));
        void Invalid(NasdaqObservedCandle[] evidence, int cut = 5, string source = "fixture") =>
            Assert.Throws<ArgumentException>(() => NasdaqRangeBreakout.Inspect(Day, At(cut), Levels(), evidence, source));
        Invalid(rows, 150);
        Invalid(rows, source: "other");
        Invalid(rows[1..]);
        rows[0] = rows[0] with { Candle = Bar(0, 130) };
        Invalid(rows);
    }

    private static BreakoutProtection Protection(bool buy, bool broken)
    {
        var sequence = new[] { 95, 90, 95, 92, 95, broken ? 89 : 92, 95 };
        var bars = sequence.Select((v, i) => buy
            ? Bar(5 * (i - 6), low: v, close: i == 5 ? v : 100, length: 5)
            : Bar(5 * (i - 6), high: 200 - v, close: i == 5 ? 200 - v : 100, length: 5)).ToArray();
        return NasdaqRangeBreakout.Protect(new(bars[0].ProviderId, bars[0].Symbol, bars[0].Timeframe, bars), buy);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ActiveWickUsesConfirmedRelationAndSurvivesEqualityOnly(bool buy)
    {
        var active = Protection(buy, false);
        Assert.Equal("Active", active.Status);
        Assert.Equal(buy ? 92 : 108, active.Pivot!.Price);
        Assert.Equal(buy ? 90 : 110, active.Previous!.Price);
        Assert.Equal(At(-5), active.Pivot.ConfirmedAtUtc);
        Assert.Equal("AllBroken", Protection(buy, true).Status);
    }

    [Fact]
    public void OneDelayedSlotRequiresTargetAndProtectionWithNoImputedOrder()
    {
        var decision = Inspect(5, Bar(4, 114, close: 112)) with { Protection = Protection(true, false) };
        var high = Levels().Single(x => x.Category == "AH");
        BreakoutDecision Bind(int minute) => NasdaqRangeBreakout.Bind(decision, new("Tracking", new(120, [high], At(minute))));
        Assert.Throws<ArgumentException>(() => Bind(6));
        Assert.Equal("NoTarget", NasdaqRangeBreakout.Bind(decision, new("NoEligibleLevel")).State);
        var slot = Bind(5);
        Assert.True(slot.Reserved);
        NasdaqResearchSimulationOutcome Run(int cut, params Candle[] bars) =>
            NasdaqRangeBreakout.Settle(Day, slot, At(cut), bars.ToDictionary(c => c.OpenTimeUtc));
        var wait = Bar(5, 114, 109, 112, 112);
        var entry = Bar(6, 114, 109, 112, 112);
        Assert.Null(Run(6, wait, entry).EntryUtc);
        Assert.Equal("StopTouchedBeforeModeledEntry", Run(7, Bar(5, low: 92), entry).Reason);
        Assert.Equal("TargetTouchedBeforeModeledEntry", Run(7, Bar(5, 120), entry).Reason);
        Assert.Equal("ModeledOpenOutsideBracket", Run(7, wait, Bar(6, 125, open: 121)).Reason);
        Assert.Equal(At(6), Run(7, wait, entry).EntryUtc);
        Assert.Null(Run(7, wait, entry).GrossR);
        Assert.Null(Run(7, wait, Bar(6, 120, 92, 110, 112)).GrossR);
        Assert.Equal(-1m, Run(7, wait, Bar(6, 114, 92, 110, 112)).GrossR);
        Assert.Equal(0.4m, Run(7, wait, Bar(6, 120, 95, 110, 112)).GrossR);
    }
}
