using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.ScOriginPolicy;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqScOriginTests
{
    private static readonly DateTimeOffset Start = new(2026, 7, 20, 14, 15, 0, TimeSpan.Zero);

    private static NasdaqObservedCandle Bar(int i, decimal low, decimal close, decimal high = 110,
        bool sell = false, int size = 5)
    {
        var end = Start.AddMinutes(size * i);
        decimal P(decimal price) => sell ? 200 - price : price;
        return new(new(new("oanda-global-markets-mt5-demo"), new("US100"), new(size, TimeframeUnit.Minute),
            end.AddMinutes(-size), end, P(close), P(sell ? low : high), P(sell ? high : low),
            P(close), null), end, $"M{size}/{i}");
    }

    private static ScOriginBinding Sc(bool sell = false)
    {
        var previous = Bar(-3, 95, 97, 100, sell);
        var active = Bar(-1, 90, 96, sell: sell);
        return new("key", "cross", "sc", "packet", sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish,
            [Bar(-2, 93, 97, sell: sell), active], Bar(0, 96, 105, sell: sell),
            new(100, sell ? "Low" : "High", [previous.Candle], previous.AvailableAtUtc, previous.AvailableAtUtc,
                active.Candle.OpenTimeUtc));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExactTouchWickBodyCloseAndRecoveryAreDifferent(bool sell)
    {
        var sc = Sc(sell);
        NasdaqObservedCandle[] rows = [Bar(1, 100, 103, sell: sell), Bar(2, 98, 100, sell: sell),
            Bar(3, 97, 102, sell: sell), Bar(4, 92, 95, sell: sell), Bar(5, 90, 95, sell: sell),
            Bar(6, 89, 95, sell: sell), Bar(7, 87, 89, sell: sell), Bar(8, 101, 103, sell: sell)];
        ScOriginCut Run(ScOriginPolicy p) => NasdaqScOrigin.Evaluate(sc, p, rows, rows[^1].AvailableAtUtc);
        var a = Run(A);
        Assert.Equal(new[] { "Touch", "EqualClose", "Wick", "AdverseClose" }, a.Events.Take(4).Select(e => e.Interaction));
        Assert.Equal(Start.AddMinutes(20), a.Lost);
        Assert.True(a.Recovered && a.Veto);
        Assert.Equal("BeforePullback", a.Stage);
        Assert.Equal(Start.AddMinutes(20), Run(Body).Lost);
        Assert.Equal(Start.AddMinutes(30), Run(B2).Lost);
        Assert.Equal(Start.AddMinutes(35), Run(B1).Lost);
        Assert.Equal(Run(B1).Level, Run(B2).Level);
        Assert.NotEqual(sc.Body, sc.Extreme);
        Assert.NotEqual(sc.Broken.Price, sc.Extreme);
        Assert.False(Run(Control).Veto);
        Assert.False(a.EntryAuthorized || a.CanonicalAdmissionPermitted);
    }

    [Fact]
    public void ConfirmedOpposingBreakAndNewProtectionRequireSeparateCausalEvidence()
    {
        NasdaqObservedCandle[] bars = [Bar(1, 101, 103), Bar(2, 97, 102, 108), Bar(3, 102, 104),
            Bar(4, 101, 112, 115), Bar(5, 95, 96)];
        ScOriginCut Run(ScOriginPolicy p, int count) =>
            NasdaqScOrigin.Evaluate(Sc(), p, bars, Start.AddMinutes(5 * count));
        Assert.True(Run(C1, 2).Conditional);
        Assert.True(Run(C2, 3).Conditional);
        Assert.False(Run(B1, 1).Conditional);
        Assert.Equal(Start.AddMinutes(15), Run(C1, 3).Level!.Known);
        Assert.Equal(Start.AddMinutes(20), Run(C2, 4).Level!.Known);
        Assert.Equal(Start.AddMinutes(25), Run(C1, 5).Lost);
        Assert.Equal(Start.AddMinutes(25), Run(C2, 5).Lost);
        Assert.False(Run(B1, 5).Veto);
        Assert.Equal("Unavailable", Run(Prior, 5).State);
    }

    [Fact]
    public void DelayedMissingOrConflictingEvidenceDoesNotValidateAndCannotRevive()
    {
        var sc = Sc();
        var x = Bar(1, 88, 89);
        var late = x with { AvailableAtUtc = x.AvailableAtUtc.AddMinutes(1) };
        ScOriginCut Run(ScOriginBinding binding, params NasdaqObservedCandle[] rows) =>
            NasdaqScOrigin.Evaluate(binding, B1, rows, Start.AddMinutes(10));
        Assert.Equal("Unavailable", Run(sc, late).State);
        Assert.Equal("Unavailable", Run(sc, x, x).State);
        Assert.Equal("Unavailable", Run(sc, x, Bar(1, 92, 96)).State);
        Assert.Equal("Unavailable", Run(sc with { Broken = sc.Broken with { AvailableAtUtc = Start } }, x).State);
        Assert.Equal("Unavailable", Run(sc with { Anchors = [sc.Anchor, sc.Anchors[0]] }, x).State);
        Assert.Equal("Unavailable", Run(sc with { Confirmation = sc.Confirmation with { AvailableAtUtc = late.AvailableAtUtc } }, x).State);
        Assert.Equal("Invalidated", Run(sc, x).State);
        Assert.Equal("NoLossObserved", NasdaqScOrigin.Evaluate(sc, B1, [x], Start).State);
        Assert.Equal("NoLossObserved", NasdaqScOrigin.Evaluate(sc, B1, [Bar(1, 91, 95)], x.AvailableAtUtc).State);
    }

    [Fact]
    public void RealignmentAndDelayedOpenCollisionsAbstainWithoutRefillingOrChangingOtherRoutes()
    {
        var at = Start.AddMinutes(5);
        var loss = Bar(1, 89, 95);
        ScOriginCut Run(DateTimeOffset alignment, DateTimeOffset open) =>
            NasdaqScOrigin.Evaluate(Sc(), B2, [loss], Start.AddMinutes(10), Start.AddMinutes(1), alignment, open);
        Assert.Equal("Realignment", Run(at, at.AddMinutes(1)).Stage);
        Assert.Equal("Pullback", Run(at.AddMinutes(1), at.AddMinutes(2)).Stage);
        Assert.False(Run(at.AddMinutes(-2), at.AddMinutes(-1)).Veto);
        var cut = Run(at.AddMinutes(-1), at);
        Assert.True(cut.Collision);
        var slot = new ContinuationSlot(at.AddMinutes(-1), ["key"], "control",
            new("id", at.AddMinutes(-1), M5FvgDirection.Bullish, 1, 90, 110, NasdaqResearchTradeStatus.Incomplete, "open", at));
        var decisions = new Dictionary<string, ScOriginCut> { ["key"] = cut };
        var blocked = NasdaqScOrigin.PairedSlot(slot, decisions);
        Assert.Null(blocked.Outcome);
        Assert.Equal(slot.Reserved, blocked.Reserved);
        var ifvg = slot with { Keys = ["ifvg"] };
        Assert.Same(ifvg, NasdaqScOrigin.PairedSlot(ifvg, decisions));
        var common = slot with { Outcome = null, Reason = "ActiveTargetReached" };
        Assert.Same(common, NasdaqScOrigin.PairedSlot(common, decisions));
        var other = Sc() with { Anchors = [Bar(-1, 85, 96)] };
        Assert.False(NasdaqScOrigin.Evaluate(other, B2, [loss], at).Veto);
        Assert.True(NasdaqScOrigin.Evaluate(Sc(), B2Minute, [Bar(1, 89, 96, size: 1)], Start.AddMinutes(1)).Veto);
    }
}
