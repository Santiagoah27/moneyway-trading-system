using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqSessionAttemptReservationV2Tests
{
    private static readonly DateTimeOffset Start = new(2026, 10, 1, 13, 30, 0, TimeSpan.Zero);
    private static readonly NasdaqProtectionSource Source = new(new("oanda-global-markets-mt5-demo"), new("US100"), "OANDA_Global-Demo-1");
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void MandatoryFvgRejectionLeavesTheSlotForTheNextEligibleSetup(bool sell, bool boundary)
    {
        var setups = new[] { Setup("second", 10, sell), Setup("first", 0, sell) };
        var report = Run(setups, sell: sell, boundary: boundary, confirmed: new HashSet<string> { "second" });

        Assert.Equal("first", Assert.Single(report.FrozenReservation.FirstCandidateIds));
        Assert.Equal("RequiredContinuationFvgUnavailableAtRealignment", report.FrozenOutcomes[0].Reason);
        Assert.Equal("SessionSlotReservedByEarlierSetup", report.FrozenOutcomes[1].Reason);
        Assert.All(report.FrozenOutcomes, outcome => Assert.Null(outcome.EntryUtc));
        Assert.Equal(2, report.AfterResearchRequirements.DetectedSetups);
        Assert.Equal(1, report.AfterResearchRequirements.RejectedBeforeReservation);
        Assert.Equal("second", report.AfterResearchRequirements.SimulatedEntryId);
        Assert.Equal(Start.AddMinutes(boundary ? 10 : 11), report.AfterResearchRequirements.ReservedAtUtc);
        Assert.True(report.AfterResearchRequirements.EarlierFrozenReservationWouldBlockEntry);
        Assert.Null(report.AfterExecutionFeasibility.SimulatedEntryId);
        Assert.Equal("QuoteOrSpecificationMissing", report.AfterExecutionFeasibility.Events[1].EligibilityReason);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InvalidatedStopAndInvalidOpenAreRejectedWithoutChangingStopSelection(bool sell)
    {
        var setups = new[] { Setup("stale", 0, sell), Setup("invalid-open", 1, sell), Setup("valid", 10, sell) };
        var bars = Minutes(sell).Select(candle => candle.OpenTimeUtc == Start.AddMinutes(1)
            ? Bar(M1, 1, 90, 89, 94, sell) : candle).ToArray();
        var report = Run(setups, sell: sell, minutes: bars, breached: true);
        var arm = report.AfterResearchRequirements;

        Assert.Equal("SelectedProtectiveStopInvalidated", arm.Events[0].Outcome.Reason);
        Assert.Equal("ModeledOpenOutsideBracket", arm.Events[1].Outcome.Reason);
        Assert.Equal(2, arm.RejectedBeforeReservation);
        Assert.Equal("valid", arm.SimulatedEntryId);
        Assert.Equal(Price(88, sell), arm.Events[2].Outcome.Stop);
        Assert.Equal("pivot-second", arm.Events[2].Outcome.StopPivotId);
        Assert.Equal("stale", Assert.Single(report.FrozenOutcomes, outcome => outcome.EntryUtc is not null).RealignmentId);
    }

    [Theory]
    [InlineData(95, 110, NasdaqResearchTradeStatus.TakeProfit)]
    [InlineData(90, 105, NasdaqResearchTradeStatus.StopLoss)]
    [InlineData(90, 110, NasdaqResearchTradeStatus.Unresolved)]
    [InlineData(95, 105, NasdaqResearchTradeStatus.Incomplete)]
    public void EnteredTradeKeepsTheSlotRegardlessOfOutcome(int low, int high, NasdaqResearchTradeStatus status)
    {
        var minutes = Minutes(false).Select(candle => candle.OpenTimeUtc == Start ? Bar(M1, 0, 100, low, high, false) : candle);
        var arm = Run([Setup("first", 0), Setup("second", 10)], minutes: minutes).AfterResearchRequirements;

        Assert.Equal(status, arm.Events[0].Outcome.Status);
        Assert.Equal("first", arm.SimulatedEntryId);
        Assert.Equal("second", Assert.Single(arm.SubsequentEligibleEventIds));
        Assert.Equal("SessionEntryAlreadyReserved", arm.Events[1].Outcome.Reason);
        Assert.Single(arm.Events, row => row.Outcome.EntryUtc is not null);
    }

    [Fact]
    public void StartIsInclusiveEndIsExclusiveAndEntryMinuteMustBeObservable()
    {
        var setups = new[] { Setup("before", -1), Setup("start", 0), Setup("end", 1), Setup("future", 2) };
        var boundary = Run(setups, end: 1, cutoff: 1).AfterResearchRequirements;
        Assert.Equal(3, boundary.DetectedSetups);
        Assert.Equal("start", boundary.SimulatedEntryId);
        Assert.Equal("SetupOutsideVisibleEntryWindow", boundary.Events[0].Outcome.Reason);
        Assert.Equal("SetupOutsideVisibleEntryWindow", boundary.Events[2].Outcome.Reason);

        var delayed = Run(setups, end: 1, cutoff: 1, boundary: false).AfterResearchRequirements;
        Assert.Equal("DelayedOpenOutsideEntryWindow", delayed.Events[1].Outcome.Reason);
        Assert.Null(delayed.SimulatedEntryId);
        var unavailable = Run(setups, cutoff: 0).AfterResearchRequirements;
        Assert.Equal("EntryMinuteUnavailable", unavailable.Events[1].Outcome.Reason);
        Assert.Null(unavailable.ReservedAtUtc);
    }

    [Fact]
    public void ACompetingEligibleTieAbstainsWithoutGivingPriorityToAnIdOrADeferredSetup()
    {
        var setups = new[] { Setup("z", 0), Setup("a", 0), Setup("later", 10) };
        var tied = Run(setups).AfterResearchRequirements;
        Assert.Null(tied.ReservedAtUtc);
        Assert.Equal(new[] { "a", "z" }, tied.AmbiguousCandidateIds);
        Assert.All(tied.Events.Take(2), row => Assert.Equal("SimultaneousEligibleEntries", row.Outcome.Reason));
        Assert.Equal("EarlierSimultaneousEligibleEntriesUnresolved", tied.Events[2].Outcome.Reason);

        var resolvedByGate = Run(setups, confirmed: new HashSet<string> { "z", "later" }).AfterResearchRequirements;
        Assert.Equal("z", resolvedByGate.SimulatedEntryId);
        Assert.Empty(resolvedByGate.AmbiguousCandidateIds);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExecutionArmRequiresContemporaneousFeasibilityAndNeverReplacesTheResearchArm(bool sell)
    {
        NasdaqReservationExecutionEvidence Evidence(int minute, int stops)
        {
            var at = Start.AddMinutes(minute);
            var window = new NasdaqProtectionEvidenceWindow(at, at, at.AddSeconds(1), "synthetic");
            return new(new(Source, Price(sell ? 100 : 99, sell), Price(sell ? 99 : 100, sell), window),
                new(Source, 1, 1, stops, window));
        }
        var setups = new[] { Setup("first", 0, sell), Setup("second", 10, sell) };
        var inputs = new Dictionary<string, NasdaqReservationExecutionEvidence>
        {
            ["first"] = Evidence(0, 10), ["second"] = Evidence(10, 11)
        };
        var report = Run(setups, sell: sell, evidence: inputs);

        Assert.Equal("first", report.AfterResearchRequirements.SimulatedEntryId);
        Assert.Equal("second", report.AfterExecutionFeasibility.SimulatedEntryId);
        Assert.Equal("MinimumStopDistanceNotMet", report.AfterExecutionFeasibility.Events[0].EligibilityReason);
        Assert.Equal(NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints,
            report.AfterExecutionFeasibility.Events[1].ExecutionFeasibility!.Status);
        inputs["second"] = Evidence(11, 0);
        var late = Run(setups, sell: sell, evidence: inputs).AfterExecutionFeasibility;
        Assert.Null(late.SimulatedEntryId);
        Assert.Equal("ExecutionEvidenceOutsideObservableValidity", late.Events[1].EligibilityReason);
    }

    [Fact]
    public void SeveralRejectionsKeepTheSessionUnreservedAndExcludeIncompleteSetupFromFrozenUniverse()
    {
        var report = Run([Setup("incomplete", 0) with { InFrozenSetupSet = false }, Setup("no-fvg", 10)],
            confirmed: new HashSet<string>());
        Assert.Equal("no-fvg", Assert.Single(report.FrozenOutcomes).RealignmentId);
        var arm = report.AfterResearchRequirements;
        Assert.Equal(2, arm.RejectedBeforeReservation);
        Assert.Equal(new[] { "ExistingSetupGeometryUnavailable", "RequiredContinuationFvgUnavailableAtRealignment" },
            arm.Events.Select(row => row.EligibilityReason));
        Assert.Null(arm.SimulatedEntryId);
    }

    [Fact]
    public void CorrelatedEvidenceSupportsOnlyItsOwnEventAndFutureSuffixDoesNotChangeEitherArm()
    {
        var first = Setup("first", 0);
        var future = Setup("future", 10);
        var inputs = new Dictionary<string, Mt5CorrelatedExecutionInput>
        {
            ["first"] = Mt5CorrelatedExecutionEvidenceTests.Fixture(Start)
        };
        var prefix = Run([first], cutoff: 2, correlated: inputs);
        inputs["future"] = Mt5CorrelatedExecutionEvidenceTests.Fixture(Start.AddMinutes(10));
        Assert.Equal(JsonSerializer.Serialize(prefix), JsonSerializer.Serialize(Run([first, future], cutoff: 2, correlated: inputs)));
        Assert.Equal("first", prefix.AfterExecutionFeasibility.SimulatedEntryId);

        inputs["first"] = inputs["future"];
        var delayed = Run([first, future], correlated: inputs);
        Assert.Equal("first", delayed.AfterResearchRequirements.SimulatedEntryId);
        Assert.Equal("future", delayed.AfterExecutionFeasibility.SimulatedEntryId);
        Assert.Equal("ExecutionQualificationNotYetObservable", delayed.AfterExecutionFeasibility.Events[0].EligibilityReason);
    }

    [Fact]
    public void ReplayIsDeterministicAndLaterBarsAndSignalsCannotAlterTheCut()
    {
        var setups = new[] { Setup("first", 0), Setup("future", 10) };
        var withSuffix = Run(setups, cutoff: 2);
        var prefix = Run([setups[0]], cutoff: 2, minutes: Minutes(false).Take(2));
        Assert.Equal(JsonSerializer.Serialize(prefix), JsonSerializer.Serialize(withSuffix));
        Assert.Equal(JsonSerializer.Serialize(withSuffix), JsonSerializer.Serialize(Run(setups.Reverse().ToArray(), cutoff: 2)));
        Assert.Equal("first", Run(setups).AfterResearchRequirements.SimulatedEntryId);
    }

    [Fact]
    public void PublicComparisonProjectsExistingLanesAndMatchesTheFrozenSimulatorExactly()
    {
        var first = Setup("first", 0);
        var m1 = new CandleSeries(Source.Provider, Source.Symbol, M1, [Bar(M1, -1, 100, 95, 105, false), .. Minutes(false)]);
        var m5 = StructuralMinutes(false, false);
        var signal = m1.Candles[0];
        var geometry = new NasdaqDownstreamGeometry(
            M5StructuralPivotProfile.Initial.Select(profile =>
            {
                var selected = new M5StructuralClassification(first.SelectedStop!, [], M5StructuralRelation.HigherLow);
                return new M5StructuralStopObservation(first.Outcome.Direction, new(signal), profile, "synthetic", 3,
                    Start.AddMinutes(-15), [], [selected], [selected], selected, true, 10m,
                    M5StructuralStopOutcome.StructuralReferenceIdentified, "SyntheticPivot");
            }).ToArray(),
            M5StructuralPivotProfile.Initial.Select(profile => Target(StructuralTargetPolicy.NearestConfirmedM5Swing, profile))
                .Append(Target(StructuralTargetPolicy.NearestAuditedSessionExtreme, null)).ToArray());
        var path = new NasdaqLiquidityResearchProgress("episode", "configuration", M1RealignmentProfile.BodyDirectionTurn,
            "reference", null, NasdaqLiquidityResearchStage.StructuralReferences, "none", null, null, null, Start,
            [], [], null, "first", null, true, true, []);
        var cutoff = Start.AddMinutes(15);
        var comparison = new NasdaqH4ScenarioComparison(new("synthetic", DateOnly.FromDateTime(Start.Date),
            Source.Provider.Value, Source.Symbol.Value, "synthetic", new(cutoff, cutoff, null, [], []), Start.AddMinutes(-30),
            NasdaqTradingWindowAlignment.Evaluate(cutoff, Start), new(new(0, 0), new(0, 0), new(0, 0), new(0, 0), [], [], 0, 0, 0, 0),
            default, [], [new("H1", null, [], [path, path, path with { StructuralTp = false }])], [],
            new Dictionary<string, NasdaqDownstreamGeometry> { ["first"] = geometry }), []);

        var expected = Assert.Single(NasdaqResearchTradeSimulation.ExecuteNextBarOpen(comparison, m1));
        var report = NasdaqSessionAttemptReservationV2.Compare(comparison, m1, m5, nextBarOpen: true);
        var observed = NasdaqSessionAttemptReservationV2.ReviewProspective(geometry, m5, Start, true,
            Mt5CorrelatedExecutionEvidenceTests.Fixture(Start));
        Assert.All(observed, row =>
        {
            Assert.Equal("ActiveProtectionObserved", row.Status);
            Assert.Equal("pivot-first", row.Pivot!.Id);
            Assert.Equal(NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints, row.Execution!.Status);
        });
        Assert.All(NasdaqSessionAttemptReservationV2.ReviewProspective(geometry, m5, Start, true, null), row =>
            Assert.Equal(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, row.Execution!.Status));
        Assert.All(NasdaqSessionAttemptReservationV2.ReviewProspective(geometry, m5, Start, false, null), row =>
            Assert.Equal("RequiredContinuationFvgUnavailableAtRealignment", row.Status));
        Assert.All(NasdaqSessionAttemptReservationV2.ReviewProspective(geometry, m5, Start, true,
            Mt5CorrelatedExecutionEvidenceTests.Fixture(Start.AddMinutes(1))), row =>
            Assert.Equal("ExecutionQualificationNotYetObservable", row.Execution!.Reason));
        var visibleM5 = new CandleSeries(Source.Provider, Source.Symbol, M5, m5.Candles.TakeWhile(bar => bar.CloseTimeUtc <= Start));
        Assert.Equal(JsonSerializer.Serialize(observed), JsonSerializer.Serialize(
            NasdaqSessionAttemptReservationV2.ReviewProspective(geometry, visibleM5, Start, true,
                Mt5CorrelatedExecutionEvidenceTests.Fixture(Start))));
        var actual = Assert.Single(report.Arms);
        Assert.False(report.IndependentDatasetQualified);
        Assert.False(report.CanonicalAdmissionPermitted);
        Assert.False(report.OperationalSignal);
        Assert.Equal(expected.Lanes.Count, actual.Lanes.Count);
        for (var index = 0; index < expected.Lanes.Count; index++)
        {
            Assert.Equal(JsonSerializer.Serialize(expected.Lanes[index].Outcomes), JsonSerializer.Serialize(actual.Lanes[index].FrozenOutcomes));
            var lane = actual.Lanes[index];
            var entered = Assert.Single(lane.AfterResearchRequirements.Events).Outcome;
            Assert.Equal(2, entered.SupportingPathCount);
            Assert.Equal(Start.AddMinutes(1), lane.AfterResearchRequirements.EntryEvidenceCloseUtc);
            var row = NasdaqHistoricalTradeDecisionTrace.ForOutcome(entered,
                geometry.Stops.Single(stop => stop.Profile.Id == lane.StopProfile),
                geometry.Targets.First(target => target.Profile.Policy == lane.TargetPolicy), m5,
                NasdaqResearchTradeSimulation.ReadClosedMinutes(m1, cutoff),
                lane.AfterResearchRequirements.ReservationEventId == entered.RealignmentId);
            Assert.True(row.ReservedByThisEvent);
            Assert.Equal("pivot-first", row.SelectedStop!.Pivot.Id);
        }

        StructuralTargetEvaluation Target(StructuralTargetPolicy policy, M5StructuralPivotProfile? profile) =>
            new(new(signal), first.Outcome.Direction, new(policy, profile), "synthetic", [], [], ["target"], 110m,
                10m, StructuralTargetOutcome.TargetIdentified, "SyntheticTarget");
    }

    private static NasdaqReservationLaneComparison Run(NasdaqResearchTradeSimulation.Setup[] setups, bool sell = false,
        bool boundary = true, int end = 20, int cutoff = 15, IReadOnlySet<string>? confirmed = null,
        IEnumerable<Candle>? minutes = null, bool breached = false,
        IReadOnlyDictionary<string, NasdaqReservationExecutionEvidence>? evidence = null,
        IReadOnlyDictionary<string, Mt5CorrelatedExecutionInput>? correlated = null)
    {
        return NasdaqSessionAttemptReservationV2.CompareLane(new("1/1", StructuralTargetPolicy.NearestAuditedSessionExtreme, setups),
            Start, Start.AddMinutes(end), Start.AddMinutes(cutoff), (minutes ?? Minutes(sell)).ToDictionary(c => c.OpenTimeUtc),
            StructuralMinutes(sell, breached), boundary, confirmed, evidence, correlated);
    }

    private static CandleSeries StructuralMinutes(bool sell, bool breached) => new(Source.Provider, Source.Symbol, M5,
    [
        Bar(M5, -15, 100, 90, 105, sell), Bar(M5, -10, 100, 95, 105, sell),
        Bar(M5, -5, breached ? 89 : 100, 89, 105, sell), Bar(M5, 0, 100, 88, 105, sell),
        Bar(M5, 5, 100, 95, 105, sell), Bar(M5, 10, 100, 95, 105, sell)
    ]);

    private static NasdaqResearchTradeSimulation.Setup Setup(string id, int minute, bool sell = false)
    {
        var stop = Price(minute >= 10 ? 88 : 90, sell);
        var pivot = new M5StructuralPivot(minute >= 10 ? "pivot-second" : "pivot-first",
            sell ? M5StructuralPivotKind.High : M5StructuralPivotKind.Low, stop,
            Start.AddMinutes(minute >= 10 ? 0 : -15), Start.AddMinutes(minute >= 10 ? 5 : -10),
            Start.AddMinutes(minute >= 10 ? 10 : -5), "1/1", false);
        var setup = new NasdaqResearchSimulationOutcome(id, Start.AddMinutes(minute),
            sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, 1, stop, Price(110, sell),
            NasdaqResearchTradeStatus.Rejected, "Initial") { StopPivotId = pivot.Id };
        return new(setup, pivot);
    }

    private static IEnumerable<Candle> Minutes(bool sell) => Enumerable.Range(0, 15)
        .Select(minute => Bar(M1, minute, 100, 95, 105, sell));

    private static Candle Bar(Timeframe timeframe, int minute, decimal close, decimal low, decimal high, bool sell) =>
        new(Source.Provider, Source.Symbol, timeframe, Start.AddMinutes(minute), Start.AddMinutes(minute + timeframe.Amount),
            Price(close, sell), Price(sell ? low : high, sell), Price(sell ? high : low, sell), Price(close, sell), null);

    private static decimal Price(decimal value, bool sell) => sell ? 200m - value : value;
}
