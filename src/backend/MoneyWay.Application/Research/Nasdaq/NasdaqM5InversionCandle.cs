using MoneyWay.Application.StrategyReplay;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record OverlapEvidence(string Key, string TriggerId, string Kind, DateTimeOffset InversionOpen,
    string Role, string ZoneId, DateTimeOffset C1, DateTimeOffset C2, DateTimeOffset C3,
    DateTimeOffset Available, decimal Lower, decimal Upper, string Status, bool Selected);

public sealed record InversionCandleStudy(RequiredFormationResult Result, OverlapEvidence[] Evidence)
{
    public bool EntryAuthorized => false;
    public bool BrokerExecution => false;
    public bool OperationalSignal => false;
    public bool CanonicalAdmissionPermitted => false;
}

// Only candidate C runs here. A and B are the sealed results from the formation study.
public static class NasdaqM5InversionCandle
{
    public const string Id = "EXP-NQ-M5-INVERSION-CANDLE-CONTINUATION-OVERLAP-V1";

    public static InversionCandleStudy Replay(NasdaqV4Market market, NasdaqV4Window window,
        DateTimeOffset horizon, Func<StrategyReplayContext, NasdaqIntegratedPrefix> project)
    {
        var frames = new List<NasdaqIntegratedPrefix>();
        var report = NasdaqIntegratedV4.Replay(market, window, horizon, context =>
        {
            var frame = project(context);
            frames.Add(frame);
            return frame;
        });
        var branches = new Dictionary<string, NasdaqDownstreamBranch>();
        var result = NasdaqM5FormationQuality.RunRequired(market, report, frames.ToArray(), branches, includeC2: true);
        // Diagnostics stop at the decision cut. Later zones never select an earlier entry.
        var evidence = new List<OverlapEvidence>();
        foreach (var route in result.Routes)
        {
            var branch = branches[route.Key];
            var open = branch.Trigger.EvidenceCandle.OpenTimeUtc;
            var last = branch.Cuts.Single(c => c.AsOfUtc == route.Through);
            foreach (var d in last.Diagnostics)
            {
                var f = d.Zone.Formation;
                if (f.OriginalDirection != branch.Trigger.Direction || f.Id == route.OriginId) continue;
                var role = f.C2.OpenTimeUtc == open ? "C2" : f.C1.OpenTimeUtc == open ? "C1" :
                    f.C3.OpenTimeUtc == open ? "C3" : null;
                if (role == null) continue;
                evidence.Add(new(route.Key, route.TriggerId, route.Trigger, open, role, f.Id,
                    f.C1.OpenTimeUtc, f.C2.OpenTimeUtc, f.C3.OpenTimeUtc, f.FormationUtc,
                    f.LowerBoundary, f.UpperBoundary, d.Reason, f.Id == route.ZoneId));
            }
        }
        foreach (var signal in result.Signals)
        {
            var branch = branches[signal.Key];
            var cut = branch.Cuts.Single(c => c.AsOfUtc == signal.Signal);
            if (signal.Support == null || signal.Support != cut.Continuation?.Formation.Id ||
                signal.TriggerId != branch.MarketEvent.MarketEventId ||
                signal.Pullback < cut.Continuation.Formation.FormationUtc ||
                NasdaqOptionalContinuation.SupportBlocker(cut, signal.Support, true) != null)
                throw new InvalidOperationException($"Lost causal formation for {signal.Key} at {signal.Signal:O}.");
        }
        return new(result, evidence.ToArray());
    }

    internal static NasdaqDownstreamReport Project(NasdaqDownstreamReport path, DateTimeOffset end)
    {
        var branch = path.Branches.Single();
        var cuts = branch.Cuts.Select(c => Select(branch.Trigger, c, end)).ToArray();
        return path with { Branches = [branch with { Cuts = cuts }] };
    }

    internal static bool Matches(M5SequenceConfirmation trigger, M5FvgFormation f)
    {
        var bar = trigger.EvidenceCandle;
        var t = trigger.ConfirmedAtUtc;
        bool SameSeries(Candle c) => c.ProviderId == bar.ProviderId && c.Symbol == bar.Symbol &&
            c.Timeframe == new Timeframe(5, TimeframeUnit.Minute);
        return trigger.Verified && bar.CloseTimeUtc == t && SameSeries(bar) &&
            f.Profile == M5FvgProfile.MiddleCloseConfirmation && f.MiddleCloseConfirmed &&
            f.OriginalDirection == trigger.Direction && f.Id != trigger.OriginZone?.Formation.Id &&
            SameSeries(f.C1) && SameSeries(f.C2) && SameSeries(f.C3) &&
            f.C1.OpenTimeUtc == t.AddMinutes(-10) && f.C1.CloseTimeUtc == f.C2.OpenTimeUtc &&
            f.C2.OpenTimeUtc == t.AddMinutes(-5) && f.C2.OpenTimeUtc == bar.OpenTimeUtc &&
            f.C2.CloseTimeUtc == t && f.C2.Open == bar.Open && f.C2.High == bar.High &&
            f.C2.Low == bar.Low && f.C2.Close == bar.Close && f.C2.Volume == bar.Volume &&
            f.C3.OpenTimeUtc == t && f.C3.CloseTimeUtc == t.AddMinutes(5);
    }

    // Use only the attempt already selected by P1T1. Its strict-only reprice recovers the
    // clock and price, but cannot carry a C2 zone through to the final supported reservation.
    internal static Dictionary<string, NasdaqV4Route> Recover(NasdaqV4Run run,
        Dictionary<string, NasdaqDownstreamBranch> branches, ProtectionResult clock)
    {
        var recovered = new Dictionary<string, NasdaqV4Route>();
        foreach (var path in clock.Paths.Where(p => p.Events.LastOrDefault()?.Status == "Eligible"))
        {
            var route = run.Routes.Single(r => r.Key == path.Key);
            var first = route.Decision.Entry!;
            var zone = first.Decision!.Continuation!.Formation;
            var branch = branches[path.Key];
            if (!Matches(branch.Trigger, zone)) continue;
            var selected = path.Events[^1];
            var at = selected.AsOfUtc;
            if (clock.Timing != ProtectionPolicy.P1T1 || first.ActiveStop != null || first.AsOfUtc != path.First ||
                path.TriggerId != branch.MarketEvent.MarketEventId || selected.Vetoes.Length != 0 ||
                selected.Support != zone.Id || selected.Stop == null || selected.Clock == null ||
                path.GeometryAvailableAtUtc != at || at > clock.Slot.Reserved)
                throw new InvalidOperationException($"Unverified protected attempt for {path.Key}.");

            var timeline = RecoveryPrefix(branch, route.Decision, at, zone.Id);
            var last = timeline[^1];
            var signal = last.Evidence.Single(e => e.EvidenceId == selected.Minute);
            var attempt = last.Scan!.Attempts.Single(a => a.WindowEligible && a.ConfirmedAtUtc == at);
            if (attempt.Id != selected.Attempt || attempt.StartUtc != selected.Clock.PullbackStartEffectiveAtUtc ||
                attempt.ObservedAtUtc != selected.Clock.PullbackConfirmedAtUtc || signal.Candle.Close != selected.Close)
                throw new InvalidOperationException($"Changed recovery identity for {path.Key}.");
            var entry = NasdaqPersistenceGeometry.Reprice(first, timeline, signal, selected.Stop);
            if (entry.Geometry == null || entry.Geometry != path.Choice?.Geometry ||
                !entry.ProposedTarget!.SelectedIds.SequenceEqual(path.Choice.Ids))
                throw new InvalidOperationException($"Changed recovery geometry for {path.Key}.");
            recovered.Add(path.Key, route with
            {
                Decision = new(path.Key, entry.State, timeline, entry), FirstBlocker = null
            });
        }
        return recovered;
    }

    private static NasdaqDownstreamCut[] RecoveryPrefix(NasdaqDownstreamBranch branch, ContinuationDecision decision,
        DateTimeOffset at, string zoneId)
    {
        // Preserve the actual C2 wait and the first unprotected decision, not the raw strict scan.
        var timeline = decision.Cuts.ToList();
        var first = decision.Entry!.AsOfUtc;
        var anchor = decision.Last!.Scan!.Anchor;
        var one = new Timeframe(1, TimeframeUnit.Minute);
        bool VisibleMinute(NasdaqObservedCandle r) =>
            r.Candle.Timeframe == one && r.Candle.OpenTimeUtc >= anchor.AtUtc;
        var minutes = timeline.SelectMany(c => c.Evidence).Where(VisibleMinute).Select(r => r.Candle).ToList();
        foreach (var cut in branch.Cuts.Skip(decision.Cuts.Length).TakeWhile(c => c.AsOfUtc <= at))
        {
            if (cut.AsOfUtc != branch.Trigger.ConfirmedAtUtc.AddMinutes(timeline.Count) ||
                cut.Evidence.Any(r => r.AvailableAtUtc != r.Candle.CloseTimeUtc || r.AvailableAtUtc > cut.AsOfUtc))
                throw new InvalidOperationException("Changed nominal prefix.");
            minutes.AddRange(cut.Evidence.Where(VisibleMinute).Select(r => r.Candle));
            var scan = EvaluateM1RealignmentCandidateUseCase.Scan(anchor, M1RealignmentProfile.PullbackRangeReclaim,
                cut.AsOfUtc, minutes);
            if (scan.SourceGaps.Count != 0 || scan.FirstRealignmentUtc != first ||
                cut.Continuation?.Formation.FormationUtc != anchor.AtUtc ||
                NasdaqOptionalContinuation.SupportBlocker(cut, zoneId, cut.AsOfUtc == at) != null ||
                cut.TargetContact != null || cut.OppositeTake != null || cut.Origin?.InvalidationUtc <= cut.AsOfUtc)
                throw new InvalidOperationException("Unverified continuation while waiting for protection.");
            timeline.Add(cut with { Scan = scan, State = cut.AsOfUtc == at ? "DocumentaryRealignment" : "Waiting" });
        }
        if (first >= at || timeline.LastOrDefault()?.AsOfUtc != at)
            throw new InvalidOperationException("Missing recovery cut.");
        return timeline.ToArray();
    }

    // Each raw cut came from IntegratedDownstream, with its own closed-candle detector and vetoes.
    internal static NasdaqDownstreamCut Select(M5SequenceConfirmation trigger, NasdaqDownstreamCut raw,
        DateTimeOffset end)
    {
        var at = raw.AsOfUtc;
        var t = trigger.ConfirmedAtUtc;
        if (at >= end || at < t.AddMinutes(5)) return raw;
        var middle = raw.Diagnostics.Where(d => d.Zone.Formation.C2.CloseTimeUtc == t &&
            d.Zone.Formation.OriginalDirection == trigger.Direction).ToArray();
        if (middle.Length == 0) return raw;
        NasdaqDownstreamCut Unresolved() => raw with
        {
            State = "ContinuationEvidenceUnresolved", Scan = null, Continuation = null
        };
        if (middle.Length != 1) return Unresolved();
        var candidate = middle[0];
        var zone = candidate.Zone;
        if (candidate.ConfirmationId != trigger.Id || !Matches(trigger, zone.Formation) ||
            candidate.Reason != "SequenceStartedBeforeConfirmation" ||
            (trigger.Kind == M5ConfirmationKind.IFVG && (trigger.OriginZone == null ||
                raw.Origin?.Formation.Id != trigger.OriginZone.Formation.Id ||
                raw.Origin.InversionUtc != t || raw.Origin.Formation.OppositeDirection != trigger.Direction)) ||
            (trigger.Kind == M5ConfirmationKind.StructuralChange && (trigger.OriginZone != null || raw.Origin != null)))
            return Unresolved();

        // Relax C1 timing only after proving exact C2 identity. Keep origin, gaps and session checks.
        var config = NasdaqCausalCrossingM5Binding.Configuration with
            { FormationPolicy = M5SequenceFvgPolicy.FormationAfterConfirmation };
        var checkedZone = EvaluateM5ContextualSequenceUseCase.AssessContinuation(trigger with { OriginZone = raw.Origin },
            zone, config, at, zone.Formation.FormationUtc < end, zone.EvidenceLimitedAtUtc <= zone.Formation.FormationUtc);
        var diagnostics = raw.Diagnostics.Select(d => d == candidate ? checkedZone : d).ToArray();
        return raw with
        {
            Diagnostics = diagnostics, Continuation = checkedZone.Eligible ? zone : raw.Continuation,
            Scan = null
        };
    }
}
