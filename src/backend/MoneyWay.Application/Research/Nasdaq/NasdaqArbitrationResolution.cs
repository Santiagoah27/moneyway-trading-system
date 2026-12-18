using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record ArbitrationDecisionKey(string Candidate, string Anchor, string Event, string Reference,
    string Validity, string Continuation, DateTimeOffset Cut, string Signal, string Protection, NasdaqEntryGeometry Geometry);

public sealed record ArbitrationObservation(string State, DateTimeOffset? Fvg, DateTimeOffset? Pullback,
    DateTimeOffset? Realignment, DateTimeOffset? Invalidated, string? Continuation, string? ProtectionState,
    NasdaqEntryGeometry? Geometry, string? StopId, IReadOnlyList<string>? TargetIds);

public sealed record ArbitrationResolution(string Ordering, bool Shared, bool Independent, string Abstention)
{
    public bool GrantsStrategicProgression => false;
    public bool AttemptReserved => false;
    public bool CanonicalAdmissionPermitted => false;
}

public static class NasdaqArbitrationResolution
{
    public const string Id = "EXP-NQ-CAUSAL-ARBITRATION-RESOLUTION-V1";
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);

    // The caller supplies a complete first-event prefix, never an outcome-selected subset.
    public static string First(DateTimeOffset at, IEnumerable<NasdaqConfirmationAssertion> input, bool complete,
        NasdaqObservedCandle? revision = null)
    {
        if (!complete) return "IncompletePrefix";
        var visible = input.Where(a => a.AvailableAtUtc <= at && a.Evidence.ConfirmedAtUtc <= at)
            .GroupBy(a => a.Evidence.ConfirmedAtUtc).OrderBy(g => g.Key).ToArray();
        if (visible.Length == 0) return "Unavailable";
        var first = visible[0];
        var comparison = NasdaqSimultaneousConfirmationResearch.Evaluate(at, first,
            NasdaqConfirmationScope.SharedClose, CrossingM5Order.CrossingBeforeConfirmation, revision);
        var events = comparison.StructuralChanges.Concat(comparison.Inversions).ToArray();
        if (comparison.Reason is not ("SingleBranch" or "SharedConfirmationClose" or "DistinctStructuralReferences") ||
            events.Sum(e => e.Assertions.Count) != first.Count()) return "Unverified";
        if (events.Length != 1) return "EqualCloseUnknownOrder";
        if (visible.Length > 1 && first.Max(a => a.AvailableAtUtc) >= visible[1].Key)
            return "LateSupport";
        return events[0].Assertions[0].Evidence.Kind.ToString();
    }

    public static ArbitrationResolution Resolve(NasdaqIntegratedReference lane, DateTimeOffset at)
    {
        if (lane.CandidateId is null || lane.Crossing is null || lane.Replacement is not { Compatible: true } active ||
            lane.OriginalAnchor is null || active.Order != CrossingM5Order.CrossingBeforeConfirmation ||
            active.Arbitration.AsOfUtc != at || lane.EvaluatedM5 is null || lane.EvaluatedM5.AvailableAtUtc > at ||
            lane.Invalidation?.Confirmed == true || lane.Target?.Status == "ActiveTargetReached")
            return new("Unavailable", false, false, "MissingOrInvalidContext");
        var a = active.Arbitration;
        var assertions = a.StructuralChanges.Concat(a.Inversions).SelectMany(e => e.Assertions).ToArray();
        if (assertions.Length == 0 || assertions.Any(x => x.Context?.Crossing.EvidenceId != lane.Crossing.EvidenceId ||
            x.Context.Anchor.EvidenceId != lane.OriginalAnchor.EvidenceId ||
            x.Evidence.ConfirmedAtUtc != lane.EvaluatedM5.Candle.CloseTimeUtc || x.AvailableAtUtc > at))
            return new("Unavailable", false, false, "IncompleteBinding");
        var revision = active.Anchor.EvidenceId == lane.OriginalAnchor.EvidenceId ? null : active.Anchor;
        var order = First(at, assertions, true, revision);
        var shared = a.JointConfirmation != null && a.Reason == "SharedConfirmationClose";
        var independent = order == "EqualCloseUnknownOrder" && (shared ||
            a.Reason == "SingleBranch" && a.StructuralChanges.Count == 0 && a.Inversions.Count > 1);
        return new(order, shared, independent, a.StructuralChanges.Count > 1 ? "DistinctStructuralReferences" :
            independent ? "BranchSpecificRequirements" : "NoUniqueContext");
    }

    public static string Reconcile(IEnumerable<ArbitrationDecisionKey> decisions, DateTimeOffset at)
    {
        var keys = decisions.Where(k => k.Cut <= at).Distinct().ToArray();
        if (keys.Length == 0) return "NoDecision";
        if (keys.Select(k => k.Candidate).Distinct().Count() > 1) return "CompetingCandidates";
        if (keys.Length > 1) return "BranchConflict";
        return "SingleIdentityOnly";
    }

    public static ArbitrationObservation Observe(NasdaqDownstreamReport report, NasdaqDownstreamBranch branch,
        DateTimeOffset at)
    {
        if (!report.Branches.Contains(branch) || at.Offset != TimeSpan.Zero || report.Upstream.Steps[^1].AsOfUtc > at)
            throw new ArgumentException("Expected a visible branch of this setup.");
        DateTimeOffset? fvg = null, pullback = null, invalid = null;
        string? continuation = null;
        var state = "NoEvidence";
        foreach (var cut in branch.Cuts.TakeWhile(c => c.AsOfUtc <= at))
        {
            state = cut.State;
            if (state is "TriggerContextInvalidated" or "OppositeTakeObserved" or "ActiveTargetReached" or
                "ContinuationInverted" or "MaterialEventsAtSameCut")
            {
                invalid = cut.AsOfUtc;
                break;
            }
            if (state is not ("WaitingForContinuationFvg" or "WaitingForPullback" or "WaitingForRealignment"
                or "DocumentaryRealignment" or "TargetNotEstablished")) break;
            if (cut.Continuation is { } zone)
            {
                fvg ??= cut.AsOfUtc;
                continuation ??= zone.Formation.Id;
            }
            if (cut.Scan?.Attempts.Count > 0) pullback ??= cut.AsOfUtc;
            if (state == "DocumentaryRealignment")
                return Protect(report, branch, cut, fvg, pullback, continuation);
            if (state == "TargetNotEstablished") break;
        }
        return new(state, fvg, pullback, null, invalid, continuation, null, null, null, null);
    }

    // Read-only projection of Integrated V1's post-arbitration geometry predicates.
    // Never manufacture a DocumentaryReady source or an entry report for a tied setup.
    private static ArbitrationObservation Protect(NasdaqDownstreamReport report, NasdaqDownstreamBranch branch,
        NasdaqDownstreamCut decision, DateTimeOffset? fvg, DateTimeOffset? pullback, string? continuation)
    {
        ArbitrationObservation Wait(string reason) => new(decision.State, fvg, pullback, decision.AsOfUtc, null,
            continuation, reason, null, null, null);
        if (decision.Scan is not { FirstRealignmentUtc: { } close } scan || decision.Continuation is null ||
            decision.TargetContact is not null || decision.OppositeTake is not null ||
            report.Source.Target is not { Status: "Tracking", Selected: { } objective } ||
            objective.SelectedAtUtc > decision.AsOfUtc || close > decision.AsOfUtc)
            return Wait("IncompleteDocumentarySequence");
        var attempts = scan.Attempts.Where(a => a.WindowEligible && a.ConfirmedAtUtc == close).ToArray();
        if (attempts.Length != 1 || attempts[0].Realignment is not { } signal ||
            attempts[0].StartUtc < decision.Continuation.Formation.FormationUtc ||
            attempts[0].ObservedAtUtc >= close) return Wait("RealignmentOrderUnresolved");

        var rows = branch.Cuts.TakeWhile(c => c.Sequence <= decision.Sequence).SelectMany(c => c.Evidence)
            .Where(r => r.Candle.CloseTimeUtc <= close).ToArray();
        var observed = rows.SingleOrDefault(r => r.Candle.Timeframe == M1 && r.Candle.CloseTimeUtc == close);
        if (observed is null || observed.Candle.Open != signal.Open || observed.Candle.Close != signal.Close ||
            observed.Candle.High != signal.High || observed.Candle.Low != signal.Low ||
            rows.Any(r => r.AvailableAtUtc > decision.AsOfUtc ||
            r.Candle.CloseTimeUtc > r.AvailableAtUtc)) return Wait("EntryEvidenceUnavailable");
        CandleSeries Series(Timeframe frame) => new(signal.ProviderId, signal.Symbol, frame,
            rows.Where(r => r.Candle.Timeframe == frame).OrderBy(r => r.Candle.OpenTimeUtc).Select(r => r.Candle));
        var five = Series(M5);
        var one = Series(M1);
        var direction = branch.Trigger.Direction;
        var stop = new EvaluateM5StructuralStopLossCandidateUseCase().Execute(five, signal, direction,
            NasdaqConditionalH1TradeSimulation.StopProfile, decision.Provenance);
        var pivot = NasdaqActiveStructuralStop.Select(stop, five);
        var target = NasdaqStructuralTakeProfitCandidate.Swings(stop, five, []);
        var contacts = target.Candidates.Where(c => target.SelectedIds.Contains(c.Id)).ToDictionary(c => c.Id,
            c => NasdaqActiveStructuralTarget.ObserveContact(five, one, c.Pivot!.ExtremeCloseUtc, close,
                c.Price!.Value, direction == M5FvgDirection.Bullish));
        var status = stop.SourceGaps.Count > 0 ? "MissingStructuralEvidence" :
            pivot is null || pivot.ConfirmedAtUtc > close ? "ActiveStructuralStopUnavailable" :
            target.TargetPrice is null || contacts.Count == 0 ? "StructuralTargetUnavailable" :
            contacts.Values.Any(s => s == "Unknown") ? "TargetContactUnknown" :
            contacts.Values.Any(s => s != "Untouched") ? "StructuralTargetConsumed" : "DocumentaryGeometry";
        NasdaqEntryGeometry? geometry = null;
        if (status == "DocumentaryGeometry")
        {
            geometry = NasdaqIntegratedEntry.Measure(direction, stop.CloseReference.Price, pivot!.Price, target.TargetPrice!.Value);
            if (geometry is null) status = "InvalidGeometry";
        }

        return new(decision.State, fvg, pullback, decision.AsOfUtc, null, continuation,
            status, geometry, pivot?.Id, target.SelectedIds.ToArray());
    }
}
