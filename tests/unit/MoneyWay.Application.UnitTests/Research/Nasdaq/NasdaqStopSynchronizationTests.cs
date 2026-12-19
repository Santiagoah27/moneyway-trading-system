using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqStopSynchronization;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqStopSynchronizationTests
{
    private static readonly DateTimeOffset At = new(2026, 7, 20, 14, 0, 0, TimeSpan.Zero);
    private static Candle Bar(int offset, int width, decimal close = 100, decimal radius = 2) =>
        new(new("oanda-global-markets-mt5-demo"), new("US100"), new(width, TimeframeUnit.Minute),
            At.AddMinutes(offset - width), At.AddMinutes(offset), 100, 100 + radius, 100 - radius, close, null);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ProtectedOriginNeedsConfirmedSimplePivotDisplacementAndNoInclusiveRetest(bool buy)
    {
        var p = new M5StructuralPivot("p", buy ? M5StructuralPivotKind.Low : M5StructuralPivotKind.High,
            buy ? 98 : 102, At.AddMinutes(-10), At.AddMinutes(-5), At, "1/1", false);
        var origin = Bar(-5, 5);
        var right = Bar(0, 5, buy ? 101 : 99, 1);
        var signal = Bar(6, 1, buy ? 101 : 99, 1);
        var departure = Bar(5, 5, buy ? 103 : 97, 4);
        Assert.False(Protected(p, buy, signal, [], [origin, right]));
        Assert.False(Protected(p, buy, signal, [], [origin, right, Bar(5, 5, buy ? 102 : 98)]));
        Candle[] bars = [origin, right, departure];
        Assert.True(Protected(p, buy, signal, [signal, Bar(7, 1)], bars));
        Assert.False(Protected(p, buy, signal, [Bar(1, 1)], bars));
        Assert.False(Protected(p with { SimultaneousHighAndLow = true }, buy, signal, [], bars));
        Assert.False(Protected(p with { ConfirmedAtUtc = At.AddMinutes(7) }, buy, signal, [], bars));
        Assert.False(Protected(p, buy, Bar(6, 1, p.Price), [], bars));
    }

    [Fact]
    public void ProspectiveDecisionRequiresLiveUncontestedCutAfterNewPivot()
    {
        var day = new DateOnly(2026, 7, 20);
        var direction = M5FvgDirection.Bullish;
        var anchor = Bar(-30, 5, 100, 10);
        var bars = Enumerable.Range(-83, 85).Select(i => i switch
        {
            -6 => anchor, 0 => Bar(0, 5, 101, 5), _ => Bar(i * 5, 5)
        });
        var minutes = Enumerable.Range(-419, 427).Select(i => i switch
        {
            -30 => Bar(i, 1, 100, 10), 0 => Bar(i, 1, 101, 5),
            6 => Bar(i, 1, 99, 1), 7 => Bar(i, 1, 102), _ => Bar(i, 1)
        }).ToArray();
        var feed = bars.Concat(minutes).Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc,
            $"{c.Timeframe}/{c.OpenTimeUtc:O}")).ToArray();
        var zone = new M5SequenceZone(new("zone", M5FvgProfile.GeometryOnly, direction,
            Bar(-20, 5), Bar(-15, 5), Bar(-10, 5), 90, 92, true, "fixture"), null, null, null);
        // Stub the existing downstream classifier. Only the synchronization boundary is under test.
        var cuts = Enumerable.Range(0, 8).Select(i =>
        {
            var t = At.AddMinutes(i);
            var attempt = new M1CountertrendAttempt("new", minutes[^2], minutes[^2], 1, 0, 99, 101,
                minutes[^1], minutes[^1], M1AttemptStatus.RealignmentObserved, null, true, M1WindowPosition.InsideWindow);
            var scan = new M1RealignmentScan(new(day, At.AddMinutes(-10), direction, At.AddMinutes(-30), At.AddMinutes(150)),
                M1RealignmentProfile.PullbackRangeReclaim, t, i + 10, null, t, 0, [], i == 7 ? [attempt] : [], "fixture");
            return new NasdaqDownstreamCut(i, t, "fixture", "DocumentaryRealignment", [], [], null, zone, scan, null, null);
        }).ToArray();
        var path = new NasdaqDownstreamBranch(new("event", "reference", []), new("id", M5ConfirmationKind.StructuralChange,
            direction, At.AddMinutes(-25), "key", "config", "observation", "ref", "fixture", true, Bar(-25, 5), null), cuts);
        StopComparison Run(int i, params string[] peers) => Compare(day, path, anchor, new(120, [], At.AddMinutes(-30)),
            [], feed, "fixture", 'B', At.AddMinutes(i), true, peers, null);
        Assert.Null(Run(4).Wait!.Frozen);
        var locked = Run(5).Wait!.Frozen;
        Assert.NotNull(locked);
        Assert.Null(Run(6).Wait!.Decision);
        var result = Run(7);
        Assert.Null(result.Initial[1].Geometry);
        Assert.Equal(locked, result.Wait!.Decision!.Pivot);
        Assert.NotNull(result.Wait.Decision.Geometry);
        Assert.Null(Run(7, "peer").Wait!.Decision);
        cuts[3] = cuts[3] with { State = "OppositeTakeObserved" };
        Assert.Equal("OppositeTakeObserved", Run(7).Wait!.Reason);
        Assert.Null(Run(7).Wait!.Frozen);
    }

    [Fact]
    public void EntirePullbackMustFollowProtectionAndOnlyItsOwnDecisionCanUseIt()
    {
        var first = Bar(1, 1, 99);
        var aligned = Bar(2, 1, 102);
        var a = new M1CountertrendAttempt("fresh", first, first, 1, 0, 98, 102, aligned, aligned,
            M1AttemptStatus.RealignmentObserved, null, true, M1WindowPosition.InsideWindow);
        var at = aligned.CloseTimeUtc;
        Assert.True(Fresh(a, At, at));
        Assert.False(Fresh(a, At.AddMinutes(1), at));
        Assert.False(Fresh(a, At, at.AddMinutes(1)));
        Assert.False(Fresh(a with { ContinuousFromAnchor = false }, At, at));
        Assert.False(Fresh(a with { Realignment = null }, At, at));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void RightFlankMustCloseBeforeNewRelationExists(bool buy)
    {
        Candle[] bars = [Bar(-20, 5, 100, 1), Bar(-15, 5, 100, 4), Bar(-10, 5, 100, 1),
            Bar(-5, 5, 100, 3), Bar(0, 5, 100, 1)];
        var previous = Assert.Single(Classifications(bars[..^1], buy));
        var confirmed = Classifications(bars, buy);
        Assert.Equal(previous.Pivot, confirmed[0].Pivot);
        Assert.Equal(At, confirmed[1].Pivot.ConfirmedAtUtc);
        Assert.Equal(buy ? M5StructuralRelation.HigherLow : M5StructuralRelation.LowerHigh, confirmed[1].Relation);
        bars[^1] = Bar(0, 5, 100, 3);
        Assert.Single(Classifications(bars, buy));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TerminalGuardsUseInclusiveTargetStrictStopAndExistingReservation(bool buy)
    {
        decimal stop = buy ? 98 : 102;
        string? Check(decimal distance = 3, string state = "DocumentaryRealignment", bool same = true,
            int? reservation = null, int end = 1, decimal? close = null) =>
            Cancellation(At, At.AddMinutes(end), reservation.HasValue ? At.AddMinutes(reservation.Value) : null,
                state, same, Bar(0, 1), buy, buy ? 100 + distance : 100 - distance, stop, close ?? stop);
        Assert.Null(Check(reservation: 1));
        Assert.Equal("ProtectionLost", Check(close: buy ? 97 : 103));
        Assert.Equal("TradeTargetReached", Check(2));
        Assert.Equal("ChangedContext", Check(same: false));
        Assert.Equal("ContinuationInverted", Check(state: "ContinuationInverted"));
        Assert.Equal("AlreadyReserved", Check(reservation: 0));
        Assert.Equal("ExclusiveWindowEnd", Check(end: 0));
    }
}
