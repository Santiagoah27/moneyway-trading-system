using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqProspectiveLifecycleCandle(NasdaqProspectiveDecisionCandle Candle,
    DateTimeOffset DiscoveryHostUtcCandidate);

internal sealed record NasdaqProspectiveLifecycleStep(NasdaqConditionalLifecycleTransition NominalTransition,
    NasdaqProspectiveLifecycleCandle Evidence, DateTimeOffset PrefixAvailableByUtc);

internal sealed record NasdaqProspectiveLifecycleTiming(int AnchorRevisions, decimal DirectionalDisplacement,
    TimeSpan InitialTakeToFinalAnchor, TimeSpan? FinalAnchorToM5Confirmation, TimeSpan? M5ConfirmationToRealignment);

internal sealed record NasdaqProspectiveLifecycleBracket(DateTimeOffset AsOfUtc, DateTimeOffset? SignalAvailableByUtc,
    NasdaqConditionalH1BracketEvaluation? NominalGeometry, string? Blocker)
{
    public bool StructurallyEligible => NominalGeometry?.BracketEligible == true && Blocker is null;
}

internal sealed record NasdaqProspectiveLifecycleLane(string CandidateId, string Version, string? Blocker,
    IReadOnlyList<NasdaqProspectiveLifecycleStep> Steps, NasdaqConditionalLifecycleProjectionV2? NominalProjection,
    IReadOnlyList<NasdaqConditionalLifecycleTakeGroup> AnchorHistory,
    IReadOnlyList<NasdaqConditionalLifecycleTakeMember> CompatibleTakes,
    NasdaqProspectiveLifecycleTiming? NominalTiming, NasdaqProspectiveLifecycleBracket? Bracket);

internal sealed record NasdaqProspectiveLifecycleReport(string Status, string? Reason, DateTimeOffset AsOfUtc,
    DateTimeOffset EffectivePreparationUtc, string ClockBasisSha256, int NativeMinusUtcSeconds, double ClockRadiusMs,
    IReadOnlyList<NasdaqProspectiveLifecycleCandle> Evidence, IReadOnlyList<NasdaqProspectiveLifecycleLane> Lanes)
{
    public string CandidateId => NasdaqProspectiveLifecycleResearch.CandidateId;
    public string DecisionScope => "ConditionalResearchOnly";
    public bool QualifiedProspectiveDecision => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? CompositionId { get; init; }
}

internal static class NasdaqProspectiveLifecycleResearch
{
    internal const string CandidateId = "EXP-NQ-PROSPECTIVE-LIFECYCLE-RESEARCH-V1";

    internal static NasdaqProspectiveLifecycleReport Evaluate(DateTimeOffset at, DateOnly date, DateTimeOffset effective,
        string clockBasisSha256, int offset, double radius, IReadOnlyList<CandleSeries> series,
        IReadOnlyList<NasdaqProspectiveDecisionCandle> prefix, IReadOnlyDictionary<long, Mt5LocalReceiptLabel> discoveries,
        NasdaqConditionalClosureAdmission? conditionalClosure = null)
    {
        var conditionalInventory = conditionalClosure?.Inventory;
        var evidence = new List<NasdaqProspectiveLifecycleCandle>();
        NasdaqProspectiveLifecycleLane[] lanes = [];
        NasdaqProspectiveLifecycleReport Report(string status, string? reason) =>
            new(status, reason, at, effective, clockBasisSha256, offset, radius, evidence.ToArray(), lanes)
            { CompositionId = conditionalInventory is null ? null : NasdaqConditionalProviderClosure.CandidateId };

        foreach (var bar in prefix.Where(bar => bar.Timeframe is "H1" or "M5" or "M1"))
        {
            if (!discoveries.TryGetValue(bar.Sequence, out var label) || label.Sha256 != bar.ReceiptSha256 ||
                label.ObservedAtHostUtcCandidate > bar.AvailableBy || bar.AvailableBy > at || bar.NominalClose > at)
                return Report("Abstained", "LifecyclePrefixReceiptNotObservable");
            evidence.Add(new(bar, label.ObservedAtHostUtcCandidate));
        }

        var h1 = Series("H1");
        var m5 = Series("M5");
        var m1 = Series("M1");
        var provenance = conditionalClosure is null ? CandidateId + "/" + clockBasisSha256 :
            NasdaqConditionalProviderClosure.CandidateId + "/" + conditionalClosure.Trace.ProvenanceSha256 + "/" + clockBasisSha256;
        var request = new NasdaqConditionalLifecycleRequest(date, at, h1, m5, m1, provenance);
        var byClose = evidence.ToDictionary(item => (item.Candle.Timeframe, item.Candle.NominalClose));
        // A recovered slot can delay the availability of all dependent transitions.
        var frontier = effective;
        var availableThrough = new Dictionary<DateTimeOffset, DateTimeOffset>();
        foreach (var group in evidence.GroupBy(item => item.Candle.NominalClose).OrderBy(group => group.Key))
        {
            frontier = group.Select(item => item.Candle.AvailableBy).Append(frontier).Max();
            availableThrough.Add(group.Key, frontier);
        }
        lanes = [Review(Project(request, false), false), Review(Project(request, true), true)];
        var reason = lanes.All(lane => lane.Blocker is not null)
            ? string.Join(" | ", lanes.Select(lane => lane.Blocker).Distinct(StringComparer.Ordinal))
            : null;
        return Report(reason is null ? "ResearchDecisionEvaluated" : "Abstained", reason);

        CandleSeries Series(string frame) => series.Single(stream => stream.Timeframe == NasdaqEvidenceCoverage.Timeframes[frame]);

        NasdaqConditionalLifecycleProjectionV2 Project(NasdaqConditionalLifecycleRequest input, bool revisions) =>
            (NasdaqConditionalLifecycleProjectionV2)new NasdaqConditionalH1LifecycleProjector().Project(input,
                groupSameSideTakes: true, reviseSweepAnchor: revisions, admittedOffsetSeconds: offset, conditionalInventory: conditionalInventory);

        NasdaqProspectiveLifecycleLane Review(NasdaqConditionalLifecycleProjectionV2 projection, bool revisions)
        {
            var steps = new List<NasdaqProspectiveLifecycleStep>();
            DateTimeOffset? previous = null;
            foreach (var transition in projection.Transitions)
            {
                if (transition.Candle is not { } candle) continue;
                var frame = candle.Timeframe == m5.Timeframe ? "M5" : "M1";
                if (!byClose.TryGetValue((frame, candle.CloseTimeUtc), out var observed) ||
                    observed.Candle.NativeOpen.Raw != transition.NativeOpen)
                    return Abstain("LifecycleTransitionReceiptUnavailable/" + transition.Reason);
                var knownBy = availableThrough.GetValueOrDefault(transition.AtUtc, availableThrough[candle.CloseTimeUtc]);
                if (transition.Reason is "DecisiveTakeAndTargetFixed" or "CompatibleSweepAnchorRevised" or
                    "UniqueM5TriggerObserved" or "PullbackObserved" or "FirstEligibleRealignmentObserved")
                {
                    if (observed.Candle.HistoricalWarmup || observed.Candle.EarliestOpen is not { } open || open < effective)
                        return Abstain("TrackedTransitionRequiresLiveEvidence/" + transition.Reason);
                    if (previous >= candle.CloseTimeUtc.AddMilliseconds(-radius))
                        return Abstain("TrackedTransitionOrderAmbiguous/" + transition.Reason);
                    previous = knownBy;
                }
                steps.Add(new(transition, observed, knownBy));
            }

            var v3 = projection as NasdaqConditionalLifecycleProjectionV3;
            var anchors = v3?.AnchorHistory ?? (projection.InitiatingTakeGroup is { } take ? [take] : []);
            return new(projection.CandidateId, projection.Version,
                projection.State == NasdaqConditionalLifecycleState.InsufficientEvidence ? projection.Reason : null,
                steps.ToArray(), projection, anchors, v3?.CompatibleTakes ?? [], Timing(projection, anchors),
                ReviewBracket(projection, revisions));

            NasdaqProspectiveLifecycleLane Abstain(string reason) =>
                new(projection.CandidateId, projection.Version, reason, steps.ToArray(), null, [], [], null, null);
        }

        NasdaqProspectiveLifecycleBracket ReviewBracket(NasdaqConditionalLifecycleProjectionV2 projection, bool revisions)
        {
            if (projection.State != NasdaqConditionalLifecycleState.EligibleForProtectionAndReservationEvaluation ||
                projection.Realignment?.Realignment is not { } signal)
                return new(at, null, null, projection.State switch
                {
                    NasdaqConditionalLifecycleState.WaitingForLiquidityTake => "LiquidityTakeUnavailable",
                    NasdaqConditionalLifecycleState.WaitingForM5Confirmation => "M5ConfirmationUnavailable",
                    NasdaqConditionalLifecycleState.WaitingForM1Realignment => "M1RealignmentUnavailable",
                    _ => projection.Reason
                });

            var signalCut = signal.CloseTimeUtc;
            var signalAvailableBy = byClose[("M1", signalCut)].Candle.AvailableBy;
            if (availableThrough[signalCut] > signalAvailableBy)
                return new(at, signalAvailableBy, null, "BracketPrefixNotObservableAtSignalReceipt");
            var exact = request with { AsOfUtc = signalCut, H1 = Through(h1), M5 = Through(m5), M1 = Through(m1) };
            var signalProjection = Project(exact, revisions);
            if (signalProjection.SequenceId != projection.SequenceId ||
                signalProjection.Realignment?.Id != projection.Realignment.Id ||
                signalProjection.Trigger?.MarketEventId != projection.Trigger?.MarketEventId)
                return new(at, signalAvailableBy, null, "ExactReceiptBoundLifecycleRealignmentUnavailable");
            var bracket = NasdaqConditionalH1BracketEligibility.Evaluate(signalProjection, exact.H1, exact.M5, conditionalInventory);
            var blocker = bracket.BracketEligible
                ? NasdaqSessionAttemptReservationV2.CheckStop(bracket.StopLoss?.Selected,
                    projection.Direction == M5FvgDirection.Bullish, signalCut, m5, at)
                : string.Join(" | ", bracket.RejectionReasons);
            return new(at, signalAvailableBy, bracket, blocker);

            CandleSeries Through(CandleSeries stream) => new(stream.ProviderId, stream.Symbol, stream.Timeframe,
                stream.Candles.TakeWhile(candle => candle.CloseTimeUtc <= signalCut));
        }
    }

    private static NasdaqProspectiveLifecycleTiming? Timing(NasdaqConditionalLifecycleProjectionV2 projection,
        IReadOnlyList<NasdaqConditionalLifecycleTakeGroup> anchors)
    {
        if (anchors.Count == 0) return null;
        var first = anchors[0].Candle;
        var last = anchors[^1].Candle;
        var trigger = projection.Trigger?.Candle.CloseTimeUtc;
        var displacement = projection.Direction == M5FvgDirection.Bullish ? first.Low - last.Low : last.High - first.High;
        return new(anchors.Count - 1, displacement, last.CloseTimeUtc - first.CloseTimeUtc,
            trigger - last.CloseTimeUtc, projection.Realignment?.ConfirmedAtUtc - trigger);
    }
}
