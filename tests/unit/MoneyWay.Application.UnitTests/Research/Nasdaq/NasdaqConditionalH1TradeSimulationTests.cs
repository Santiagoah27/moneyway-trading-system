using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqConditionalH1TradeSimulationTests
{
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);
    private static readonly DateTimeOffset Start = new(2026, 10, 13, 13, 30, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(95, 112, NasdaqResearchTradeStatus.TakeProfit, 1)]
    [InlineData(88, 105, NasdaqResearchTradeStatus.StopLoss, -1)]
    public void EligibleSyntheticBranchEntersAndSettlesOnClosedEvidence(int low, int high, NasdaqResearchTradeStatus status, int grossR)
    {
        var result = Run([new("first", null)], Minutes().Select(bar => bar.OpenTimeUtc == At(2) ? Bar(M1, 2, low, high) : bar));
        var outcome = Assert.Single(result.Outcomes);
        Assert.Equal(Start, result.ReservedAtUtc);
        Assert.Equal(At(1), outcome.EntryUtc);
        Assert.Equal(At(2), outcome.EntryEvidenceCloseUtc);
        Assert.Equal(At(3), outcome.ExitEvidenceCloseUtc);
        Assert.Equal(status, outcome.Status);
        Assert.Equal((decimal)grossR, outcome.GrossR);
        Assert.Equal("pivot", outcome.StopPivotId);
        Assert.Equal(["target"], outcome.TargetReferenceIds);
    }

    [Theory]
    [InlineData("StructuralSlUnavailable")]
    [InlineData("SessionLifecycleUnresolved")]
    [InlineData("UnresolvedTakeTriggerOrder")]
    [InlineData("RequiredH1InventoryUnavailable_NoQuoteClosureWaiver")]
    public void UpstreamBlockersPreventReservation(string blocker)
    {
        var result = Run([new("first", blocker)]);
        Assert.Empty(result.Outcomes);
        Assert.Null(result.ReservedAtUtc);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(99)]
    [InlineData(100)]
    public void MissingOrInvalidTargetCannotReserve(int? target)
    {
        var result = Run([new("first", null)], geometry: new() { ["first"] = Geometry(0, target) });
        var rejected = Assert.Single(result.Outcomes);
        Assert.Equal("SessionTargetUnavailableOrInvalid", rejected.Reason);
        Assert.Null(rejected.EntryUtc);
        Assert.Null(result.ReservedAtUtc);
    }

    [Fact]
    public void InvalidatedStopCannotReachEntryOrBeReplacedByFutureStructure()
    {
        var structure = Structural().Select(bar => bar.OpenTimeUtc == At(0) ? Bar(M5, 0, 88, 105, close: 89) : bar);
        var result = Run([new("first", null), new("later", null)], m5: structure, geometry: new()
        {
            ["first"] = Geometry(4),
            ["later"] = Geometry(6)
        });
        Assert.Equal("SelectedProtectiveStopInvalidated", result.Outcomes[0].Reason);
        Assert.Equal("ActiveProtectiveStopUnavailable", result.Outcomes[1].Reason);
        Assert.All(result.Outcomes, outcome => Assert.Null(outcome.EntryUtc));
        Assert.Equal(At(4), result.ReservedAtUtc);
    }

    [Theory]
    [InlineData(false, false, "SessionSlotReservedByEarlierSetup")]
    [InlineData(false, true, "SessionSlotReservedByEarlierSetup")]
    [InlineData(true, false, "SimultaneousSetupCandidates")]
    public void UsesEarliestEligibleIdentityAndNeverReenters(bool tied, bool rejectFirst, string laterReason)
    {
        var rows = Minutes().Select(bar => bar.OpenTimeUtc == At(rejectFirst ? 0 : 1)
            ? Bar(M1, rejectFirst ? 0 : 1, 95, 112) : bar);
        var source = new Dictionary<string, NasdaqDownstreamGeometry>
        {
            ["first"] = Geometry(0),
            ["later"] = Geometry(tied ? 0 : 3)
        };
        NasdaqConditionalTradeBranch[] branches = [new("later", null), new("first", null), new("first", null)];
        var result = Run(branches, rows, source);
        Assert.Equal(2, result.Outcomes[0].SupportingPathCount);
        Assert.Equal(laterReason, result.Outcomes[1].Reason);
        Assert.Equal(tied || rejectFirst ? 0 : 1, result.Outcomes.Count(outcome => outcome.EntryUtc is not null));
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(Run(branches.Reverse().ToArray(), rows, source)));
    }

    [Fact]
    public void SignalAndEntryWaitForTheirOwnCloses()
    {
        Assert.Empty(Run([new("first", null)], cutoff: -1).Outcomes);
        Assert.Equal("EntryMinuteUnavailable", Assert.Single(Run([new("first", null)], cutoff: 1).Outcomes).Reason);
        Assert.Equal(At(2), Assert.Single(Run([new("first", null)], cutoff: 2).Outcomes).EntryEvidenceCloseUtc);
        var excluded = Run([new("first", null)], end: 1);
        Assert.Equal("DelayedOpenOutsideEntryWindow", Assert.Single(excluded.Outcomes).Reason);
    }

    [Theory]
    [InlineData("BothLevelsSameMinuteOrderUnknown", NasdaqResearchTradeStatus.Unresolved)]
    [InlineData("MissingPostEntryMinute", NasdaqResearchTradeStatus.Incomplete)]
    [InlineData("NoExitBeforeDatasetCutoff", NasdaqResearchTradeStatus.Incomplete)]
    public void KeepsUnresolvedAndIncompleteAfterEntry(string reason, NasdaqResearchTradeStatus status)
    {
        var rows = reason switch
        {
            "BothLevelsSameMinuteOrderUnknown" => Minutes().Select(bar => bar.OpenTimeUtc == At(2) ? Bar(M1, 2, 88, 112) : bar),
            "MissingPostEntryMinute" => Minutes().Where(bar => bar.OpenTimeUtc != At(2)),
            _ => Minutes()
        };
        var outcome = Assert.Single(Run([new("first", null)], rows).Outcomes);
        Assert.Equal(At(1), outcome.EntryUtc);
        Assert.Equal(reason, outcome.Reason);
        Assert.Equal(status, outcome.Status);
        Assert.Null(outcome.GrossR);
        Assert.Null(outcome.ExitPrice);
    }

    [Fact]
    public void EntryWindowEndDoesNotLiquidate()
    {
        var rows = Minutes().Select(bar => bar.OpenTimeUtc == At(4) ? Bar(M1, 4, 95, 112) : bar);
        var outcome = Assert.Single(Run([new("first", null)], rows, end: 3).Outcomes);
        Assert.Equal(At(5), outcome.ExitEvidenceCloseUtc);
        Assert.Equal(NasdaqResearchTradeStatus.TakeProfit, outcome.Status);
    }

    private static NasdaqConditionalTradeSimulationResult Run(NasdaqConditionalTradeBranch[] branches,
        IEnumerable<Candle>? minutes = null, Dictionary<string, NasdaqDownstreamGeometry>? geometry = null,
        IEnumerable<Candle>? m5 = null, int end = 8, int cutoff = 8) =>
        NasdaqConditionalH1TradeSimulation.Evaluate(branches, geometry ?? new() { ["first"] = Geometry(0) },
            new(Provider, Symbol, M1, minutes ?? Minutes()), new(Provider, Symbol, M5, m5 ?? Structural()),
            Start, At(end), At(cutoff));

    private static NasdaqDownstreamGeometry Geometry(int signal, decimal? target = 110m)
    {
        var close = new M1RealignmentCloseReference(Bar(M1, signal - 1));
        var profile = NasdaqConditionalH1TradeSimulation.StopProfile;
        var pivot = new M5StructuralPivot("pivot", M5StructuralPivotKind.Low, 90m, At(-15), At(-10), At(-5), profile.Id, false);
        var future = pivot with { Id = "future", Price = 97m, ExtremeOpenUtc = At(5), ExtremeCloseUtc = At(10), ConfirmedAtUtc = At(15) };
        var selected = new M5StructuralClassification(pivot, [], M5StructuralRelation.HigherLow);
        var later = new M5StructuralClassification(future, [], M5StructuralRelation.HigherLow);
        var stop = new M5StructuralStopObservation(M5FvgDirection.Bullish, close, profile, "synthetic", 3,
            At(-15), [], [selected, later], [selected], selected, true, 10m,
            M5StructuralStopOutcome.StructuralReferenceIdentified, "Synthetic");
        return new([stop], [new(close, stop.Direction, new(StructuralTargetPolicy.NearestAuditedSessionExtreme, null),
            "synthetic", [], [], target is null ? [] : ["target"], target, target - 100m,
            target is null ? StructuralTargetOutcome.ReferencesUnavailable : StructuralTargetOutcome.TargetIdentified, "Synthetic")]);
    }

    private static IEnumerable<Candle> Minutes() => Enumerable.Range(-2, 10).Select(i => Bar(M1, i));
    private static IEnumerable<Candle> Structural() => Enumerable.Range(-3, 6)
        .Select(i => Bar(M5, 5 * i, low: i == -3 ? 90 : 95));
    private static Candle Bar(Timeframe timeframe, int minute, decimal low = 95, decimal high = 105, decimal close = 100) =>
        new(Provider, Symbol, timeframe, At(minute), At(minute + timeframe.Amount), 100, high, low, close, null);
    private static DateTimeOffset At(int minute) => Start.AddMinutes(minute);
}
