using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqProspectiveEntryFeasibilityTests
{
    private static readonly DateTimeOffset Signal = new(2026, 10, 21, 13, 51, 0, TimeSpan.Zero);
    private static readonly NasdaqProspectiveEntryCut Decision = new(Signal.AddSeconds(10), new(2, new string('a', 64)));
    private static readonly NasdaqProtectionSource Source =
        new(new("oanda-global-markets-mt5-demo"), new("US100"), "OANDA_Global-Demo-1");

    [Theory]
    [InlineData(false, 102, 101, 120)]
    [InlineData(true, 98, 99, 80)]
    public void AssessesRealReceiptBoundBracketsOnTheSameQualifiedQuote(bool sell, int price, int stopSide, int target)
    {
        var result = Observe(sell: sell);
        Assert.Equal("ConditionallyFeasible", result.Status);
        Assert.False(result.QualifiedEntryEligible);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
        Assert.Equal(Decision, result.Decision);
        Assert.Equal(Signal.AddSeconds(20), result.AsOfUtc);
        Assert.Equal(Signal.AddSeconds(18), result.Quote!.DiscoveryHostUtcCandidate);
        Assert.True(result.Quote.EarliestQuoteUtc > Decision.AsOfUtc);
        Assert.Equal(["2.0.0", "3.0.0"], result.Lanes.Select(lane => lane.Version));
        Assert.Equal(result.Lanes[0].Signal!.Evidence, result.Lanes[1].Signal!.Evidence);
        Assert.Equal(result.Lanes[0].RealignmentId, result.Lanes[1].RealignmentId);
        Assert.Equal(result.Lanes[0].Risk, result.Lanes[1].Risk);
        Assert.All(result.Lanes, lane =>
        {
            Assert.True(lane.StructurallyEligibleAtDecision);
            Assert.True(lane.StructurallyEligibleAtCut);
            Assert.Equal("ConditionallyFeasible", lane.Status);
            Assert.Equal(Signal.AddSeconds(1), lane.Signal!.Evidence.DiscoveryHostUtcCandidate);
            Assert.Equal((decimal)price, lane.Protection!.QuotedEntry);
            Assert.Equal((decimal)stopSide, lane.Protection.StopTriggerSide);
            Assert.Equal((decimal)target, lane.TargetPrice);
            Assert.Equal(0.01m, lane.Risk!.AdmissibleLots);
            Assert.Equal(0.16m, lane.Risk.ModeledRisk);
            Assert.Equal("StopOnlyCostsUnknown", lane.Risk.Status);
            Assert.True(lane.Risk.MarginCapApplied);
        });
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(Observe(sell: sell)));
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(Observe(sell: sell, futureTarget: true)));
    }

    [Theory]
    [InlineData("missing-quote", "DecisionQuoteUnavailable")]
    [InlineData("stale", "ExecutionValidityExpired")]
    [InlineData("late", "ExecutionQualificationNotYetObservable")]
    [InlineData("unqualified-quote", "CausalQualificationMissing")]
    [InlineData("same-quote", "PostDecisionQuoteObservationUnproven")]
    [InlineData("stop-distance", "MinimumStopDistanceNotMet")]
    [InlineData("missing-monetary", "QualifiedMonetarySpecificationUnavailable")]
    [InlineData("missing-risk", "ApplicableResearchRiskProfileUnavailable")]
    [InlineData("future-capacity", "DirectionalCapacityEvidenceUnavailable")]
    [InlineData("missing-margin", "MarginCapacityEvidenceUnavailable")]
    [InlineData("margin", "MinimumVolumeExceedsBudgetOrCapacity")]
    [InlineData("capacity", "MinimumVolumeExceedsBudgetOrCapacity")]
    [InlineData("budget", "MinimumVolumeExceedsBudgetOrCapacity")]
    public void MissingOrInapplicableEvidenceAndInfeasibleGeometryAbstain(string scenario, string reason)
    {
        var result = Observe(scenario);
        Assert.Equal("Abstained", result.Status);
        Assert.Equal(reason, result.Reason);
        Assert.All(result.Lanes, lane =>
        {
            Assert.True(lane.StructurallyEligibleAtDecision);
            Assert.True(lane.StructurallyEligibleAtCut);
            Assert.Equal(reason, lane.Reason);
            Assert.Null(lane.Risk?.AdmissibleLots);
        });
        if (scenario is "late" or "unqualified-quote")
        {
            Assert.Null(result.Quote);
            Assert.All(result.Lanes, lane => Assert.Null(lane.Protection));
        }
    }

    [Fact]
    public void TemporalFailureAndTargetCancellationCannotBeOverriddenByAQuote()
    {
        var unqualified = Observe("unqualified-clock");
        Assert.Equal("IndependentPointsNotObservableBeforePreparation", unqualified.Reason);
        Assert.Empty(unqualified.Lanes);
        Assert.Null(unqualified.Quote);
        var cancelled = Observe("cancelled", futureTarget: true);
        Assert.Equal("Abstained", cancelled.Status);
        Assert.All(cancelled.Lanes, lane =>
        {
            Assert.True(lane.StructurallyEligibleAtDecision);
            Assert.False(lane.StructurallyEligibleAtCut);
            Assert.Null(lane.Risk);
        });
    }

    private static NasdaqProspectiveFeasibilityResult Observe(string? scenario = null, bool sell = false, bool futureTarget = false)
    {
        var at = Signal.AddSeconds(scenario == "cancelled" ? 123 : 20);
        var cut = new NasdaqProspectiveEntryCut(at, new(3, new string('b', 64)));
        var first = NasdaqProspectiveLifecycleResearchTests.Observe(Decision.AsOfUtc, sell: sell, futureTargetReach: futureTarget);
        var last = NasdaqProspectiveLifecycleResearchTests.Observe(at, sell: sell, futureTargetReach: futureTarget);
        var input = NasdaqProspectiveEntryTests.Quote(at, scenario,
            sell ? 98 : scenario == "stop-distance" ? 94.5m : 101m,
            sell ? 99 : scenario == "stop-distance" ? 95.5m : 102m,
            monetary: scenario != "missing-monetary", tinyLots: true, offsetHours: 3, contractSize: scenario == "budget" ? "100" : "2");
        var q = input.Qualification!;
        var eventId = first.Lanes[0].NominalProjection!.Realignment!.Id;
        var quote = new NasdaqProspectiveQuoteBinding(eventId, new("evidence", q.EvidenceSha256), new("response", q.ResponseSha256),
            new("review", q.BasisSha256), q);
        var direction = sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish;
        var window = new NasdaqProtectionEvidenceWindow(Signal, Signal, at.AddMinutes(1), "fixture");
        var risk = new NasdaqProspectiveEntryRisk(new(Source, "fixture", "USD", direction, 1, 0.01m,
            scenario == "missing-margin" ? null : scenario == "margin" ? 0.005m : 0.01m, window),
            scenario == "capacity" ? 0.005m : 2m,
            scenario == "future-capacity" ? window with { AvailableAtUtc = at.AddSeconds(1) } : window);
        var request = new NasdaqProspectiveFeasibilityRequest(NasdaqProspectiveEntryFeasibility.Version, Decision,
            Signal.AddHours(-1), new("fixture", new string('d', 64)), scenario == "missing-quote" ? null : quote,
            scenario == "missing-risk" ? null : risk);
        var decision = Replay(Decision, first);
        if (scenario == "unqualified-clock")
            decision = decision with { Status = "Abstained", Reason = "IndependentPointsNotObservableBeforePreparation", DecisionConsumer = null };
        var reads = 0;
        var result = NasdaqProspectiveEntryFeasibility.Evaluate(request, cut, 0, decision, Replay(cut, last),
            (_, _) =>
            {
                reads++;
                return (scenario == "unqualified-quote" ? input with { Qualification = null } : input, "PinnedExecutionEvidenceLoaded");
            });
        Assert.Equal(scenario is "missing-quote" or "unqualified-clock" ? 0 : 1, reads);
        return result;
    }

    private static NasdaqCausalPreparationResult Replay(NasdaqProspectiveEntryCut cut, NasdaqProspectiveLifecycleReport lifecycle) =>
        new(lifecycle.Status, lifecycle.Reason, cut.AsOfUtc, 10800, 500, cut.AsOfUtc.AddMinutes(1), [], [], [], [])
        {
            DecisionConsumer = new(lifecycle.Status, lifecycle.Reason, cut.AsOfUtc, NasdaqProspectiveDecisionConsumer.Version,
                false, cut.Boundary, lifecycle.Evidence.Select(item => item.Candle).ToArray(), [])
            { LifecycleResearch = lifecycle }
        };
}
