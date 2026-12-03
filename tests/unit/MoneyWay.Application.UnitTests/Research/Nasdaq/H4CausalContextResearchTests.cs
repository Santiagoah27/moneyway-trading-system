using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class H4CausalContextResearchTests
{
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly Timeframe H4 = new(4, TimeframeUnit.Hour);
    private static readonly DateTimeOffset Start = new(2026, 6, 22, 5, 0, 0, TimeSpan.Zero);
    private static readonly H4PivotProfile Profile = H4PivotProfile.InitialResearchProfiles[0];
    private static readonly EvaluateH4CausalContextResearchUseCase Subject = new();

    [Theory]
    [InlineData(false, H4ResearchDirection.Buy, H4HighRelation.HigherHigh, H4LowRelation.HigherLow)]
    [InlineData(true, H4ResearchDirection.Sell, H4HighRelation.LowerHigh, H4LowRelation.LowerLow)]
    public void ConfirmedStructureAndSingleBreakoutCanAlignWithBothDirections(bool mirror,
        H4ResearchDirection expected, H4HighRelation highs, H4LowRelation lows)
    {
        var bars = Trend(mirror);
        var result = Execute(bars);
        Assert.Equal(H4CausalStructureState.Confirmed, result.StructureState);
        Assert.Equal(expected, result.ConfirmedStructureDirection);
        Assert.Equal(highs, result.StructureEvidence.HighRelation);
        Assert.Equal(lows, result.StructureEvidence.LowRelation);
        Assert.Equal(H4CausalContextState.Observed, result.ContextState);
        Assert.Equal(expected, result.ContextAlignedDirection);
        var current = Assert.Single(result.ContextEvents, e => e.ObservedAtUtc == result.AsOfUtc);
        Assert.Equal(H4CausalContextKind.Breakout, current.Kind);
        Assert.Equal(mirror ? H4PivotKind.Low : H4PivotKind.High, current.Reference.Kind);
        Assert.Same(bars[^1], current.ObservationCandle);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
    }

    [Fact]
    public void WickfillRetainsTheBreakoutReferenceAndQualifiesOnlyAtTheRenewalClose()
    {
        var bars = Trend();
        var retracement = Bar(8, 19, 26, 25, 24.5m);
        var renewal = Bar(9, 17, 27, 24.5m, 26);

        foreach (var mirror in new[] { false, true })
        {
            Candle Mirror(Candle candle, int index) => mirror
                ? Bar(index, 100 - candle.High, 100 - candle.Low, 100 - candle.Open, 100 - candle.Close) : candle;
            Candle[] prefix = [.. Trend(mirror), Mirror(retracement, 8)];
            Candle[] complete = [.. prefix, Mirror(renewal, 9)];
            var before = renewal.CloseTimeUtc.AddTicks(-1);
            Assert.Equal(JsonSerializer.Serialize(Wickfill(Execute(prefix, before))),
                JsonSerializer.Serialize(Wickfill(Execute(complete, before))));
            Assert.Empty(Wickfill(Execute(complete, before)).ObservedSequences);

            var assessment = Wickfill(Execute(complete));
            var selected = Assert.IsType<NasdaqH4WickfillSequence>(assessment.SelectedWickfill);
            Assert.Equal(mirror ? H4ResearchDirection.Sell : H4ResearchDirection.Buy, assessment.Scenario.Decision.Direction);
            Assert.Equal(mirror ? 75m : 25m, selected.Wick.Base);
            Assert.Equal(mirror ? 73m : 27m, selected.Wick.Extreme);
            Assert.Equal(H4WickOutcome.FullyReached, selected.Wick.Outcome);
            Assert.Equal(bars[^1].OpenTimeUtc, selected.Wick.ReferenceOpenUtc);
            Assert.Equal(bars[^1].CloseTimeUtc, selected.Wick.ReferenceCloseUtc);
            Assert.True(selected.Breakout.Reference.ConfirmedAtUtc <= selected.Breakout.ObservationCandle.OpenTimeUtc);
            Assert.Equal(renewal.CloseTimeUtc, selected.ObservedAtUtc);
            Assert.Equal(JsonSerializer.Serialize(assessment), JsonSerializer.Serialize(Wickfill(
                Execute([.. complete, Bar(10, 1, 700)], renewal.CloseTimeUtc))));
        }
    }

    [Theory]
    [InlineData(250, 250, 245, 245, "BoundaryTouched")]
    [InlineData(265, 260, 245, 245, "PartiallyReached")]
    [InlineData(270, 250, 245, 245, "FullReachWithoutRenewalClose")]
    [InlineData(270, 260, 255, 245, "GapAmbiguous")]
    [InlineData(270, 260, 245, 250, "DistinctRetracementNotObserved")]
    [InlineData(270, 260, 245, 240, "DistinctRetracementNotObserved")]
    public void WickfillDistinguishesExactBasePartialReachClosingEvidenceAndGaps(
        int high, int close, int open, int retreatClose, string status)
    {
        var assessment = Wickfill(Execute([.. Trend(), Bar(8, 19, 26, 25, retreatClose / 10m),
            Bar(9, 17, high / 10m, open / 10m, close / 10m)]));
        Assert.Equal(status, Assert.Single(assessment.ObservedSequences).Status);
        Assert.Null(assessment.SelectedWickfill);
    }

    [Fact]
    public void WickfillAbstainsAcrossMissingIntervalsAndWhenEvidenceCompetes()
    {
        Candle[] prefix = [.. Trend(), Bar(8, 19, 26, 25, 24.5m)];
        var missing = Wickfill(Execute([.. prefix, Bar(10, 17, 27, 24.5m, 26)]));
        Assert.Equal("DiscontinuousWickfillSequence", Assert.Single(missing.ObservedSequences).Status);
        Assert.Equal("UnclassifiedH4Gap", missing.Scenario.Decision.Status);
        Assert.Null(missing.SelectedWickfill);
        var competing = Wickfill(Execute([.. prefix, Bar(9, 17, 30, 24.5m, 28)]));
        Assert.Equal("FullWickReach", Assert.Single(competing.ObservedSequences).Status);
        Assert.Equal("AmbiguousWickfillPreparationScenario", competing.Scenario.Decision.Status);
        Assert.Null(competing.Scenario.Decision.Direction);
        Assert.Null(competing.SelectedWickfill);
    }

    [Fact]
    public void AReferenceWithoutAQualifiedEventDoesNotPassTheV2ContextGate()
    {
        var bars = Trend();
        bars[^1] = Bar(7, low: 13, high: 24, open: 21, close: 24);
        var report = Compare(bars);
        var shortProfile = report.Profiles[0];
        Assert.True(shortProfile.V1ContextAvailable);
        Assert.NotNull(shortProfile.V2);
        Assert.Equal(H4CausalStructureState.Confirmed, shortProfile.V2.StructureState);
        Assert.Equal(H4ResearchDirection.Buy, shortProfile.V2.ConfirmedStructureDirection);
        Assert.Equal(H4LevelOutcome.CloseAtReference, shortProfile.V2.LatestClosedCandle!.Upper.Outcome);
        Assert.Equal(H4CausalContextState.NoQualifiedEvent, shortProfile.V2.ContextState);
        Assert.Null(shortProfile.V2.ContextAlignedDirection);
        Assert.Equal(0, shortProfile.V2CompleteAssociations);
        var persistent = CompareNasdaqH4LiquidityUseCase.AssessPreparation(shortProfile.V2);
        Assert.Equal("PersistentConfirmedH4Structure", persistent.Status);
        Assert.Equal(H4ResearchDirection.Buy, persistent.Direction);
        Assert.Equal("NoQualifiedScenarioAtPreparation", NasdaqH4ScenarioResearch.Assess(shortProfile.V2).Decision.Status);
    }

    [Fact]
    public void MixedStructureCanSupportABreakoutFromAnAlreadyConfirmedReference()
    {
        var bars = Trend();
        bars[5] = Bar(5, 4, 22);
        var evidence = Execute(bars);
        Assert.Equal(H4StructureClassification.Mixed, evidence.StructureEvidence.Classification);
        Assert.Null(CompareNasdaqH4LiquidityUseCase.AssessPreparation(evidence).Direction);
        var scenario = NasdaqH4ScenarioResearch.Assess(evidence);
        Assert.Equal(H4ResearchDirection.Buy, scenario.Decision.Direction);
        Assert.Equal(H4CausalContextKind.Breakout, scenario.SelectedScenario!.Kind);
        Assert.True(scenario.SelectedScenario.Reference.ConfirmedAtUtc <= bars[^1].OpenTimeUtc);
        Assert.Equal("WickfillDefinitionUnresolved", scenario.WickfillStatus);

        var after = bars.Append(Bar(8, 17, 28, 25, 22)).ToArray();
        Assert.Equal(JsonSerializer.Serialize(scenario),
            JsonSerializer.Serialize(NasdaqH4ScenarioResearch.Assess(Execute(after, evidence.AsOfUtc))));
        var fakeout = NasdaqH4ScenarioResearch.Assess(Execute(after));
        Assert.Equal(H4ResearchDirection.Sell, fakeout.Decision.Direction);
        Assert.Equal(H4CausalContextKind.DelayedFakeout, fakeout.SelectedScenario!.Kind);
        Assert.Equal(bars[^1].OpenTimeUtc, fakeout.SelectedScenario.OriginalBreakoutOpenUtc);
        Assert.Equal(after[^1].CloseTimeUtc, fakeout.SelectedScenario.ObservedAtUtc);
    }

    [Fact]
    public void ImmediateRejectionAmbiguityAndGapsCannotSupplyScenarioDirection()
    {
        var bars = Trend();
        bars[^1] = Bar(7, 13, 27, 21, 22);
        var immediate = NasdaqH4ScenarioResearch.Assess(Execute(bars));
        Assert.Equal("ImmediateRejectionWithoutSubsequentReturn", immediate.Decision.Status);
        Assert.Null(immediate.Decision.Direction);
        Assert.Contains(immediate.ObservedEvents, item => item.Kind == H4CausalContextKind.ImmediateFakeout);

        bars[^1] = Bar(7, 6, 27, 21, 20);
        var ambiguous = NasdaqH4ScenarioResearch.Assess(Execute(bars));
        Assert.Equal("AmbiguousPreparationScenario", ambiguous.Decision.Status);
        Assert.Null(ambiguous.Decision.Direction);
        var gap = NasdaqH4ScenarioResearch.Assess(Execute(bars.Where((_, index) => index != 3).ToArray()));
        Assert.Equal("UnclassifiedH4Gap", gap.Decision.Status);
        Assert.Null(gap.SelectedScenario);
    }

    [Theory]
    [InlineData(false, 0, H4ResearchDirection.Sell)]
    [InlineData(true, 0, H4ResearchDirection.Buy)]
    [InlineData(false, 1, H4ResearchDirection.Sell)]
    [InlineData(true, 1, H4ResearchDirection.Buy)]
    [InlineData(false, 2, H4ResearchDirection.Sell)]
    [InlineData(true, 2, H4ResearchDirection.Buy)]
    public void FakeoutDirectionStartsOnlyAtTheFirstStrictSubsequentReturn(
        bool mirror, int wait, H4ResearchDirection expected)
    {
        var bars = Trend(mirror);
        var waiting = wait == 0 ? Array.Empty<Candle>() :
            new[] { Later(8, wait == 1 ? 24 : 25) };
        var returning = Later(8 + waiting.Length, 22);
        Candle[] complete = [.. bars, .. waiting, returning];
        var beforeReturn = returning.CloseTimeUtc.AddTicks(-1);
        var prefix = NasdaqH4ScenarioResearch.AssessFakeout(Execute([.. bars, .. waiting], beforeReturn));
        Assert.DoesNotContain(prefix.ObservedEvents, item => item.Kind == H4CausalContextKind.DelayedFakeout);
        Assert.Equal(JsonSerializer.Serialize(prefix),
            JsonSerializer.Serialize(NasdaqH4ScenarioResearch.AssessFakeout(Execute(complete, beforeReturn))));

        var actual = NasdaqH4ScenarioResearch.AssessFakeout(Execute(complete));
        Assert.Equal(expected, actual.Decision.Direction);
        Assert.Equal(H4CausalContextKind.DelayedFakeout, actual.SelectedScenario!.Kind);
        Assert.Equal(bars[^1].OpenTimeUtc, actual.SelectedScenario.OriginalBreakoutOpenUtc);
        Assert.Equal(returning.CloseTimeUtc, actual.SelectedScenario.ObservedAtUtc);
        Assert.True(actual.SelectedScenario.Reference.ConfirmedAtUtc <= bars[^1].OpenTimeUtc);
        Assert.Equal(JsonSerializer.Serialize(actual), JsonSerializer.Serialize(NasdaqH4ScenarioResearch.AssessFakeout(
            Execute([.. complete, Bar(9 + waiting.Length, -200, 900)], returning.CloseTimeUtc))));

        var frozen = NasdaqH4ScenarioResearch.Assess(Execute(complete, horizon: 1));
        Assert.Equal(wait == 0, frozen.SelectedScenario?.Kind == H4CausalContextKind.DelayedFakeout);

        Candle Later(int index, decimal close) => mirror
            ? Bar(index, 72, 83, 75, 100 - close) : Bar(index, 17, 28, 25, close);
    }

    [Fact]
    public void FakeoutAbstainsForSameBarRejectionMissingSlotsAndAmbiguousOrigin()
    {
        var bars = Trend();
        var immediate = NasdaqH4ScenarioResearch.AssessFakeout(Execute([.. bars[..^1], Bar(7, 13, 27, 21, 22)]));
        Assert.Equal("ImmediateRejectionWithoutSubsequentReturn", immediate.Decision.Status);
        var sourceGap = new[] { Bar(9, 17, 28, 25, 22) };
        Assert.Equal("UnclassifiedH4Gap", NasdaqH4ScenarioResearch.AssessFakeout(Execute([.. bars, .. sourceGap])).Decision.Status);
        var closure = new H4DocumentedClosure(At(8), At(9), "synthetic:documented closure");
        Assert.Equal("FakeoutReturnSequenceNotContiguous", NasdaqH4ScenarioResearch.AssessFakeout(
            Execute([.. bars, .. sourceGap], closures: [closure])).Decision.Status);

        bars[^1] = Bar(7, 6, 27, 21, 25);
        var ambiguous = NasdaqH4ScenarioResearch.AssessFakeout(Execute([.. bars, Bar(8, 17, 28, 25, 22)]));
        Assert.Equal("FakeoutSequenceOpposingPenetration", ambiguous.Decision.Status);
        Assert.Null(ambiguous.Decision.Direction);
        Assert.Contains(ambiguous.ObservedEvents, item => item.Kind == H4CausalContextKind.DelayedFakeout);
    }

    [Fact]
    public void AProvisionalExtremeCannotBecomeConfirmedBeforeTheExactRightClose()
    {
        var bars = new[] { Bar(0, 10, 20), Bar(1, 9, 21), Bar(2, 10, 20) };
        var awaiting = Execute(bars, At(3).AddTicks(-1));
        Assert.Empty(awaiting.ConfirmedReferences);
        Assert.Equal(H4CausalStructureState.Provisional, awaiting.StructureState);
        Assert.Equal(2, awaiting.ProvisionalReferences.Count);
        Assert.All(awaiting.ProvisionalReferences, p =>
        {
            Assert.Equal(2, p.EvidenceCandles.Count);
            Assert.Null(p.ConfirmedAtUtc);
        });
        var confirmed = Execute(bars, At(3));
        Assert.Equal(At(1), Assert.Single(confirmed.SimultaneousExtremeOpensUtc));
        Assert.Equal(new[] { H4PivotKind.High, H4PivotKind.Low }, confirmed.ConfirmedReferences.Select(p => p.Side));
        Assert.All(confirmed.ConfirmedReferences, p =>
        {
            Assert.Equal(At(1), p.ExtremeOpenUtc);
            Assert.Equal(At(2), p.ExtremeNominalCloseUtc);
            Assert.Equal(At(3), p.ConfirmedAtUtc);
            Assert.Equal(TimeSpan.FromHours(4), p.ConfirmationDelay);
            Assert.Equal(bars, p.EvidenceCandles);
        });
        Assert.Empty(confirmed.ProvisionalReferences);
        Assert.Equal(H4CausalContextState.Unavailable, confirmed.ContextState);
        Assert.Null(confirmed.ConfirmedStructureDirection);
    }

    [Theory]
    [InlineData(7, "PersistentConfirmedH4Structure")]
    [InlineData(6, "H4ProtectivePivotBroken")]
    public void PersistentRelevanceUsesStrictClosedInvalidationOfTheConfirmedPair(int close, string expected)
    {
        var bars = Trend();
        bars[^1] = Bar(7, low: 6, high: 23, open: 12, close: close);
        var decision = CompareNasdaqH4LiquidityUseCase.AssessPreparation(Execute(bars));
        Assert.Equal(expected, decision.Status);
        Assert.Equal(close == 6, decision.InvalidatingClose is not null);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ProfileSensitivityChangesTheEarliestPossibleConfirmation(int neighbors)
    {
        var bars = Enumerable.Range(0, 2 * neighbors + 1)
            .Select(i => i == neighbors ? Bar(i, 5, 25) : Bar(i, 10, 20)).ToArray();
        var profile = H4PivotProfile.InitialResearchProfiles[neighbors - 1];
        Assert.Empty(Execute(bars, bars[^1].CloseTimeUtc.AddTicks(-1), profile: profile).ConfirmedReferences);
        var atClose = Execute(bars, profile: profile);
        Assert.Equal(2, atClose.ConfirmedReferences.Count);
        Assert.All(atClose.ConfirmedReferences, p => Assert.Equal(TimeSpan.FromHours(neighbors * 4), p.ConfirmationDelay));
    }

    [Fact]
    public void TwoSidedPenetrationKeepsBothEventsWithUnknownOrdering()
    {
        var bars = Trend();
        bars[^1] = Bar(7, low: 6, high: 27, open: 21, close: 20);
        var report = Execute(bars);
        Assert.True(report.LatestClosedCandle!.IntrabarOrderingUnknown);
        Assert.Equal(H4CausalContextState.Ambiguous, report.ContextState);
        Assert.Null(report.ContextAlignedDirection);
        Assert.Equal(2, report.ContextEvents.Count(e => e.ObservedAtUtc == report.AsOfUtc));
        var continuity = new EvaluateH4ContextContinuityUseCase().ProjectEvents(report);
        var simultaneous = continuity.Where(e => e.AtLatestClosedCandle).ToArray();
        Assert.Equal(2, simultaneous.Length);
        Assert.All(simultaneous, e =>
        {
            Assert.Empty(e.LaterOpposingEvents);
            Assert.Equal(H4ContinuityValidity.ContextValidityUnresolved, e.Validity);
        });
    }

    [Fact]
    public void DelayedInvalidationIsAPostBreakoutEventAndConflictingDirectionIsRetained()
    {
        var bars = Trend().Append(Bar(8, low: 17, high: 27, open: 25, close: 22)).ToArray();
        var before = Execute(bars, At(8));
        var after = Execute(bars);
        Assert.DoesNotContain(before.ContextEvents, e => e.Kind == H4CausalContextKind.DelayedFakeout);
        var rejection = Assert.Single(after.ContextEvents, e => e.Kind == H4CausalContextKind.DelayedFakeout);
        Assert.Equal(At(7), rejection.OriginalBreakoutOpenUtc);
        Assert.Equal(At(9), rejection.ObservedAtUtc);
        Assert.Equal(H4ResearchDirection.Sell, rejection.Direction);
        Assert.Equal(H4ResearchDirection.Buy, after.ConfirmedStructureDirection);
        Assert.Null(after.ContextAlignedDirection);
        var continuity = new EvaluateH4ContextContinuityUseCase();
        var initial = Assert.Single(continuity.ProjectEvents(before), e => e.Event.Kind == H4CausalContextKind.Breakout);
        var invalidated = Assert.Single(continuity.ProjectEvents(after), e => e.Event.Kind == H4CausalContextKind.Breakout);
        Assert.Equal(H4ContinuityValidity.ContextValidityUnresolved, initial.Validity);
        Assert.Equal(H4ContinuityValidity.TrackedBreakoutInvalidated, invalidated.Validity);
        Assert.Equal(initial.Event.ObservedAtUtc, invalidated.Event.ObservedAtUtc);
        Assert.Equal(At(9), Assert.Single(invalidated.LaterOpposingEvents).ObservedAtUtc);
        Assert.Equal(At(9), Assert.Single(invalidated.TrackedBreakoutHistory, d => d.Status == H4DelayedStatus.Invalidated).ObservedAtUtc);
    }

    [Fact]
    public void EqualNeighborhoodHasNoStrictPivotAndEqualConfirmedHighsAreAmbiguous()
    {
        var flat = Execute(Enumerable.Range(0, 5).Select(i => Bar(i, 10, 20)).ToArray());
        Assert.Empty(flat.ConfirmedReferences);
        Assert.Empty(flat.ProvisionalReferences);
        var bars = Trend();
        bars[4] = Bar(4, low: 11, high: 20, open: 18, close: 19);
        bars[5] = Bar(5, low: 7, high: 19);
        bars[6] = Bar(6, low: 12, high: 19);
        var equal = Execute(bars);
        Assert.Equal(H4HighRelation.EqualHigh, equal.StructureEvidence.HighRelation);
        Assert.Equal(H4CausalStructureState.Ambiguous, equal.StructureState);
        Assert.Null(equal.ConfirmedStructureDirection);
    }

    [Fact]
    public void UnexplainedGapAndDocumentedClosureRemainDistinctWithoutCrossGapPivots()
    {
        var bars = new[] { Bar(0, 10, 20), Bar(1, 9, 21), Bar(2, 10, 20), Bar(4, 7, 30), Bar(5, 8, 29) };
        var unknown = Execute(bars);
        Assert.Equal(H4CausalContextState.Unavailable, unknown.ContextState);
        Assert.False(Assert.Single(unknown.StructureEvidence.SourceGaps).DocumentedClosure);
        Assert.Empty(unknown.ConfirmedReferences);
        var known = Execute(bars, closures: [new(At(3), At(4), "synthetic:documented closure")]);
        Assert.True(Assert.Single(known.StructureEvidence.SourceGaps).DocumentedClosure);
        Assert.Equal(2, known.ConfirmedReferences.Count);
        Assert.All(known.ConfirmedReferences, p => Assert.Equal(At(1), p.ExtremeOpenUtc));
        Assert.DoesNotContain(known.ConfirmedReferences, p => p.ExtremeOpenUtc == At(4));
    }

    [Fact]
    public void BoundedHistoryDistinguishesAbsentShortAndExtendedPrefixes()
    {
        Assert.Equal(H4CausalStructureState.Unavailable, Execute([], At(1)).StructureState);
        var bars = Trend();
        var tooShort = Execute(bars[^2..], start: bars[^2].OpenTimeUtc);
        Assert.Equal(H4ResearchStatus.InsufficientHistory, tooShort.StructureEvidence.Status);
        Assert.Null(tooShort.ConfirmedStructureDirection);
        Assert.Equal(H4CausalStructureState.Confirmed, Execute(bars).StructureState);
        Assert.Equal(H4ResearchStatus.InsufficientHistory, Execute(bars[1..]).StructureEvidence.Status);
    }

    [Fact]
    public void FutureAppendAndMutationIncludingAnOpenCandleCannotRewriteThePrefix()
    {
        var bars = Trend();
        var asOf = At(7).AddHours(2);
        var initial = JsonSerializer.Serialize(Execute(bars[..^1], asOf));
        Assert.Equal(initial, JsonSerializer.Serialize(Execute(bars, asOf)));
        bars[7] = Bar(7, 0, 500, 300, 400);
        Assert.Equal(initial, JsonSerializer.Serialize(Execute([.. bars, Bar(8, 1, 550)], asOf)));
    }

    [Theory]
    [InlineData(false, H4ResearchDirection.Buy, H4CloseRelation.AboveReference)]
    [InlineData(true, H4ResearchDirection.Sell, H4CloseRelation.BelowReference)]
    public void ContinuitySeparatesEarlierEventsFromValidityAndClosingEvidence(bool mirror,
        H4ResearchDirection direction, H4CloseRelation relation)
    {
        var bars = Trend(mirror);
        Candle Later(int i, decimal low, decimal high, decimal open, decimal close) =>
            mirror ? Bar(i, 100 - high, 100 - low, 100 - open, 100 - close) : Bar(i, low, high, open, close);
        var after = new[] { Later(8, 20, 27, 25, 26), Later(9, 21, 28, 26, 27), Later(10, 17, 28, 27, 22) };
        var continuity = new EvaluateH4ContextContinuityUseCase();
        Assert.Empty(continuity.ProjectEvents(Execute(bars[..2])));
        Assert.DoesNotContain(continuity.ProjectEvents(Execute(bars, At(8).AddTicks(-1))), e => e.Event.Kind == H4CausalContextKind.Breakout);
        var observed = Assert.Single(continuity.ProjectEvents(Execute(bars)), e => e.Event.Kind == H4CausalContextKind.Breakout);
        Assert.True(observed.AtLatestClosedCandle);
        Assert.Equal(direction, observed.Event.Direction);
        var followed = Assert.Single(continuity.ProjectEvents(Execute([.. bars, .. after])), e => e.Event.Kind == H4CausalContextKind.Breakout);
        Assert.False(followed.AtLatestClosedCandle);
        Assert.Equal(observed.Event.ObservedAtUtc, followed.Event.ObservedAtUtc);
        Assert.All(followed.SubsequentCloses.Take(2), e => Assert.Equal(relation, e.CloseRelation));
        Assert.NotEqual(relation, followed.SubsequentCloses[^1].CloseRelation);
        Assert.Equal(H4DelayedStatus.HorizonCompleted, followed.TrackedBreakoutHistory[^1].Status);
        Assert.True(followed.HumanValidationRequired);
        Assert.Equal(H4ContinuityValidity.ContextValidityUnresolved, followed.Validity);
    }

    [Fact]
    public void ContinuityDoesNotTreatAReplacementReferenceOrASourceGapAsInvalidation()
    {
        var continuity = new EvaluateH4ContextContinuityUseCase();
        var bars = Trend();
        var replacement = Assert.Single(continuity.ProjectEvents(Execute(
            [.. bars, Bar(8, 20, 29, 25, 28), Bar(9, 21, 28, 27, 26)])), e => e.Event.Kind == H4CausalContextKind.Breakout);
        Assert.NotNull(replacement.LatestConfirmedSameSideReference);
        Assert.NotEqual(replacement.Event.Reference.CandidateId, replacement.LatestConfirmedSameSideReference.CandidateId);
        Assert.Equal(H4ContinuityValidity.ContextValidityUnresolved, replacement.Validity);
        var gap = Assert.Single(continuity.ProjectEvents(Execute([.. bars, Bar(9, 13, 21, 20, 19)])),
            e => e.Event.Kind == H4CausalContextKind.Breakout);
        Assert.False(Assert.Single(gap.SubsequentSourceGaps).DocumentedClosure);
        Assert.Equal(H4DelayedStatus.EvidenceLimited, gap.TrackedBreakoutHistory[^1].Status);
        Assert.True(gap.HumanValidationRequired);
    }

    [Fact]
    public void ContinuityOfAConfirmedEventIsInvariantToFutureAppendAndMutation()
    {
        var continuity = new EvaluateH4ContextContinuityUseCase();
        var bars = Trend();
        var cutoff = At(8);
        string Snapshot(Candle[] source) => JsonSerializer.Serialize(continuity.ProjectEvents(Execute(source, cutoff)));
        var expected = Snapshot(bars);
        Assert.Equal(expected, Snapshot([.. bars, Bar(8, 17, 27, 25, 22)]));
        Assert.Equal(expected, Snapshot([.. bars, Bar(8, -1, 500, 30, 400), Bar(9, 6, 700)]));
    }

    private static Candle[] Trend(bool mirror = false)
    {
        var bars = new[] { Bar(0, 8, 15), Bar(1, 10, 20), Bar(2, 5, 16), Bar(3, 9, 18),
            Bar(4, 11, 24), Bar(5, 7, 22), Bar(6, 12, 23, 20, 21), Bar(7, 13, 27, 21, 25) };
        return mirror ? bars.Select((b, i) => Bar(i, 100 - b.High, 100 - b.Low, 100 - b.Open, 100 - b.Close)).ToArray() : bars;
    }

    private static DateTimeOffset At(int i) => Start.AddHours(4 * i);

    [Fact]
    public void NativeShadowKeepsOnlyNativeEventCoordinatesAndRequiresReceiptMembership()
    {
        var bars = Trend().Select((bar, index) => new NasdaqNativeH4ShadowBar(
            new Mt5NativeTimestamp(1_795_000_000L + index * 14_400, $"native-{index}"), index + 2,
            bar.Open, bar.High, bar.Low, bar.Close)).ToArray();
        var profiles = NasdaqNativeH4ShadowResearch.Evaluate(bars, 9, false);
        var breakout = Assert.Single(profiles[0].Events, item => item.Kind == "Breakout");
        Assert.Equal(bars[^1].Open, breakout.ObservationOpen);
        Assert.Equal(bars[4].Open, breakout.ReferenceOpen);
        Assert.Null(breakout.OriginalBreakoutOpen);
        Assert.Throws<ArgumentException>(() => NasdaqNativeH4ShadowResearch.Evaluate(bars, 8, false));
        Assert.All(NasdaqNativeH4ShadowResearch.Evaluate(bars, 9, true), profile => Assert.Empty(profile.Events));
        Assert.All(NasdaqNativeH4ShadowResearch.Evaluate([.. bars, bars[^1]], 9, false),
            profile => Assert.Equal("NativeOrderAmbiguous", profile.Status));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WickfillContextRetainsAContiguousRetracementUntilTheExactTipRenewal(bool mirror)
    {
        Candle M(int i, decimal low, decimal high, decimal open, decimal close) => mirror
            ? Bar(i, 100 - high, 100 - low, 100 - open, 100 - close) : Bar(i, low, high, open, close);
        Candle[] prefix = [.. Trend(mirror), M(8, 19, 26, 25, 24.5m), M(9, 18, 26, 24.5m, 25)];
        Candle[] complete = [.. prefix, M(10, 17, 27, 25, 26)];
        var before = At(11).AddTicks(-1);
        Assert.Null(Context(Execute(complete, before)).Selected);
        Assert.Equal(JsonSerializer.Serialize(Context(Execute(prefix, before)).Sequences),
            JsonSerializer.Serialize(Context(Execute(complete, before)).Sequences));
        var result = Context(Execute(complete));
        var selected = Assert.IsType<NasdaqH4WickfillContextSequence>(result.Selected);
        Assert.Equal(At(11), selected.ObservedAtUtc);
        Assert.Equal(At(8), selected.Retracement!.OpenTimeUtc);
        Assert.Equal(mirror ? H4ResearchDirection.Sell : H4ResearchDirection.Buy, result.Scenario.Decision.Direction);
        Assert.Equal(H4WickOutcome.FullyReached, selected.Wick.Outcome);
        Assert.Null(Wickfill(Execute(complete)).SelectedWickfill);
        Assert.Equal(JsonSerializer.Serialize(result.Sequences), JsonSerializer.Serialize(Context(
            Execute([.. complete, M(11, 1, 90, 25, 50)], At(11))).Sequences));
    }

    [Fact]
    public void WickfillContextStopsAtGapStructureLossOrCompetingEvent()
    {
        Candle[] prefix = [.. Trend(), Bar(8, 19, 26, 25, 24.5m)];
        var gap = Context(Execute([.. prefix, Bar(10, 17, 27, 25, 26)]));
        Assert.Null(gap.Selected);
        Assert.Contains(gap.Sequences, row => row.Status == "DiscontinuousWickfillSequence");
        var invalidated = Context(Execute([.. prefix, Bar(9, 18, 25, 24, 24), Bar(10, 17, 27, 25, 26)]));
        Assert.Null(invalidated.Selected);
        Assert.Contains(invalidated.Sequences, row => row.Status == "BreakoutSideLost");
        var evidence = Execute([.. prefix, Bar(9, 17, 30, 24.5m, 28)]);
        Assert.Null(Context(evidence).Selected);
        Assert.Equal(Wickfill(evidence).Scenario.Decision, Context(evidence).Scenario.Decision);
    }

    private static (NasdaqH4ScenarioAssessment Scenario, NasdaqH4WickfillContextSequence? Selected,
        IReadOnlyList<NasdaqH4WickfillContextSequence> Sequences, string Status) Context(H4CausalContextObservation evidence) =>
        NasdaqH4WickfillContextResearch.Assess(evidence, Wickfill(evidence));

    [Theory]
    [InlineData(false, H4ResearchDirection.Sell)]
    [InlineData(true, H4ResearchDirection.Buy)]
    public void FakeoutContextRetainsOnlyConfirmedReturnAndIgnoresFutureSuffix(bool mirror, H4ResearchDirection direction)
    {
        Candle M(int i, decimal low, decimal high, decimal open, decimal close) => mirror
            ? Bar(i, 100 - high, 100 - low, 100 - open, 100 - close) : Bar(i, low, high, open, close);
        Candle[] confirmed = [.. Trend(mirror), M(8, 17, 28, 25, 22)];
        Candle[] retained = [.. confirmed, M(9, 18, 23, 22, 21)];
        var before = FakeoutContext(Execute(retained, At(9).AddTicks(-1)));
        Assert.DoesNotContain(before.Candidates, c => c.Event.Kind == H4CausalContextKind.DelayedFakeout);
        Assert.Equal("ReturnAtPreparation", Assert.Single(FakeoutContext(Execute(confirmed)).Candidates,
            c => c.Event.Kind == H4CausalContextKind.DelayedFakeout).Status);
        var result = FakeoutContext(Execute(retained));
        Assert.Equal("RetainedFakeoutContextHypothesis", result.Status);
        Assert.Equal(direction, result.Scenario.Decision.Direction);
        Assert.Equal(At(9), result.Scenario.SelectedScenario!.ObservedAtUtc);
        Assert.Equal(JsonSerializer.Serialize(result.Scenario), JsonSerializer.Serialize(FakeoutContext(
            Execute([.. retained, M(10, 1, 90, 22, 22)], At(10))).Scenario));

        var boundary = FakeoutContext(Execute([.. confirmed, M(9, 18, 24, 22, 24)]));
        Assert.Null(boundary.Scenario.Decision.Direction);
        Assert.Contains(boundary.Candidates, c => c.Status == "StrictInteriorLost");
    }

    [Fact]
    public void FakeoutContextRejectsGapAndOpposingPenetrationAndPreservesCompetingBreakout()
    {
        Candle[] confirmed = [.. Trend(), Bar(8, 17, 28, 25, 22)];
        var gap = FakeoutContext(Execute([.. confirmed, Bar(10, 18, 23, 22, 21)]));
        Assert.Equal("UnclassifiedH4Gap", gap.Status);
        Assert.Contains(gap.Candidates, c => c.Status == "RetentionGap");
        var opposing = FakeoutContext(Execute([.. confirmed, Bar(9, 6, 23, 22, 21)]));
        Assert.Contains(opposing.Candidates, c => c.Status == "OpposingStructurePenetrated");
        var competingEvidence = Execute([.. confirmed, Bar(9, 18, 31, 23, 30)]);
        Assert.Equal(Context(competingEvidence).Scenario.Decision, FakeoutContext(competingEvidence).Scenario.Decision);
    }

    private static (NasdaqH4ScenarioAssessment Scenario, IReadOnlyList<NasdaqH4FakeoutContextCandidate> Candidates,
        string Status) FakeoutContext(H4CausalContextObservation evidence) =>
        NasdaqH4FakeoutContextResearch.Assess(evidence, Context(evidence).Scenario);

    private static NasdaqH4WickfillAssessment Wickfill(H4CausalContextObservation evidence) =>
        NasdaqH4WickfillResearch.Assess(evidence, NasdaqH4ScenarioResearch.AssessFakeout(evidence));

    private static Candle Bar(int i, decimal low, decimal high, decimal? open = null, decimal? close = null) =>
        new(Provider, Symbol, H4, At(i), At(i + 1), open ?? (low + high) / 2, high, low, close ?? (low + high) / 2, null);
    private static H4CausalContextObservation Execute(Candle[] bars, DateTimeOffset? cutoff = null,
        DateTimeOffset? start = null, H4PivotProfile? profile = null, H4DocumentedClosure[]? closures = null, int horizon = 2) =>
        Subject.Execute(new(new(Provider, Symbol, H4, bars), start ?? Start, cutoff ?? bars[^1].CloseTimeUtc,
            profile ?? Profile, "synthetic:causal H4", closures), horizon);

    private static NasdaqH4CausalContextComparison Compare(Candle[] bars)
    {
        CandleSeries Empty(int amount, TimeframeUnit unit) => new(Provider, Symbol, new(amount, unit), []);
        return new CompareNasdaqH4CausalContextUseCase().Execute(new("synthetic", new(2026, 6, 23),
            new(2026, 6, 23, 16, 30, 0, TimeSpan.Zero),
            [new(Provider, Symbol, H4, bars), Empty(1, TimeframeUnit.Hour), Empty(5, TimeframeUnit.Minute), Empty(1, TimeframeUnit.Minute)],
            Start, "synthetic:causal H4"));
    }
}
