using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqOptionalContinuationTests
{
    private static readonly DateTimeOffset T = new(2026, 7, 8, 14, 0, 0, TimeSpan.Zero);

    private static Candle Bar(bool sell, int from, int length = 1, int close = 100)
    {
        var low = Math.Min(close, 99);
        var high = Math.Max(close, 101);
        return new(new("oanda-global-markets-mt5-demo"), new("US100"), new(length, TimeframeUnit.Minute),
            T.AddMinutes(from), T.AddMinutes(from + length), 100, sell ? 200 - low : high,
            sell ? 200 - high : low, sell ? 200 - close : close, null);
    }

    private static M5SequenceZone Zone(bool sell, int formed, string id) =>
        new(new(id, M5FvgProfile.MiddleCloseConfirmation, sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish,
            Bar(sell, formed - 15, 5), Bar(sell, formed - 10, 5), Bar(sell, formed - 5, 5),
            99, 100, true, "fixture"), null, null, null);

    // Supply preclassified zone observations. Geometry itself belongs to the frozen M5 detector.
    private static NasdaqDownstreamCut Cut(bool sell, bool inversion = false, int? formation = null,
        int pull = 0, int signal = 10, int? cancel = null, string? reason = null, bool gap = false, int? until = null)
    {
        var direction = sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish;
        var origin = inversion ? Zone(!sell, -10, "origin") with { InversionUtc = T } : null;
        var trigger = new M5SequenceConfirmation("trigger", inversion ? M5ConfirmationKind.IFVG :
            M5ConfirmationKind.StructuralChange, direction, T, "candidate", "config", "observation", "source",
            "fixture", true, Bar(sell, -5, 5), origin);
        var close = until ?? signal;
        var at = T.AddMinutes(close);
        var anchor = new M1ResearchAnchor(new(2026, 7, 8), T, direction, T.AddMinutes(-30), T.AddMinutes(150));
        var minutes = Enumerable.Range(-2, signal + 4).Where(i => !gap || i != 1).Select(i =>
            Bar(sell, i, 1, i == pull || i == -2 ? 99 : i == signal - 1 || i == -1 ? 102 : 100)).ToArray();
        var zone = formation is { } f && f <= close ? Zone(sell, f, "support") : null;
        if (reason == "Inverted") zone = zone! with { InversionUtc = at };
        if (origin != null && cancel <= close) origin = origin with { InvalidationUtc = T.AddMinutes(cancel!.Value) };
        var diagnostics = new List<M5SequenceFvgDiagnostic>();
        if (zone != null)
        {
            diagnostics.Add(new("trigger", zone, reason is "Rejected" or "Conflict" or "DataUnavailable" ?
                reason : "Eligible", "Formed", zone.StateAt(at, false), null));
            if (reason == "Tied") diagnostics.Add(diagnostics[0] with { Zone = Zone(sell, formation!.Value, "other") });
        }
        var contact = new NasdaqObservedCandle(minutes.Single(c => c.CloseTimeUtc == at), at, "event");
        var raw = new NasdaqDownstreamCut(close, at, "fixture", "WaitingForContinuationFvg", [], diagnostics,
            origin, zone, null, reason == "Target" ? contact : null, reason == "Opposite" ? contact : null);
        return NasdaqOptionalContinuation.Advance(anchor, trigger, raw, null, minutes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FirstTriggerIgnoresPreAnchorBodiesAndFutureZone(bool sell)
    {
        foreach (var inversion in new[] { false, true })
        {
            var cut = Cut(sell, inversion);
            Assert.Equal("DocumentaryRealignment", cut.State);
            Assert.Null(cut.Continuation);
            Assert.Equal(T, cut.Scan!.Attempts.Single().StartUtc);
            Assert.Equal(T.AddMinutes(1), cut.Scan.Attempts.Single().ObservedAtUtc);
            Assert.Equal(T.AddMinutes(10), cut.Scan.FirstRealignmentUtc);
            Assert.Equal(cut.State, Cut(sell, inversion, 15).State);
            Assert.Null(Cut(sell, inversion, 15).Continuation);
            Assert.Equal("WaitingForPullback", Cut(sell, inversion, until: 0).State);
            Assert.Equal("RequiredM1CoverageUnavailable", Cut(sell, inversion, gap: true).State);
        }
        Assert.Equal("ExclusiveWindowEnd", Cut(sell, signal: 150).State);
        Assert.Equal("EarlierRealignmentAlreadyObserved", Cut(sell, until: 11).State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DistinctSupportCannotRewriteFirstAttempt(bool sell)
    {
        foreach (var start in new[] { 0, 6 })
        {
            var cut = Cut(sell, true, 5, pull: start);
            Assert.Equal("DocumentaryRealignment", cut.State);
            Assert.Equal(T.AddMinutes(start), cut.Scan!.Attempts.Single().StartUtc);
            Assert.NotEqual(cut.Origin!.Formation.Id, cut.Continuation!.Formation.Id);
            Assert.Equal("ContinuationIdentityLost", NasdaqOptionalContinuation.SupportBlocker(cut, "prior", true));
        }
        Assert.Equal("SameCloseSupportUnresolved", Cut(sell, formation: 10).State);
        Assert.Equal("ContinuationInverted", Cut(sell, formation: 5, reason: "Inverted", until: 8).State);
        Assert.Equal("ContinuationEvidenceUnresolved", Cut(sell, formation: 5, reason: "Tied").State);
        foreach (var reason in new[] { "Rejected", "Conflict", "DataUnavailable" })
            Assert.Equal("UnusableSupport", Cut(sell, formation: 5, reason: reason).State);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EarlierRealignmentSurvivesOnlyLaterCancellation(bool sell)
    {
        Assert.Equal("DocumentaryRealignment", Cut(sell, true, cancel: 15).State);
        Assert.Equal("TriggerContextInvalidated", Cut(sell, true, cancel: 5, until: 5).State);
        Assert.Equal("MaterialEventsAtSameCut", Cut(sell, true, cancel: 10).State);
        Assert.Equal("ActiveTargetReached", Cut(sell, reason: "Target", until: 5).State);
        Assert.Equal("OppositeTakeObserved", Cut(sell, reason: "Opposite", until: 5).State);
        Assert.Equal("MaterialEventsAtSameCut", Cut(sell, reason: "Target").State);
    }
}
