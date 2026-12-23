using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqTargetQuality;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record QualitySignal(string Key, string Trigger, string TriggerId, DateTimeOffset Crossing,
    DateTimeOffset TriggerAt, string Attempt, DateTimeOffset Pullback, DateTimeOffset Observed,
    DateTimeOffset First, DateTimeOffset Protection, DateTimeOffset Signal, string Minute, string StopId,
    decimal Stop, decimal Close, DateTimeOffset SelectedAt, decimal Objective, string[] References,
    string[] Categories, string? Support, string[] Blockers)
{
    public bool Persistent => Signal != First;
    public double TakeToTrigger => (TriggerAt - Crossing).TotalMinutes;
    public double TriggerToPullback => (Pullback - TriggerAt).TotalMinutes;
    public double PullbackToSignal => (Signal - Pullback).TotalMinutes;
    public double FirstToProtection => (Protection - First).TotalMinutes;
    public double ProtectionToSignal => (Signal - Protection).TotalMinutes;
}

public sealed record QualityInventory(QualitySignal Source, ExitLevel[] Levels,
    Dictionary<string, M5StructuralRelation> Relations, QualityChoice[] Choices);

public sealed record QualityArm(QualityPolicy Policy, int Geometries, ContinuationSlot Slot,
    string Change, string? Key, string? Trigger, bool? Persistent, string? Basis,
    QualityPair? Pair, QualityObservation? Observation)
{
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
    public double? SignalToOpen => (Slot.Outcome?.EntryUtc - Slot.Reserved)?.TotalMinutes;
}

public static class NasdaqTargetLifecycle
{
    private sealed record Bound(ContinuationDecision Decision, QualityInventory Inventory);

    // The timing study intentionally publishes only the event identity. Rebind its closed
    // prefix to the frozen detector and pricing primitive before varying the final target.
    private static ContinuationDecision BindSignal(NasdaqV4Route route, NasdaqIntegratedPrefix[] prefixes,
        ProtectionPath path)
    {
        var selected = path.Events[^1];
        var first = route.Decision.Entry!;
        var original = first.Downstream;
        var branch = original.Branches.Single();
        var anchor = first.Decision!.Scan!.Anchor;
        var at = selected.AsOfUtc;
        var history = prefixes.Where(p => p.Sequence >= original.Upstream.Steps[^1].Sequence &&
            p.AsOfUtc <= at).ToArray();
        var raw = NasdaqIntegratedDownstream.Run(original.Upstream, original.Source.Category, history, at)
            .Branches.Single();
        if (first.State != "ActiveStructuralStopUnavailable" || first.AsOfUtc != path.First ||
            raw.MarketEvent.MarketEventId != path.TriggerId || raw.Trigger.Id != branch.Trigger.Id ||
            raw.Trigger.Direction != path.Direction || raw.Cuts[^1].AsOfUtc != at)
            throw new ArgumentException("Persistent trigger mismatch.");
        var timeline = branch.Cuts.ToList();
        var minutes = new List<Candle>();
        foreach (var cut in raw.Cuts)
        {
            minutes.AddRange(cut.Evidence.Where(r => r.Candle.Timeframe == new Timeframe(1, TimeframeUnit.Minute) &&
                r.Candle.OpenTimeUtc >= anchor.AtUtc).Select(r => r.Candle));
            if (cut.AsOfUtc <= path.First) continue;
            var scan = EvaluateM1RealignmentCandidateUseCase.Scan(anchor, M1RealignmentProfile.PullbackRangeReclaim,
                cut.AsOfUtc, minutes.ToArray());
            if (scan.SourceGaps.Count != 0 || scan.FirstRealignmentUtc != path.First)
                throw new ArgumentException("M1 coverage or first signal changed.");
            timeline.Add(cut with { Scan = scan, State = cut.AsOfUtc == at ? "DocumentaryRealignment" : "Waiting" });
        }
        var signal = timeline[^1].Evidence.Single(r => r.EvidenceId == selected.Minute);
        var attempt = timeline[^1].Scan!.Attempts.Single(a => a.ConfirmedAtUtc == at && a.WindowEligible);
        if (attempt.Id != selected.Attempt || attempt.StartUtc != selected.Clock!.PullbackStartEffectiveAtUtc ||
            attempt.ObservedAtUtc != selected.Clock.PullbackConfirmedAtUtc || signal.Candle.Close != selected.Close ||
            timeline.SelectMany(c => c.Evidence).Any(r => r.AvailableAtUtc != r.Candle.CloseTimeUtc))
            throw new ArgumentException("Nominal cut mismatch.");
        var entry = NasdaqPersistenceGeometry.Reprice(first, timeline, signal, selected.Stop!);
        return new(path.Key, entry.State, timeline.ToArray(), entry);
    }

    private static Bound Bind(NasdaqV4Market market, NasdaqV4Route route, ProtectionPath? recovered,
        NasdaqV4Report report, NasdaqIntegratedPrefix[] prefixes)
    {
        var decision = recovered == null ? route.Decision : BindSignal(route, prefixes, recovered);
        var e = decision.Entry!;
        var at = e.AsOfUtc;
        var first = route.Decision.Entry!;
        var source = e.Downstream.Source;
        var objective = source.Target!.Selected!;
        var branch = e.Downstream.Branches.Single();
        var attempt = e.Decision!.Scan!.Attempts.Single(x => x.WindowEligible && x.ConfirmedAtUtc == at);
        var pivot = e.ActiveStop!;
        var prefix = prefixes.Single(p => p.AsOfUtc == at);
        if (prefix.Blocker != null || prefix.Provenance != report.PacketSha256 || prefix.Day != report.Day ||
            pivot.ConfirmedAtUtc > at || objective.SelectedAtUtc > at || at >= report.ExclusiveEndUtc ||
            e.Signal!.AvailableAtUtc != at || e.Signal.Candle.CloseTimeUtc != at ||
            recovered != null && (recovered.GeometryAvailableAtUtc != at ||
                recovered.Events[^1].Vetoes.Length != 0 || recovered.Events[^1].Status != "Eligible"))
            throw new ArgumentException("Unverified decision prefix.");
        // H4 is absent from the V4 execution prefix. Attach closed H4 only to the reference inventory.
        var hourly = market.H4.Candles.Where(c => c.CloseTimeUtc <= at).Select(c =>
            new NasdaqObservedCandle(c, c.CloseTimeUtc, FormattableString.Invariant($"H4/{c.OpenTimeUtc:O}")));
        var study = NasdaqStructuralExit.Inspect(report.Day, e.Signal.Candle, branch.Trigger.Direction,
            objective, report.Levels, prefix.Rows.Concat(hourly), report.PacketSha256);
        var choices = Enum.GetValues<QualityPolicy>().Select(p => Choose(p, study, objective)).ToArray();
        var control = choices.Single(c => c.Policy == QualityPolicy.A).Selection;
        if (study.StopId != pivot.Id || study.Stop != pivot.Price || control.Geometry != e.Geometry ||
            !control.Ids.SequenceEqual(e.ProposedTarget!.SelectedIds))
            throw new InvalidOperationException("Frozen geometry drift.");
        var signal = new QualitySignal(route.Key, branch.Trigger.Kind.ToString(), branch.MarketEvent.MarketEventId,
            source.Crossing!.AvailableAtUtc, branch.Trigger.ConfirmedAtUtc, attempt.Id, attempt.StartUtc,
            attempt.ObservedAtUtc, first.AsOfUtc, pivot.ConfirmedAtUtc, at, e.Signal.EvidenceId, pivot.Id,
            pivot.Price, study.Signal, objective.SelectedAtUtc, objective.Price,
            objective.References.Select(x => x.Id).ToArray(), objective.References.Select(x => x.Category).ToArray(),
            e.Decision.Continuation?.Formation.Id, e.Blockers.ToArray());
        var relations = e.Structure!.ConfirmedSwings.ToDictionary(x => x.Pivot.Id, x => x.Relation);
        return new(decision, new(signal, study.Levels, relations, choices));
    }

    private static ContinuationDecision Project(Bound bound, QualityPolicy policy)
    {
        var d = bound.Decision;
        var entry = d.Entry!;
        var choice = bound.Inventory.Choices.Single(c => c.Policy == policy).Selection;
        if (policy == QualityPolicy.A) return d;
        if (choice.Geometry == null) return d with { State = choice.State, Entry = null };
        var proposal = entry.ProposedTarget! with
        {
            TargetPrice = choice.Price, SelectedIds = choice.Ids, ReasonCode = Id + "/" + policy,
            RewardDistancePoints = choice.Geometry.RewardPoints,
            Outcome = choice.Ids.Length == 1 ? StructuralTargetOutcome.TargetIdentified :
                StructuralTargetOutcome.TiedTargetsIdentified
        };
        var contacts = choice.Ids.ToDictionary(k => k, k => policy == QualityPolicy.F ? "Untouched" :
            bound.Inventory.Levels.Single(l => l.Id == k).Status);
        if (contacts.Values.Any(v => v != "Untouched")) throw new InvalidOperationException("Consumed target.");
        return d with { Entry = entry with { Geometry = choice.Geometry, ProposedTarget = proposal, TargetContacts = contacts } };
    }

    private static ContinuationSlot Reserve(NasdaqV4Report report, NasdaqV4Run run, ContinuationDecision[] decisions,
        NasdaqObservedCandle[] management, NasdaqObservedCandle[] rows, ScOriginPolicy policy,
        IReadOnlyDictionary<string, ScOriginBinding> origins)
    {
        var end = report.ExclusiveEndUtc;
        var lanes = run.Routes.Zip(decisions, (r, d) => new IntegratedExperimentLane(r.Key, r.Objective,
            r.SelectedAt, null, d.Entry?.Downstream, d.Entry, null, d.State)).ToArray();
        var control = run.Objective == NasdaqV4Objective.A ? NasdaqIntegratedArm.B : NasdaqIntegratedArm.C;
        var slot = NasdaqOptionalContinuation.Reserve(report.Day, report.Preparation, report.Candidates.Select(c => c.Gate).ToArray(),
            new(control, lanes, null), decisions, management, report.AsOfUtc, false,
            NasdaqIntegratedV4.Closing(report.Window));
        if (slot.Reserved >= end || slot.Outcome?.EntryUtc >= end)
            throw new InvalidOperationException("First slot or exclusive end changed.");
        var checks = new Dictionary<string, ScOriginCut>();
        if (slot.Outcome?.EntryUtc is { } open)
        foreach (var k in slot.Keys.Where(origins.ContainsKey))
        {
            var decision = decisions.Single(d => d.Key == k);
            checks.Add(k, NasdaqScOrigin.Evaluate(origins[k], policy, rows, open,
                alignment: decision.Entry!.AsOfUtc, entry: open));
        }
        return NasdaqScOrigin.PairedSlot(slot, checks);
    }

    public static (QualityInventory[] Inventory, QualityArm[] Arms) Compare(NasdaqV4Market market,
        NasdaqV4Report report, NasdaqV4Run run, NasdaqIntegratedPrefix[] prefixes,
        IReadOnlyDictionary<string, ScOriginBinding> origins, ProtectionResult? timing)
    {
        if (!report.AcquisitionClosed || report.Day != market.Day || report.PacketSha256 != market.PacketSha256 ||
            !report.Runs.Contains(run) || prefixes[^1].AsOfUtc != report.ExclusiveEndUtc.AddMinutes(-1))
            throw new ArgumentException("Complete Development report required.");
        var rows = prefixes[^1].Rows.ToArray();
        var end = report.ExclusiveEndUtc;
        var policy = timing?.Policy ?? ScOriginPolicy.Control;
        var horizon = report.AsOfUtc;
        var paths = timing?.Paths ?? [];
        var signals = new Dictionary<string, Bound>();
        foreach (var route in run.Routes)
        {
            var recovered = paths.SingleOrDefault(p => p.Key == route.Key && p.Events.Any(e => e.Status == "Eligible"));
            if (route.Decision.Entry?.ActiveStop != null || recovered != null)
                signals.Add(route.Key, Bind(market, route, recovered, report, prefixes));
        }
        var original = timing?.Slot ?? run.Slot;
        if (signals.Count == 0)
        {
            if (original.Reserved != null) throw new InvalidOperationException("Missing signal.");
            return ([], Enum.GetValues<QualityPolicy>().Select(p => new QualityArm(p, 0, original,
                "None", null, null, null, null, null, null)).ToArray());
        }
        var from = report.Preparation.AsOfUtc.AddHours(-6);
        var management = market.M1.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= horizon)
            .Concat(market.M5.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc < end))
            .Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc,
                FormattableString.Invariant($"{c.Timeframe}/{c.OpenTimeUtc:O}"))).ToArray();
        var minutes = NasdaqResearchTradeSimulation.ReadClosedMinutes(market.M1, horizon);
        var arms = new List<QualityArm>();
        foreach (var arm in Enum.GetValues<QualityPolicy>())
        {
            var decisions = run.Routes.Select(r => signals.TryGetValue(r.Key, out var b)
                ? Project(b, arm) : r.Decision).ToArray();
            var slot = Reserve(report, run, decisions, management, rows, policy, origins);
            var pos = slot.Outcome;
            var opened = pos?.EntryUtc != null;
            var baseline = original.Outcome;
            var paired = baseline?.EntryUtc != null;
            var change = !opened ? paired ? "Lost" : "None" : !paired ? "New" :
                slot.Keys.SequenceEqual(original.Keys) && pos!.EntryUtc == baseline!.EntryUtc &&
                pos.EntryPrice == baseline.EntryPrice && pos.StopPivotId == baseline.StopPivotId &&
                pos.Stop == baseline.Stop && pos.Direction == baseline.Direction &&
                pos.RealignmentId == baseline.RealignmentId && slot.Reserved == original.Reserved ? "Preserved" : "Replaced";
            QualityPair? pair = null;
            if (paired)
            {
                var choices = original.Keys.Select(k => signals[k].Inventory.Choices.Single(c => c.Policy == arm)).ToArray();
                pair = choices.Skip(1).Any(x => !x.Selection.Ids.SequenceEqual(choices[0].Selection.Ids))
                    ? new("AlternativeTargetAmbiguous", "IdentityConflict", null, null)
                    : Pair(baseline!, choices[0], end, horizon, minutes);
            }
            var key = opened ? slot.Keys.First() : null;
            var inventory = key == null ? null : signals[key].Inventory;
            var choice = inventory?.Choices.Single(c => c.Policy == arm);
            var local = inventory?.Choices.Single(c => c.Policy == QualityPolicy.A).Selection.Price;
            var observation = opened ? Observe(pos!, choice!.Selection.Geometry!, local, horizon, minutes) : null;
            arms.Add(new(arm, decisions.Count(d => d.Entry?.Geometry != null), slot, change, key,
                inventory?.Source.Trigger, inventory?.Source.Persistent, choice?.Basis, pair, observation));
        }
        return (signals.Values.Select(s => s.Inventory).ToArray(), arms.ToArray());
    }
}
