using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Worker.NasdaqExposedBenchmarkCommand;

namespace MoneyWay.Worker;

internal sealed record TargetDivergence(DateOnly Day, NasdaqV4Window Window, string Packet, string[] Fields,
    ContinuationSlot A, ContinuationSlot B, DateTimeOffset? WaitingCloseUtc, decimal? WaitingHigh,
    decimal? WaitingLow, decimal? DelayedOpen, string Cause, bool Verified)
{
    public string Classification => NasdaqExposedBenchmark.Classification;
    public decimal? PairedDifferenceR => null;
    public bool PairedAttributionAllowed => false;
}

internal sealed class UnverifiedPair(TargetDivergence evidence) :
    InvalidOperationException("Unverified or material target divergence. Stop for review.")
{
    internal TargetDivergence Evidence => evidence;
}

// This diagnostic operates on the original terminal slots. It cannot turn a failed pair into a V5 run.
internal static class NasdaqExposedDivergence
{
    internal const string Rejection = "Target policy changed the paired reservation or entry.";

    internal static TargetDivergence Inspect(DateOnly day, NasdaqV4Window window, string packet,
        ContinuationSlot a, ContinuationSlot b, DateTimeOffset end, DateTimeOffset horizon,
        IReadOnlyDictionary<DateTimeOffset, Candle> minutes)
    {
        var x = a.Outcome;
        var y = b.Outcome;
        var fields = new List<string>();
        if (a.Reserved != b.Reserved) fields.Add(nameof(a.Reserved));
        if (!a.Keys.SequenceEqual(b.Keys)) fields.Add(nameof(a.Keys));
        if (a.Convergence != b.Convergence) fields.Add(nameof(a.Convergence));
        if (x?.RealignmentId != y?.RealignmentId) fields.Add(nameof(x.RealignmentId));
        if (x?.AvailableAtUtc != y?.AvailableAtUtc) fields.Add(nameof(x.AvailableAtUtc));
        if (x?.Direction != y?.Direction) fields.Add(nameof(x.Direction));
        if (x?.StopPivotId != y?.StopPivotId) fields.Add(nameof(x.StopPivotId));
        if (x?.Stop != y?.Stop) fields.Add(nameof(x.Stop));
        var samePlan = fields.Count == 0;
        if (x?.EntryUtc != y?.EntryUtc) fields.Add(nameof(x.EntryUtc));
        if (x?.EntryPrice != y?.EntryPrice) fields.Add(nameof(x.EntryPrice));
        if (x?.EntryEvidenceCloseUtc != y?.EntryEvidenceCloseUtc) fields.Add(nameof(x.EntryEvidenceCloseUtc));

        var t = a.Reserved;
        var wait = t == null ? null : minutes.GetValueOrDefault(t.Value);
        var next = t == null ? null : minutes.GetValueOrDefault(t.Value.AddMinutes(1));
        TargetDivergence Decision(string cause, bool verified = false) =>
            new(day, window, packet, fields.ToArray(), a, b, wait?.CloseTimeUtc, wait?.High, wait?.Low,
                next?.Open, cause, verified);
        if (!samePlan || a.Keys.Length == 0 || t == null || x == null || y == null || t != x.AvailableAtUtc ||
            x.Stop == null || x.StopPivotId == null || x.Target == null || y.Target == null || x.Target == y.Target ||
            fields.Count != 3 || x.EntryUtc.HasValue == y.EntryUtc.HasValue)
            return Decision("ReservationOrPlannedIdentityNotPreserved");
        if (wait == null || next == null || wait.CloseTimeUtc != t.Value.AddMinutes(1) ||
            next.CloseTimeUtc != t.Value.AddMinutes(2) || next.CloseTimeUtc > horizon || next.OpenTimeUtc >= end)
            return Decision("EntryEvidenceIncomplete");
        var rejected = x.EntryUtc == null ? x : y;
        var opened = x.EntryUtc == null ? y : x;
        var reason = rejected.Reason;
        if (rejected.Status != NasdaqResearchTradeStatus.Rejected || rejected.GrossR.HasValue ||
            reason is not ("TargetTouchedBeforeModeledEntry" or "ModeledOpenOutsideBracket"))
            return Decision("UnexplainedVeto/" + reason);
        var buy = x.Direction == M5FvgDirection.Bullish;
        var reached = buy ? wait.High >= rejected.Target : wait.Low <= rejected.Target;
        var beyond = buy ? next.Open >= rejected.Target : next.Open <= rejected.Target;
        if (!(buy ? rejected.Target < opened.Target : rejected.Target > opened.Target) ||
            (reason == "TargetTouchedBeforeModeledEntry" ? !reached : reached || !beyond))
            return Decision("VetoNotSupportedByTargetPath");

        // Re-evaluate the actual entry gates without either exit or any post-entry bars.
        NasdaqResearchSimulationOutcome Gate(NasdaqResearchSimulationOutcome o) =>
            NasdaqResearchTradeSimulation.EvaluateEntry(new(o.RealignmentId, o.AvailableAtUtc, o.Direction,
                o.SupportingPathCount, o.Stop, o.Target, NasdaqResearchTradeStatus.Rejected, "GeometryPrepared")
                { StopPivotId = o.StopPivotId, TargetReferenceIds = o.TargetReferenceIds },
                end, next.CloseTimeUtc, new Dictionary<DateTimeOffset, Candle>
                    { [wait.OpenTimeUtc] = wait, [next.OpenTimeUtc] = next }, false);
        var denied = Gate(rejected);
        var admitted = Gate(opened);
        if (denied.EntryUtc != null || denied.Reason != reason || admitted.EntryUtc != opened.EntryUtc ||
            admitted.EntryPrice != opened.EntryPrice || admitted.EntryEvidenceCloseUtc != opened.EntryEvidenceCloseUtc ||
            admitted.EntryUtc != next.OpenTimeUtc || opened.EntryPrice != next.Open)
            return Decision("FrozenEntryGateDisagrees");
        return Decision((x.EntryUtc == null ? "TP-A/" : "TP-B/") + reason, true);
    }

    internal static (QualityArm Arm, TargetDivergence Diagnostic) Diagnose(NasdaqV4Market market,
        NasdaqV5Report single, NasdaqIntegratedPrefix[] prefixes, NasdaqV5Configuration alternative)
    {
        var report = single.Acquisition;
        var baseline = single.Runs.Single();
        if (baseline.Configuration.Target != QualityPolicy.A || !baseline.Configuration.PrincipalPair ||
            alternative != (baseline.Configuration with { Target = QualityPolicy.B }))
            throw new InvalidDataException("Mismatched principal target pair.");
        var run = report.Runs.Single(r => r.Objective == alternative.Objective);
        var rows = prefixes[^1].Rows.ToArray();
        var origins = run.Routes.Where(r => r.Decision.Entry?.Downstream.Branches.Single().Trigger.Kind ==
            M5ConfirmationKind.StructuralChange).ToDictionary(r => r.Key, r =>
                Bind(report, report.Candidates.Single(c => c.Key == r.Key), rows));
        var trail = NasdaqSetupPersistence.Compare(market, report, run, prefixes, origins)
            .Single(t => t.Arm == PersistenceArm.C && t.Policy == alternative.Sc);
        var timing = NasdaqProtectionTiming.Compare(market, report, run, prefixes, origins, trail)
            .Single(t => t.Timing == alternative.Timing);
        var comparison = NasdaqTargetLifecycle.Compare(market, report, run, prefixes, origins, timing);
        var signals = comparison.Inventory.Select(i => i with
        {
            Choices = i.Choices.Where(c => c.Policy is QualityPolicy.A or QualityPolicy.B).ToArray()
        }).ToArray();
        var a = comparison.Arms.Single(arm => arm.Policy == QualityPolicy.A);
        var b = comparison.Arms.Single(arm => arm.Policy == QualityPolicy.B);
        V5Transition[] History(NasdaqV5Configuration config, QualityArm arm) =>
            NasdaqV5Timeline.Build(report, run, config, timing, signals, arm, origins, rows, trail.Trails);
        if (Digest(a) != Digest(baseline.Exit) || Digest(timing) != Digest(baseline.Timing) ||
            Digest(signals) != Digest(baseline.Signals) || Digest(History(baseline.Configuration, a)) != Digest(baseline.Timeline))
            throw new InvalidDataException("Standalone A or its source changed.");
        var diagnostic = Inspect(market.Day, report.Window, market.PacketSha256, a.Slot, b.Slot,
            report.ExclusiveEndUtc, report.AsOfUtc, NasdaqResearchTradeSimulation.ReadClosedMinutes(market.M1, report.AsOfUtc));
        try
        {
            NasdaqIntegratedV5.RequireSameEntry(a.Slot, b.Slot);
            throw new InvalidDataException("V5 pair rejection did not reproduce.");
        }
        catch (InvalidOperationException e) when (e.Message == Rejection)
        {
            if (!diagnostic.Verified) throw new UnverifiedPair(diagnostic);
        }
        var history = History(alternative, b);
        if (history.Any(h => h.AvailableAtUtc > report.AsOfUtc) ||
            history.Any(h => h.To == "Opened") != (b.Slot.Outcome?.EntryUtc != null))
            throw new InvalidDataException("Standalone B evidence mismatch.");
        return (b, diagnostic);
    }

    // Reconstruct the private V5 binding from the same visible cuts, checking its published lineage.
    private static ScOriginBinding Bind(NasdaqV4Report report, NasdaqV4Candidate candidate, NasdaqObservedCandle[] rows)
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
            throw new InvalidDataException("Changed SC lineage in target diagnosis.");
        return origin;
    }
}
