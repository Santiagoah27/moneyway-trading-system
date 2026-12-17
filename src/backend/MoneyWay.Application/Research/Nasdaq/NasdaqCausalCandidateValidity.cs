using System.Text.Json;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqAnchorAssessment(NasdaqObservedCandle Anchor, DateTimeOffset FreezeUtc,
    IReadOnlyList<ContextualStructuralSelection> References, IReadOnlyList<M5ConfirmationDiagnostic> Assertions,
    IReadOnlyList<M5SequenceConfirmation> Claims, CrossingM5Order Order, NasdaqConfirmationComparison Arbitration,
    string State)
{
    public bool Compatible => State == "DocumentaryConfirmation";
    public bool Terminal => State != "Waiting";
}

public sealed record NasdaqCandidateInvalidation(string Reason, NasdaqObservedCandle? Evidence,
    IReadOnlyList<string> References, NasdaqConditionalLifecycleTarget? Target)
{
    public bool Confirmed => Reason == "ActiveTargetReached";
}

public sealed record NasdaqCandidateTransition(NasdaqFollowUpCut Cut, bool ExceedsOriginal, bool ExceedsCurrent,
    bool Replaced, NasdaqAnchorAssessment A, NasdaqAnchorAssessment B, NasdaqAnchorAssessment C,
    NasdaqCandidateInvalidation Invalidation, NasdaqTradingWindowComparison Windows)
{
    public string Validity => Invalidation.Confirmed ? "Invalidated" : "unresolved";
}

public sealed record NasdaqCandidateValidityReport(IReadOnlyList<NasdaqCandidateTransition> Transitions, string Stop)
{
    public string CandidateId => NasdaqCausalCandidateValidity.CandidateId;
    public bool GrantsStrategicProgression => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool HumanValidationRequired => true;
}

public static class NasdaqCausalCandidateValidity
{
    public const string CandidateId = "EXP-NQ-CAUSAL-CANDIDATE-VALIDITY-V1";
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);

    public static NasdaqCandidateValidityReport Compare(DateOnly day, IEnumerable<NasdaqFollowUpCut> prefixes,
        NasdaqConditionalLifecycleTarget? establishedTarget = null)
    {
        var timeline = new List<NasdaqCandidateTransition>();
        NasdaqCandidateValidityReport Stop(string reason) => new(timeline.AsReadOnly(), reason);
        foreach (var cut in prefixes)
        {
            var previous = timeline.LastOrDefault();
            if (NasdaqCrossingConfirmationFollowUp.ValidateNext(day, previous?.Cut, cut) is { } blocker)
                return Stop(blocker);
            var binding = cut.Binding;
            var bar = cut.EvaluatedM5!;
            var original = binding.Anchor!;
            var active = previous?.B.Anchor ?? original;
            var high = binding.Reference!.HighSide;
            var windows = NasdaqTradingWindowAlignment.Evaluate(cut.AsOfUtc, cut.AsOfUtc);
            if (windows.Candidate?.WithinNewSetupAndEntryTimeWindow != true) return Stop("OutsideWindow");
            if (cut.Tracking is null || cut.Tracking.CutoffUtc != cut.AsOfUtc ||
                bar.AvailableAtUtc > cut.AsOfUtc || cut.Prefix.Any(r => r.AvailableAtUtc > cut.AsOfUtc))
                return Stop("UnverifiedPrefix");
            var extends = NasdaqConditionalH1LifecycleProjectorV3.Extends(bar.Candle, active.Candle, high);
            var invalidation = previous?.C.Terminal == true ? previous.Invalidation :
                CheckInvalidation(cut, establishedTarget);
            var baseline = Original(cut);
            var a = previous?.A.Terminal == true ? previous.A : baseline;
            var c = previous?.C.Terminal == true ? previous.C : invalidation.Confirmed
                ? baseline with { State = "Invalidated" } : Original(cut, checkOpposite: false);
            var b = previous?.B.Terminal == true ? previous.B :
                active.EvidenceId == original.EvidenceId ? baseline : Reevaluate(cut, active);
            if (b is null) return Stop("ReplacementSweepEvidenceUnavailable");
            if (previous is not null && !previous.B.Terminal &&
                JsonSerializer.Serialize(previous.B.References) != JsonSerializer.Serialize(b.References))
                return Stop("ChangedStructuralEvidence");

            var replaced = false;
            if (previous?.B.Terminal != true && extends)
            {
                var revised = Reevaluate(cut, bar);
                if (revised is null) return Stop("ReplacementSweepEvidenceUnavailable");
                if (b.Claims.Count > 0 || revised.Claims.Count > 0 || cut.OppositeTakes.Count > 0)
                    b = b with { State = "MaterialEventsAtSameCut" };
                else
                {
                    b = revised;
                    replaced = true;
                }
            }
            timeline.Add(new(cut, cut.ExtendsOriginal, extends, replaced, a, b, c, invalidation, windows));
            if (a.Terminal && b.Terminal && c.Terminal) return Stop("BranchesComplete");
            if (bar.Candle.CloseTimeUtc == windows.Candidate.EndUtc.AddMinutes(-5)) return Stop("ExclusiveWindowEnd");
        }
        return Stop("AwaitingNextPrefix");
    }

    private static NasdaqAnchorAssessment Original(NasdaqFollowUpCut cut, bool checkOpposite = true)
    {
        var b = cut.Binding;
        var state = checkOpposite && cut.OppositeTakes.Count > 0 ? cut.InvalidationAssessment :
            b.Order == CrossingM5Order.ConfirmationUnavailable ? "Waiting" :
            b.Order == CrossingM5Order.CrossingBeforeConfirmation &&
            cut.Arbitration.Reason is "SingleBranch" or "SharedConfirmationClose" or "DistinctStructuralReferences"
                ? "DocumentaryConfirmation" : "UnresolvedConfirmation";
        return new(b.Anchor!, b.Contrast!.FirstDemonstratedCrossing!.Evidence.Candle.OpenTimeUtc,
            cut.References, cut.Assertions, b.Claims ?? [], b.Order, cut.Arbitration, state);
    }

    private static NasdaqAnchorAssessment? Reevaluate(NasdaqFollowUpCut cut, NasdaqObservedCandle active)
    {
        var tracking = cut.Tracking!;
        var binding = cut.Binding;
        var reference = tracking.References.Single(r => r.Reference.Category == binding.Category);
        var sweep = reference.Observations.SingleOrDefault(o => o.Candle.OpenTimeUtc == active.Candle.OpenTimeUtc &&
            o.Relationship.StrictPenetration);
        var five = cut.Prefix.Where(r => r.Candle.Timeframe == M5 && r.Candle.OpenTimeUtc >= tracking.RangeStartUtc).ToArray();
        // V3-style revision is observed at receipt. Only the preceding closed geometry is frozen.
        if (sweep is null || five.Any(r => r.Candle.CloseTimeUtc <= active.Candle.OpenTimeUtc &&
            r.AvailableAtUtc > active.AvailableAtUtc)) return null;
        var series = new CandleSeries(active.Candle.ProviderId, active.Candle.Symbol, M5, five.Select(r => r.Candle));
        var selection = new ContextualScEventSelection(CandidateId, "1.0.0", reference.Reference, "Selected",
            "Strict same-side extension of the existing crossing.", sweep, sweep, null, null, [], reference.ObservationCoverage);
        var sc = CompareContextualSwingScUseCase.EvaluateSelections(tracking, series, [selection]);
        var result = new EvaluateM5ContextualSequenceUseCase().Execute(cut.Provenance, sc, series,
            [NasdaqCausalCrossingM5Binding.Configuration]).Results.Single();
        if (result.SweepReason != "Eligible") return null;
        var bar = cut.EvaluatedM5!;
        var assertions = result.Confirmations.Where(c => c.Event.ConfirmedAtUtc == bar.Candle.CloseTimeUtc).ToArray();
        var claims = assertions.Where(c => c.DirectionCompatible && c.WithinWindow && c.Event.Verified &&
            c.Reason is "Eligible" or "SameSweepClose").Select(c => c.Event).ToArray();
        var crossing = binding.Contrast!.FirstDemonstratedCrossing!.Evidence;
        var order = NasdaqCausalCrossingM5Binding.CompareInterval(crossing.Candle, claims.FirstOrDefault()?.ConfirmedAtUtc);
        var context = new NasdaqConfirmationContext(reference.Reference.Id, crossing, binding.Anchor!, result.Direction!.Value,
            cut.Provenance, binding.FirstSupportingCutUtc!.Value);
        var support = cut.Prefix.Where(r => r.Candle.CloseTimeUtc <= bar.Candle.CloseTimeUtc).Max(r => r.AvailableAtUtc);
        var arbitration = NasdaqSimultaneousConfirmationResearch.Evaluate(cut.AsOfUtc,
            claims.Select(c => new NasdaqConfirmationAssertion(NasdaqConditionalLifecycleConfirmationEvidence.From(c),
                support, c.SourceReference, context)), NasdaqConfirmationScope.SharedClose, order, active);
        var state = cut.OppositeTakes.Count > 0 ? "OppositeTakeObserved" : claims.Length == 0 ? "Waiting" :
            arbitration.Reason is "SingleBranch" or "SharedConfirmationClose" or "DistinctStructuralReferences"
                ? "DocumentaryConfirmation" : "UnresolvedConfirmation";
        return new(active, active.AvailableAtUtc, sc.Comparisons.Select(c => c.StructuralReference)
            .OfType<ContextualStructuralSelection>().ToArray(), assertions, claims, order, arbitration, state);
    }

    private static NasdaqCandidateInvalidation CheckInvalidation(NasdaqFollowUpCut cut,
        NasdaqConditionalLifecycleTarget? target)
    {
        var bar = cut.EvaluatedM5!.Candle;
        var sell = cut.Binding.Reference!.HighSide;
        var minutes = cut.Prefix.Where(m => m.Candle.Timeframe == M1 && m.Candle.OpenTimeUtc >= bar.OpenTimeUtc &&
            m.Candle.CloseTimeUtc <= bar.CloseTimeUtc).ToArray();
        if (target is not null && target.SelectedAtUtc >= cut.Binding.Anchor!.AvailableAtUtc &&
            target.SelectedAtUtc <= cut.AsOfUtc && target.References.Count > 0 &&
            target.References.All(r => r.HighSide != sell && r.Price == target.Price && r.AvailableAtUtc <= target.SelectedAtUtc &&
                cut.Tracking!.References.Any(t => t.Reference.Category == r.Category && t.Reference.Price == r.Price &&
                    t.Reference.HighSide == r.HighSide && t.Reference.OperatingDate == r.OperatingDate &&
                    JsonSerializer.Serialize(t.Reference.SourceCandles) == JsonSerializer.Serialize(r.SourceCandles))))
        {
            var hit = minutes.FirstOrDefault(m => m.Candle.OpenTimeUtc >= target.SelectedAtUtc &&
                (sell ? m.Candle.Low <= target.Price : m.Candle.High >= target.Price));
            if (hit is not null) return new("ActiveTargetReached", hit, target.References.Select(r => r.Id).ToArray(), target);
        }
        var opposite = minutes.FirstOrDefault(m => cut.Tracking!.References.Any(r =>
            cut.OppositeTakes.Contains(r.Reference.Category) &&
            AnalyzeLondonAsiaInteractionUseCase.ObserveSide(m.Candle, r.Reference.Price, r.Reference.HighSide).StrictPenetration));
        return new(opposite is null ? "NoEstablishedInvalidation" : "OppositeTakeRequiresValidatedDirection",
            opposite, cut.OppositeTakes, null);
    }
}
