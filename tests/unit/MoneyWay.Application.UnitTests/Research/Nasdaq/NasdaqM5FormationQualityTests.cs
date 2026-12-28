using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqM5FormationQualityTests
{
    private static readonly DateTimeOffset TriggerAt = new(2026, 6, 29, 13, 50, 0, TimeSpan.Zero);
    private static Candle Bar(int minute, int length = 1, int close = 100) =>
        new(new("oanda-global-markets-mt5-demo"), new("US100"), new(length, TimeframeUnit.Minute),
            TriggerAt.AddMinutes(minute), TriggerAt.AddMinutes(minute + length), 100, Math.Max(101, close),
            Math.Min(99, close), close, null);

    // Supply preclassified diagnostics. The frozen detector owns geometry, not this timing fixture.
    private static NasdaqDownstreamCut Run(int at, int pull, bool buy, bool ifvg,
        string? issue = null, int formation = 15)
    {
        var side = buy ? M5FvgDirection.Bullish : M5FvgDirection.Bearish;
        M5SequenceZone Zone(string id, int end) => new(new(id, M5FvgProfile.MiddleCloseConfirmation, side,
            Bar(end - 15, 5), Bar(end - 10, 5), Bar(end - 5, 5), buy ? 80 : 120, buy ? 81 : 121,
            true, "fixture"), null, null, null);
        var origin = ifvg ? Zone("source", -5) with { InversionUtc = TriggerAt } : null;
        var trigger = new M5SequenceConfirmation("event", ifvg ? M5ConfirmationKind.IFVG : M5ConfirmationKind.StructuralChange,
            side, TriggerAt, "key", "config", "case", "source", "fixture", true, Bar(-5, 5), origin);
        var cut = TriggerAt.AddMinutes(at);
        var zone = at < formation ? null : Zone(issue == "reused" ? "source" : "continuation", formation);
        if (issue == "inverted") zone = zone! with { InversionUtc = cut };
        var minutes = Enumerable.Range(0, at).Where(i => issue != "gap" || i != 16)
            .Select(i => Bar(i, 1, i == pull ? buy ? 99 : 101 : i == pull + 1 ? buy ? 102 : 98 : 100)).ToArray();
        var raw = new NasdaqDownstreamCut(at, cut, "fixture", issue == "cancel" ? "ActiveTargetReached" :
            "WaitingForContinuationFvg", [], zone == null ? [] :
                [new("event", zone, "Eligible", "Formed", "Formed", null)], origin, zone, null, null, null);
        return NasdaqM5FormationQuality.Advance(new(2026, 6, 29), trigger, raw,
            issue == "changed" ? "previous" : null, minutes, TriggerAt.AddMinutes(60));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void OnlyFreshPullbacksCanAlignWithoutRetest(bool buy, bool ifvg)
    {
        Assert.Equal("WaitingForContinuationFvg", Run(14, 12, buy, ifvg).State);
        Assert.Null(Run(15, 13, buy, ifvg).Scan!.FirstRealignmentUtc);
        Assert.Null(Run(17, 14, buy, ifvg).Scan!.FirstRealignmentUtc);
        var fresh = Run(17, 15, buy, ifvg);
        Assert.Equal("DocumentaryRealignment", fresh.State);
        Assert.Equal(TriggerAt.AddMinutes(15), fresh.Scan!.Anchor.AtUtc);
        Assert.Equal(TriggerAt.AddMinutes(17), fresh.Scan.FirstRealignmentUtc);
    }

    [Theory]
    [InlineData(12, "cancel", "ActiveTargetReached")]
    [InlineData(17, "inverted", "MaterialEventsAtSameCut")]
    [InlineData(17, "changed", "ContinuationIdentityLost")]
    [InlineData(17, "reused", "ContinuationEvidenceUnresolved")]
    [InlineData(18, "gap", "RequiredM1CoverageUnavailable")]
    [InlineData(60, null, "ExclusiveWindowEnd")]
    public void FailureIsNotCleanAbsence(int at, string? issue, string state) =>
        Assert.Equal(state, Run(at, 15, false, true, issue).State);

    [Fact]
    public void SequenceOverlappingTriggerCannotConfirm() =>
        Assert.Equal("ContinuationEvidenceUnresolved", Run(17, 15, true, false, formation: 10).State);
}
