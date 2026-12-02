using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqH4WickfillSequence(H4CausalContextEvent Breakout, Candle Retracement,
    Candle Renewal, H4WickObservation Wick, string Status)
{
    public DateTimeOffset ObservedAtUtc => Renewal.CloseTimeUtc;
}

public sealed record NasdaqH4WickfillAssessment(NasdaqH4ScenarioAssessment Scenario,
    NasdaqH4WickfillSequence? SelectedWickfill, IReadOnlyList<NasdaqH4WickfillSequence> ObservedSequences);

public sealed record NasdaqH4WickfillArm(NasdaqH4WickfillAssessment Assessment, NasdaqH4LiquidityArm Progression);

public sealed record NasdaqH4WickfillComparison(NasdaqH4FakeoutComparison Frozen,
    IReadOnlyList<NasdaqH4WickfillArm> WickfillArms)
{
    public const string CandidateId = "EXP-NQ-H4-WICKFILL-RENEWAL-V1";
    public const string Version = "1.0.0";

    public NasdaqH4ScenarioComparison ToSimulationComparison() => new(Frozen.Frozen.Baseline,
        WickfillArms.Select(arm => new NasdaqH4ScenarioArm(arm.Assessment.Scenario, arm.Progression)).ToArray());
}

internal static class NasdaqH4WickfillResearch
{
    internal static NasdaqH4WickfillAssessment Assess(H4CausalContextObservation evidence,
        NasdaqH4ScenarioAssessment fallback)
    {
        var sequences = Observe(evidence);
        var fullAtPreparation = sequences.Where(sequence => sequence.ObservedAtUtc == evidence.AsOfUtc &&
            sequence.Status == "FullWickReach").ToArray();
        if (fullAtPreparation.Length == 0 || NasdaqH4ScenarioResearch.PreparationBlock(evidence) is not null)
            return new(fallback, null, sequences);

        if (fullAtPreparation.Length != 1 || evidence.ContextState == H4CausalContextState.Ambiguous ||
            evidence.ContextEvents.Any(item => item.ObservedAtUtc == evidence.AsOfUtc))
            return new(Update("AmbiguousWickfillPreparationScenario", null, H4CausalContextState.Ambiguous), null, sequences);

        var selected = fullAtPreparation[0];
        return new(Update("WickfillContinuationHypothesis", selected.Breakout.Direction, H4CausalContextState.Observed),
            selected, sequences);

        NasdaqH4ScenarioAssessment Update(string status, H4ResearchDirection? direction, H4CausalContextState context) =>
            fallback with
            {
                Decision = fallback.Decision with { Status = status, Direction = direction, Context = context },
                SelectedScenario = null,
                WickfillStatus = status
            };
    }

    internal static IReadOnlyList<NasdaqH4WickfillSequence> Observe(H4CausalContextObservation evidence)
    {
        var candles = evidence.ClosedSourceCandles;
        var breakouts = evidence.ContextEvents.Where(item => item.Kind == H4CausalContextKind.Breakout)
            .ToLookup(item => item.ObservationCandle.OpenTimeUtc);
        var observed = new List<NasdaqH4WickfillSequence>();
        for (var index = 2; index < candles.Count; index++)
        {
            var extension = candles[index - 2];
            var retracement = candles[index - 1];
            var renewal = candles[index];
            foreach (var breakout in breakouts[extension.OpenTimeUtc])
            {
                var wick = EvaluateH4ContextCandidateUseCase.Wick(renewal, extension, breakout.Reference.Kind);
                var status = Classify(evidence, breakout, retracement, renewal, wick);
                observed.Add(new(breakout, retracement, renewal, wick, status));
            }
        }
        return observed.AsReadOnly();
    }

    private static string Classify(H4CausalContextObservation evidence, H4CausalContextEvent breakout,
        Candle retracement, Candle renewal, H4WickObservation wick)
    {
        var extension = breakout.ObservationCandle;
        if (extension.CloseTimeUtc != retracement.OpenTimeUtc || retracement.CloseTimeUtc != renewal.OpenTimeUtc)
            return "DiscontinuousWickfillSequence";
        if (wick.Length == 0)
            return "NoReferenceWick";

        var upper = breakout.Reference.Kind == H4PivotKind.High;
        bool Beyond(decimal price, decimal level) => upper ? price > level : price < level;
        if (!Beyond(wick.Base!.Value, retracement.Close) || !Beyond(retracement.Close, breakout.Reference.Price) ||
            !Beyond(wick.Extreme!.Value, upper ? retracement.High : retracement.Low))
            return "DistinctRetracementNotObserved";
        if (NasdaqH4ScenarioResearch.HasOpposingPenetration(evidence, breakout.Reference.Kind, [extension, retracement, renewal]))
            return "WickfillSequenceOpposingPenetration";
        if (wick.Outcome != H4WickOutcome.FullyReached)
            return wick.Outcome.ToString();
        return Beyond(renewal.Close, wick.Base.Value) ? "FullWickReach" : "FullReachWithoutRenewalClose";
    }
}
