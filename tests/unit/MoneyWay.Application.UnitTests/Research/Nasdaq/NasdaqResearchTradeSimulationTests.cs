using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Domain.TradeEvaluation;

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
    public void BoundaryOpenUsesTheSubsequentBarAndRetainsIntrabarAmbiguityAndReservation()
    {
        var bars = new[] { Bar(-1, 100, 80, 120), Bar(0, 101, 90, 110), Bar(1, 102, 94, 106) };
        var candidates = new[] { Setup(), Setup("later", 1) };
        var baseline = Run(candidates, 2, bars);
        var boundary = NasdaqResearchTradeSimulation.EvaluateLane(candidates, Start, Start.AddMinutes(30),
            Start.AddMinutes(2), bars.ToDictionary(c => c.OpenTimeUtc), nextBarOpen: true);

        Assert.Equal("TargetTouchedBeforeModeledEntry", baseline[0].Reason);
        Assert.Equal(Start, boundary[0].EntryUtc);
        Assert.Equal(Start.AddMinutes(1), boundary[0].EntryEvidenceCloseUtc);
        Assert.Equal(101m, boundary[0].EntryPrice);
        Assert.Equal("BothLevelsSameMinuteOrderUnknown", boundary[0].Reason);
        Assert.Null(boundary[0].GrossR);
        Assert.Equal(baseline[1], boundary[1]);
    }

    [Fact]
    public void BoundaryOpenNeedsTheExactClosedSlotAndCannotTradeAtOrBeyondTheCutoff()
    {
        var bar = Bar(0, 100, 95, 110);
        NasdaqResearchSimulationOutcome At(DateTimeOffset cutoff, DateTimeOffset end, params Candle[] bars) =>
            Assert.Single(NasdaqResearchTradeSimulation.EvaluateLane([Setup()], Start, end, cutoff,
                bars.ToDictionary(c => c.OpenTimeUtc), nextBarOpen: true));
        var end = Start.AddMinutes(1);
        Assert.Equal("EntryMinuteUnavailable", At(Start, end, bar).Reason);
        Assert.Equal("EntryMinuteUnavailable", At(end, end, Bar(1, 100, 95, 111)).Reason);
        Assert.Equal("SetupOutsideVisibleEntryWindow", At(end, Start, bar).Reason);
        Assert.Equal("ModeledOpenOutsideBracket", At(end, end, Bar(0, 110, 97, 115)).Reason);

        var resolved = At(end, end, bar);
        Assert.Equal(NasdaqResearchTradeStatus.TakeProfit, resolved.Status);
        Assert.Equal(1m, resolved.GrossR);
        Assert.Equal(resolved, At(end, end, bar, Bar(1, 90, 1, 999)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RequiredFvgPreservesTheFrozenSessionReservation(bool nextBarOpen)
    {
        var bars = new[] { Bar(0, 100, 95, 105), Bar(1, 100, 97, 111), Bar(2, 100, 97, 111) }
            .ToDictionary(candle => candle.OpenTimeUtc);
        var setups = new[] { Setup(), Setup("later", 1) };
        NasdaqResearchSimulationOutcome[] Run(IReadOnlySet<string> confirmed) =>
            NasdaqResearchTradeSimulation.EvaluateLane(setups, Start, Start.AddMinutes(30),
                Start.AddMinutes(3), bars, nextBarOpen, confirmed);

        var failed = Run(new HashSet<string> { "later" });
        Assert.Equal("RequiredContinuationFvgUnavailableAtRealignment", failed[0].Reason);
        Assert.Null(failed[0].EntryUtc);
        Assert.Equal("SessionSlotReservedByEarlierSetup", failed[1].Reason);
        var eligible = Run(new HashSet<string> { "event", "later" });
        Assert.NotNull(eligible[0].EntryUtc);
        Assert.Null(eligible[1].EntryUtc);
    }

    [Fact]
    public void ContinuationGateUsesOnlyStrictlyEarlierLiveZonesOnTheTriggerBranch()
    {
        var at = Start.AddMinutes(5);
        NasdaqDownstreamZone Zone(string id, int finalBarMinute)
        {
            var formation = new M5FvgFormation(id, M5FvgProfile.GeometryOnly, M5FvgDirection.Bullish,
                Bar(finalBarMinute - 2, 100, 95, 103), Bar(finalBarMinute - 1, 103, 97, 106),
                Bar(finalBarMinute, 107, 105, 110), 103, 105, false, "synthetic");
            return new(formation, formation.FormationUtc, null, null, null, "BeforeRealignment",
                "NotInvalidatedWithinObservableEvidence");
        }
        var observed = Zone("observed", 3);
        var sameClose = Zone("same", 4);
        var future = Zone("future", 5);
        var origin = Zone("origin", 2);
        var trigger = new NasdaqDownstreamTrigger("confirmation", "market", M5ConfirmationKind.IFVG, M5FvgDirection.Bullish,
            Start, Bar(-1, 100, 90, 110), "NotInvalidatedWithinObservableEvidence", "NotInvalidatedWithinObservableEvidence",
            null, null, origin, "ObservableBeforeRealignment", [observed, sameClose, future, origin], [future]);
        Assert.Equal(observed, Assert.Single(NasdaqResearchFvgConfirmation.EligibleZones(trigger, at)));
        Assert.Empty(NasdaqResearchFvgConfirmation.EligibleZones(trigger with
        {
            OptionalFvgs = [observed with { InversionUtc = at }, observed with { EvidenceLimitedAtUtc = at }, sameClose]
        }, at));
        Assert.Empty(NasdaqResearchFvgConfirmation.EligibleZones(trigger with { ValidityAtAssessment = "Invalidated" }, at));
        Assert.Equal(observed, Assert.Single(NasdaqResearchFvgConfirmation.EligibleZones(trigger with
        {
            OptionalFvgs = [observed with { InversionUtc = at.AddMinutes(1) }], LaterOptionalFvgs = []
        }, at)));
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

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExcursionSeparatesPreTerminalPathAndUnorderedTerminalRange(bool sell)
    {
        Candle Mirror(Candle candle) => sell
            ? new(Provider, Symbol, M1, candle.OpenTimeUtc, candle.CloseTimeUtc,
                200 - candle.Open, 200 - candle.Low, 200 - candle.High, 200 - candle.Close, null)
            : candle;
        var candidate = sell ? Setup() with { Direction = M5FvgDirection.Bearish, Stop = 110, Target = 90 } : Setup();
        var bars = new[] { Bar(0, 100, 96, 104), Bar(1, 100, 96, 106), Bar(2, 103, 91, 117) }.Select(Mirror).ToArray();
        var result = Assert.Single(Run([candidate], 3, bars));
        var excursion = NasdaqResearchTradeDiagnostics.MeasureExcursion(result, Start.AddMinutes(3),
            bars.ToDictionary(c => c.OpenTimeUtc));
        Assert.Equal(new NasdaqResearchPriceExcursion(6, 17, 4, 9, Start.AddMinutes(3), "TerminalRangeUpperBound"), excursion);
        var future = bars.Append(Mirror(Bar(3, 100, 5, 195))).ToDictionary(c => c.OpenTimeUtc);
        Assert.Equal(excursion, NasdaqResearchTradeDiagnostics.MeasureExcursion(result, Start.AddMinutes(3), future));
    }

    [Fact]
    public void DiagnosticsKeepOpeningGapAndMissingSourceSeparateFromStrategyLoss()
    {
        var bars = new[] { Bar(0, 100, 96, 104), Bar(1, 100, 97, 106), Bar(2, 87, 80, 117) };
        var gapStop = Assert.Single(Run([Setup()], 3, bars));
        var excursion = NasdaqResearchTradeDiagnostics.MeasureExcursion(gapStop, Start.AddMinutes(3),
            bars.ToDictionary(c => c.OpenTimeUtc));
        Assert.Equal(new NasdaqResearchPriceExcursion(6, 6, 13, 13, Start.AddMinutes(2), "ThroughTerminalOpen"), excursion);
        Assert.Equal((FailureClassification.Inconclusive, "SimulatedStop_CanonicalRuleComplianceNotEvaluated"),
            NasdaqResearchTradeDiagnostics.Attribute(gapStop));

        var missing = Assert.Single(Run([Setup()], 4, bars[..2]));
        var missingExcursion = NasdaqResearchTradeDiagnostics.MeasureExcursion(missing, Start.AddMinutes(4),
            bars[..2].ToDictionary(c => c.OpenTimeUtc));
        Assert.Equal(new NasdaqResearchPriceExcursion(6, 6, 3, 3, Start.AddMinutes(2), "ContiguousPrefixBeforeMissingM1"),
            missingExcursion);
        Assert.Equal((FailureClassification.Inconclusive, "MarketDataCoverageLimited"),
            NasdaqResearchTradeDiagnostics.Attribute(missing));
    }

    private static NasdaqResearchSimulationOutcome[] Run(NasdaqResearchSimulationOutcome[] setups, int cutoff, params Candle[] candles) =>
        NasdaqResearchTradeSimulation.EvaluateLane(setups, Start, Start.AddMinutes(30), Start.AddMinutes(cutoff),
            candles.ToDictionary(candle => candle.OpenTimeUtc));

    private static NasdaqResearchSimulationOutcome Setup(string id = "event", int minute = 0) =>
        new(id, Start.AddMinutes(minute), M5FvgDirection.Bullish, 4, 90, 110, NasdaqResearchTradeStatus.Rejected, "initial");

    private static Candle Bar(int minute, decimal open, decimal low, decimal high) =>
        new(Provider, Symbol, M1, Start.AddMinutes(minute), Start.AddMinutes(minute + 1), open, high, low, open, null);
}
