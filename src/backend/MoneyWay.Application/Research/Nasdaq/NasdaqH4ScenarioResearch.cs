namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqH4ScenarioAssessment(NasdaqPersistentH4Decision Decision,
    H4CausalContextEvent? SelectedScenario, H4CandleContext? LatestClosedCandle,
    IReadOnlyList<H4CausalContextEvent> ObservedEvents, string WickfillStatus);

public sealed record NasdaqH4ScenarioArm(NasdaqH4ScenarioAssessment Assessment, NasdaqH4LiquidityArm Progression);

public sealed record NasdaqH4ScenarioComparison(NasdaqH4LiquidityResearchReport Baseline,
    IReadOnlyList<NasdaqH4ScenarioArm> ScenarioArms)
{
    public const string CandidateId = "EXP-NQ-H4-SCENARIO-CONTEXT-V1";
    public const string Version = "1.0.0";
}

public sealed record NasdaqH4FakeoutComparison(NasdaqH4ScenarioComparison Frozen,
    NasdaqH4ScenarioComparison Extended)
{
    public const string CandidateId = "EXP-NQ-H4-FAKEOUT-RETURN-V1";
    public const string Version = "1.0.0";
    internal const int ReturnHorizon = 2;
}

/// <summary>Applies a preparation-time hypothesis to existing closed-candle scenario evidence.</summary>
internal static class NasdaqH4ScenarioResearch
{
    internal static NasdaqH4ScenarioAssessment AssessFakeout(H4CausalContextObservation evidence)
    {
        var assessment = Assess(evidence);
        if (assessment.SelectedScenario is not { Kind: H4CausalContextKind.DelayedFakeout } scenario)
            return assessment;

        var sequence = evidence.ClosedSourceCandles.Where(candle =>
            candle.OpenTimeUtc >= scenario.OriginalBreakoutOpenUtc &&
            candle.CloseTimeUtc <= scenario.ObservedAtUtc).ToArray();
        if (sequence.Length < 2 || sequence.Length > NasdaqH4FakeoutComparison.ReturnHorizon + 1 ||
            sequence.Zip(sequence.Skip(1)).Any(pair => pair.First.CloseTimeUtc != pair.Second.OpenTimeUtc))
            return Abstain("FakeoutReturnSequenceNotContiguous");

        // A strict break on one side supplies no ordering against an opposing penetration.
        // Keep such a sequence as evidence without assigning a reversal.
        if (HasOpposingPenetration(evidence, scenario.Reference.Kind, sequence))
            return Abstain("FakeoutSequenceOpposingPenetration");
        return assessment;

        NasdaqH4ScenarioAssessment Abstain(string reason) => assessment with
        {
            Decision = assessment.Decision with { Status = reason, Direction = null },
            SelectedScenario = null
        };
    }

    internal static bool HasOpposingPenetration(H4CausalContextObservation evidence, H4PivotKind side,
        IReadOnlyList<MoneyWay.Domain.MarketData.Candle> sequence)
    {
        var opposingKind = side == H4PivotKind.High ? H4PivotKind.Low : H4PivotKind.High;
        foreach (var candle in sequence)
        {
            var opposing = evidence.StructureEvidence.ConfirmedPivots.LastOrDefault(pivot =>
                pivot.Kind == opposingKind && pivot.ConfirmedAtUtc <= candle.OpenTimeUtc);
            if (opposing is not null && (opposingKind == H4PivotKind.Low
                ? candle.Low < opposing.Price : candle.High > opposing.Price))
                return true;
        }
        return false;
    }

    internal static NasdaqH4ScenarioAssessment Assess(H4CausalContextObservation evidence)
    {
        var structure = evidence.StructureEvidence;
        var latest = evidence.LatestClosedCandle;
        var currentEvents = evidence.ContextEvents.Where(item => item.ObservedAtUtc == evidence.AsOfUtc).ToArray();

        NasdaqH4ScenarioAssessment Result(string status, H4CausalContextEvent? scenario = null) =>
            new(new(structure.Profile.Id, evidence.AsOfUtc, status, scenario?.Direction, structure, evidence.ContextState, null),
                scenario, latest, evidence.ContextEvents, "WickfillDefinitionUnresolved");

        if (PreparationBlock(evidence) is { } block)
            return Result(block);
        if (evidence.ContextState == H4CausalContextState.Ambiguous || currentEvents.Length > 1)
            return Result("AmbiguousPreparationScenario");
        if (currentEvents.Length == 0)
            return Result("NoQualifiedScenarioAtPreparation");

        var observed = currentEvents[0];
        if (observed.Reference.ConfirmedAtUtc > observed.ObservationCandle.OpenTimeUtc)
            return Result("ScenarioReferenceNotConfirmedAtOpen");
        // V1 immediate rejection is retained as evidence. Its same-candle return cannot satisfy
        // the audited subsequent-close Fakeout sequence.
        return observed.Kind switch
        {
            H4CausalContextKind.Breakout => Result("BreakoutDirectionalHypothesis", observed),
            H4CausalContextKind.DelayedFakeout => Result("DelayedFakeoutReversalHypothesis", observed),
            _ => Result("ImmediateRejectionWithoutSubsequentReturn")
        };
    }

    internal static string? PreparationBlock(H4CausalContextObservation evidence)
    {
        var structure = evidence.StructureEvidence;
        if (evidence.LatestClosedCandle?.ObservedAtUtc != evidence.AsOfUtc)
            return "ExactPreparationCloseUnavailable";
        if (structure.SourceGaps.Any(gap => !gap.DocumentedClosure))
            return "UnclassifiedH4Gap";
        if (structure.Status != H4ResearchStatus.Classified)
            return structure.ReasonCode;
        return structure.CurrentHigh!.Price <= structure.CurrentLow!.Price ? "AmbiguousH4Pair" : null;
    }
}
