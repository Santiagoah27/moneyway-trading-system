using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqM5InversionCandleTests
{
    // Synthetic geometry. At 09:00 Bogotá only the inversion is confirmed.
    private static readonly DateTimeOffset T = new(2026, 6, 29, 14, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset End = T.AddHours(2);
    private static Candle Bar(int offset, int length, int open, int close, bool buy)
    {
        if (!buy) (open, close) = (200 - open, 200 - close);
        return new(new("oanda-global-markets-mt5-demo"), new("US100"), new(length, TimeframeUnit.Minute),
            T.AddMinutes(offset), T.AddMinutes(offset + length), open, Math.Max(open, close) + 1,
            Math.Min(open, close) - 1, close, null);
    }

    private static (M5SequenceConfirmation Trigger, NasdaqDownstreamCut Raw) Sample(bool buy, bool ifvg,
        int minute, bool future = false)
    {
        Candle Five(int offset, int open, int close) => Bar(offset, 5, open, close, buy);
        var bars = new List<Candle> { Five(-25, 104, 104), Five(-20, 104, 100), Five(-15, 100, 100),
            Five(-10, 100, 100), Five(-5, 100, 110), Five(0, 110, 110) };
        if (future) bars.Add(Five(5, 110, 90));
        var first = bars[0];
        var series = new CandleSeries(first.ProviderId, first.Symbol, first.Timeframe, bars);
        var at = T.AddMinutes(minute);
        var zones = new EvaluateM5FvgCandidateUseCase().Execute(new(series, first.OpenTimeUtc, at,
            M5FvgProfile.MiddleCloseConfirmation, "fixture")).Zones
            .Select(z => new M5SequenceZone(z.Formation, z.InversionUtc, z.InvalidationUtc, null)).ToArray();
        var origin = ifvg ? zones.Single(z => z.InversionUtc == T) : null;
        var kind = ifvg ? M5ConfirmationKind.IFVG : M5ConfirmationKind.StructuralChange;
        var trigger = new M5SequenceConfirmation("trigger", kind,
            buy ? M5FvgDirection.Bullish : M5FvgDirection.Bearish, T, "key", "config", "origin",
            "fixture", "verified", true, bars[4], origin);
        var diagnostics = zones.Where(z => z.Formation.FormationUtc >= T || z == origin)
            .Select(z => EvaluateM5ContextualSequenceUseCase.AssessContinuation(trigger, z,
                NasdaqCausalCrossingM5Binding.Configuration, at, true, false)).ToArray();
        return (trigger, new(minute, at, "fixture", "WaitingForContinuationFvg", [], diagnostics,
            origin, null, null, null, null));
    }

    private static NasdaqDownstreamCut Advance(M5SequenceConfirmation trigger, NasdaqDownstreamCut cut, int pull)
    {
        var minutes = Enumerable.Range(0, (int)(cut.AsOfUtc - T).TotalMinutes)
            .Select(i => Bar(i, 1, 115, i == pull ? 114 : i == pull + 1 ? 118 : 115,
                trigger.Direction == M5FvgDirection.Bullish)).ToArray();
        var selected = NasdaqM5InversionCandle.Select(trigger, cut, End);
        return NasdaqM5FormationQuality.Advance(new(2026, 6, 29), trigger, selected, null, minutes, End, true);
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void OnlyClosedC3StartsAnIndependentScanWithoutContact(bool buy, bool ifvg)
    {
        var (early, forming) = Sample(buy, ifvg, 4);
        Assert.Equal("WaitingForContinuationFvg", Advance(early, forming, 2).State);
        var (trigger, raw) = Sample(buy, ifvg, 5);
        Assert.Null(raw.Continuation);
        var close = Advance(trigger, raw, 2);
        Assert.Equal(T.AddMinutes(5), close.Continuation!.Formation.FormationUtc);
        Assert.NotEqual(trigger.OriginZone?.Formation.Id, close.Continuation.Formation.Id);
        Assert.Equal(trigger.EvidenceCandle, close.Continuation.Formation.C2);
        Assert.Null(close.Scan!.FirstRealignmentUtc);
        var (later, after) = Sample(buy, ifvg, 7);
        Assert.Null(Advance(later, after, 4).Scan!.FirstRealignmentUtc);
        var valid = Advance(later, after, 5);
        Assert.Equal("DocumentaryRealignment", valid.State);
        Assert.Equal(T.AddMinutes(7), valid.Scan!.FirstRealignmentUtc);
        Assert.True(buy ? 113 > valid.Continuation!.Formation.UpperBoundary :
            87 < valid.Continuation!.Formation.LowerBoundary);
    }

    [Fact]
    public void PriorInvalidationOrMismatchedOriginBlocksFormation()
    {
        var (trigger, raw) = Sample(true, true, 5);
        var invalid = raw with { Origin = raw.Origin! with { InvalidationUtc = T.AddMinutes(4) },
            State = "TriggerContextInvalidated" };
        Assert.Equal("TriggerContextInvalidated", Advance(trigger, invalid, 2).State);
        Assert.Equal("ContinuationEvidenceUnresolved", Advance(trigger, raw with { Origin = null }, 2).State);
        var f = raw.Diagnostics.Single(d => d.Zone.Formation.C2.CloseTimeUtc == T).Zone.Formation;
        Assert.False(NasdaqM5InversionCandle.Matches(trigger, f with { Id = raw.Origin!.Formation.Id }));
    }

    [Fact]
    public void AmbiguousOrChangedEvidenceCannotReplaceTheTrigger()
    {
        var (trigger, raw) = Sample(false, false, 5);
        var changed = trigger with { EvidenceCandle = Bar(-5, 5, 100, 109, false) };
        Assert.Equal("ContinuationEvidenceUnresolved", Advance(changed, raw, 2).State);
        Assert.Equal("ContinuationEvidenceUnresolved", Advance(trigger,
            raw with { Diagnostics = [.. raw.Diagnostics, .. raw.Diagnostics] }, 2).State);
        Assert.Null(NasdaqM5InversionCandle.Select(trigger, raw, raw.AsOfUtc).Continuation);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(7)]
    public void FutureReversalCannotRewriteAnEarlierPrefix(int at)
    {
        var (trigger, raw) = Sample(true, true, at);
        var (other, extended) = Sample(true, true, at, future: true);
        var a = Advance(trigger, raw, 5);
        var b = Advance(other, extended, 5);
        Assert.Equal(a.State, b.State);
        Assert.Equal(a.Continuation?.Formation.Id, b.Continuation?.Formation.Id);
        Assert.Equal(a.Scan?.FirstRealignmentUtc, b.Scan?.FirstRealignmentUtc);
        Assert.Null(b.Continuation?.InversionUtc);
    }

    [Fact]
    public void OtherOverlapRolesRemainExcluded()
    {
        var (trigger, raw) = Sample(true, false, 5);
        var f = raw.Diagnostics.Single(d => d.Zone.Formation.C2.CloseTimeUtc == T).Zone.Formation;
        foreach (var bar in new[] { f.C1, f.C3 })
        {
            var other = trigger with { EvidenceCandle = bar, ConfirmedAtUtc = bar.CloseTimeUtc };
            Assert.False(NasdaqM5InversionCandle.Matches(other, f));
            Assert.Null(NasdaqM5InversionCandle.Select(other, raw, End).Continuation);
        }
    }
}
