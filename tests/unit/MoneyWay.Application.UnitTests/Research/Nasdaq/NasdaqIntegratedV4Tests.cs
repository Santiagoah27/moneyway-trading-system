using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqIntegratedV4Tests
{
    [Theory]
    [InlineData(NasdaqV4Window.AuditedWindow, 0, true)]
    [InlineData(NasdaqV4Window.AuditedWindow, 0, false)]
    [InlineData(NasdaqV4Window.Research, 30, true)]
    [InlineData(NasdaqV4Window.Research, 30, false)]
    public void ExclusiveAcquisitionDoesNotCutManagement(NasdaqV4Window window, int minutes, bool buy)
    {
        var day = new DateOnly(2026, 8, 12);
        var end = NasdaqOptionalContinuation.Boundary(day, NasdaqIntegratedV4.Closing(window));
        Assert.Equal(new DateTimeOffset(2026, 8, 12, 16, minutes, 0, TimeSpan.Zero), end);
        var opening = NasdaqOptionalContinuation.Boundary(day, NasdaqTradingWindowAlignment.Opening);
        var direction = buy ? M5FvgDirection.Bullish : M5FvgDirection.Bearish;
        NasdaqResearchSimulationOutcome Setup(int shift) => new($"signal/{shift}", end.AddMinutes(shift),
            direction, 1, buy ? 90 : 110, buy ? 110 : 90, NasdaqResearchTradeStatus.Rejected, "GeometryPrepared");
        Candle Minute(int shift, int low, int high) => new(new("oanda-global-markets-mt5-demo"), new("US100"),
            new(1, TimeframeUnit.Minute), end.AddMinutes(shift), end.AddMinutes(shift + 1),
            100, high, low, 100, null);
        var horizon = end.AddMinutes(2);
        var bars = Enumerable.Range(-2, 4).Select(i => Minute(i, 99, 101)).ToDictionary(c => c.OpenTimeUtc);
        bars[end.AddMinutes(1)] = Minute(1, buy ? 99 : 90, buy ? 110 : 101);
        NasdaqResearchSimulationOutcome Run(int shift, DateTimeOffset at) =>
            NasdaqResearchTradeSimulation.EvaluateLane([Setup(shift)], opening, end, at,
                bars.Where(b => b.Value.CloseTimeUtc <= at).ToDictionary())[0];

        Assert.Null(NasdaqResearchTradeSimulation.SessionReservation([Setup(0)], opening, end, horizon).ReservedAtUtc);
        Assert.Equal("DelayedOpenOutsideEntryWindow", Run(-1, horizon).Reason);
        Assert.Equal("SetupOutsideVisibleEntryWindow", Run(0, horizon).Reason);
        var pending = Run(-2, end);
        Assert.Equal(end.AddMinutes(-1), pending.EntryUtc);
        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, pending.Status);
        Assert.Null(pending.GrossR);
        var managed = Run(-2, horizon);
        Assert.Equal(pending.EntryUtc, managed.EntryUtc);
        Assert.Equal(horizon, managed.ExitEvidenceCloseUtc);
        Assert.Equal(1m, managed.GrossR);
        bars[end] = Minute(0, 90, 110);
        var collision = Run(-2, horizon);
        Assert.Equal(NasdaqResearchTradeStatus.Unresolved, collision.Status);
        Assert.Null(collision.GrossR);
        bars[end.AddMinutes(-2)] = Minute(-2, buy ? 99 : 90, buy ? 110 : 101);
        var rejected = NasdaqResearchTradeSimulation.EvaluateLane([Setup(-2), Setup(-1)], opening, end, horizon, bars);
        Assert.Equal("TargetTouchedBeforeModeledEntry", rejected[0].Reason);
        Assert.Equal("SessionSlotReservedByEarlierSetup", rejected[1].Reason);
        Assert.All(rejected, x => Assert.Null(x.EntryUtc));
    }

    [Fact]
    public void AnUnknownWindowCannotDefaultToResearch() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => NasdaqIntegratedV4.Closing((NasdaqV4Window)42));
}
