namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqH4FakeoutContextCandidate(H4CausalContextEvent Event, string Status,
    DateTimeOffset? EndedAtUtc);

public sealed record NasdaqH4FakeoutContextArm(NasdaqH4ScenarioArm Scenario,
    IReadOnlyList<NasdaqH4FakeoutContextCandidate> Candidates, IReadOnlyList<H4DelayedObservation> ReturnTracking,
    string Status);

public sealed record NasdaqH4FakeoutContextComparison(NasdaqH4WickfillContextComparison Frozen,
    IReadOnlyList<NasdaqH4FakeoutContextArm> FakeoutArms)
{
    public const string CandidateId = "EXP-NQ-H4-FAKEOUT-CONTEXT-V1";
    public NasdaqH4ScenarioComparison ToSimulationComparison() =>
        new(Frozen.ToSimulationComparison().Baseline, FakeoutArms.Select(arm => arm.Scenario).ToArray());
}

internal static class NasdaqH4FakeoutContextResearch
{
    internal static (NasdaqH4ScenarioAssessment Scenario, IReadOnlyList<NasdaqH4FakeoutContextCandidate> Candidates,
        string Status) Assess(H4CausalContextObservation evidence, NasdaqH4ScenarioAssessment frozen)
    {
        var candidates = evidence.ContextEvents.Where(e => e.Kind != H4CausalContextKind.Breakout &&
                e.ObservedAtUtc <= evidence.AsOfUtc)
            .Select(Trace).ToArray();
        if (NasdaqH4ScenarioResearch.PreparationBlock(evidence) is { } block)
            return (frozen, candidates, block);
        if (frozen.Decision.Direction.HasValue || evidence.ContextState == H4CausalContextState.Ambiguous ||
            evidence.ContextEvents.Any(e => e.ObservedAtUtc == evidence.AsOfUtc))
            return (frozen, candidates, "FrozenScenarioOrCompetingEvent");
        var retained = candidates.Where(c => c.Status == "RetainedThroughPreparation").ToArray();
        if (retained.Length != 1)
            return (frozen, candidates, retained.Length > 1 ? "AmbiguousRetainedFakeouts" : "NoRetainedFakeout");

        var selected = retained[0].Event;
        const string status = "RetainedFakeoutContextHypothesis";
        return (frozen with
        {
            Decision = frozen.Decision with { Status = status, Direction = selected.Direction, Context = H4CausalContextState.Observed },
            SelectedScenario = selected
        }, candidates, status);

        NasdaqH4FakeoutContextCandidate Trace(H4CausalContextEvent candidate)
        {
            if (candidate.Kind == H4CausalContextKind.ImmediateFakeout)
                return new(candidate, "NoSeparateReturnClose", candidate.ObservedAtUtc);
            var sequence = evidence.ClosedSourceCandles.Where(c => c.OpenTimeUtc >= candidate.OriginalBreakoutOpenUtc &&
                c.CloseTimeUtc <= candidate.ObservedAtUtc).ToArray();
            if (sequence.Length < 2 || sequence.Length > NasdaqH4FakeoutComparison.ReturnHorizon + 1 ||
                sequence[0].OpenTimeUtc != candidate.OriginalBreakoutOpenUtc ||
                sequence[^1].CloseTimeUtc != candidate.ObservedAtUtc ||
                sequence.Zip(sequence.Skip(1)).Any(p => p.First.CloseTimeUtc != p.Second.OpenTimeUtc))
                return new(candidate, "ReturnSequenceNotContiguous", candidate.ObservedAtUtc);
            if (candidate.Reference.ConfirmedAtUtc > sequence[0].OpenTimeUtc ||
                NasdaqH4ScenarioResearch.HasOpposingPenetration(evidence, candidate.Reference.Kind, sequence))
                return new(candidate, "ReturnStructureAmbiguous", candidate.ObservedAtUtc);
            if (evidence.ContextEvents.Any(e => e != candidate && e.ObservedAtUtc == candidate.ObservedAtUtc))
                return new(candidate, "CompetingReturnEvent", candidate.ObservedAtUtc);
            if (candidate.ObservedAtUtc == evidence.AsOfUtc)
                return new(candidate, "ReturnAtPreparation", candidate.ObservedAtUtc);

            var priorClose = candidate.ObservedAtUtc;
            var upper = candidate.Reference.Kind == H4PivotKind.High;
            foreach (var candle in evidence.ClosedSourceCandles.Where(c => c.OpenTimeUtc >= candidate.ObservedAtUtc &&
                         c.CloseTimeUtc <= evidence.AsOfUtc))
            {
                if (candle.OpenTimeUtc != priorClose)
                    return new(candidate, "RetentionGap", candle.CloseTimeUtc);
                if (upper ? candle.Close >= candidate.Reference.Price : candle.Close <= candidate.Reference.Price)
                    return new(candidate, "StrictInteriorLost", candle.CloseTimeUtc);
                if (NasdaqH4ScenarioResearch.HasOpposingPenetration(evidence, candidate.Reference.Kind, [candle]))
                    return new(candidate, "OpposingStructurePenetrated", candle.CloseTimeUtc);
                if (evidence.ContextEvents.Any(e => e.ObservedAtUtc == candle.CloseTimeUtc))
                    return new(candidate, "SupersededByStructuralEvent", candle.CloseTimeUtc);
                priorClose = candle.CloseTimeUtc;
            }
            return priorClose == evidence.AsOfUtc
                ? new(candidate, "RetainedThroughPreparation", null)
                : new(candidate, "MissingPreparationCoverage", null);
        }
    }
}
