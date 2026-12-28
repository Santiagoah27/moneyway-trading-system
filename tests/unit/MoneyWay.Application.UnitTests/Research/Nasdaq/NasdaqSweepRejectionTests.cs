using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqSweepRejectionTests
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

    private static SweepDecision Inspect(int cut, params Candle[] changes) =>
        NasdaqSweepRejection.Inspect(Day, At(cut), Levels(), Rows(changes), "fixture");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FreezeAtFirstStrictReturnWithAllEqualExtremeOwners(bool buy)
    {
        Candle Event(int i) => buy ? Bar(i, low: 87) : Bar(i, high: 113);
        var a = Inspect(5, Event(0), Event(3));
        Assert.True(a.Geometry);
        Assert.Equal(buy ? 87m : 113m, a.Return!.Stop);
        Assert.Equal(buy ? 110m : 90m, a.Take!.Target);
        Assert.Equal(2, a.Return.ExtremeIds.Length);
        Assert.Equal(At(1), a.Take.Available);
        Assert.Equal(At(5), a.Return.At);
        var b = Inspect(5, Event(0), Event(3), Bar(6, 150, 50));
        Assert.Equal(a.Return.Stop, b.Return!.Stop);
        Assert.Equal(a.Take.Key, b.Take!.Key);
    }

    [Fact]
    public void EqualTouchAndEqualCloseDoNotEstablishPrecedenceOrReturn()
    {
        Assert.Equal("AwaitingCross", Inspect(5, Bar(0, high: 110)).State);
        Assert.Equal("AwaitingReturn", Inspect(5, Bar(4, 112)).State);
        Assert.Equal(At(10), Inspect(10, Bar(4, 112)).Return!.At);
        Assert.Equal("AwaitingReturn", Inspect(5, Bar(0, 112), Bar(4, 110, close: 110)).State);
        Assert.Equal("AwaitingCross", Inspect(5, Bar(0, 115, 111, 113, 112)).State);
    }

    [Fact]
    public void NoPrecedenceAcrossSimultaneousSweepsOrOppositeContact()
    {
        Assert.Equal("AmbiguousFirstSweep", Inspect(5, Bar(0, 112, 88)).State);
        Assert.Equal("OppositeBeforeReturn", Inspect(5, Bar(0, 112), Bar(2, low: 89)).State);
        Assert.Equal("OppositeAtReturn", Inspect(5, Bar(0, 112), Bar(4, low: 89)).State);
        Assert.Equal("TargetConsumedThroughReturn", Inspect(5, Bar(0, 112), Bar(2, low: 90)).State);
    }

    [Fact]
    public void IncompleteContradictoryOrForeignEvidenceCannotAdvance()
    {
        var bars = Rows(Bar(0, 112));
        Assert.Throws<ArgumentException>(() => NasdaqSweepRejection.Inspect(Day, At(5), Levels(), bars[1..], "fixture"));
        Assert.Throws<ArgumentException>(() => NasdaqSweepRejection.Inspect(Day, At(5), Levels(), bars, "other"));
        bars[0] = bars[0] with { Candle = Bar(0, 120) };
        Assert.Throws<ArgumentException>(() => NasdaqSweepRejection.Inspect(Day, At(5), Levels(), bars, "fixture"));
        Assert.Throws<ArgumentException>(() => NasdaqSweepRejection.Inspect(Day, At(150), Levels(), bars, "fixture"));
    }

    [Fact]
    public void DelayedEntryRequiresEvidenceAndNeverImputesIntrabarOrdering()
    {
        var signal = Inspect(5, Bar(0, 112));
        NasdaqResearchSimulationOutcome Run(int through, params Candle[] bars) =>
            NasdaqSweepRejection.Settle(Day, signal, At(through), bars.ToDictionary(c => c.OpenTimeUtc));
        Assert.Null(Run(6, Bar(5), Bar(6)).EntryUtc);
        Assert.Equal("StopTouchedBeforeModeledEntry", Run(7, Bar(5, 112), Bar(6)).Reason);
        Assert.Equal("TargetTouchedBeforeModeledEntry", Run(7, Bar(5, low: 90), Bar(6)).Reason);
        Assert.Equal("ModeledOpenOutsideBracket", Run(7, Bar(5), Bar(6, 116, open: 115)).Reason);
        var collision = Run(7, Bar(5), Bar(6, 114, 89));
        Assert.Equal(At(6), collision.EntryUtc);
        Assert.Equal(At(7), collision.EntryEvidenceCloseUtc);
        Assert.Equal(NasdaqResearchTradeStatus.Unresolved, collision.Status);
        Assert.Null(collision.GrossR);
        Assert.Null(Run(7, Bar(5), Bar(6)).GrossR);
        Assert.Equal(-1m, Run(7, Bar(5), Bar(6, 112)).GrossR);
        Assert.Equal(10m / 12m, Run(7, Bar(5), Bar(6, low: 90)).GrossR);
    }
}
