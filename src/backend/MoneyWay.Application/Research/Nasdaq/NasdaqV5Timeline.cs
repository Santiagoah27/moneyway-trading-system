namespace MoneyWay.Application.Research.Nasdaq;

// Key is local to the enclosing day, packet and configuration. Same-cut annotations imply no price order.
public sealed record V5Transition(string Key, DateTimeOffset AvailableAtUtc, string From, string To,
    string Reason, string[] Evidence, string[] Vetoes);

internal static class NasdaqV5Timeline
{
    internal static V5Transition[] Build(NasdaqV4Report report, NasdaqV4Run run, NasdaqV5Configuration config,
        ProtectionResult timing, QualityInventory[] signals, QualityArm arm,
        IReadOnlyDictionary<string, ScOriginBinding> origins, NasdaqObservedCandle[] rows,
        PersistenceTrail[] trails)
    {
        var log = new List<V5Transition>();
        var slot = arm.Slot;
        var prep = report.Preparation.AsOfUtc;
        var end = report.ExclusiveEndUtc;
        void Add(string key, DateTimeOffset at, string state, string reason, string?[] ids, string[]? veto = null)
        {
            if (at < prep || at > report.AsOfUtc) throw new InvalidOperationException("Transition outside replay.");
            log.Add(new(key, at, "", state, reason, ids.OfType<string>().Distinct().ToArray(), veto ?? []));
        }
        Add("Session", prep, "Prepared", "StrictDevelopment", [report.PacketSha256]);
        Add("Session", prep, "Context", report.Preparation.Blocker ?? "H4Contextual", [report.PacketSha256]);
        Add("Session", prep, "Liquidity", "SessionInventory", report.Levels.Select(l => l.Id).ToArray());
        Add("Session", prep.AddMinutes(30), "WaitingForCrossing", "ExclusiveWindow", [config.Window.ToString()]);
        foreach (var route in run.Routes)
        {
            var key = route.Key;
            var c = report.Candidates.Single(x => x.Key == key);
            var r = c.Reference;
            var cross = r.Crossing!;
            var path = timing.Paths.SingleOrDefault(p => p.Key == key);
            var signal = signals.SingleOrDefault(s => s.Source.Key == key);
            var d = route.Decision;
            var pending = c.Order is "AwaitingClosedAnchor" or "AwaitingConfirmation" or "AnchorReplaced";
            var firstBlock = !c.Confirmed && !pending ? report.Trace.Steps.FirstOrDefault(s =>
                s.References.Any(x => x.CandidateId == key && x.Progress == c.Order)) : null;
            var limit = c.Confirmed ? r.Replacement!.Arbitration.AsOfUtc : firstBlock?.AsOfUtc ?? end.AddMinutes(-1);
            Add(key, cross.AvailableAtUtc, "Crossed", r.Category, [cross.EvidenceId]);
            Add(key, c.Gate.Cross.AsOfUtc, "Context", c.Gate.Decision.ToString(), [cross.EvidenceId]);
            if (route.SelectedAt is { } selected)
                Add(key, selected, "Objective", route.Objective.Status,
                    route.Objective.Selected?.References.Select(x => x.Id).ToArray() ?? []);
            if (r.OriginalAnchor is { } anchor)
                Add(key, anchor.AvailableAtUtc, "Anchor", c.Memory.State, [anchor.EvidenceId]);
            foreach (var step in report.Trace.Steps.Where(s => s.AsOfUtc <= limit))
            foreach (var reference in step.References.Where(x => x.CandidateId == key))
            {
                if (reference.Replaced)
                    Add(key, step.AsOfUtc, "AnchorReplaced", reference.Progress, [reference.Replacement!.Anchor.EvidenceId]);
                if (reference.Invalidation?.Evidence is { } invalid && invalid.AvailableAtUtc == step.AsOfUtc)
                    Add(key, step.AsOfUtc, "Validity", reference.Invalidation.Reason, [invalid.EvidenceId],
                        [reference.Invalidation.Reason]);
            }
            if (c.Confirmed)
            {
                var arb = r.Replacement!.Arbitration;
                var refs = arb.StructuralChanges.Concat(arb.Inversions).Select(x => x.MarketEventId).ToArray();
                Add(key, limit, "Confirmation", r.Progress, refs);
                Add(key, limit, "Arbitration", c.Order, refs, c.Resolved ? [] : [c.Order]);
            }
            else
            {
                var blocked = firstBlock?.References.Single(x => x.CandidateId == key) ?? r;
                Add(key, pending ? end : limit, pending ? "Expired" : "AcquisitionStopped", c.Order,
                    [blocked.EvaluatedM5?.EvidenceId, blocked.OriginalAnchor?.EvidenceId, cross.EvidenceId],
                    pending ? [] : [c.Order]);
            }
            if (d.Cuts.Length == 0 && c.Resolved)
                Add(key, limit, "Stopped", d.State, [cross.EvidenceId], [d.State]);
            string? previous = null;
            string? support = null;
            foreach (var cut in d.Cuts)
            {
                var at = cut.AsOfUtc;
                var zone = cut.Continuation;
                var id = zone?.Formation.Id;
                var attempt = cut.Scan?.Attempts.LastOrDefault();
                if (id != support || previous == null)
                    Add(key, at, "OptionalContinuation", zone?.StateAt(at, false) ?? "Absent",
                        [id, cut.Origin?.Formation.Id]);
                if (attempt?.ObservedAtUtc == at) Add(key, at, "Pullback", "Observed", [attempt.Id]);
                if (previous != cut.State || cut == d.Last)
                    Add(key, at, "M1", cut.State, [attempt?.Id, id, cut.TargetContact?.EvidenceId,
                        cut.OppositeTake?.EvidenceId, cut.Origin?.Formation.Id],
                        cut == d.Last && d.Entry == null && !cut.State.StartsWith("Waiting", StringComparison.Ordinal)
                            ? [cut.State] : []);
                previous = cut.State;
                support = id;
            }
            if (d.Entry is { } first)
                Add(key, first.AsOfUtc, "FirstRealignment", first.State, [first.Signal?.EvidenceId, first.ActiveStop?.Id],
                    first.ActiveStop == null ? ["ActiveStructuralStopUnavailable"] : []);
            if (path != null)
            {
                var trail = trails.Single(t => t.Key == key);
                var through = path.Events.LastOrDefault()?.AsOfUtc ?? path.First;
                foreach (var item in trail.Cuts.Where(x => x.At <= through && x.At > path.First))
                {
                    if (item.Support != support)
                        Add(key, item.At, "OptionalContinuation", item.Support == null ? "SupportLost" :
                            support == null ? "SupportObserved" : "SupportChanged", [item.Minute, item.Support], item.Vetoes);
                    support = item.Support;
                    if (item.Observed == item.At)
                        Add(key, item.At, "Pullback", "PersistentAttempt", [item.Minute, item.Attempt]);
                }
                foreach (var point in path.Events)
                    Add(key, point.AsOfUtc, "Persistence", point.Status,
                        [point.Minute, point.Attempt, point.Stop?.Id, point.Support, path.TriggerId], point.Vetoes);
                if (path.Terminal == "Expired") Add(key, end, "Expired", path.Terminal, [path.TriggerId]);
            }
            if (signal != null)
            {
                var s = signal.Source;
                var target = signal.Choices.Single(x => x.Policy == config.Target);
                Add(key, s.Signal, "ProtectedRealignment", "SL-A", [s.Minute, s.StopId, s.TriggerId, s.Attempt]);
                Add(key, s.Signal, "Geometry", target.Selection.State, [s.StopId, .. target.Selection.Ids]);
            }
            var reserved = slot.Keys.Contains(key);
            var open = reserved ? slot.Outcome?.EntryUtc : null;
            if (origins.TryGetValue(key, out var origin))
            {
                var until = open ?? path?.Events.LastOrDefault()?.AsOfUtc ?? d.Entry!.AsOfUtc;
                var cut = NasdaqScOrigin.Evaluate(origin, config.Sc, rows, until,
                    alignment: signal?.Source.Signal, entry: open);
                if (cut.Lost is { } lost)
                    Add(key, lost, "OriginLoss", config.Sc.ToString(),
                        [origin.TriggerId, origin.Anchor.EvidenceId, cut.Events.First(x => x.ObservedAtUtc == lost).EvidenceId],
                        ["ScOriginInvalidated"]);
            }
            if (!reserved) continue;
            var reservation = slot.Reserved!.Value;
            Add(key, reservation, "Reserved", "FirstGeometry", [signal!.Source.Attempt, signal.Source.StopId]);
            if (slot.Outcome is not { EntryUtc: not null } pos)
            {
                var known = slot.Reason is "ConflictingSetupEvidence" or "SimultaneousSetupCandidates"
                    ? reservation : end;
                Add(key, known, "NoOpening", slot.Reason, slot.Keys, [slot.Reason]);
                continue;
            }
            var available = pos.EntryEvidenceCloseUtc!.Value;
            Add(key, available, "Opened", "DelayedOpen", [pos.RealignmentId, pos.StopPivotId, .. pos.TargetReferenceIds]);
            Add(key, available, "Monitoring", "StaticBracket", [pos.StopPivotId, .. pos.TargetReferenceIds]);
            Add(key, pos.ExitEvidenceCloseUtc ?? report.AsOfUtc, pos.Status.ToString(), pos.Reason,
                [pos.RealignmentId, pos.StopPivotId, .. pos.TargetReferenceIds]);
        }
        Add("Session", end, "AcquisitionClosed", "ExclusiveCutoff", [config.Window.ToString()]);
        Add("Session", report.AsOfUtc, "SessionClosed", slot.Reason, slot.Keys);
        var states = new Dictionary<string, string>();
        return log.OrderBy(x => x.AvailableAtUtc).Select(x =>
        {
            var before = states.GetValueOrDefault(x.Key) ?? "Initial";
            states[x.Key] = x.To;
            return x with { From = before };
        }).ToArray();
    }
}
