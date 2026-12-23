using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqSetupPersistence;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqSetupPersistenceTests
{
    private static readonly DateTimeOffset T = new(2026, 7, 8, 14, 0, 0, TimeSpan.Zero);
    private static DateTimeOffset At(int i) => T.AddMinutes(i);

    private static Candle Bar(int from, int close, bool sell = false, int length = 1, int low = 90, int high = 110)
    {
        decimal P(int x) => sell ? 200 - x : x;
        return new(new("oanda-global-markets-mt5-demo"), new("US100"), new(length, TimeframeUnit.Minute),
            At(from), At(from + length), 100, P(sell ? low : high), P(sell ? high : low), P(close), null);
    }

    private static M1RealignmentScan Scan(bool sell, int cut, int end = 10, bool gap = false)
    {
        var minutes = new[] { 99, 111, 99, 101, 111, 99, 111, 100 }.Select((p, i) =>
            Bar(i, p, sell, high: Math.Max(p, 110))).Where((_, i) => !gap || i != 3).ToArray();
        return EvaluateM1RealignmentCandidateUseCase.Scan(new(new(2026, 7, 8), T,
            sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, T, At(end)),
            M1RealignmentProfile.PullbackRangeReclaim, At(cut), minutes);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DistinctSignalMayStartBeforeProtectionButNeverConfirmBeforeIt(bool sell)
    {
        var scan = Scan(sell, 7);
        Assert.Equal(At(2), scan.FirstRealignmentUtc);
        Assert.Equal(3, scan.Attempts.Count);
        var second = scan.Attempts[1];
        Assert.Equal(At(5), second.ConfirmedAtUtc);
        Assert.NotEqual(second.Id, scan.FirstRealignmentIds.Single());
        bool Valid(PersistenceArm arm, int available) =>
            Admissible(arm, second, At(2), At(available), At(available), At(5));
        Assert.True(Valid(PersistenceArm.B, 4));
        Assert.True(Valid(PersistenceArm.B, 5));
        Assert.False(Valid(PersistenceArm.B, 6));
        Assert.False(Valid(PersistenceArm.C, 4));
        Assert.False(Valid(PersistenceArm.D, 4));
        Assert.True(Admissible(PersistenceArm.C, scan.Attempts[2], At(2), At(5), At(5), At(7)));
        Assert.False(Admissible(PersistenceArm.B, scan.Attempts[0], At(2), At(2), At(2), At(2)));
        Assert.Equal(JsonSerializer.Serialize(second), JsonSerializer.Serialize(Scan(sell, 5).Attempts[1]));
        Assert.Null(Scan(sell, 4).Attempts[1].ConfirmedAtUtc);
        Assert.False(Scan(sell, 5, 5).Attempts[1].WindowEligible);
    }

    [Fact]
    public void VetoesAccumulateAndSameCloseCannotBeOrdered()
    {
        var mark = new NasdaqObservedCandle(Bar(4, 100), At(5), "minute");
        var formation = new M5FvgFormation("support", M5FvgProfile.MiddleCloseConfirmation, M5FvgDirection.Bullish,
            Bar(-15, 100, length: 5), Bar(-10, 100, length: 5), Bar(-5, 100, length: 5), 99, 100, true, "test");
        var support = new M5SequenceZone(formation, At(5), null, null);
        var origin = new M5SequenceZone(formation with { Id = "ifvg" }, T, At(5), null);
        var cut = new NasdaqDownstreamCut(5, At(5), "test", "cut", [mark],
            [new("trigger", support, "Eligible", "Formed", support.StateAt(At(5), false), null)],
            origin, support, Scan(false, 5), mark, mark);
        var vetoes = Vetoes(cut, "support", true, true, true, true, true);
        Assert.Equal(new[] { "ActiveTargetReached", "OppositeTakeObserved", "TriggerContextInvalidated",
            "ContinuationInverted", "ScOriginInvalidated", "LocalTargetConsumed", "StructuralProtectionLost" }, vetoes);
        Assert.Equal("SetupCancelled", Termination(vetoes, false, false));
        Assert.Equal("MaterialEventsAtSameCut", Termination(vetoes, false, true));
        Assert.Equal("MaterialEventsAtSameCut", Termination(vetoes, true, false));
        var missing = Vetoes(cut with { Scan = Scan(false, 5, gap: true), Origin = null },
            "other", true, true, false, false, false);
        Assert.Contains("RequiredM1CoverageUnavailable", missing);
        Assert.Contains("OriginEvidenceUnavailable", missing);
        Assert.Contains("ContinuationIdentityLost", missing);
        Assert.Equal("ValidityUnresolved", Termination(missing, true, true));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ProtectionUsesOnlyClosedEvidenceAndIsNeverRestoredAfterLoss(bool sell)
    {
        var direction = sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish;
        var bars = new[] { 96, 85, 98, 92, 97, 89, 96 }.Select((l, i) =>
            Bar(i * 5, i == 5 ? 90 : 100, sell, 5, l)).ToArray();
        CandleSeries Series(IEnumerable<Candle> source) =>
            new(bars[0].ProviderId, bars[0].Symbol, bars[0].Timeframe, source);
        M5StructuralPivot? Select(int at, int length, int close = 102)
        {
            var series = Series(bars.Take(length));
            var mark = Bar(at - 1, close, sell);
            var observation = NasdaqPersistenceGeometry.Observe(series, mark, direction, "test");
            return NasdaqActiveStructuralStop.Select(observation, series);
        }
        Assert.Null(Select(24, 7));
        var pivot = Select(25, 7);
        Assert.Equal(At(25), pivot!.ConfirmedAtUtc);
        Assert.Equal(pivot, Select(25, 5));
        Assert.Null(Select(26, 7, 92));
        Assert.Null(Select(35, 7));
        Assert.Throws<ArgumentException>(() => Select(25, 4));
    }

    [Fact]
    public void ExhaustionAndAnyEarlierReservationTerminateObservation()
    {
        Assert.Equal("ExpiredBeforeProtection", FinishWait(false, null));
        Assert.Equal("ExpiredBeforeRealignment", FinishWait(false, At(5)));
        Assert.Equal("SessionReserved", FinishWait(true, null));
        Assert.Equal("SessionReserved", FinishWait(true, At(5)));
    }

    [Fact]
    public void LocalSwingBreakIsOnlyADiagnostic()
    {
        Candle[] bars = [Bar(0, 99, high: 120), Bar(1, 99, high: 104), Bar(2, 99, high: 109),
            Bar(3, 99, high: 105), Bar(4, 111, high: 112)];
        var scan = EvaluateM1RealignmentCandidateUseCase.Scan(new(new(2026, 7, 8), T,
            M5FvgDirection.Bullish, T, At(10)), M1RealignmentProfile.PullbackRangeReclaim, At(5), bars);
        var attempt = Assert.Single(scan.Attempts);
        Assert.Null(attempt.ConfirmedAtUtc);
        Assert.Equal(109m, NasdaqPersistenceGeometry.SwingOnly(attempt, bars, true));
        Assert.Null(NasdaqPersistenceGeometry.SwingOnly(attempt, [.. bars[..4], Bar(4, 108)], true));
    }
}
