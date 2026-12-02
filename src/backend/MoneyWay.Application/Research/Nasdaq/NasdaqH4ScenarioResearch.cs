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

/// <summary>Applies a preparation-time hypothesis to existing closed-candle scenario evidence.</summary>
internal static class NasdaqH4ScenarioResearch
{
    internal static NasdaqH4ScenarioAssessment Assess(H4CausalContextObservation evidence)
    {
        var structure = evidence.StructureEvidence;
        var latest = evidence.LatestClosedCandle;
        var currentEvents = evidence.ContextEvents.Where(item => item.ObservedAtUtc == evidence.AsOfUtc).ToArray();

        NasdaqH4ScenarioAssessment Result(string status, H4CausalContextEvent? scenario = null) =>
            new(new(structure.Profile.Id, evidence.AsOfUtc, status, scenario?.Direction, structure, evidence.ContextState, null),
                scenario, latest, evidence.ContextEvents, "WickfillDefinitionUnresolved");

        if (latest is null || latest.ObservedAtUtc != evidence.AsOfUtc)
            return Result("ExactPreparationCloseUnavailable");
        if (structure.SourceGaps.Any(gap => !gap.DocumentedClosure))
            return Result("UnclassifiedH4Gap");
        if (structure.Status != H4ResearchStatus.Classified)
            return Result(structure.ReasonCode);
        if (structure.CurrentHigh!.Price <= structure.CurrentLow!.Price)
            return Result("AmbiguousH4Pair");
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
}
