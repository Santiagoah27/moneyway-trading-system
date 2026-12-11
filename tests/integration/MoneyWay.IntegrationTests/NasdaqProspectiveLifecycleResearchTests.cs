using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqProspectiveLifecycleResearchTests
{
    private const int Offset = 10_800;
    private static readonly DateOnly Date = new(2026, 10, 21);
    private static readonly Timeframe Hour = NasdaqEvidenceCoverage.Timeframes["H1"];
    private static readonly Timeframe Five = NasdaqEvidenceCoverage.Timeframes["M5"];
    private static readonly Timeframe One = NasdaqEvidenceCoverage.Timeframes["M1"];
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly DateTimeOffset Preparation = new(2026, 10, 21, 13, 0, 0, TimeSpan.Zero);
    private static DateTimeOffset At(int minute) => Preparation.AddMinutes(minute);

    [Fact]
    public void BothFrozenPoliciesObserveTheSameReceiptBoundBracketAndNativeEvents()
    {
        var at = At(51).AddSeconds(3);
        var result = Observe(at);
        Assert.Equal("ResearchDecisionEvaluated", result.Status);
        Assert.Equal(at, result.AsOfUtc);
        Assert.Equal("ConditionalResearchOnly", result.DecisionScope);
        Assert.False(result.QualifiedProspectiveDecision);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
        Assert.Equal(["2.0.0", "3.0.0"], result.Lanes.Select(lane => lane.Version));
        Assert.Equal(result.Lanes[0].NominalProjection!.SequenceId, result.Lanes[1].NominalProjection!.SequenceId);
        Assert.Equal(JsonSerializer.Serialize(result.Lanes[0].Steps), JsonSerializer.Serialize(result.Lanes[1].Steps));
        Assert.All(result.Lanes, lane =>
        {
            Assert.Equal(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, lane.NominalProjection!.State);
            Assert.Equal(new(0, 0m, TimeSpan.Zero, TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(11)), lane.NominalTiming);
            var realignment = Assert.Single(lane.Steps, step => step.NominalTransition.Reason == "FirstEligibleRealignmentObserved");
            Assert.Equal(At(51), realignment.NominalTransition.AtUtc);
            Assert.Equal(At(51).AddSeconds(1), realignment.Evidence.DiscoveryHostUtcCandidate);
            Assert.Equal(At(51).AddSeconds(2), realignment.PrefixAvailableByUtc);
            Assert.Equal(At(50).ToUnixTimeSeconds() + Offset, realignment.NominalTransition.NativeOpen);
            var bracket = lane.Bracket!;
            Assert.True(bracket.StructurallyEligible, bracket.Blocker);
            Assert.Equal(at, bracket.AsOfUtc);
            Assert.Equal(realignment.PrefixAvailableByUtc, bracket.SignalAvailableByUtc);
            Assert.Equal(At(51), bracket.NominalGeometry!.AsOfUtc);
            Assert.Equal(94m, bracket.NominalGeometry.StopLoss!.Selected!.Price);
            Assert.Equal(NasdaqBracketTargetAgreement.ExactMatch, bracket.NominalGeometry.TargetAgreement);
            Assert.Equal(120m, bracket.NominalGeometry.TakeProfit!.TargetPrice);
        });
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(Observe(at)));
    }

    [Fact]
    public void LateRecoveredEvidenceCannotBackdateProgressOrResolveOrder()
    {
        var before = At(50).AddSeconds(3);
        var recovery = At(49).AddSeconds(30);
        var previous = At(47).AddSeconds(3);
        var incomplete = Observe(previous, delayedSupport: recovery);
        Assert.All(incomplete.Lanes, lane => Assert.Equal(NasdaqConditionalLifecycleState.InsufficientEvidence, lane.NominalProjection!.State));
        Assert.DoesNotContain(incomplete.Evidence, item => item.Candle is { Timeframe: "M1" } && item.Candle.NominalClose == At(41));
        var recovered = Observe(before, delayedSupport: recovery);
        var support = Assert.Single(recovered.Evidence, item => item.Candle is { Timeframe: "M1" } && item.Candle.NominalClose == At(41));
        Assert.Equal(recovery, support.DiscoveryHostUtcCandidate);
        Assert.All(recovered.Lanes, lane =>
        {
            var pullback = Assert.Single(lane.Steps, item => item.NominalTransition.Reason == "PullbackObserved");
            Assert.Equal(recovery.AddSeconds(1), pullback.PrefixAvailableByUtc);
            Assert.False(lane.Bracket!.StructurallyEligible);
        });
        var delayed = Observe(At(52).AddSeconds(3), delayedSupport: At(51).AddSeconds(5));
        Assert.All(delayed.Lanes, lane =>
        {
            Assert.Equal("TrackedTransitionOrderAmbiguous/FirstEligibleRealignmentObserved", lane.Blocker);
            Assert.Null(lane.NominalProjection);
            Assert.Null(lane.Bracket);
            Assert.DoesNotContain(lane.Steps, item => item.NominalTransition.Reason == "FirstEligibleRealignmentObserved");
        });
    }

    [Fact]
    public void MissingH1AbstainsAndLaterCandlesCannotChangeAnEarlierReceiptCut()
    {
        var at = At(51).AddSeconds(3);
        var missing = Observe(at, missingH1: true);
        Assert.Equal("Abstained", missing.Status);
        Assert.All(missing.Lanes, lane =>
        {
            Assert.Equal("RequiredH1InventoryUnavailable_NoQuoteClosureWaiver", lane.Blocker);
            Assert.Empty(lane.Steps);
        });
        Assert.Equal(JsonSerializer.Serialize(Observe(at)), JsonSerializer.Serialize(Observe(at, futureTargetReach: true)));
        var cancelled = Observe(At(53).AddSeconds(3), futureTargetReach: true);
        Assert.All(cancelled.Lanes, lane =>
        {
            Assert.Equal(NasdaqConditionalLifecycleState.Invalidated, lane.NominalProjection!.State);
            Assert.False(lane.Bracket!.StructurallyEligible);
        });
    }

    [Fact]
    public void RevisionsKeepTheInitiatingLineageAndUseTheirOwnReceiptCut()
    {
        var result = Observe(At(52).AddSeconds(3), extensions: true);
        var v2 = result.Lanes[0];
        var v3 = result.Lanes[1];
        Assert.Equal("UnresolvedSameSideAnchorReplacement", v2.Blocker);
        Assert.Equal(v2.NominalProjection!.SequenceId, v3.NominalProjection!.SequenceId);
        Assert.Equal(v2.NominalProjection.ActiveTarget!.Price, v3.NominalProjection.ActiveTarget!.Price);
        Assert.Equal(2, v3.NominalTiming!.AnchorRevisions);
        Assert.Equal(2m, v3.NominalTiming.DirectionalDisplacement);
        Assert.Equal(TimeSpan.FromMinutes(10), v3.NominalTiming.InitialTakeToFinalAnchor);
        Assert.Equal(TimeSpan.FromMinutes(5), v3.NominalTiming.FinalAnchorToM5Confirmation);
        var revisions = v3.Steps.Where(step => step.NominalTransition.Reason == "CompatibleSweepAnchorRevised").ToArray();
        Assert.Equal(new[] { At(40).AddSeconds(1), At(45).AddSeconds(1) },
            revisions.Select(step => step.Evidence.DiscoveryHostUtcCandidate));
        Assert.Equal(new[] { At(40).AddSeconds(2), At(45).AddSeconds(2) }, revisions.Select(step => step.PrefixAvailableByUtc));
        Assert.Equal(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, v3.NominalProjection.State);
    }

    [Fact]
    public void ConditionalInventoryReusesLifecycleAndBracketWithOnlyTheActualH1Candles()
    {
        var cut = At(51).AddSeconds(3);
        var conditional = Observe(cut, omitAsiaOpening: true, useConditionalClosure: true);
        Assert.Equal(NasdaqConditionalProviderClosure.CandidateId, conditional.CompositionId);
        Assert.False(conditional.QualifiedProspectiveDecision);
        Assert.False(conditional.CanonicalAdmissionPermitted);
        Assert.DoesNotContain(conditional.Evidence, row => row.Candle is { Timeframe: "H1" } &&
            row.Candle.NativeOpen.Raw == Preparation.AddHours(-15).ToUnixTimeSeconds() + 7200);
        Assert.All(conditional.Lanes, lane =>
        {
            Assert.Equal(NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation, lane.NominalProjection!.State);
            Assert.True(lane.Bracket!.StructurallyEligible, lane.Bracket.Blocker);
            Assert.Equal(NasdaqBracketTargetAgreement.ExactMatch, lane.Bracket.NominalGeometry!.TargetAgreement);
            Assert.Equal(120m, lane.Bracket.NominalGeometry.TakeProfit!.TargetPrice);
        });
        var control = Observe(cut, omitAsiaOpening: true);
        Assert.All(control.Lanes, lane => Assert.Equal("RequiredH1InventoryUnavailable_NoQuoteClosureWaiver", lane.Blocker));
    }

    [Fact]
    public void ConditionalReceiptSimulationReplaysOneTradeAndRejectsLateSignalDiscovery()
    {
        NasdaqConditionalReceiptSimulationLane[]? lanes = null;
        Observe(At(53).AddSeconds(3), futureTargetReach: true, omitAsiaOpening: true, useConditionalClosure: true,
            simulation: value => lanes = value);
        Assert.NotNull(lanes);
        Assert.All(lanes, lane =>
        {
            Assert.Equal(At(51), lane.Simulation!.ReservedAtUtc);
            var outcome = lane.Simulation.Outcome!;
            Assert.Equal(At(52), outcome.EntryUtc);
            Assert.Equal(105m, outcome.EntryPrice);
            Assert.Equal(NasdaqResearchTradeStatus.TakeProfit, outcome.Status);
            Assert.Equal(15m / 11m, outcome.GrossR);
            Assert.Equal(At(53).AddSeconds(2), lane.OutcomeObservedByHostUtcCandidate);
            Assert.False(lane.Simulation.ProspectiveExecutionEligible);
        });
        var serialized = JsonSerializer.Serialize(lanes);
        Observe(At(53).AddSeconds(3), futureTargetReach: true, omitAsiaOpening: true, useConditionalClosure: true,
            simulation: value => Assert.Equal(serialized, JsonSerializer.Serialize(value)));
        Observe(At(53).AddSeconds(3), futureTargetReach: true, omitAsiaOpening: true, useConditionalClosure: true,
            delayedSignal: At(52).AddSeconds(1), simulation: value => Assert.All(value, lane =>
            {
                Assert.Null(lane.Simulation!.Outcome!.EntryUtc);
                Assert.Equal("SignalReceiptNotObservableBeforeModeledEntry", lane.Simulation.Outcome.Reason);
            }));
        Observe(At(53).AddSeconds(3), futureTargetReach: true, omitAsiaOpening: true, useConditionalClosure: true,
            delayedSupport: At(54), simulation: value => Assert.All(value, lane => Assert.Null(lane.Simulation)));
        Observe(At(52).AddSeconds(3), futureTargetReach: true, omitAsiaOpening: true, useConditionalClosure: true,
            simulation: value => Assert.All(value, lane =>
                Assert.Equal("EntryMinuteUnavailable", lane.Simulation!.Outcome!.Reason)));
    }

    [Fact]
    public void DemoCarriesOpenPositionsThroughTakeProfitAndStopLoss()
    {
        foreach (var stop in new[] { false, true })
        {
            var current = new Dictionary<string, NasdaqConditionalReceiptSimulationLane>();
            Observe(At(53).AddSeconds(3), omitAsiaOpening: true, useConditionalClosure: true,
                simulation: lanes =>
                {
                    Assert.All(lanes, lane =>
                    {
                        Assert.Equal(At(52), lane.Simulation!.Outcome!.EntryUtc);
                        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, lane.Simulation.Outcome.Status);
                        current.Add(lane.Lifecycle.CandidateId, lane);
                    });
                });
            var status = stop ? NasdaqResearchTradeStatus.StopLoss : NasdaqResearchTradeStatus.TakeProfit;
            Observe(At(55).AddSeconds(3), omitAsiaOpening: true, useConditionalClosure: true, targetMinute: 54,
                stopOutcome: stop, previous: current, simulation: lanes => Assert.All(lanes, lane =>
                {
                    var outcome = lane.Simulation!.Outcome!;
                    Assert.Equal(At(52), outcome.EntryUtc);
                    Assert.Equal(status, outcome.Status);
                    Assert.Equal(At(55), outcome.ExitEvidenceCloseUtc);
                    Assert.Equal(stop ? -1m : 15m / 11m, outcome.GrossR);
                    current[lane.Lifecycle.CandidateId] = lane;
                }));
            Observe(At(56).AddSeconds(3), omitAsiaOpening: true, useConditionalClosure: true,
                targetMinute: 54, stopOutcome: stop, previous: current, simulation: lanes => Assert.All(lanes, lane =>
                    Assert.Equal(current[lane.Lifecycle.CandidateId].Simulation, lane.Simulation)));
        }
    }

    internal static NasdaqProspectiveLifecycleReport Observe(DateTimeOffset at,
        DateTimeOffset? delayedSupport = null, bool missingH1 = false, bool futureTargetReach = false, bool extensions = false, bool sell = false,
        bool omitAsiaOpening = false, bool useConditionalClosure = false,
        Action<NasdaqConditionalReceiptSimulationLane[]>? simulation = null, DateTimeOffset? delayedSignal = null,
        IReadOnlyDictionary<string, NasdaqConditionalReceiptSimulationLane>? previous = null, int? targetMinute = null,
        bool stopOutcome = false)
    {
        var london = Preparation.AddHours(-6);
        var flat = new Prices(105, 106, 104, 105);
        var rows = Enumerable.Range(0, 420).ToDictionary(index => london.AddMinutes(index), _ => flat);
        rows[london.AddHours(5)] = new(101, 120, 92, 101);
        Block(10, new(105, 107, 102, 104));
        Block(15, new(104, 105, 95, 98));
        Block(20, new(98, 100, 96, 98));
        Block(25, new(98, 106, 96, 98));
        Block(30, new(98, 100, 89, 97));
        Block(35, new(97, 106, 96, 104));
        rows[At(40)] = new(104, 105, 94, 102);
        for (var minute = 41; minute < 50; minute++)
            rows[At(minute)] = new(102, 102, 102, 102);
        rows[At(50)] = new(102, 108, 102, 108);
        if (extensions)
        {
            rows[At(20)] = new(98, 102, 96, 98);
            Block(35, new(97, 100, 88, 98));
            Block(40, new(98, 100, 87, 98));
            Block(45, new(98, 107, 97, 104));
            rows[At(50)] = new(104, 105, 101, 102);
            rows[At(51)] = new(102, 107, 102, 106);
        }
        if (targetMinute is { } exitMinute)
            rows[At(exitMinute)] = stopOutcome ? new(105, 106, 94, 105) : new(105, 120, 104, 105);
        if (futureTargetReach) rows[At(52)] = new(105, 120, 104, 105);
        var minutes = rows.OrderBy(row => row.Key).Select(row => CandleAt(One, row.Key, Mirror(row.Value))).ToArray();
        var hours = Enumerable.Range(0, missingH1 ? 8 : 9).Where(index => !omitAsiaOpening || index != 0)
            .Select(index => CandleAt(Hour, london.AddHours(index - 9),
                Mirror(index == (omitAsiaOpening ? 1 : 0) ? new(105, 130, 90, 105) : flat)))
            .Concat(minutes.Take(360).Chunk(60).Select(chunk => Aggregate(Hour, chunk)));
        var prefix = new List<NasdaqProspectiveDecisionCandle>();
        var discoveries = new Dictionary<long, Mt5LocalReceiptLabel>();
        var offset = useConditionalClosure ? 7200 : Offset;
        var series = new[] { Admit("H1", Hour, hours),
            Admit("M5", Five, minutes.Chunk(5).Select(chunk => Aggregate(Five, chunk))), Admit("M1", One, minutes) };
        var effective = useConditionalClosure ? Preparation.AddSeconds(2) : Preparation;
        var start = Preparation.AddHours(-15);
        var closure = useConditionalClosure ? NasdaqConditionalProviderClosure.Declare(new(
            NasdaqConditionalProviderClosure.CandidateId, Date, offset, start.ToUnixTimeSeconds() + offset,
            start.AddHours(1).ToUnixTimeSeconds() + offset, new("fixture", new string('c', 64))), Date) : null;
        var admission = closure is null ? null :
            NasdaqConditionalProviderClosure.Inventory(closure, series[0], Date, effective, Preparation, new HashSet<DateTimeOffset>());
        simulation?.Invoke(NasdaqConditionalReceiptSimulation.Simulate(Date, at, effective, Preparation.AddHours(3.5),
            admission!, series, prefix, discoveries, previous));
        return NasdaqProspectiveLifecycleResearch.Evaluate(at, Date, effective, new string('a', 64),
            offset, 500, series, prefix, discoveries, admission);

        Prices Mirror(Prices prices) =>
            sell ? new(200 - prices.Open, 200 - prices.Low, 200 - prices.High, 200 - prices.Close) : prices;

        CandleSeries Admit(string name, Timeframe frame, IEnumerable<Candle> candles)
        {
            var admitted = new List<Candle>();
            foreach (var candle in candles)
            {
                var discovery = name == "H1" ? Preparation : name == "M1" && candle.CloseTimeUtc == At(41)
                    ? delayedSupport ?? candle.CloseTimeUtc.AddSeconds(1) : name == "M1" && candle.CloseTimeUtc == At(51)
                    ? delayedSignal ?? candle.CloseTimeUtc.AddSeconds(1) : candle.CloseTimeUtc.AddSeconds(1);
                var availableBy = discovery.AddSeconds(1);
                if (availableBy > at) continue;
                admitted.Add(candle);
                var sequence = (long)prefix.Count + 1;
                var sha = sequence.ToString("x64");
                discoveries.Add(sequence, new(sequence, sha, discovery));
                prefix.Add(new(name, new(candle.OpenTimeUtc.ToUnixTimeSeconds() + offset, "fixture"),
                    candle.CloseTimeUtc, candle.OpenTimeUtc.AddMilliseconds(-500), candle.CloseTimeUtc.AddMilliseconds(500),
                    availableBy, sequence, sha, new string('b', 64)));
            }
            return new(Provider, Symbol, frame, admitted);
        }

        void Block(int minute, Prices prices)
        {
            rows[At(minute)] = prices;
            for (var i = 1; i < 5; i++)
                rows[At(minute + i)] = new(prices.Close, prices.Close, prices.Close, prices.Close);
        }
    }

    private sealed record Prices(decimal Open, decimal High, decimal Low, decimal Close);

    private static Candle Aggregate(Timeframe frame, Candle[] bars) =>
        CandleAt(frame, bars[0].OpenTimeUtc, new(bars[0].Open, bars.Max(bar => bar.High), bars.Min(bar => bar.Low), bars[^1].Close));

    private static Candle CandleAt(Timeframe frame, DateTimeOffset open, Prices prices) =>
        new(Provider, Symbol, frame, open, open.AddMinutes(frame == Hour ? 60 : frame.Amount),
            prices.Open, prices.High, prices.Low, prices.Close, null);
}
