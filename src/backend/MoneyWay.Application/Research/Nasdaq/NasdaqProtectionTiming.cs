using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqOptionalContinuation;

namespace MoneyWay.Application.Research.Nasdaq;

public enum ProtectionPolicy { P0T0, P0T1, P1T0, P1T1 }

public sealed record ProtectionClock(DateTimeOffset PullbackStartEffectiveAtUtc, DateTimeOffset PullbackConfirmedAtUtc,
    DateTimeOffset RealignmentEffectiveAtUtc, DateTimeOffset RealignmentAvailableAtUtc,
    DateTimeOffset ProtectionFormationUtc, DateTimeOffset ProtectionConfirmedAtUtc,
    DateTimeOffset ProtectionAvailableAtUtc, DateTimeOffset FirstProtectionAtUtc, DateTimeOffset AsOfUtc)
{
    public DateTimeOffset Threshold => FirstProtectionAtUtc > ProtectionAvailableAtUtc
        ? FirstProtectionAtUtc : ProtectionAvailableAtUtc;
    public bool Early => PullbackStartEffectiveAtUtc < Threshold;
    public bool Joint => Threshold == RealignmentEffectiveAtUtc;
}

public sealed record ProtectionEvent(DateTimeOffset AsOfUtc, string Minute, string? Attempt, decimal Close,
    decimal? Range, string? Support, string Validity, string[] Vetoes, M5StructuralPivot? Stop,
    DateTimeOffset? Arrival, bool Aligned, ProtectionClock? Clock, string Status);

public sealed record ProtectionPath(string Key, string TriggerId, string Kind, M5FvgDirection Direction,
    DateTimeOffset First, ProtectionEvent[] Events, string Terminal, DateTimeOffset? GeometryAvailableAtUtc,
    ExitChoice? Choice);

public sealed record ProtectionResult(ProtectionPolicy Timing, ScOriginPolicy Policy, ProtectionPath[] Paths,
    ContinuationSlot Slot, string[] EntryVetoes)
{
    public DateTimeOffset? ReservationAtUtc => Slot.Reserved;
    public DateTimeOffset? EntryEffectiveAtUtc => Slot.Outcome?.EntryUtc;
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

// Nominal Development replay. Inputs are the verified C prefixes, never its final decisions.
public static class NasdaqProtectionTiming
{
    public const string Id = "EXP-NQ-M1-M5-PROTECTION-TIMING-SAME-CLOSE-V1";

    internal static string Evaluate(ProtectionPolicy rule, ProtectionClock c, DateTimeOffset first,
        DateTimeOffset end, bool requiresPrecedence = false, bool collision = false)
    {
        if (!Enum.IsDefined(rule)) throw new ArgumentOutOfRangeException(nameof(rule));
        if (c.AsOfUtc >= end) return "Expired";
        if (collision) return "MaterialEventsAtSameCut";
        if (c.PullbackStartEffectiveAtUtc < first || c.PullbackStartEffectiveAtUtc >= c.PullbackConfirmedAtUtc ||
            c.PullbackConfirmedAtUtc >= c.RealignmentEffectiveAtUtc ||
            c.ProtectionFormationUtc >= c.ProtectionConfirmedAtUtc ||
            c.ProtectionConfirmedAtUtc > c.ProtectionAvailableAtUtc ||
            c.RealignmentEffectiveAtUtc > c.RealignmentAvailableAtUtc ||
            c.RealignmentAvailableAtUtc != c.AsOfUtc || c.Threshold > c.AsOfUtc)
            return "InvalidOrUnavailable";
        if (c.Threshold > c.RealignmentEffectiveAtUtc) return "LateProtection";
        if (c.Early && rule is ProtectionPolicy.P0T0 or ProtectionPolicy.P0T1) return "EarlyStart";
        if (c.Joint && (requiresPrecedence || rule is ProtectionPolicy.P0T0 or ProtectionPolicy.P1T0))
            return "StrictPrecedence";
        return "Eligible";
    }

    // Stop at the first admissible close, even if repricing later rejects the geometry.
    internal static ProtectionPath Select(PersistenceTrail trail, ProtectionPolicy timing,
        DateTimeOffset end, DateTimeOffset? reserved)
    {
        var events = new List<ProtectionEvent>();
        var terminal = "Expired";
        var expected = trail.First;
        foreach (var x in trail.Cuts)
        {
            if (expected >= end) break;
            if (expected > reserved) { terminal = "SessionReserved"; break; }
            if (x.At != expected) { terminal = "MissingCoverage"; break; }
            expected = expected.AddMinutes(1);
            var initial = x.At == trail.First;
            var status = initial ? "FirstUnprotected" : !x.Aligned ? "Waiting" : "BeforeProtection";
            ProtectionClock? clock = null;
            if (x.Vetoes.Length != 0)
                status = initial && x.ScLoss < x.At ? "SetupCancelled" :
                    NasdaqSetupPersistence.Termination(x.Vetoes, x.Aligned, x.Stop != null && x.Arrival == null);
            else if (x.Stop is { } pivot && x.Aligned)
            {
                if (x.Attempt == null || x.Attempt == trail.Cuts[0].Attempt || x.Start == null ||
                    x.Observed == null || x.Arrival == null || initial ||
                    pivot.Kind != (trail.Direction == M5FvgDirection.Bullish ?
                        M5StructuralPivotKind.Low : M5StructuralPivotKind.High))
                    throw new ArgumentException("Invalid attempt or pivot.");
                clock = new(x.Start.Value, x.Observed.Value, x.At, x.At, pivot.ExtremeCloseUtc,
                    pivot.ConfirmedAtUtc, pivot.ConfirmedAtUtc, x.Arrival.Value, x.At);
                status = Evaluate(timing, clock, trail.First, end);
            }
            if (x.Aligned || x.Vetoes.Length > 0 || x.Arrival == x.At || x.Observed == x.At ||
                x.Stop?.ConfirmedAtUtc == x.At || x.At == end.AddMinutes(-1))
                events.Add(new(x.At, x.Minute, x.Attempt, x.Close, x.Range, x.Support, x.Validity, x.Vetoes,
                    x.Stop, x.Arrival, x.Aligned, clock, status));
            if (x.Vetoes.Length != 0 || status is "Eligible" or "InvalidOrUnavailable")
            {
                terminal = status;
                break;
            }
        }
        if (terminal == "Expired" && expected < end)
            terminal = expected > reserved ? "SessionReserved" : "MissingCoverage";
        return new(trail.Key, trail.TriggerId, trail.Kind, trail.Direction, trail.First,
            events.ToArray(), terminal, null, null);
    }

    private static ContinuationDecision Price(NasdaqV4Route route, NasdaqIntegratedPrefix[] prefixes,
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

    public static ProtectionResult[] Compare(NasdaqV4Market market, NasdaqV4Report report, NasdaqV4Run run,
        NasdaqIntegratedPrefix[] prefixes, IReadOnlyDictionary<string, ScOriginBinding> origins, PersistenceRun inventory)
    {
        var end = report.ExclusiveEndUtc;
        if (report.Day != market.Day || report.PacketSha256 != market.PacketSha256 || !report.AcquisitionClosed ||
            !report.Runs.Contains(run) || prefixes[^1].AsOfUtc != end.AddMinutes(-1))
            throw new ArgumentException("Complete frozen Development session required.");
        var rows = prefixes[^1].Rows.ToArray();
        if (inventory.Arm != PersistenceArm.C ||
            !inventory.Trails.Select(t => t.Key).SequenceEqual(run.Routes.Where(r =>
                r.Decision.State == "ActiveStructuralStopUnavailable").Select(r => r.Key)))
            throw new ArgumentException("Expected the complete C inventory.");
        var policy = inventory.Policy;
        var from = report.Preparation.AsOfUtc.AddHours(-6);
        var management = market.M1.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= report.AsOfUtc)
            .Concat(market.M5.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc < end))
            .Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc,
                FormattableString.Invariant($"{c.Timeframe}/{c.OpenTimeUtc:O}"))).ToArray();
        var cache = new Dictionary<(string, DateTimeOffset), ContinuationDecision>();
        var output = new List<ProtectionResult>();
        foreach (var timing in Enum.GetValues<ProtectionPolicy>())
        {
            var barrier = run.Routes.Min(r => r.Decision.Entry?.Geometry == null ? null : r.Decision.Entry.SignalCloseUtc);
            var paths = inventory.Trails.Select(t => Select(t, timing, end, barrier)).ToArray();
            var chosen = new Dictionary<string, ContinuationDecision>();
            foreach (var path in paths.Where(p => p.Terminal == "Eligible").OrderBy(p => p.Events[^1].AsOfUtc))
            {
                var at = path.Events[^1].AsOfUtc;
                if (at > barrier) break;
                if (!cache.TryGetValue((path.Key, at), out var d))
                    cache.Add((path.Key, at), d = Price(run.Routes.Single(r => r.Key == path.Key), prefixes, path));
                chosen.Add(path.Key, d);
                if (d.Entry!.Geometry != null) barrier = at;
            }
            paths = inventory.Trails.Select(t =>
            {
                var path = Select(t, timing, end, barrier);
                if (path.Terminal is "MissingCoverage" or "InvalidOrUnavailable")
                    throw new ArgumentException("Incomplete nominal inventory.");
                if (!chosen.TryGetValue(t.Key, out var d)) return path;
                var entry = d.Entry!;
                return path with { Terminal = entry.State, GeometryAvailableAtUtc = entry.Geometry == null ? null : entry.AsOfUtc,
                    Choice = new('B', entry.ProposedTarget!.TargetPrice, entry.ProposedTarget.SelectedIds.ToArray(),
                        entry.State, entry.Geometry) };
            }).ToArray();
            var decisions = run.Routes.Select(r => chosen.GetValueOrDefault(r.Key) ?? r.Decision).ToArray();
            var lanes = run.Routes.Zip(decisions, (r, d) => new IntegratedExperimentLane(r.Key, r.Objective,
                r.SelectedAt, null, d.Entry?.Downstream, d.Entry, null, d.State)).ToArray();
            var control = run.Objective == NasdaqV4Objective.A ? NasdaqIntegratedArm.B : NasdaqIntegratedArm.C;
            var slot = Reserve(report.Day, report.Preparation, report.Candidates.Select(c => c.Gate).ToArray(),
                new(control, lanes, null), decisions, management, report.AsOfUtc, false,
                NasdaqIntegratedV4.Closing(report.Window));
            if (slot.Reserved != barrier || slot.Reserved >= end || slot.Outcome?.EntryUtc >= end)
                throw new InvalidOperationException("First slot or exclusive end changed.");
            var checks = new Dictionary<string, ScOriginCut>();
            if (slot.Outcome?.EntryUtc is { } open)
            foreach (var k in slot.Keys.Where(origins.ContainsKey))
            {
                var decision = decisions.Single(d => d.Key == k);
                checks.Add(k, NasdaqScOrigin.Evaluate(origins[k], policy, rows, open,
                    alignment: decision.Entry!.AsOfUtc, entry: open));
            }
            var paired = NasdaqScOrigin.PairedSlot(slot, checks);
            output.Add(new(timing, policy, paths, paired, checks.Where(x => x.Value.Veto).Select(x => x.Key).ToArray()));
        }
        return output.ToArray();
    }
}
