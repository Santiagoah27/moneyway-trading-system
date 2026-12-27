using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

internal sealed record IdentityWindow(NasdaqV4Window Window, int Candidates, ContinuationSlot V4,
    IdentityClock[] Clocks, OriginReview[] Vetoes, IdentityWait[] Attempts)
{
    public bool EntryAuthorized => false;
    public bool BrokerExecution => false;
    public bool CanonicalAdmissionPermitted => false;
    public decimal? NetR => null;
}

internal sealed record IdentityClock(string Policy, ContinuationSlot A, ContinuationSlot B,
    IdentitySignal[] Decisions, ProfitExit[]? Management);
internal sealed record IdentitySignal(QualitySignal Source, bool Buy, string AnchorId, DateTimeOffset Anchor,
    string[] Revisions, string? Zone, string InitialState, string? InitialAttempt, decimal FirstClose,
    string[] FirstIds, decimal? FirstTarget, DateTimeOffset? Arrival, string? FirstStop, int StopChanges,
    M5StructuralPivot Stop, string[] StopParents, bool? Early, bool? Joint, decimal FavorableDuringWait,
    decimal? FavorableBeforeOpen, bool? WaitingContactA, bool? WaitingContactB, decimal? DelayedOpen,
    string SessionState, string AOrigin, string BOrigin, string Continuity,
    QualityChoice A, QualityChoice B, TargetReference[] Inventory);
internal sealed record TargetReference(ExitLevel Level, string? Relation, bool? Dual, string[] Parents);
internal sealed record IdentityWait(string Key, string TriggerId, DateTimeOffset First, string Terminal,
    ProtectionEvent[] Events);
internal sealed record OriginReview(string Key, string Crossing, string Trigger, bool Buy, string Anchor,
    decimal Extreme, DateTimeOffset Confirmed, DateTimeOffset Open, ScOriginCut B1, ScOriginCut B2);

internal static class NasdaqTargetIdentity
{
    internal const string Id = "EXP-NQ-TARGET-IDENTITY-PERSISTENCE-V1";

    // Diagnostic provenance. Does not assign a priority to a newer or older price.
    internal static string Membership(ExitChoice choice, ExitLevel[] levels, DateTimeOffset at, DateTimeOffset anchor)
    {
        if (choice.Ids.Length == 0 || choice.Price == null) return "Absent";
        if (choice.Ids.Distinct().Count() != choice.Ids.Length) throw new InvalidDataException("Duplicate ID.");
        var selected = levels.Where(l => l.Frame == "M5" && l.Known <= at && choice.Ids.Contains(l.Id)).ToArray();
        if (selected.Length != choice.Ids.Length || selected.Select(l => l.Id).Distinct().Count() != selected.Length ||
            selected.Any(l => !l.Favorable || l.Status != "Untouched" || l.FirstContact != null ||
                l.Price != choice.Price || l.Origin >= l.Known))
            throw new InvalidDataException("Unavailable, consumed or conflicting local reference.");
        return selected.All(l => l.Origin >= anchor) ? "Episode" :
            selected.All(l => l.Origin < anchor) ? "Historical" : "Mixed";
    }

    internal static string Retention(string[] original, string[] final, IEnumerable<ExitLevel> levels)
    {
        if (original.Length == 0) return "NoOriginal";
        var known = levels.Where(l => original.Contains(l.Id)).ToArray();
        if (known.Length != original.Length) return "Unproven";
        if (known.Any(l => l.FirstContact.HasValue || l.Status == "Consumed")) return "Consumed";
        if (known.Any(l => l.Status != "Untouched" || !l.Favorable)) return "Unavailable";
        return original.ToHashSet().SetEquals(final) ? "SameReferences" :
            final.Intersect(original).Any() ? "PartialOverlap" : "DifferentIntactReference";
    }

    internal static void VerifyAttempt(QualitySignal signal, ProtectionPath? path)
    {
        if (!signal.Persistent) return;
        if (path == null || signal.Signal <= signal.First || signal.Protection > signal.Signal ||
            path.First != signal.First || path.Key != signal.Key || path.TriggerId != signal.TriggerId ||
            path.Kind != signal.Trigger || path.Events.Length == 0 || path.Events[0].AsOfUtc != signal.First ||
            path.Events[0].Attempt == signal.Attempt || path.Events.Any(e => e.Vetoes.Length != 0) ||
            path.Events.Take(path.Events.Length - 1).Any(e => e.Status == "Eligible") ||
            path.Events[^1] is not { Status: "Eligible", Clock: not null } last ||
            last.AsOfUtc != signal.Signal || last.Attempt != signal.Attempt || last.Stop?.Id != signal.StopId ||
            last.Clock.ProtectionAvailableAtUtc != signal.Protection || last.Clock.PullbackStartEffectiveAtUtc != signal.Pullback)
            throw new InvalidDataException("Inconsistent setup or non-first recovery.");
    }

    private static IdentitySignal Describe(NasdaqV4Report report, NasdaqV4Route route, QualityInventory inventory,
        NasdaqV4Market market, CandleSeries five, ProtectionPath? path, PersistenceTrail? trail)
    {
        var signal = inventory.Source;
        var entry = route.Decision.Entry!;
        var branch = entry.Downstream.Branches.Single();
        var trigger = branch.Trigger;
        var buy = trigger.Direction == M5FvgDirection.Bullish;
        var candidate = report.Candidates.Single(c => c.Key == signal.Key);
        var anchor = candidate.Reference.Replacement!.Anchor;
        var first = entry.Decision!.Scan!.Attempts.Single(x => x.ConfirmedAtUtc == entry.AsOfUtc && x.WindowEligible);
        if (signal.First != entry.AsOfUtc || signal.TriggerId != branch.MarketEvent.MarketEventId ||
            signal.TriggerAt != trigger.ConfirmedAtUtc || candidate.Reference.Crossing!.AvailableAtUtc != signal.Crossing ||
            anchor.AvailableAtUtc > signal.TriggerAt || signal.TriggerAt > signal.First ||
            signal.Signal >= report.ExclusiveEndUtc || signal.SelectedAt > signal.Signal)
            throw new InvalidDataException("Unbound episode.");
        VerifyAttempt(signal, path);
        var at = signal.Signal;
        var sign = buy ? 1 : -1;
        var one = market.M1.Candles;
        var c = one.Single(x => x.CloseTimeUtc == at);
        var snapshot = NasdaqPersistenceGeometry.Observe(five, c, trigger.Direction, report.PacketSha256);
        var swings = snapshot.ConfirmedSwings.ToDictionary(x => x.Pivot.Id);
        var stop = swings[signal.StopId];
        if (stop.Pivot.ConfirmedAtUtc > at || stop.Pivot.Price != signal.Stop ||
            NasdaqActiveStructuralStop.Select(snapshot, five)?.Id != signal.StopId)
            throw new InvalidDataException("Protection drift.");
        var levels = inventory.Levels;
        var refs = levels.Select(level =>
        {
            if (level.Known > at || level.FirstContact > at) throw new InvalidDataException("Future reference.");
            var swing = level.Frame == "M5" ? swings[level.Id] : null;
            return new TargetReference(level, swing?.Relation.ToString(), swing?.Pivot.SimultaneousHighAndLow,
                swing?.Previous.Select(p => p.Id).ToArray() ?? []);
        }).ToArray();
        var a = inventory.Choices.Single(x => x.Policy == QualityPolicy.A);
        var b = inventory.Choices.Single(x => x.Policy == QualityPolicy.B);
        var legacy = NasdaqStructuralExit.Choose('B', levels, at, c.Close, buy, signal.Stop, null);
        if (a.Selection.Price != legacy.Price || !legacy.Ids.SequenceEqual(a.Selection.Ids) ||
            legacy.Geometry != a.Selection.Geometry) throw new InvalidDataException("I1 differs from V4 selection.");
        var firstIds = entry.ProposedTarget?.SelectedIds.ToArray() ?? [];
        var cuts = trail?.Cuts.TakeWhile(x => x.At <= at).ToArray() ?? [];
        var active = cuts.Where(x => x.Stop != null).Select(x => x.Stop!).ToArray();
        var clock = path?.Events.LastOrDefault()?.Clock;
        if (signal.Persistent && (cuts.Length == 0 || cuts[0].Attempt != first.Id || cuts[^1].At != at ||
            cuts[^1].Stop?.Id != signal.StopId || cuts.Any(x => x.Vetoes.Length > 0)))
            throw new InvalidDataException("Missing or superseded persistence prefix.");
        var firstClose = entry.Signal!.Candle.Close;
        var excursion = one.Where(x => x.OpenTimeUtc >= signal.First && x.CloseTimeUtc <= at)
            .Select(x => sign * ((buy ? x.High : x.Low) - firstClose)).Prepend(0).Max();
        // Post-selection evidence only. Never used to choose a signal, reference or reservation.
        var waiting = one.SingleOrDefault(x => x.OpenTimeUtc == at && x.CloseTimeUtc <= report.AsOfUtc);
        var opening = one.SingleOrDefault(x => x.OpenTimeUtc == at.AddMinutes(1) &&
            x.OpenTimeUtc < report.ExclusiveEndUtc && x.CloseTimeUtc <= report.AsOfUtc);
        bool? Hit(decimal? price) => waiting == null || price == null ? null :
            (buy ? waiting.High >= price : waiting.Low <= price);
        return new(signal, buy, anchor.EvidenceId, anchor.Candle.OpenTimeUtc,
            candidate.Revisions.Select(x => x.EvidenceId).ToArray(), trigger.OriginZone?.Formation.Id,
            entry.State, first.Id, firstClose, firstIds, entry.ProposedTarget?.TargetPrice,
            signal.Persistent ? clock?.FirstProtectionAtUtc : at, active.FirstOrDefault()?.Id ?? signal.StopId,
            active.Zip(active.Skip(1)).Count(p => p.First.Id != p.Second.Id), stop.Pivot,
            stop.Previous.Select(x => x.Id).ToArray(), clock?.Early, clock?.Joint, excursion,
            waiting == null ? null : Math.Max(0, sign * ((buy ? waiting.High : waiting.Low) - c.Close)),
            Hit(a.Selection.Price), Hit(b.Selection.Price), opening?.Open,
            inventory.Choices.Single(x => x.Policy == QualityPolicy.C).Basis,
            Membership(a.Selection, levels, at, anchor.Candle.OpenTimeUtc),
            Membership(b.Selection, levels, at, anchor.Candle.OpenTimeUtc),
            Retention(firstIds, a.Selection.Ids, levels), a, b, refs);
    }


    internal static IdentityWindow Inspect(NasdaqV4Report report, NasdaqV4Market market, CandleSeries five,
        NasdaqIntegratedPrefix[] prefixes, V5EconomicRow[] rows, RiskWindow frozen)
    {
        var run = report.Runs.Single(r => r.Objective == NasdaqV4Objective.B);
        var final = prefixes[^1].Rows.ToArray();
        var origins = run.Routes.Where(r => r.Decision.Entry?.Downstream.Branches.Single().Trigger.Kind ==
            M5ConfirmationKind.StructuralChange).ToDictionary(r => r.Key, r =>
                Origin(report, report.Candidates.Single(c => c.Key == r.Key), final));
        if (frozen.Window != report.Window || !report.Candidates.Select(c => c.Key)
            .SequenceEqual(frozen.Candidates.Select(c => c.Key)))
            throw new InvalidDataException("Opportunity inventory changed.");
        var history = NasdaqSetupPersistence.Compare(market, report, run, prefixes, origins)
            .Where(x => x.Policy == ScOriginPolicy.B1).ToDictionary(x => x.Arm);
        var trail = history[PersistenceArm.C];
        var off = history[PersistenceArm.A];
        var clocks = NasdaqProtectionTiming.Compare(market, report, run, prefixes, origins, trail);
        var attempts = clocks.Single(x => x.Timing == ProtectionPolicy.P1T1).Paths
            .Select(p => new IdentityWait(p.Key, p.TriggerId, p.First, p.Terminal, p.Events)).ToArray();

        var v4 = rows[0].Source.Slot;
        var vetoes = new List<OriginReview>();
        if (v4.Outcome?.EntryUtc is { } open)
        foreach (var key in v4.Keys.Where(origins.ContainsKey))
        {
            var sc = origins[key];
            ScOriginCut Cut(ScOriginPolicy policy) => NasdaqScOrigin.Evaluate(sc, policy, final, open,
                alignment: v4.Reserved, entry: open);
            var b1 = Cut(ScOriginPolicy.B1);
            if (b1.Veto)
                vetoes.Add(new(key, sc.CrossingId, sc.TriggerId, sc.Buy, sc.Anchor.EvidenceId,
                    sc.Extreme, sc.ObservedAtUtc, open, b1, Cut(ScOriginPolicy.B2)));
        }

        IdentityClock Evaluate(string policy, ProtectionResult timing)
        {
            var (inventory, arms) = NasdaqTargetLifecycle.Compare(market, report, run, prefixes, origins, timing);
            var a = arms.Single(x => x.Policy == QualityPolicy.A);
            var b = arms.Single(x => x.Policy == QualityPolicy.B);
            NasdaqIntegratedV5.RequireSameEntry(timing.Slot, a.Slot);
            if (a.Slot.Outcome?.Target != timing.Slot.Outcome?.Target)
                throw new InvalidDataException("Local target changed.");
            if (a.Slot.Outcome?.EntryUtc != null && b.Slot.Outcome?.EntryUtc != null)
                NasdaqIntegratedV5.RequireSameEntry(a.Slot, b.Slot);
            var decisions = inventory.Where(i => policy == "P1T1" || a.Slot.Keys.Contains(i.Source.Key) ||
                b.Slot.Keys.Contains(i.Source.Key)).Select(i => Describe(report,
                run.Routes.Single(r => r.Key == i.Source.Key), i, market, five,
                timing.Paths.SingleOrDefault(p => p.Key == i.Source.Key),
                trail.Trails.SingleOrDefault(t => t.Key == i.Source.Key))).ToArray();
            ProfitExit[]? management = null;
            if (policy is "Off" or "P1T1" && b.Slot.Outcome?.EntryUtc != null)
            {
                var left = NasdaqV5Economics.Observe("A", rows[1].Source, a);
                var right = NasdaqV5Economics.Observe("B", rows[2].Source, b);
                var candidate = report.Candidates.Single(c => c.Key == b.Key);
                var context = NasdaqProfitProtection.Describe(inventory.Single(i => i.Source.Key == b.Key),
                    candidate.Gate.Decision.ToString(), candidate.Reference.Category,
                    b.Slot.Outcome.Direction == M5FvgDirection.Bullish);
                management = NasdaqProfitProtection.Evaluate(left, right, !left.Source.Opened, context,
                    market.M1, five, report.AsOfUtc).Exits;
            }
            return new(policy, a.Slot, b.Slot, decisions, management);
        }
        // An empty path set cannot recover any failed alignment. Keep the original SC veto.
        var control = Evaluate("Off", new(ProtectionPolicy.P1T1, ScOriginPolicy.B1, [], off.Slot, off.EntryVetoes));
        var variants = clocks.Where(t => t.Timing != ProtectionPolicy.P0T1)
            .Select(t => Evaluate(t.Timing.ToString(), t)).Prepend(control).ToArray();
        return new(report.Window, report.Candidates.Length, v4, variants, vetoes.ToArray(), attempts);
    }

    private static ScOriginBinding Origin(NasdaqV4Report report, NasdaqV4Candidate candidate, NasdaqObservedCandle[] rows)
    {
        var reference = candidate.Reference;
        var first = reference.OriginalAnchor!;
        var last = reference.Replacement!.Arbitration;
        var cuts = new List<NasdaqFollowUpCut>();
        for (var at = first.AvailableAtUtc; at <= last.AsOfUtc; at = at.AddMinutes(5))
            cuts.Add(NasdaqCrossingConfirmationFollowUp.Evaluate(report.Day, at, cuts.Count + 1, reference.Category,
                first.Candle.ProviderId, first.Candle.Symbol, rows.Where(r => r.AvailableAtUtc <= at), report.PacketSha256));
        var origin = NasdaqScOrigin.Bind(report.Day, candidate.Key, report.PacketSha256, cuts);
        if (origin.TriggerId != last.StructuralChanges.Single().MarketEventId ||
            origin.CrossingId != reference.Crossing!.EvidenceId || origin.Anchor != reference.Replacement.Anchor ||
            !origin.Anchors.Skip(1).SequenceEqual(candidate.Revisions) || origin.ObservedAtUtc != last.AsOfUtc)
            throw new InvalidOperationException("Changed SC origin, trigger or revision lineage.");
        return origin;
    }
}
