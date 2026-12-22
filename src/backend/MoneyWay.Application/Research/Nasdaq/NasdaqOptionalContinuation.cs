using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record ContinuationDecision(string Key, string State, NasdaqDownstreamCut[] Cuts,
    NasdaqIntegratedEntryReport? Entry)
{
    public NasdaqDownstreamCut? Last => Cuts.LastOrDefault();
    public bool Supported => Entry?.Decision?.Continuation != null;
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
}

public sealed record ContinuationSlot(DateTimeOffset? Reserved, string[] Keys, string Reason,
    NasdaqResearchSimulationOutcome? Outcome, string? Convergence = null)
{
    public bool EntryAuthorized => false;
    public bool OperationalSignal => false;
    public bool CanonicalAdmissionPermitted => false;
}

// Only the verified Development cuts are shared with A. Never read its final state to choose a signal.
public static class NasdaqOptionalContinuation
{
    public const string Id = "EXP-NQ-OPTIONAL-CONTINUATION-CAUSAL-M1-V1";
    private static readonly Timeframe One = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);

    internal static DateTimeOffset Boundary(DateOnly day, TimeOnly time) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(time), NasdaqSupervisedSessionPolicy.Zone);

    internal static string? SupportBlocker(NasdaqDownstreamCut cut, string? selected, bool aligned)
    {
        var zone = cut.Continuation;
        var at = cut.AsOfUtc;
        if (cut.Diagnostics.Any(d => d.Reason is "MissingSourceBeforeFvg" or "Rejected" or "Conflict" or
            "DataUnavailable" or "InvalidSelectedEvidence")) return "UnusableSupport";
        if (selected != null && zone?.Formation.Id != selected) return "ContinuationIdentityLost";
        if (zone == null) return cut.Diagnostics.Any(d => d.Eligible) ? "UnusableSupport" : null;
        var first = zone.Formation.FormationUtc;
        var eligible = cut.Diagnostics.Where(d => d.Eligible && d.Zone.Formation.FormationUtc <= first).ToArray();
        if (eligible.Length != 1 || eligible[0].Zone != zone || first > at ||
            cut.Origin?.Formation.Id == zone.Formation.Id || zone.EvidenceLimitedAtUtc <= at)
            return "ContinuationEvidenceUnresolved";
        if (zone.InversionUtc <= at || zone.InvalidationUtc <= at) return "ContinuationInverted";
        return aligned && first == at ? "SameCloseSupportUnresolved" : null;
    }

    internal static NasdaqDownstreamCut Advance(M1ResearchAnchor anchor, M5SequenceConfirmation trigger,
        NasdaqDownstreamCut cut, string? selected, IReadOnlyList<Candle> minutes)
    {
        var at = cut.AsOfUtc;
        var scan = EvaluateM1RealignmentCandidateUseCase.Scan(anchor, M1RealignmentProfile.PullbackRangeReclaim, at, minutes);
        NasdaqDownstreamCut End(string state) => cut with { State = state, Scan = scan };
        if (at >= anchor.WindowCloseUtc) return End("ExclusiveWindowEnd");
        if (scan.SourceGaps.Count != 0) return End("RequiredM1CoverageUnavailable");
        if (trigger.Kind == M5ConfirmationKind.IFVG && (cut.Origin == null ||
            cut.Origin.Formation.Id != trigger.OriginZone?.Formation.Id ||
            cut.Origin.InversionUtc != trigger.ConfirmedAtUtc)) return End("OriginEvidenceUnavailable");
        if (cut.Origin?.EvidenceLimitedAtUtc <= at) return End("InsufficientEvidence");
        var aligned = scan.FirstRealignmentUtc == at;
        var veto = SupportBlocker(cut, selected, aligned);
        var cancel = cut.TargetContact != null ? "ActiveTargetReached" :
            cut.OppositeTake != null ? "OppositeTakeObserved" :
            cut.Origin?.InvalidationUtc <= at ? "TriggerContextInvalidated" : veto;
        if (cancel != null)
            return End(aligned && cancel is ("ActiveTargetReached" or "OppositeTakeObserved" or
                "TriggerContextInvalidated" or "ContinuationInverted") ? "MaterialEventsAtSameCut" : cancel);
        if (scan.FirstRealignmentUtc < at) return End("EarlierRealignmentAlreadyObserved");
        if (!aligned) return End(scan.Attempts.Count == 0 ? "WaitingForPullback" : "WaitingForRealignment");
        if (scan.FirstRealignmentIds.Count != 1) return End("RealignmentOrderUnresolved");
        var attempt = scan.Attempts.Single(a => a.Id == scan.FirstRealignmentIds[0]);
        return End(attempt.StartUtc >= anchor.AtUtc && attempt.ObservedAtUtc < at
            ? "DocumentaryRealignment" : "RealignmentOrderUnresolved");
    }

    public static ContinuationDecision Follow(IntegratedExperimentLane lane, DateTimeOffset through) =>
        Follow(lane, through, NasdaqTradingWindowAlignment.Closing);

    internal static ContinuationDecision Follow(IntegratedExperimentLane lane, DateTimeOffset through, TimeOnly closing)
    {
        var cuts = new List<NasdaqDownstreamCut>();
        ContinuationDecision End(string reason, NasdaqIntegratedEntryReport? entry = null) =>
            new(lane.Key, reason, cuts.ToArray(), entry);
        if (lane.Path is not { } path) return End(lane.Terminal);
        if (!path.Source.DocumentaryReady || path.Branches.Count != 1 ||
            path.Source.Replacement is not { Compatible: true } active ||
            active.Arbitration.ArbitrationUnresolved || path.Source.CandidateId != lane.Key)
            return End("TriggerArbitrationUnresolved");
        if (path.Upstream.Configuration.Coverage != NasdaqIntegratedCoverage.StrictDevelopment ||
            through.Offset != TimeSpan.Zero) throw new ArgumentException("Expected a nominal Development cutoff.");
        var branch = path.Branches[0];
        var trigger = branch.Trigger;
        var start = trigger.ConfirmedAtUtc;
        var step = path.Upstream.Steps[^1];
        var day = path.Upstream.Day;
        var anchor = new M1ResearchAnchor(day, start, trigger.Direction,
            Boundary(day, NasdaqTradingWindowAlignment.Opening), Boundary(day, closing));
        if (path.Source.Crossing == null || path.Source.OriginalAnchor == null ||
            path.Source.Invalidation?.Evidence != null || active.Order != CrossingM5Order.CrossingBeforeConfirmation ||
            !active.Claims.Any(c => c.Id == trigger.Id) ||
            path.Upstream.Steps.SelectMany(s => s.References).Where(r => r.CandidateId == lane.Key && r.Replaced)
                .LastOrDefault()?.Replacement?.Anchor is { } last && last.EvidenceId != active.Anchor.EvidenceId)
            return End("ActiveAnchorUnverified");
        if (start > through || start != step.AsOfUtc || !trigger.Verified ||
            path.Source.EvaluatedM5?.AvailableAtUtc != start || active.FreezeUtc > start ||
            active.Anchor.AvailableAtUtc > start || branch.MarketEvent.Assertions.Any(a => a.AvailableAtUtc > start))
            return End("TriggerAvailabilityUnverified");
        var minutes = new List<Candle>();
        string? selected = null;
        foreach (var raw in branch.Cuts)
        {
            var at = raw.AsOfUtc;
            if (at > through) break;
            if (at != start.AddMinutes(cuts.Count) || raw.Provenance != step.Provenance ||
                raw.Evidence.Any(r => r.AvailableAtUtc != r.Candle.CloseTimeUtc || r.AvailableAtUtc > at) ||
                raw.Evidence.Count(r => r.Candle.Timeframe == Five && r.Candle.CloseTimeUtc == at) != (at.Minute % 5 == 0 ? 1 : 0) ||
                raw.Evidence.Count(r => r.Candle.Timeframe == One && r.Candle.CloseTimeUtc == at) != 1)
                return End("IncompleteOrDelayedEvidence");
            if (cuts.Count == 0 && (!raw.Evidence.Contains(active.Anchor) ||
                !raw.Evidence.Contains(path.Source.Crossing) || !raw.Evidence.Contains(path.Source.EvaluatedM5!)))
                return End("MissingTriggerDependency");
            minutes.AddRange(raw.Evidence.Where(r => r.Candle.Timeframe == One &&
                r.Candle.OpenTimeUtc >= start).Select(r => r.Candle));
            var cut = Advance(anchor, trigger, raw, selected, minutes);
            cuts.Add(cut);
            selected ??= cut.Continuation?.Formation.Id;
            if (cut.State is "WaitingForPullback" or "WaitingForRealignment") continue;
            if (cut.State != "DocumentaryRealignment") return End(cut.State);
            if (path.Source.Target is not { Status: "Tracking", Selected: { } target } || target.SelectedAtUtc > at)
                return End("TargetNotEstablished");
            var bounded = path with { Branches = [branch with { Cuts = cuts.ToArray() }], Stop = "AsOfUtc" };
            var entry = Geometry(bounded, cut, target);
            return End(entry.State, entry);
        }
        return End(cuts.Count == 0 ? "MissingConfirmationPrefix" :
            cuts[^1].AsOfUtc < through && cuts[^1].AsOfUtc.AddMinutes(1) < anchor.WindowCloseUtc
                ? "IncompleteOrDelayedEvidence" : cuts[^1].State);
    }

    // V2's entry wrapper requires a continuation before the pullback. Reuse the same structural
    // selection at the actual signal instead. TP-B reads only local M5 levels.
    private static NasdaqIntegratedEntryReport Geometry(NasdaqDownstreamReport path, NasdaqDownstreamCut cut,
        NasdaqConditionalLifecycleTarget objective)
    {
        var branch = path.Branches.Single();
        var rows = branch.Cuts.SelectMany(c => c.Evidence).ToArray();
        var signal = rows.Single(r => r.Candle.Timeframe == One && r.Candle.CloseTimeUtc == cut.AsOfUtc);
        var direction = branch.Trigger.Direction;
        var study = NasdaqStructuralExit.Inspect(path.Upstream.Day, signal.Candle, direction, objective, [],
            rows, cut.Provenance);
        var choice = study.Choices.Single(c => c.Arm == 'B');
        var five = new CandleSeries(signal.Candle.ProviderId, signal.Candle.Symbol, Five,
            rows.Where(r => r.Candle.Timeframe == Five).Select(r => r.Candle));
        var structure = new EvaluateM5StructuralStopLossCandidateUseCase().Execute(five, signal.Candle, direction,
            NasdaqConditionalH1TradeSimulation.StopProfile, cut.Provenance);
        var pivot = NasdaqActiveStructuralStop.Select(structure, five);
        var contacts = study.Levels.Where(l => choice.Ids.Contains(l.Id)).ToDictionary(l => l.Id, l => l.Status);
        if (study.StopId != pivot?.Id || structure.SourceGaps.Count > 0 ||
            choice.Geometry != null && (contacts.Count == 0 || contacts.Values.Any(v => v != "Untouched")))
            throw new InvalidOperationException("Unverified TP-B or SL-A.");
        var proposal = NasdaqStructuralTakeProfitCandidate.Swings(structure, five, []) with
        {
            TargetPrice = choice.Price, SelectedIds = choice.Ids, RewardDistancePoints = choice.Geometry?.RewardPoints,
            Outcome = choice.Ids.Length switch
            {
                0 => StructuralTargetOutcome.ReferencesUnavailable,
                1 => StructuralTargetOutcome.TargetIdentified,
                _ => StructuralTargetOutcome.TiedTargetsIdentified
            },
            ReasonCode = NasdaqStructuralExit.Id + "/B/" + choice.State
        };
        var blockers = path.Source.Blockers.Append("ExecutableQuoteUnavailable").Append("VersionedTradingWindowCorrectionPending");
        if (branch.Trigger.Kind == M5ConfirmationKind.StructuralChange) blockers = blockers.Append(branch.TriggerValidity);
        if (choice.Geometry == null) blockers = blockers.Append(choice.State);
        return new(path, cut.AsOfUtc, choice.State, blockers.Distinct().ToArray(), cut, signal, structure,
            pivot, proposal, contacts, choice.Geometry);
    }

    // B and C reserve the same first complete geometry. B may veto that slot, never try a later one.
    public static ContinuationSlot Reserve(DateOnly day, IntegratedH4Cut preparation, NasdaqH4PolicyReport report, IntegratedExperimentResult control,
        ContinuationDecision[] decisions, NasdaqObservedCandle[] rows, DateTimeOffset horizon, bool required) =>
        Reserve(day, preparation, report.Cuts.Select(c => c.Gate).ToArray(), control, decisions, rows,
            horizon, required, NasdaqTradingWindowAlignment.Closing);

    internal static ContinuationSlot Reserve(DateOnly day, IntegratedH4Cut preparation, IntegratedH4Gate[] contexts,
        IntegratedExperimentResult control, ContinuationDecision[] decisions, NasdaqObservedCandle[] rows,
        DateTimeOffset horizon, bool required, TimeOnly closing)
    {
        var opening = Boundary(day, NasdaqTradingWindowAlignment.Opening);
        var end = Boundary(day, closing);
        var entries = decisions.Where(d => d.Entry?.Geometry != null && d.Entry.AsOfUtc <= horizon)
            .Select(d => d.Entry!).ToArray();
        var setups = entries.Select(e => new NasdaqResearchSimulationOutcome(
            FormattableString.Invariant($"{e.Geometry!.Direction}/{e.SignalCloseUtc:O}"), e.AsOfUtc, e.Geometry.Direction,
            1, e.Geometry.Stop, e.Geometry.Target, NasdaqResearchTradeStatus.Rejected, "GeometryPrepared")
        {
            StopPivotId = e.ActiveStop!.Id, TargetReferenceIds = e.ProposedTarget!.SelectedIds
        }).ToArray();
        var slot = NasdaqResearchTradeSimulation.SessionReservation(setups, opening, end, horizon);
        if (slot.ReservedAtUtc is not { } at) return new(null, [], slot.Reason, null);
        var first = entries.Where(e => e.AsOfUtc == at).ToArray();
        var keys = first.Select(e => e.Downstream.Source.CandidateId!).Order(StringComparer.Ordinal).ToArray();
        ContinuationSlot Reject(string reason) => new(at, keys, reason, null);
        if (slot.FirstCandidateIds.Distinct().Count() != 1) return Reject("SimultaneousSetupCandidates");
        if (first.All(e => e.Decision!.Continuation != null))
        {
            // The frozen supported path has its own 11:30 limit. Guard the earlier boundary before simulation.
            if (closing < NasdaqTradingWindowAlignment.Closing && at.AddMinutes(1) >= end)
                return Reject("DelayedOpenOutsideEntryWindow");
            // Only fully supported paths satisfy the frozen convergence identity contract.
            if (first.Length > 1 && first.Any(e => e.Downstream.Branches.Single().MarketEvent.Assertions.Count != 1))
                return Reject("ConflictingSetupEvidence");
            var gates = contexts.Where(g => keys.Contains(g.Key)).ToArray();
            var lanes = control.Lanes.Where(l => keys.Contains(l.Key)).Select(l =>
            {
                var e = first.Single(x => x.Downstream.Source.CandidateId == l.Key);
                return l with { Entry = e, Path = e.Downstream, Terminal = e.State, Tp = null, Contact = null };
            }).ToArray();
            var input = new IntegratedExperimentResult(control.Arm, lanes, null);
            var result = NasdaqConvergentSetupReservation.Run(new(day, preparation, gates, input, input),
                false, rows, horizon);
            if (result.Experimental?.Reservation.ReservedAtUtc != at) throw new InvalidOperationException("Slot changed.");
            return new(at, keys, result.Experimental.Reason, result.Experimental.Outcome, result.Group?.Status.ToString());
        }
        if (first.Length != 1) return Reject("ConflictingSetupEvidence");
        if (required) return Reject("RequiredContinuationFvgUnavailableAtRealignment");
        if (at.AddMinutes(1) >= end) return Reject("DelayedOpenOutsideEntryWindow");
        var entry = first[0];
        var setup = setups.Single(s => s.AvailableAtUtc == at);
        var visible = new[] { horizon, Boundary(day, TimeOnly.MaxValue) }.Min();
        var signal = entry.Signal!.Candle;
        var evidence = rows.Where(r => r.AvailableAtUtc <= visible && r.Candle.ProviderId == signal.ProviderId &&
            r.Candle.Symbol == signal.Symbol && r.Candle.CloseTimeUtc <= r.AvailableAtUtc &&
            !string.IsNullOrWhiteSpace(r.EvidenceId)).ToArray();
        var minutes = evidence.Where(r => r.Candle.Timeframe == One && r.Candle.OpenTimeUtc >= at).ToArray();
        if (minutes.GroupBy(r => r.Candle.OpenTimeUtc).Any(g => g.Count() > 1)) return Reject("DuplicateMinuteEvidence");
        IReadOnlyDictionary<DateTimeOffset, Candle> closed = minutes.Length == 0 ? new Dictionary<DateTimeOffset, Candle>() :
            NasdaqResearchTradeSimulation.ReadClosedMinutes(new(signal.ProviderId, signal.Symbol, One,
                minutes.Select(r => r.Candle).OrderBy(c => c.OpenTimeUtc)), visible);
        if (closed.TryGetValue(at, out var waiting))
        {
            if (minutes.Any(r => r.Candle == waiting && r.AvailableAtUtc > at.AddMinutes(1))) return Reject("WaitingEvidenceLate");
            var buy = setup.Direction == M5FvgDirection.Bullish;
            var objective = entry.Downstream.Source.Target!.Selected!;
            if (buy ? waiting.High >= objective.Price : waiting.Low <= objective.Price) return Reject("ActiveTargetReached");
            if (entry.Downstream.Upstream.Steps[^1].References.Any(r => r.Price is { } level &&
                (r.Category is "AH" or "LH") == buy &&
                AnalyzeLondonAsiaInteractionUseCase.ObserveSide(waiting, level, buy).StrictPenetration))
                return Reject("OppositeTakeObserved");
        }
        var outcome = NasdaqResearchTradeSimulation.EvaluateLane([setup], opening, end, visible, closed,
            rejectBeforeExit: modeled => ProtectWithoutSupport(entry, modeled, evidence)).Single();
        return new(at, keys, outcome.Reason, outcome);
    }

    // The frozen wrapper dereferences Continuation at M5 entry boundaries. With clean absence,
    // recheck the same SL and IFVG dependencies without inventing a continuation identity.
    private static string? ProtectWithoutSupport(NasdaqIntegratedEntryReport entry, NasdaqResearchSimulationOutcome modeled,
        NasdaqObservedCandle[] evidence)
    {
        var at = modeled.EntryUtc!.Value;
        var branch = entry.Downstream.Branches.Single();
        var candles = evidence.Where(r => r.Candle.Timeframe == Five && r.Candle.CloseTimeUtc <= at && r.AvailableAtUtc <= at)
            .Select(r => r.Candle).OrderBy(c => c.OpenTimeUtc).ToArray();
        if (candles.Length == 0 || candles.GroupBy(c => c.OpenTimeUtc).Any(g => g.Count() > 1))
            return "ProtectiveStopCoverageUnavailable";
        var series = new CandleSeries(candles[0].ProviderId, candles[0].Symbol, Five, candles);
        var stop = NasdaqSessionAttemptReservationV2.CheckStop(entry.ActiveStop, modeled.Direction == M5FvgDirection.Bullish,
            modeled.AvailableAtUtc, series, at);
        if (stop != null) return stop;
        if (at.Minute % 5 == 0 && candles[^1].CloseTimeUtc != at) return "RequiredM5CoverageUnavailable";
        if (candles[^1].CloseTimeUtc == at && branch.Trigger.OriginZone is { } origin)
        {
            var zones = new EvaluateM5FvgCandidateUseCase().Execute(new(series, candles[0].OpenTimeUtc, at,
                NasdaqCausalCrossingM5Binding.Configuration.Profile, entry.Decision!.Provenance)).Zones;
            var tracked = zones.SingleOrDefault(z => z.Formation.Id == origin.Formation.Id);
            if (tracked == null || tracked.InversionUtc != branch.Trigger.ConfirmedAtUtc || tracked.InvalidationUtc <= at)
                return "TriggerContextUnavailableOrInvalidated";
        }
        return NasdaqIntegratedEntry.Measure(modeled.Direction, modeled.EntryPrice!.Value,
            modeled.Stop!.Value, modeled.Target!.Value) == null ? "InvalidModeledGeometry" : null;
    }
}
