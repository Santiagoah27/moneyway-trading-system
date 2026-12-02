using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqResearchTradeSimulationTests
{
    private static readonly DateTimeOffset Start = new(2026, 10, 1, 13, 30, 0, TimeSpan.Zero);
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void UsesDelayedOpenAndMeasuresGrossRiskFromThatPrice(bool sell)
    {
        Candle Mirror(Candle candle) => sell
            ? new(Provider, Symbol, M1, candle.OpenTimeUtc, candle.CloseTimeUtc,
                200 - candle.Open, 200 - candle.Low, 200 - candle.High, 200 - candle.Close, null)
            : candle;
        var candidate = sell ? Setup() with { Direction = M5FvgDirection.Bearish, Stop = 110, Target = 90 } : Setup();
        var result = Assert.Single(Run([candidate], 2, Mirror(Bar(-1, 100, 80, 120)),
            Mirror(Bar(0, 100, 96, 104)), Mirror(Bar(1, 102, 98, 110))));
        Assert.Equal(Start.AddMinutes(1), result.EntryUtc);
        Assert.Equal(sell ? 98 : 102, result.EntryPrice);
        Assert.Equal(Start.AddMinutes(2), result.ExitEvidenceCloseUtc);
        Assert.Equal(NasdaqResearchTradeStatus.TakeProfit, result.Status);
        Assert.Equal(8m / 12m, result.GrossR);
    }

    [Fact]
    public void SimultaneousContactsAbstainAndAnAdverseOpeningGapUsesTheOpen()
    {
        var waiting = Bar(0, 100, 96, 104);
        var ambig = Assert.Single(Run([Setup()], 2, waiting, Bar(1, 100, 90, 110)));
        Assert.Equal("BothLevelsSameMinuteOrderUnknown", ambig.Reason);
        Assert.Equal(NasdaqResearchTradeStatus.Unresolved, ambig.Status);
        Assert.Null(ambig.GrossR);

        var gap = Assert.Single(Run([Setup()], 3, waiting, Bar(1, 100, 95, 105), Bar(2, 87, 85, 112)));
        Assert.Equal("StopAtAdverseOpen", gap.Reason);
        Assert.Equal(87, gap.ExitPrice);
        Assert.Equal(-1.3m, gap.GrossR);
    }

    [Fact]
    public void LaterCandidatesCannotReplaceAnExpiredOrUnresolvedFirstSessionSlot()
    {
        var later = Setup("later", 3);
        var tied = Run([Setup(), Setup("tie"), later], 6, Bar(0, 100, 95, 105));
        Assert.All(tied.Take(2), row => Assert.Equal("SimultaneousSetupCandidates", row.Reason));
        Assert.Equal("SessionSlotReservedByEarlierSetup", tied[2].Reason);
        Assert.All(tied, row => Assert.Null(row.EntryPrice));
        var consumed = Run([Setup(), later], 5, Bar(0, 100, 95, 110), Bar(1, 100, 99, 101));
        Assert.Equal("TargetTouchedBeforeModeledEntry", consumed[0].Reason);
        Assert.Equal("SessionSlotReservedByEarlierSetup", consumed[1].Reason);
        var boundary = Assert.Single(NasdaqResearchTradeSimulation.EvaluateLane([Setup()], Start,
            Start.AddMinutes(1), Start.AddMinutes(1), new Dictionary<DateTimeOffset, Candle>()));
        Assert.Equal("DelayedOpenOutsideEntryWindow", boundary.Reason);
    }

    [Fact]
    public void AnOpenOrMissingMinuteCannotSupplyEntryOrResolveThePrefix()
    {
        var waiting = Bar(0, 100, 95, 105);
        var entry = Bar(1, 100, 95, 105);
        var before = Assert.Single(Run([Setup()], 1, waiting, entry));
        Assert.Null(before.EntryUtc);
        Assert.Equal("EntryMinuteUnavailable", before.Reason);
        var prefix = Run([Setup()], 2, waiting, entry);
        Assert.Equal(prefix, Run([Setup()], 2, waiting, entry, Bar(2, 80, 70, 150)));
        Assert.Equal("NoExitBeforeDatasetCutoff", prefix[0].Reason);
        var afterGap = Assert.Single(Run([Setup()], 4, waiting, entry, Bar(3, 100, 95, 115)));
        Assert.Equal("MissingPostEntryMinute", afterGap.Reason);
        Assert.Null(afterGap.GrossR);
    }

    [Fact]
    public void MetricsUseOnlySettledOutcomesAndChronologicalDrawdown()
    {
        var positive = Setup() with { EntryUtc = Start, Status = NasdaqResearchTradeStatus.TakeProfit, GrossR = 2m };
        var negative = Setup() with { EntryUtc = Start.AddDays(1), Status = NasdaqResearchTradeStatus.StopLoss, GrossR = -1.5m };
        var open = Setup() with { EntryUtc = Start.AddDays(2), Status = NasdaqResearchTradeStatus.Incomplete };
        var metrics = NasdaqResearchTradeSimulation.Summarize([negative, open, positive]);
        Assert.Equal(3, metrics.Executable);
        Assert.Equal(0.5m, metrics.SettledGrossR);
        Assert.Equal(0.25m, metrics.SettledExpectancyR);
        Assert.Equal(0.5m, metrics.SettledWinRate);
        Assert.Equal(2m / 1.5m, metrics.SettledProfitFactor);
        Assert.Equal(1.5m, metrics.SettledMaxDrawdownR);
        Assert.Null(NasdaqResearchTradeSimulation.Summarize([open]).SettledMaxDrawdownR);
        Assert.Null(NasdaqResearchTradeSimulation.Summarize([positive]).SettledProfitFactor);
    }

    private static NasdaqResearchSimulationOutcome[] Run(NasdaqResearchSimulationOutcome[] setups, int cutoff, params Candle[] candles) =>
        NasdaqResearchTradeSimulation.EvaluateLane(setups, Start, Start.AddMinutes(30), Start.AddMinutes(cutoff),
            candles.ToDictionary(candle => candle.OpenTimeUtc));

    private static NasdaqResearchSimulationOutcome Setup(string id = "event", int minute = 0) =>
        new(id, Start.AddMinutes(minute), M5FvgDirection.Bullish, 4, 90, 110, NasdaqResearchTradeStatus.Rejected, "initial");

    private static Candle Bar(int minute, decimal open, decimal low, decimal high) =>
        new(Provider, Symbol, M1, Start.AddMinutes(minute), Start.AddMinutes(minute + 1), open, high, low, open, null);
}
