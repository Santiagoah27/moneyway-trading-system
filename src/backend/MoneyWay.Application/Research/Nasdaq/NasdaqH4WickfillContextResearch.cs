using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqH4WickfillContextSequence(H4CausalContextEvent Breakout, Candle? Retracement,
    DateTimeOffset ObservedAtUtc, H4WickObservation Wick, string Status);

public sealed record NasdaqH4WickfillContextArm(NasdaqH4ScenarioArm Scenario,
    NasdaqH4WickfillContextSequence? Selected, IReadOnlyList<NasdaqH4WickfillContextSequence> Sequences, string Status);

public sealed record NasdaqH4WickfillContextComparison(NasdaqH4WickfillComparison Frozen,
    IReadOnlyList<NasdaqH4WickfillContextArm> ContextArms)
{
    public const string CandidateId = "EXP-NQ-H4-WICKFILL-CONTEXT-V1";
    public NasdaqH4ScenarioComparison ToSimulationComparison() =>
        new(Frozen.Frozen.Frozen.Baseline, ContextArms.Select(arm => arm.Scenario).ToArray());
}

internal static class NasdaqH4WickfillContextResearch
{
    internal static (NasdaqH4ScenarioAssessment Scenario, NasdaqH4WickfillContextSequence? Selected,
        IReadOnlyList<NasdaqH4WickfillContextSequence> Sequences, string Status) Assess(
        H4CausalContextObservation evidence, NasdaqH4WickfillAssessment frozen)
    {
        var sequences = evidence.ContextEvents.Where(e => e.Kind == H4CausalContextKind.Breakout &&
                e.ObservedAtUtc <= evidence.AsOfUtc)
            .Select(Observe).ToArray();
        var confirmed = sequences.Where(s => s.Status == "FullWickReach" && s.ObservedAtUtc == evidence.AsOfUtc).ToArray();
        var block = NasdaqH4ScenarioResearch.PreparationBlock(evidence);
        if (block is not null)
            return (frozen.Scenario, null, sequences, block);
        if (frozen.Scenario.SelectedScenario is not null || frozen.SelectedWickfill is not null ||
            evidence.ContextState == H4CausalContextState.Ambiguous ||
            evidence.ContextEvents.Any(e => e.ObservedAtUtc == evidence.AsOfUtc))
            return (frozen.Scenario, null, sequences, "FrozenScenarioOrCompetingEvent");
        if (confirmed.Length != 1)
            return (frozen.Scenario, null, sequences, confirmed.Length > 1 ? "AmbiguousWickfillOrigins" : "NoRenewalAtPreparation");

        var selected = confirmed[0];
        const string status = "WickfillContextContinuationHypothesis";
        return (frozen.Scenario with
        {
            Decision = frozen.Scenario.Decision with { Status = status, Direction = selected.Breakout.Direction, Context = H4CausalContextState.Observed },
            WickfillStatus = status
        }, selected, sequences, status);

        NasdaqH4WickfillContextSequence Observe(H4CausalContextEvent breakout)
        {
            var extension = breakout.ObservationCandle;
            var side = breakout.Reference.Kind;
            var upper = side == H4PivotKind.High;
            bool Beyond(decimal price, decimal level) => upper ? price > level : price < level;
            var wick = EvaluateH4ContextCandidateUseCase.Wick(extension, extension, side);
            Candle? retracement = null;
            var prior = extension;
            if (wick.Length == 0) return Result("NoReferenceWick");
            if (NasdaqH4ScenarioResearch.HasOpposingPenetration(evidence, side, [extension]))
                return Result("OpposingStructurePenetrated");

            var status = "AwaitingRetracement";
            foreach (var candle in evidence.ClosedSourceCandles.Where(c =>
                         c.OpenTimeUtc >= extension.CloseTimeUtc && c.CloseTimeUtc <= evidence.AsOfUtc))
            {
                var contiguous = candle.OpenTimeUtc == prior.CloseTimeUtc;
                prior = candle;
                if (!contiguous) return Result("DiscontinuousWickfillSequence");
                if (!Beyond(candle.Close, breakout.Reference.Price)) return Result("BreakoutSideLost");
                if (NasdaqH4ScenarioResearch.HasOpposingPenetration(evidence, side, [candle]))
                    return Result("OpposingStructurePenetrated");
                if (evidence.ContextEvents.Any(e => e.ObservedAtUtc == candle.CloseTimeUtc))
                    return Result("SupersededByStructuralEvent");

                wick = EvaluateH4ContextCandidateUseCase.Wick(candle, extension, side);
                var reachedTip = !Beyond(wick.Extreme!.Value, upper ? candle.High : candle.Low);
                if (retracement is null)
                {
                    if (reachedTip) return Result("TipReachedBeforeRetracement");
                    if (!Beyond(wick.Base!.Value, candle.Close)) continue;
                    retracement = candle;
                    status = "AwaitingRenewal";
                    continue;
                }

                if (reachedTip)
                    return Result(wick.Outcome == H4WickOutcome.GapAmbiguous ? "GapAmbiguous" :
                        Beyond(candle.Close, wick.Base!.Value) ? "FullWickReach" : "FullReachWithoutRenewalClose");
                status = wick.Outcome == H4WickOutcome.PartiallyReached ? "PartialRenewal" : "AwaitingRenewal";
            }
            return Result(status);

            NasdaqH4WickfillContextSequence Result(string outcome) => new(breakout, retracement, prior.CloseTimeUtc, wick, outcome);
        }
    }
}
