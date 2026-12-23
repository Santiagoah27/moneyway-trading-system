using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqOptionalContinuation;

namespace MoneyWay.Application.Research.Nasdaq;

public enum PersistenceArm { A, B, C, D }

public sealed record PersistenceCut(DateTimeOffset At, string State, string Validity,
    string Minute, decimal Close, string? Support, string? Attempt, DateTimeOffset? Start,
    DateTimeOffset? Observed, bool Aligned, decimal? Range, decimal? SwingOnly,
    M5StructuralPivot? Stop, DateTimeOffset? Arrival, string Timing, bool Eligible,
    string[] Vetoes, DateTimeOffset? ScLoss, ExitChoice? Geometry);

public sealed record PersistenceTrail(string Key, string TriggerId, string Kind, M5FvgDirection Direction,
    DateTimeOffset First, string Terminal, PersistenceCut[] Cuts);

public sealed record PersistenceRun(PersistenceArm Arm, ScOriginPolicy Policy, PersistenceTrail[] Trails,
    ContinuationSlot Slot, string[] EntryVetoes)
{
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

public static class NasdaqSetupPersistence
{
    public const string Id = "EXP-NQ-CAUSAL-SETUP-PERSISTENCE-FIRST-EXECUTABLE-REALIGNMENT-V1";
    private static readonly Timeframe One = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);

    private sealed record Frame(NasdaqDownstreamCut Cut, NasdaqObservedCandle Mark, M1CountertrendAttempt? Attempt,
        bool Aligned, M5StructuralPivot? Stop, decimal? Swing, CandleSeries M5, CandleSeries M1,
        M5StructuralStopObservation Observation);
    private sealed record Path(NasdaqV4Route Route, NasdaqDownstreamBranch Branch, Frame[] Frames,
        ScOriginBinding? Origin);

    internal static bool Admissible(PersistenceArm arm, M1CountertrendAttempt attempt,
        DateTimeOffset first, DateTimeOffset arrival, DateTimeOffset confirmed, DateTimeOffset at) =>
        arm is PersistenceArm.B or PersistenceArm.C && attempt.WindowEligible && attempt.ConfirmedAtUtc == at &&
        attempt.StartUtc >= first && attempt.ObservedAtUtc < at && at > first && at >= arrival && at >= confirmed &&
        (arm == PersistenceArm.B || attempt.StartUtc >= arrival && attempt.StartUtc >= confirmed);

    internal static string[] Vetoes(NasdaqDownstreamCut cut, string? selected, bool aligned,
        bool ifvg, bool scLost, bool localTouch, bool broken)
    {
        var reasons = new List<string>();
        if (cut.Scan!.SourceGaps.Count != 0) reasons.Add("RequiredM1CoverageUnavailable");
        if (cut.TargetContact != null) reasons.Add("ActiveTargetReached");
        if (cut.OppositeTake != null) reasons.Add("OppositeTakeObserved");
        if (ifvg && (cut.Origin == null || cut.Origin.EvidenceLimitedAtUtc <= cut.AsOfUtc))
            reasons.Add("OriginEvidenceUnavailable");
        if (cut.Origin?.InvalidationUtc <= cut.AsOfUtc) reasons.Add("TriggerContextInvalidated");
        if (SupportBlocker(cut, selected, aligned) is { } blocker) reasons.Add(blocker);
        if (scLost) reasons.Add("ScOriginInvalidated");
        if (localTouch) reasons.Add("LocalTargetConsumed");
        if (broken) reasons.Add("StructuralProtectionLost");
        return reasons.ToArray();
    }

    internal static string Termination(string[] vetoes, bool aligned, bool arriving) =>
        vetoes.Any(v => v.Contains("Unavailable", StringComparison.Ordinal) ||
            v.Contains("Unresolved", StringComparison.Ordinal) || v is "UnusableSupport" or "ContinuationIdentityLost")
            ? "ValidityUnresolved" : aligned || arriving ? "MaterialEventsAtSameCut" : "SetupCancelled";

    internal static string FinishWait(bool reserved, DateTimeOffset? arrival) => reserved ?
        "SessionReserved" : arrival == null ? "ExpiredBeforeProtection" : "ExpiredBeforeRealignment";

    // Replay only the original downstream branch. Its raw scan can be FVG-anchored,
    // while the optional-continuation scan starts at the demonstrated trigger.
    private static Path Extend(NasdaqV4Route route, NasdaqIntegratedPrefix[] prefixes, DateTimeOffset end,
        ScOriginBinding? sc)
    {
        var first = route.Decision.Entry!;
        var path = first.Downstream;
        var source = path.Source;
        var branch = path.Branches.Single();
        var trigger = branch.Trigger;
        var anchor = first.Decision!.Scan!.Anchor;
        var start = path.Upstream.Steps[^1];
        if (first.ActiveStop != null || first.State != "ActiveStructuralStopUnavailable" ||
            first.Decision.Scan.FirstRealignmentUtc != first.AsOfUtc || first.Decision.Scan.FirstRealignmentIds.Count != 1 ||
            anchor.AtUtc != trigger.ConfirmedAtUtc || anchor.WindowCloseUtc != end || !trigger.Verified ||
            !source.DocumentaryReady || source.CandidateId != route.Key || source.Target?.Selected == null ||
            source.Target.Status != "Tracking" || source.Invalidation?.Evidence != null ||
            (trigger.Kind == M5ConfirmationKind.StructuralChange) != (sc != null) ||
            sc != null && (sc.TriggerId != branch.MarketEvent.MarketEventId || sc.CandidateId != route.Key ||
                sc.CrossingId != source.Crossing!.EvidenceId || sc.Anchor != source.Replacement!.Anchor ||
                sc.Packet != start.Provenance || sc.Direction != trigger.Direction))
            throw new ArgumentException("Unbound persistent setup.");
        var history = prefixes.Where(p => p.Sequence >= start.Sequence && p.AsOfUtc < end).ToArray();
        var through = end.AddMinutes(-1);
        if (history.Length == 0 || history[^1].AsOfUtc != through || history.Where((p, i) =>
            p.AsOfUtc != start.AsOfUtc.AddMinutes(i) || p.Provenance != start.Provenance).Any())
            throw new ArgumentException("Incomplete prefix sequence.");
        var extended = NasdaqIntegratedDownstream.Run(path.Upstream, source.Category, history, through);
        var raw = extended.Branches.Single();
        if (extended.Stop != "AsOfUtc" || raw.Trigger.Id != trigger.Id ||
            raw.MarketEvent.MarketEventId != branch.MarketEvent.MarketEventId)
            throw new ArgumentException("Changed trigger evidence.");
        var frames = new List<Frame>();
        var minutes = new List<Candle>();
        var five = new List<Candle>();
        var buy = trigger.Direction == M5FvgDirection.Bullish;
        foreach (var cut in raw.Cuts)
        {
            var at = cut.AsOfUtc;
            if (cut.Evidence.Any(r => r.AvailableAtUtc != r.Candle.CloseTimeUtc || r.AvailableAtUtc > at) ||
                cut.Evidence.Count(r => r.Candle.Timeframe == One && r.AvailableAtUtc == at) != 1 ||
                cut.Evidence.Count(r => r.Candle.Timeframe == Five && r.AvailableAtUtc == at) != (at.Minute % 5 == 0 ? 1 : 0))
                throw new ArgumentException("Missing or delayed source.");
            minutes.AddRange(cut.Evidence.Where(r => r.Candle.Timeframe == One).Select(r => r.Candle));
            five.AddRange(cut.Evidence.Where(r => r.Candle.Timeframe == Five).Select(r => r.Candle));
            if (at < first.AsOfUtc) continue;
            var mark = cut.Evidence.Single(r => r.Candle.Timeframe == One && r.AvailableAtUtc == at);
            var one = new CandleSeries(mark.Candle.ProviderId, mark.Candle.Symbol, One, minutes.ToArray());
            var series = new CandleSeries(mark.Candle.ProviderId, mark.Candle.Symbol, Five, five.ToArray());
            var post = minutes.Where(c => c.OpenTimeUtc >= anchor.AtUtc).ToArray();
            var scan = at == first.AsOfUtc ? first.Decision.Scan :
                cut.Scan is { Profile: M1RealignmentProfile.PullbackRangeReclaim } existing &&
                    existing.Anchor == anchor && existing.AsOfUtc == at ? existing :
                EvaluateM1RealignmentCandidateUseCase.Scan(anchor, M1RealignmentProfile.PullbackRangeReclaim, at, post);
            if (scan.FirstRealignmentUtc != first.AsOfUtc || scan.SourceGaps.Count != 0 ||
                trigger.Kind == M5ConfirmationKind.IFVG && (cut.Origin?.Formation.Id != trigger.OriginZone?.Formation.Id ||
                    cut.Origin?.InversionUtc != trigger.ConfirmedAtUtc))
                throw new ArgumentException("Original signal or IFVG continuity lost.");
            var attempt = scan.Attempts.LastOrDefault();
            var aligned = attempt?.ConfirmedAtUtc == at && attempt.WindowEligible;
            var observation = NasdaqPersistenceGeometry.Observe(series, mark.Candle, trigger.Direction, cut.Provenance);
            var pivot = NasdaqActiveStructuralStop.Select(observation, series);
            if (at == first.AsOfUtc && (pivot != null || !aligned || first.Signal != mark))
                throw new InvalidOperationException("First signal drift.");
            frames.Add(new(cut with { Scan = scan }, mark, attempt, aligned, pivot,
                NasdaqPersistenceGeometry.SwingOnly(attempt, post, buy), series, one, observation));
        }
        return new(route, branch, frames.ToArray(), sc);
    }

    private sealed class Cursor(Path path)
    {
        private readonly List<PersistenceCut> log = [];
        private readonly List<NasdaqDownstreamCut> timeline = [.. path.Branch.Cuts];
        private readonly NasdaqIntegratedEntryReport first = path.Route.Decision.Entry!;
        private readonly bool buy = path.Branch.Trigger.Direction == M5FvgDirection.Bullish;
        private string? selected = path.Route.Decision.Last!.Continuation?.Formation.Id;
        private M5StructuralPivot? protection;
        private DateTimeOffset? arrival;
        private string? terminal;
        public ContinuationDecision? Decision { get; private set; }

        public void Advance(Frame f, PersistenceArm arm, ScOriginPolicy policy, NasdaqObservedCandle[] rows)
        {
            if (terminal != null) return;
            var at = f.Cut.AsOfUtc;
            var initial = first.AsOfUtc == at;
            var status = path.Origin == null ? "IfvgOriginTracked" :
                policy == ScOriginPolicy.Control ? "ScInvalidationUndefined" : policy.ToString();
            var sc = path.Origin == null ? null : NasdaqScOrigin.Evaluate(path.Origin, policy, rows, at,
                alignment: f.Aligned ? at : null);
            if (sc?.State == "Unavailable") throw new InvalidOperationException("Unverified SC.");
            var candle = f.Mark.Candle;
            var touched = first.ProposedTarget!.TargetPrice is { } tp &&
                (buy ? candle.High >= tp : candle.Low <= tp);
            var broken = protection != null &&
                NasdaqActiveStructuralStop.FirstAdverseClose(f.M5.Candles, protection, buy) != null;
            var arrives = arrival == null && f.Stop != null;
            var vetoes = Vetoes(f.Cut, selected, f.Aligned, path.Origin == null, sc?.Veto == true, touched, broken);
            var state = "WaitingForStructuralProtection";
            var eligible = false;
            var timing = initial ? "FirstUnprotected" : !f.Aligned ? "NoRealignment" :
                f.Stop == null ? "BeforeProtection" : f.Stop.ConfirmedAtUtc == at ? "SameClose" : "AfterProtection";
            ExitChoice? choice = null;
            if (arm == PersistenceArm.A)
                terminal = state = first.State;
            else if (vetoes.Length != 0)
            {
                terminal = state = initial && sc?.Lost < at ? "SetupCancelled" :
                    Termination(vetoes, f.Aligned, arrives);
            }
            else
            {
                selected ??= f.Cut.Continuation?.Formation.Id;
                if (f.Stop != null)
                {
                    arrival ??= at;
                    protection ??= f.Stop;
                    state = arrives ? "ProtectionConfirmed" : "WaitingForNewRealignment";
                    eligible = f.Aligned && Admissible(arm, f.Attempt!, first.AsOfUtc, arrival.Value,
                        f.Stop.ConfirmedAtUtc, at);
                    if (arm == PersistenceArm.D)
                    {
                        choice = NasdaqPersistenceGeometry.Diagnostic(f.Observation, f.M5, f.M1, f.Stop);
                        terminal = state = "DiagnosticOnly";
                    }
                    else if (f.Aligned && !eligible) state = "WaitingForFreshPullback";
                }
                if (!initial) timeline.Add(f.Cut with { State = eligible ? "DocumentaryRealignment" : state });
                if (eligible)
                {
                    var entry = NasdaqPersistenceGeometry.Reprice(first, timeline, f.Mark, f.Stop!);
                    choice = new('B', entry.ProposedTarget!.TargetPrice, entry.ProposedTarget.SelectedIds.ToArray(),
                        entry.State, entry.Geometry);
                    terminal = state = entry.State;
                    Decision = new(path.Route.Key, state, timeline.ToArray(), entry);
                }
            }
            var a = f.Attempt;
            log.Add(new(at, state, status, f.Mark.EvidenceId, candle.Close, f.Cut.Continuation?.Formation.Id,
                a?.Id, a?.StartUtc, a?.ObservedAtUtc, f.Aligned, a == null ? null : buy ? a.High : a.Low,
                f.Swing, f.Stop, arrival, timing, eligible, vetoes, sc?.Lost, choice));
        }

        public PersistenceTrail Finish(bool reserved) => new(path.Route.Key, path.Branch.MarketEvent.MarketEventId,
            path.Branch.Trigger.Kind.ToString(), path.Branch.Trigger.Direction, first.AsOfUtc,
            terminal ?? FinishWait(reserved, arrival), log.ToArray());
    }

    public static PersistenceRun[] Compare(NasdaqV4Market market, NasdaqV4Report report, NasdaqV4Run run,
        NasdaqIntegratedPrefix[] prefixes, IReadOnlyDictionary<string, ScOriginBinding> origins)
    {
        var end = report.ExclusiveEndUtc;
        if (report.Day != market.Day || report.PacketSha256 != market.PacketSha256 || !report.AcquisitionClosed ||
            !report.Runs.Contains(run) || prefixes[^1].AsOfUtc != end.AddMinutes(-1))
            throw new ArgumentException("Complete frozen Development session required.");
        var rows = prefixes[^1].Rows.ToArray();
        var paths = run.Routes.Where(r => r.Decision.Entry?.State == "ActiveStructuralStopUnavailable")
            .Select(r => Extend(r, prefixes, end, origins.GetValueOrDefault(r.Key))).ToArray();
        var ticks = paths.SelectMany(p => p.Frames.Select(f => (p.Route.Key, Frame: f)))
            .GroupBy(t => t.Frame.Cut.AsOfUtc).OrderBy(g => g.Key).ToArray();
        var from = report.Preparation.AsOfUtc.AddHours(-6);
        var management = market.M1.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= report.AsOfUtc)
            .Concat(market.M5.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc < end))
            .Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc,
                FormattableString.Invariant($"{c.Timeframe}/{c.OpenTimeUtc:O}"))).ToArray();
        var output = new List<PersistenceRun>();
        foreach (var arm in Enum.GetValues<PersistenceArm>())
        foreach (var policy in new[] { ScOriginPolicy.Control, ScOriginPolicy.B1, ScOriginPolicy.B2 })
        {
            var states = paths.ToDictionary(p => p.Route.Key, p => new Cursor(p));
            var barrier = run.Routes.Where(r => r.Decision.Entry?.Geometry != null).Min(r => r.Decision.Entry?.SignalCloseUtc);
            foreach (var group in ticks)
            {
                if (barrier < group.Key) break;
                foreach (var item in group) states[item.Key].Advance(item.Frame, arm, policy, rows);
                if (states.Values.Any(s => s.Decision?.Entry?.Geometry != null)) barrier = group.Key;
            }
            var decisions = run.Routes.Select(r => states.GetValueOrDefault(r.Key)?.Decision ?? r.Decision).ToArray();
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
            output.Add(new(arm, policy, states.Values.Select(s => s.Finish(barrier != null)).ToArray(), paired,
                checks.Where(x => x.Value.Veto).Select(x => x.Key).ToArray()));
        }
        return output.ToArray();
    }
}
