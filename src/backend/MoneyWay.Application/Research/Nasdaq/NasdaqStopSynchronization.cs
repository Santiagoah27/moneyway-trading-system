using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record StopChoice(char Policy, DateTimeOffset At, M5StructuralPivot? Pivot,
    ExitChoice Target, bool Alternative, NasdaqEntryGeometry? Geometry);
public sealed record StopWait(string Reason, DateTimeOffset At, M5StructuralPivot? Frozen,
    DateTimeOffset? Pullback, DateTimeOffset? Fresh, string[] Peers, StopChoice? Decision);
public sealed record StopComparison(StopChoice[] Initial, DateTimeOffset? Earliest,
    M5StructuralClassification? PendingResult, M5StructuralClassification? NextRelation, StopWait? Wait)
{
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
}

public static class NasdaqStopSynchronization
{
    public const string Id = "EXP-NQ-STOP-SYNCHRONIZATION-V1";
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);

    internal static bool Protected(M5StructuralPivot p, bool buy, Candle signal,
        IEnumerable<Candle> minutes, IEnumerable<Candle> bars)
    {
        var at = signal.CloseTimeUtc;
        if (p.SimultaneousHighAndLow || p.ConfirmedAtUtc > at ||
            p.Kind != (buy ? M5StructuralPivotKind.Low : M5StructuralPivotKind.High) ||
            (buy ? p.Price >= signal.Close : p.Price <= signal.Close)) return false;
        var visible = bars.Where(c => c.CloseTimeUtc <= at).ToArray();
        var origin = visible.Single(c => c.OpenTimeUtc == p.ExtremeOpenUtc);
        return NasdaqActiveStructuralStop.FirstAdverseClose(visible, p, buy) == null &&
            visible.Any(c => c.CloseTimeUtc >= p.ConfirmedAtUtc && (buy ? c.Close > origin.High : c.Close < origin.Low)) &&
            !minutes.Any(c => c.OpenTimeUtc >= p.ConfirmedAtUtc && c.CloseTimeUtc <= at &&
                (buy ? c.Low <= p.Price : c.High >= p.Price));
    }

    internal static bool Fresh(M1CountertrendAttempt attempt, DateTimeOffset known, DateTimeOffset at) =>
        attempt.WindowEligible && attempt.StartUtc >= known && attempt.ObservedAtUtc < at && attempt.ConfirmedAtUtc == at;

    internal static string? Cancellation(DateTimeOffset at, DateTimeOffset end, DateTimeOffset? reserved,
        string state, bool sameZone, Candle bar, bool buy, decimal target, decimal? frozen, decimal? fiveClose) =>
        at >= end ? "ExclusiveWindowEnd" : reserved <= at ? "AlreadyReserved" :
        state != "DocumentaryRealignment" ? state : !sameZone ? "ChangedContext" :
        (buy ? bar.High >= target : bar.Low <= target) ? "TradeTargetReached" :
        at.Minute % 5 == 0 && (buy ? fiveClose < frozen : fiveClose > frozen) ? "ProtectionLost" : null;

    // One immutable Development lane. The caller supplies the original downstream cuts and
    // peer identities observable at the first signal. Diagnostics may outlive the decision.
    public static StopComparison Compare(DateOnly day, NasdaqDownstreamBranch branch, Candle anchor,
        NasdaqConditionalLifecycleTarget objective, ContextualLiquidityReference[] sessions,
        NasdaqObservedCandle[] feed, string packet, char targetArm, DateTimeOffset through,
        bool resolved, string[] peers, DateTimeOffset? reserved)
    {
        var first = branch.FirstComplete!;
        var at = first.AsOfUtc;
        var end = new DateTimeOffset(day.ToDateTime(new TimeOnly(16, 30)), TimeSpan.Zero);
        if (at > through || at >= end || anchor.CloseTimeUtc > at || objective.SelectedAtUtc > at ||
            targetArm is not ('A' or 'B')) throw new ArgumentException("Invalid synchronization prefix.");
        var direction = branch.Trigger.Direction;
        var buy = direction == M5FvgDirection.Bullish;
        var required = buy ? M5StructuralRelation.HigherLow : M5StructuralRelation.LowerHigh;
        var start = end.AddMinutes(-570);
        Candle[] Visible(Timeframe frame, DateTimeOffset t) => feed.Where(r => r.Candle.Timeframe == frame &&
            r.Candle.OpenTimeUtc >= start && r.AvailableAtUtc <= t && r.Candle.CloseTimeUtc <= t)
            .OrderBy(r => r.Candle.OpenTimeUtc).Select(r => r.Candle).ToArray();
        var one = Visible(M1, at);
        var five = Visible(M5, at);
        ExitStudy Study(Candle c) => NasdaqStructuralExit.Inspect(day, c, direction, objective, sessions, feed, packet);
        var original = Study(one[^1]);
        if (original.At != at || !five.Contains(anchor)) throw new ArgumentException("Missing initial evidence.");
        M5StructuralClassification[] Structure(Candle signal, Candle[] bars) =>
            new EvaluateM5StructuralStopLossCandidateUseCase().Execute(
                new(signal.ProviderId, signal.Symbol, M5, bars), signal, direction,
                NasdaqConditionalH1TradeSimulation.StopProfile, packet).ConfirmedSwings.ToArray();
        var swings = Structure(one[^1], five);
        var frozen = swings.SingleOrDefault(s => s.Pivot.Id == original.StopId)?.Pivot;
        var alternatives = swings.Select(s => s.Pivot).Where(p => p.ExtremeOpenUtc >= anchor.OpenTimeUtc &&
            Protected(p, buy, one[^1], one, five)).OrderByDescending(p => p.ConfirmedAtUtc).ToArray();
        StopChoice Select(char policy, ExitStudy study, M5StructuralPivot? pivot, bool alternative)
        {
            var target = NasdaqStructuralExit.Choose(targetArm, study.Levels, study.At, study.Signal,
                buy, pivot?.Price, objective);
            return new(policy, study.At, pivot, target, alternative, target.Geometry);
        }
        var choices = "ABCD".Select(policy =>
        {
            var alternative = alternatives.FirstOrDefault(p => policy == 'C' && p.ExtremeOpenUtc > anchor.OpenTimeUtc ||
                policy == 'D' && p.ExtremeOpenUtc == anchor.OpenTimeUtc);
            return Select(policy, original, alternative ?? frozen, alternative != null);
        }).ToArray();
        if (frozen != null) return new(choices, null, null, null, null);

        var tp = choices[0].Target;
        var intact = tp.Ids.Length > 0 && tp.Ids.All(id => original.Levels.Single(l => l.Id == id)
            is { Status: "Untouched", FirstContact: null });
        M5StructuralClassification? pending = null, next = null;
        var earliest = original.PendingExtreme.HasValue ? five[^1].CloseTimeUtc.AddMinutes(5) : (DateTimeOffset?)null;
        M5StructuralPivot? locked = null;
        StopWait Finish(string reason, DateTimeOffset t) => new(reason, t, locked, null, null, peers, null);
        StopWait? wait = !resolved ? Finish("TriggerArbitrationUnresolved", at) :
            !intact ? Finish("InitialTargetUnavailable", at) : reserved <= at ? Finish("AlreadyReserved", at) : null;
        var last = at;
        foreach (var cut in branch.Cuts.Where(c => c.AsOfUtc > at && c.AsOfUtc <= through && c.AsOfUtc < end))
        {
            var t = cut.AsOfUtc;
            if (t != last.AddMinutes(1)) throw new ArgumentException("Missing waiting prefix.");
            last = t;
            Candle Increment(Timeframe frame, int width)
            {
                var r = feed.Single(x => x.Candle.Timeframe == frame && x.Candle.CloseTimeUtc == t && x.AvailableAtUtc <= t);
                if (r.AvailableAtUtc != t || r.Candle.OpenTimeUtc != t.AddMinutes(-width) ||
                    r.Candle.ProviderId != anchor.ProviderId || r.Candle.Symbol != anchor.Symbol ||
                    string.IsNullOrWhiteSpace(r.EvidenceId)) throw new ArgumentException("Invalid waiting evidence.");
                return r.Candle;
            }
            var bar = Increment(M1, 1);
            M5StructuralClassification? relation = null;
            var closing = bar;
            if (t.Minute % 5 == 0)
            {
                var bars = Visible(M5, t);
                closing = Increment(M5, 5);
                var confirmed = Classifications(bars, buy).Where(s => s.Pivot.ConfirmedAtUtc == t).ToArray();
                if (earliest == t) pending = confirmed.SingleOrDefault(s => s.Pivot.Kind ==
                    (buy ? M5StructuralPivotKind.Low : M5StructuralPivotKind.High));
                relation = confirmed.SingleOrDefault(s => s.Relation == required);
                next ??= relation;
            }
            if (wait != null) continue;
            var same = cut.Continuation?.Formation.Id == first.Continuation!.Formation.Id &&
                cut.Origin?.Formation.Id == first.Origin?.Formation.Id && cut.Scan is { SourceGaps.Count: 0 } &&
                cut.TargetContact == null && cut.OppositeTake == null;
            var reason = Cancellation(t, end, reserved, cut.State, same, bar, buy, tp.Price!.Value,
                locked?.Price, closing.Close);
            if (reason != null) { wait = Finish(reason, t); continue; }
            if (locked == null && relation != null && (buy ? relation.Pivot.Price < closing.Close : relation.Pivot.Price > closing.Close))
                locked = relation.Pivot;
            if (locked == null) continue;
            var fresh = cut.Scan!.Attempts.Where(a => Fresh(a, locked.ConfirmedAtUtc, t)).ToArray();
            if (fresh.Length == 0) continue;
            if (fresh.Length > 1) { wait = Finish("AmbiguousRealignment", t); continue; }
            var current = Study(bar);
            var decision = current.StopId == locked.Id ? Select('B', current, locked, true) : null;
            wait = new(peers.Length > 0 ? "CompetingIdentities" : decision?.Target.State ?? "ChangedProtection",
                t, locked, fresh[0].StartUtc, t, peers, peers.Length == 0 ? decision : null);
        }
        if (last < through && last < end.AddMinutes(-1)) throw new ArgumentException("Incomplete waiting sequence.");
        return new(choices, earliest, pending, next, wait ?? (through >= end ?
            Finish("ExclusiveWindowEnd", end) : Finish("Waiting", last)));
    }
    // A waiting minute need not itself be a directional M1 realignment.
    internal static IReadOnlyList<M5StructuralClassification> Classifications(Candle[] bars, bool buy)
    {
        var profile = NasdaqConditionalH1TradeSimulation.StopProfile;
        var kind = buy ? M5StructuralPivotKind.Low : M5StructuralPivotKind.High;
        var pivots = new List<M5StructuralPivot>();
        foreach (var (c, at, high, low) in StrictConfirmedPivots.Find(bars, profile.LeftBars, profile.RightBars))
        {
            if (buy ? low : high)
                pivots.Add(new(FormattableString.Invariant($"{c.ProviderId.Value}/{c.Symbol.Value}/{profile.Id}/{kind}/{c.OpenTimeUtc:O}"),
                    kind, buy ? c.Low : c.High, c.OpenTimeUtc, c.CloseTimeUtc, at, profile.Id, high && low));
        }
        return EvaluateM5StructuralStopLossCandidateUseCase.Classify(pivots);
    }
}
