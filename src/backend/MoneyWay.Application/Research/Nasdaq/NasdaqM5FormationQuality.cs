using MoneyWay.Application.StrategyReplay;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record FormationRoute(string Key, string Trigger, string TriggerId, DateTimeOffset TriggerAt,
    string? OriginId, string? ZoneId, DateTimeOffset? Formed, DateTimeOffset? Inverted,
    string[] Exclusions, DateTimeOffset? FirstAlignment, DateTimeOffset? Pullback, string Terminal,
    DateTimeOffset Through);

public sealed record FormationMark(string Key, DateTimeOffset Signal, string Status, string? Registered,
    string? Reconstructed, DateTimeOffset? Formed, DateTimeOffset? FirstReturn, string[] Exclusions,
    DateTimeOffset? LaterFormation, DateTimeOffset? LaterInversion, DateTimeOffset DiagnosticEnd);

public sealed record RequiredFormationResult(QualityArm[] Exits, FormationRoute[] Routes,
    QualitySignal[] Signals, ProtectionPath[] Persistence);

public sealed record FormationComparison(NasdaqV5Run[] Controls, QualityArm[] Required,
    FormationRoute[] Routes, FormationMark[] Marks, QualitySignal[] Signals, ProtectionPath[] Persistence)
{
    public bool BrokerExecution => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool EntryAuthorized => false;
}

// Isolated Development contrast. Use V5's acquisition and frozen session objective, never its realized outcome.
public static class NasdaqM5FormationQuality
{
    public const string Id = "EXP-NQ-M5-FORMATION-RETEST-ENTRY-QUALITY-V1";
    private static readonly Timeframe One = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);

    public static FormationComparison Compare(NasdaqV4Market market, NasdaqV4Window window,
        DateTimeOffset horizon, Func<StrategyReplayContext, NasdaqIntegratedPrefix> project)
    {
        var frames = new List<NasdaqIntegratedPrefix>();
        var control = NasdaqIntegratedV5.Replay(market, window, horizon, context =>
        {
            var frame = project(context);
            frames.Add(frame);
            return frame;
        }, NasdaqIntegratedV5.Matrix(window).Where(c => c.PrincipalPair));
        var branches = new Dictionary<string, NasdaqDownstreamBranch>();
        var result = RunRequired(market, control.Acquisition, frames.ToArray(), branches, includeC2: false);
        var marks = control.Runs.Single(x => x.Configuration.Target == QualityPolicy.B).Signals
            .Select(i => Describe(i.Source, branches[i.Source.Key])).ToArray();
        return new(control.Runs, result.Exits, result.Routes, marks, result.Signals, result.Persistence);
    }

    internal static RequiredFormationResult RunRequired(NasdaqV4Market market, NasdaqV4Report report,
        NasdaqIntegratedPrefix[] prefixes, Dictionary<string, NasdaqDownstreamBranch> branches, bool includeC2)
    {
        var input = report.Runs.Single(r => r.Objective == NasdaqV4Objective.B);
        var origins = new Dictionary<string, ScOriginBinding>();
        var trace = new List<FormationRoute>();
        var trails = new List<PersistenceTrail>();
        var routes = new List<NasdaqV4Route>();
        foreach (var route in input.Routes)
        {
            var candidate = report.Candidates.Single(c => c.Key == route.Key);
            if (!candidate.Resolved || route.Objective.Selected == null ||
                route.Decision.State == "TargetReachedByConfirmation")
            {
                routes.Add(route with { Decision = new(route.Key, candidate.Resolved ?
                    route.Objective.Selected == null ? "TargetNotEstablished" : "TargetReachedByConfirmation"
                    : candidate.Order, [], null) });
                continue;
            }
            var path = Reconstruct(report, route, candidate, prefixes);
            if (includeC2) path = NasdaqM5InversionCandle.Project(path, report.ExclusiveEndUtc);
            var branch = path.Branches.Single();
            branches.Add(route.Key, branch);
            var trigger = branch.Trigger;
            var sc = trigger.Kind == M5ConfirmationKind.StructuralChange
                ? BindOrigin(report, candidate, prefixes[^1].Rows) : null;
            if (sc != null) origins.Add(route.Key, sc);
            var decision = Follow(path, sc, report.ExclusiveEndUtc, includeC2);
            var updated = route with { Decision = decision, FirstBlocker = decision.Entry?.Geometry == null ? decision.State : null };
            routes.Add(updated);
            if (decision.State == "ActiveStructuralStopUnavailable")
                trails.Add(Extend(updated, branch, sc));
            var last = decision.Last!;
            var zone = last.Continuation;
            var alignment = decision.Entry?.Decision?.Scan;
            trace.Add(new(route.Key, trigger.Kind.ToString(), branch.MarketEvent.MarketEventId,
                trigger.ConfirmedAtUtc, trigger.OriginZone?.Formation.Id, zone?.Formation.Id,
                zone?.Formation.FormationUtc, zone?.InversionUtc, Exclusions(last), alignment?.FirstRealignmentUtc,
                alignment?.Attempts.Single(a => a.ConfirmedAtUtc == alignment.FirstRealignmentUtc).StartUtc,
                decision.State, last.AsOfUtc));
        }

        // The frozen timing selector consumes the C inventory, recomputing its own earliest reservation.
        var empty = new ContinuationSlot(null, [], "NotReserved", null);
        var required = new NasdaqV4Run(input.Objective, routes.ToArray(), empty);
        var paired = report with { Runs = [required] };
        var inventory = new PersistenceRun(PersistenceArm.C, ScOriginPolicy.B1, trails.ToArray(), empty, []);
        var clock = NasdaqProtectionTiming.Compare(market, paired, required, prefixes, origins, inventory)
            .Single(t => t.Timing == ProtectionPolicy.P1T1);
        var selection = clock;
        var recovered = includeC2 ? NasdaqM5InversionCandle.Recover(required, branches, clock) : [];
        if (recovered.Count != 0)
        {
            // The frozen target selector otherwise rebuilds persistent branches with strict-only zones.
            required = required with { Routes = routes.Select(r => recovered.GetValueOrDefault(r.Key, r)).ToArray() };
            paired = paired with { Runs = [required] };
            var remaining = inventory with { Trails = trails.Where(t => !recovered.ContainsKey(t.Key)).ToArray() };
            selection = NasdaqProtectionTiming.Compare(market, paired, required, prefixes, origins, remaining)
                .Single(t => t.Timing == ProtectionPolicy.P1T1);
            if (selection.Slot.Reserved != clock.Slot.Reserved || !selection.Slot.Keys.SequenceEqual(clock.Slot.Keys))
                throw new InvalidOperationException("Rebinding changed the first reservation.");
        }
        var (signals, arms) = NasdaqTargetLifecycle.Compare(market, paired, required, prefixes, origins, selection);
        var sources = signals.Select(i => recovered.ContainsKey(i.Source.Key)
            ? i.Source with { First = clock.Paths.Single(p => p.Key == i.Source.Key).First } : i.Source).ToArray();
        var exits = arms.Where(a => a.Policy is QualityPolicy.A or QualityPolicy.B)
            .Select(a => a.Key != null && recovered.ContainsKey(a.Key) ? a with { Persistent = true } : a).ToArray();
        NasdaqIntegratedV5.RequireSameEntry(exits[0].Slot, exits[1].Slot);
        return new(exits, trace.ToArray(), sources, clock.Paths);
    }

    private static NasdaqDownstreamReport Reconstruct(NasdaqV4Report report, NasdaqV4Route route,
        NasdaqV4Candidate candidate, NasdaqIntegratedPrefix[] prefixes)
    {
        // The optional branch may have stopped before C3. Replay from its original trigger prefix.
        var trace = report.Trace;
        var start = trace.Steps.First(s => s.References.Any(r => r.CandidateId == route.Key && r.DocumentaryReady));
        var reference = start.References.Single(r => r.CandidateId == route.Key);
        var level = route.Objective.Selected!;
        if (reference.Invalidation?.Evidence != null || reference.EvaluatedM5?.AvailableAtUtc != start.AsOfUtc ||
            reference.Crossing?.AvailableAtUtc != route.SelectedAt || level.SelectedAtUtc > start.AsOfUtc ||
            reference.Replacement?.Anchor != candidate.Reference.Replacement?.Anchor ||
            reference.Replacement?.Order != CrossingM5Order.CrossingBeforeConfirmation)
            throw new InvalidOperationException("Unverified trigger or objective.");
        var tracked = reference with
        {
            Target = new("Tracking", level, null, level.References, []),
            Blockers = reference.Blockers.Where(b => b != reference.Target?.Status && b != "TargetNotEstablished").ToArray()
        };
        start = start with { References = start.References.Select(r => r.CandidateId == route.Key ? tracked : r).ToArray() };
        var prefix = trace with { Steps = trace.Steps.TakeWhile(s => s.Sequence < start.Sequence).Append(start).ToArray() };
        var path = NasdaqIntegratedDownstream.Run(prefix, tracked.Category,
            prefixes.Where(p => p.Sequence >= start.Sequence), report.ExclusiveEndUtc.AddMinutes(-1));
        if (path.Stop != "AsOfUtc" || path.Branches.Count != 1 ||
            path.Branches[0].Trigger.ConfirmedAtUtc != start.AsOfUtc || !path.Branches[0].Trigger.Verified ||
            path.Branches[0].MarketEvent.Assertions.Any(a => a.AvailableAtUtc > start.AsOfUtc))
            throw new InvalidOperationException("Unbound formation replay.");
        return path;
    }

    private static ScOriginBinding BindOrigin(NasdaqV4Report report, NasdaqV4Candidate candidate,
        IEnumerable<NasdaqObservedCandle> rows)
    {
        var r = candidate.Reference;
        var first = r.OriginalAnchor!;
        var last = r.Replacement!.Arbitration;
        var cuts = new List<NasdaqFollowUpCut>();
        for (var t = first.AvailableAtUtc; t <= last.AsOfUtc; t = t.AddMinutes(5))
            cuts.Add(NasdaqCrossingConfirmationFollowUp.Evaluate(report.Day, t, cuts.Count + 1, r.Category,
                first.Candle.ProviderId, first.Candle.Symbol, rows.Where(x => x.AvailableAtUtc <= t), report.PacketSha256));
        var origin = NasdaqScOrigin.Bind(report.Day, candidate.Key, report.PacketSha256, cuts);
        if (origin.TriggerId != last.StructuralChanges.Single().MarketEventId ||
            origin.CrossingId != r.Crossing!.EvidenceId || origin.Anchor != r.Replacement.Anchor ||
            !origin.Anchors.Skip(1).SequenceEqual(candidate.Revisions) || origin.ObservedAtUtc != last.AsOfUtc)
            throw new InvalidOperationException("SC lineage drift.");
        return origin;
    }

    internal static NasdaqDownstreamCut Advance(DateOnly day, M5SequenceConfirmation trigger,
        NasdaqDownstreamCut raw, string? selected, IReadOnlyList<Candle> minutes, DateTimeOffset end,
        bool includeC2 = false)
    {
        var at = raw.AsOfUtc;
        var zone = raw.Continuation?.Formation;
        if (at >= end) return raw with { State = "ExclusiveWindowEnd", Scan = null };
        if (zone != null && (zone.C1.OpenTimeUtc < trigger.ConfirmedAtUtc &&
            !(includeC2 && NasdaqM5InversionCandle.Matches(trigger, zone)) || zone.FormationUtc > at ||
            zone.OriginalDirection != trigger.Direction || zone.Id == trigger.OriginZone?.Formation.Id))
            return raw with { State = "ContinuationEvidenceUnresolved", Scan = null };
        // Until C3 the only possible state changes are cancellation or data failure.
        if (zone == null)
        {
            var stop = raw.State == "WaitingForContinuationFvg"
                ? NasdaqOptionalContinuation.SupportBlocker(raw, selected, false) : raw.State;
            return raw with { State = stop ?? "WaitingForContinuationFvg", Scan = null };
        }
        var anchor = new M1ResearchAnchor(day, zone.FormationUtc, trigger.Direction,
            NasdaqOptionalContinuation.Boundary(day, NasdaqTradingWindowAlignment.Opening), end);
        return NasdaqOptionalContinuation.Advance(anchor, trigger, raw, selected, minutes);
    }

    private static ContinuationDecision Follow(NasdaqDownstreamReport path, ScOriginBinding? sc, DateTimeOffset end,
        bool includeC2)
    {
        var branch = path.Branches.Single();
        var cuts = new List<NasdaqDownstreamCut>();
        var minutes = new List<Candle>();
        string? selected = null;
        foreach (var raw in branch.Cuts)
        {
            if (raw.AsOfUtc != branch.Trigger.ConfirmedAtUtc.AddMinutes(cuts.Count))
                throw new InvalidOperationException("Incomplete formation history.");
            minutes.AddRange(raw.Evidence.Where(r => r.Candle.Timeframe == One).Select(r => r.Candle));
            var cut = Advance(path.Upstream.Day, branch.Trigger, raw, selected, minutes, end, includeC2);
            selected ??= cut.Continuation?.Formation.Id;
            if (sc != null)
            {
                var check = NasdaqScOrigin.Evaluate(sc, ScOriginPolicy.B1,
                    branch.Cuts.Take(cuts.Count + 1).SelectMany(c => c.Evidence), cut.AsOfUtc,
                    alignment: cut.State == "DocumentaryRealignment" ? cut.AsOfUtc : null);
                if (check.Veto) cut = cut with { State = check.Collision ? "MaterialEventsAtSameCut" : "SC/" + check.State };
            }
            cuts.Add(cut);
            if (cut.State is "WaitingForContinuationFvg" or "WaitingForPullback" or "WaitingForRealignment") continue;
            if (cut.State != "DocumentaryRealignment") break;
            var bounded = path with { Branches = [branch with { Cuts = cuts.ToArray() }] };
            var entry = Price(bounded, cut);
            return new(path.Source.CandidateId!, entry.State, cuts.ToArray(), entry);
        }
        return new(path.Source.CandidateId!, cuts[^1].State, cuts.ToArray(), null);
    }

    // Keep the historical C3->M1 evidence checks but select V5's intact local target.
    private static NasdaqIntegratedEntryReport Price(NasdaqDownstreamReport path, NasdaqDownstreamCut cut)
    {
        var entry = NasdaqIntegratedEntry.Evaluate(path, cut.AsOfUtc);
        var branch = path.Branches.Single();
        if (entry.Decision != cut || entry.Signal == null || entry.Structure!.SourceGaps.Count != 0)
            throw new InvalidOperationException("Unverified C3 realignment: " + entry.State);
        var study = NasdaqStructuralExit.Inspect(path.Upstream.Day, entry.Signal.Candle, branch.Trigger.Direction,
            path.Source.Target!.Selected, [], branch.Cuts.SelectMany(c => c.Evidence), cut.Provenance);
        var choice = study.Choices.Single(c => c.Arm == 'B');
        var contacts = study.Levels.Where(l => choice.Ids.Contains(l.Id)).ToDictionary(l => l.Id, l => l.Status);
        if (study.StopId != entry.ActiveStop?.Id || contacts.Count != choice.Ids.Length ||
            contacts.Values.Any(v => v != "Untouched"))
            throw new InvalidOperationException("Structural geometry drift.");
        var proposal = entry.ProposedTarget! with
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
        var blockers = entry.Blockers.Where(x => x != entry.State).ToList();
        if (choice.Geometry == null) blockers.Add(choice.State);
        return entry with { State = choice.State, Blockers = blockers, Geometry = choice.Geometry,
            ProposedTarget = proposal, TargetContacts = contacts };
    }

    // Adapt only the scan anchor for the timing inventory. The frozen V5 Extend method
    // deliberately rejects non-trigger anchors. Select and reprice using its original consumers.
    private static PersistenceTrail Extend(NasdaqV4Route route, NasdaqDownstreamBranch branch, ScOriginBinding? sc)
    {
        var entry = route.Decision.Entry!;
        var anchor = entry.Decision!.Scan!.Anchor;
        var trigger = branch.Trigger;
        var buy = trigger.Direction == M5FvgDirection.Bullish;
        var zone = entry.Decision.Continuation!.Formation;
        if (anchor.AtUtc != zone.FormationUtc || entry.ActiveStop != null ||
            entry.Decision.Scan.FirstRealignmentUtc != entry.AsOfUtc)
            throw new InvalidOperationException("Unbound formation anchor.");
        var frames = new List<PersistenceCut>();
        var rows = new List<NasdaqObservedCandle>();
        var post = new List<Candle>();
        M5StructuralPivot? protection = null;
        DateTimeOffset? arrival = null;
        foreach (var cut in branch.Cuts)
        {
            var at = cut.AsOfUtc;
            rows.AddRange(cut.Evidence);
            post.AddRange(cut.Evidence.Where(r => r.Candle.Timeframe == One &&
                r.Candle.OpenTimeUtc >= anchor.AtUtc).Select(r => r.Candle));
            if (at < entry.AsOfUtc) continue;
            var scan = EvaluateM1RealignmentCandidateUseCase.Scan(anchor, M1RealignmentProfile.PullbackRangeReclaim,
                at, post);
            if (scan.FirstRealignmentUtc != entry.AsOfUtc || scan.SourceGaps.Count != 0 ||
                sc == null && (cut.Origin?.Formation.Id != trigger.OriginZone?.Formation.Id ||
                    cut.Origin?.InversionUtc != trigger.ConfirmedAtUtc))
                throw new InvalidOperationException("Lost original attempt or origin.");
            var mark = cut.Evidence.Single(r => r.Candle.Timeframe == One && r.AvailableAtUtc == at);
            var c = mark.Candle;
            var m5 = new CandleSeries(c.ProviderId, c.Symbol, Five,
                rows.Where(r => r.Candle.Timeframe == Five).Select(r => r.Candle));
            var observation = NasdaqPersistenceGeometry.Observe(m5, c, trigger.Direction, cut.Provenance);
            var stop = NasdaqActiveStructuralStop.Select(observation, m5);
            var attempt = scan.Attempts.LastOrDefault();
            var aligned = attempt?.ConfirmedAtUtc == at && attempt.WindowEligible;
            if (at == entry.AsOfUtc && (stop != null || !aligned || mark != entry.Signal))
                throw new InvalidOperationException("Unprotected signal drift.");
            var origin = sc == null ? null : NasdaqScOrigin.Evaluate(sc, ScOriginPolicy.B1, rows, at,
                alignment: aligned ? at : null);
            var touched = entry.ProposedTarget!.TargetPrice is { } tp && (buy ? c.High >= tp : c.Low <= tp);
            var lost = protection != null && NasdaqActiveStructuralStop.FirstAdverseClose(m5.Candles, protection, buy) != null;
            var vetoes = NasdaqSetupPersistence.Vetoes(cut with { Scan = scan }, zone.Id,
                aligned, sc == null, origin?.Veto == true, touched, lost);
            if (vetoes.Length == 0 && stop != null)
            {
                arrival ??= at;
                protection ??= stop;
            }
            frames.Add(new(at, "FormationInventory", sc == null ? "IfvgOriginTracked" : "B1",
                mark.EvidenceId, c.Close, cut.Continuation?.Formation.Id, attempt?.Id, attempt?.StartUtc,
                attempt?.ObservedAtUtc, aligned, attempt == null ? null : buy ? attempt.High : attempt.Low,
                null, stop, arrival, "Unclassified", false, vetoes, origin?.Lost, null));
            if (vetoes.Length != 0) break;
        }
        return new(route.Key, branch.MarketEvent.MarketEventId, trigger.Kind.ToString(), trigger.Direction,
            entry.AsOfUtc, "FormationInventory", frames.ToArray());
    }

    private static string[] Exclusions(NasdaqDownstreamCut cut) => cut.Diagnostics.Where(d => !d.Eligible)
        .Select(d => d.Reason + "/" + d.Zone.Formation.Id).ToArray();

    internal static FormationMark Describe(QualitySignal signal, NasdaqDownstreamBranch branch)
    {
        if (signal.TriggerId != branch.MarketEvent.MarketEventId || signal.TriggerAt != branch.Trigger.ConfirmedAtUtc)
            throw new ArgumentException("Unrelated trigger.");
        var visible = branch.Cuts.TakeWhile(c => c.AsOfUtc <= signal.Signal).ToArray();
        var cut = visible.Last();
        if (cut.AsOfUtc != signal.Signal) throw new InvalidOperationException("Missing signal cut.");
        var f = cut.Continuation?.Formation;
        var status = NasdaqOptionalContinuation.SupportBlocker(cut, null, true) ??
            (f == null ? signal.Support == null ? "NoEligibleFormation" : "InconsistentMetadata" :
            signal.Support == null ? "FormedUnregistered" : signal.Support == f.Id ? "Active" : "IdentityMismatch");
        var touch = f == null ? null : visible.SelectMany(c => c.Evidence).Where(r =>
            r.AvailableAtUtc <= signal.Signal && r.Candle.Timeframe == One && r.Candle.OpenTimeUtc >= f.FormationUtc &&
            r.Candle.Low <= f.UpperBoundary && r.Candle.High >= f.LowerBoundary).Min(r => (DateTimeOffset?)r.AvailableAtUtc);
        // Suffix-only diagnostics, after both lifecycles have finished. Never backdate a support.
        var later = branch.Cuts.FirstOrDefault(c => c.Continuation?.Formation.FormationUtc > signal.Signal);
        return new(signal.Key, signal.Signal, status, signal.Support, f?.Id, f?.FormationUtc, touch, Exclusions(cut),
            later?.Continuation?.Formation.FormationUtc, branch.Cuts[^1].Continuation?.InversionUtc,
            branch.Cuts[^1].AsOfUtc);
    }
}
