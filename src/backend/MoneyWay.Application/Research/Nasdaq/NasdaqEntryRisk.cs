using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

internal sealed record RiskWindow(NasdaqV4Window Window, RiskCandidate[] Candidates, RiskClock[] Clocks,
    PositionReview? Position, RiskExit[] Exits)
{
    public bool BrokerExecution => false;
    public bool CanonicalAdmissionPermitted => false;
    public decimal? NetR => null;
}

internal sealed record RiskClock(string Policy, ContinuationSlot Slot);
internal sealed record RiskCandidate(string Key, string Category, string H4, DateTimeOffset? Crossing,
    DateTimeOffset? Anchor, string? Trigger, DateTimeOffset? TriggerAt, string? State, string? Blocker,
    string? Support, DateTimeOffset? ScanThrough, DateTimeOffset? First, string? Persistence, bool? Early,
    bool? Joint, QualitySignal? Signal, bool Reserved, CorrectiveMark? E1);
internal sealed record CorrectiveMark(string Attempt, DateTimeOffset Start, DateTimeOffset Pivot,
    DateTimeOffset Confirmed, decimal Level, decimal Range, DateTimeOffset At, decimal Close,
    string? StopId, decimal? Stop, ExitChoice A, ExitChoice B, bool SameAttempt, decimal? Indicative,
    DateTimeOffset? Evidence, decimal? OpenRisk, decimal? RewardA, decimal? RewardB, string? Limitation);
internal sealed record RetestMark(decimal Level, DateTimeOffset? Contact, string State);
internal sealed record ProtectiveReference(M5StructuralPivot Pivot, string[] Previous, DateTimeOffset? Lost,
    string? Blocker, bool Independent);
internal sealed record RiskEvidence(string Reference, decimal? Boundary, DateTimeOffset? Lost,
    DateTimeOffset? Wick, DateTimeOffset? NewProtectionLost, string? NewProtection, DateTimeOffset Through,
    DateTimeOffset? Missing);
internal sealed record PositionReview(string Key, string[] Keys, DateTimeOffset Reservation, DateTimeOffset Entry,
    decimal Price, decimal Risk, string StopId, decimal Range, decimal FromTrigger, decimal FromTake,
    decimal BeforeEntryMfe, decimal? E1Improvement, RetestMark Retest, ProtectiveReference[] References,
    string F2, RiskEvidence Invalidation, DateTimeOffset? HitA, DateTimeOffset? HitB);
internal sealed record RiskExit(string Arm, string Key, bool Buy, DateTimeOffset Entry, decimal Price,
    string StopId, decimal Stop, decimal Target, decimal Risk, decimal VolumeRatio, decimal RewardRisk,
    string Reason, DateTimeOffset Through, decimal? Fill, decimal? Points, decimal? GrossR, decimal Mfe,
    decimal Mae, DateTimeOffset? LossAt = null, DateTimeOffset? Action = null, string? Phase = null,
    DateTimeOffset? Activation = null, decimal? Partial = null);

internal static class NasdaqEntryRisk
{
    internal const string Id = "EXP-NQ-ENTRY-RISK-INVALIDATION-V1";
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);

    internal static RiskWindow Inspect(NasdaqV5Report replay, NasdaqV4Market market, CandleSeries five,
        NasdaqObservedCandle[] rows, V5EconomicRow[] controls, ProfitAudit? management, DateTimeOffset horizon)
    {
        var report = replay.Acquisition;
        var route = report.Runs.Single(r => r.Objective == NasdaqV4Objective.B);
        var main = replay.Runs.Single(r => r.Configuration.PrincipalPair);
        var clocks = replay.Runs.Select(r => new RiskClock($"{r.Configuration.Sc}/{r.Configuration.Timing}", r.Slot)).ToArray();
        var minutes = market.M1.Candles.ToDictionary(c => c.OpenTimeUtc);
        var candidates = report.Candidates.Select(c =>
        {
            var path = route.Routes.SingleOrDefault(r => r.Key == c.Key);
            var decision = path?.Decision;
            var scan = decision?.Entry?.Decision?.Scan ?? decision?.Cuts.LastOrDefault(x => x.Scan != null)?.Scan;
            var trigger = decision?.Entry?.Downstream.Branches.Single().Trigger;
            var recovery = main.Timing.Paths.SingleOrDefault(p => p.Key == c.Key);
            var clock = recovery?.Events.LastOrDefault(x => x.Status == "Eligible")?.Clock;
            var signal = main.Signals.SingleOrDefault(s => s.Source.Key == c.Key)?.Source;
            var end = signal?.Signal ?? recovery?.Events.LastOrDefault()?.AsOfUtc ?? scan?.AsOfUtc;
            if (end > main.Slot.Reserved) end = main.Slot.Reserved;
            if (end >= report.ExclusiveEndUtc) end = report.ExclusiveEndUtc.AddMinutes(-1);
            var mark = scan != null && end >= scan.Anchor.AtUtc ?
                Corrective(scan.Anchor, end.Value, market, rows, signal, main.Slot.Reserved) : null;
            return new RiskCandidate(c.Key, c.Reference.Category, c.Gate.Decision.ToString(),
                c.Reference.Crossing?.AvailableAtUtc, c.Reference.Replacement?.Anchor.Candle.OpenTimeUtc,
                trigger?.Kind.ToString(), trigger?.ConfirmedAtUtc, decision?.State, path?.FirstBlocker,
                signal?.Support ?? decision?.Last?.Continuation?.Formation.Id, end, decision?.Entry?.AsOfUtc,
                recovery?.Terminal, clock?.Early, clock?.Joint, signal, main.Slot.Keys.Contains(c.Key), mark);
        }).ToArray();

        var exits = new List<RiskExit>();
        string[] labels = ["V4", "A1", "A2"];
        for (var i = 0; i < controls.Length; ++i)
            if (controls[i].Source.Opened)
                exits.Add(Static(labels[i], controls[i].Key!, controls[i].Source.Slot.Outcome!, minutes, horizon));
        if (management == null)
            return new(report.Window, candidates, clocks, null, exits.ToArray());

        var audit = management;
        var selected = candidates.Single(c => c.Key == audit.Key);
        var source = selected.Signal!;
        var trade = controls[2].Source.Slot.Outcome!;
        var buy = trade.Direction == M5FvgDirection.Bullish;
        var sign = buy ? 1 : -1;
        var b = exits.Single(x => x.Arm == "A2");
        var entry = route.Routes.Single(r => r.Key == audit.Key).Decision.Entry!;
        var anchor = entry.Decision!.Scan!.Anchor;
        var trigger = entry.Downstream.Branches.Single().Trigger;
        var scan = EvaluateM1RealignmentCandidateUseCase.Scan(anchor,
            M1RealignmentProfile.PullbackRangeReclaim, source.Signal, market.M1.Candles);
        var attempt = scan.Attempts.Single(x => x.Id == source.Attempt && x.ConfirmedAtUtc == source.Signal);
        if (!attempt.WindowEligible || source.Signal != audit.Reservation || source.StopId != audit.StopId ||
            selected.Anchor == null || trigger.ConfirmedAtUtc != source.TriggerAt || !selected.Reserved)
            throw new InvalidDataException("Changed entry, anchor or reservation.");
        var range = buy ? attempt.High : attempt.Low;
        var retest = Retest(b, range, report.ExclusiveEndUtc, minutes.Values);
        var mark = minutes[source.Signal.AddMinutes(-1)];
        var snapshot = NasdaqPersistenceGeometry.Observe(five, mark, trade.Direction, report.PacketSha256);
        var refs = References(snapshot, five, selected.Anchor.Value, source.TriggerAt, b);
        var eligible = refs.Where(r => r.Independent && r.Blocker == null).ToArray();
        var alternate = eligible.Length == 1 ? eligible[0].Pivot : null;
        var cause = alternate != null ? "UniqueTriggerProtection" : eligible.Length == 0 ? "NoAlternate" : "Ambiguous";

        foreach (var prior in audit.Exits.Where(e => e.Arm is not ("D25" or "D75")))
        {
            var end = prior.Legs[^1];
            var points = prior.GrossR * b.Risk;
            var fill = b.Price + sign * end.R * b.Risk;
            var basis = prior.Arm == "C" && audit.Context.Selection == "A" && audit.A != null ?
                exits.Single(x => x.Arm == "A1") : b;
            var reward = prior.Legs.Length == 2 ? (b.RewardRisk + exits.Single(x => x.Arm == "A1").RewardRisk) / 2
                : basis.RewardRisk;
            exits.Add(Excursion(basis with { Arm = prior.Arm, Reason = end.Reason, Through = prior.Through,
                Fill = fill, Points = points, GrossR = prior.GrossR, RewardRisk = reward,
                Activation = prior.Activation, Partial = prior.PartialRealized }, minutes));
        }
        var origin = report.Candidates.Single(c => c.Key == audit.Key);
        var binding = trigger.Kind == M5ConfirmationKind.StructuralChange ? Origin(report, origin, rows) : null;
        var loss = ObserveLoss(binding, trigger.OriginZone?.Formation.Id, source, b, audit.Structure,
            five, report.PacketSha256);
        foreach (var i in new[] { 1, 2 })
        {
            if (!controls[i].Source.Opened) continue;
            var arm = i == 1 ? "A" : "B";
            var original = exits.Single(x => x.Arm == labels[i]);
            var revised = original;
            if (alternate != null)
            {
                var bracket = NasdaqStructuralBreakEven.Opening(controls[i].Source.Slot.Outcome!) with
                    { Stop = alternate.Price, StopPivotId = alternate.Id };
                var updated = NasdaqResearchTradeSimulation.ResolveOutcome(bracket, horizon, minutes);
                revised = Static(original.Arm, original.Key, updated, minutes, horizon);
            }
            exits.Add(revised with { Arm = "F2-" + arm, VolumeRatio = b.Risk / revised.Risk });
            exits.Add(Invalidate(original, "G1-" + arm, loss.Lost, audit.HitA, minutes));
        }
        foreach (var name in new[] { "B1", "B2" })
            exits.Add(Invalidate(exits.Single(x => x.Arm == name), "G1+" + name, loss.Lost, audit.HitA, minutes));
        var before = minutes.Values.Where(c => c.OpenTimeUtc >= source.TriggerAt && c.CloseTimeUtc <= audit.Entry);
        var start = minutes[source.TriggerAt.AddMinutes(-1)].Close;
        var take = minutes[source.Crossing.AddMinutes(-1)].Close;
        var consumed = before.Select(c => sign * ((buy ? c.High : c.Low) - start)).Prepend(0).Max();
        var position = new PositionReview(audit.Key, audit.Keys, audit.Reservation, audit.Entry, audit.Price, audit.Risk,
            audit.StopId, range, sign * (audit.Price - start), sign * (audit.Price - take), consumed,
            sign * (audit.Price - selected.E1?.Indicative), retest, refs, cause, loss, audit.HitA, audit.HitB);
        return new(report.Window, candidates, clocks, position, exits.ToArray());
    }

    internal static (M1CountertrendAttempt Attempt, Candle Pivot, DateTimeOffset Known, decimal Price)?
        Reclaim(M1ResearchAnchor anchor, Candle[] post)
    {
        if (post.Length < 4) return null;
        var mark = post[^1];
        if (post[0].OpenTimeUtc != anchor.AtUtc ||
            anchor.Position(mark.OpenTimeUtc, mark.CloseTimeUtc) != M1WindowPosition.InsideWindow) return null;
        var scan = EvaluateM1RealignmentCandidateUseCase.Scan(anchor, M1RealignmentProfile.PullbackRangeReclaim,
            mark.CloseTimeUtc, post);
        var attempt = scan.Attempts.LastOrDefault();
        var buy = anchor.Direction == M5FvgDirection.Bullish;
        if (attempt?.Status != M1AttemptStatus.WaitingForRealignment || !attempt.ContinuousFromAnchor ||
            scan.SourceGaps.Count > 0 || NasdaqPersistenceGeometry.SwingOnly(attempt, post, buy) is not { } price)
            return null;
        var pivot = StrictConfirmedPivots.Find(post[..^1], 1, 1).Last(p =>
            (buy ? p.High : p.Low) && p.Extreme.OpenTimeUtc >= attempt.StartUtc && p.Extreme.CloseTimeUtc <= attempt.EndUtc);
        return (attempt, pivot.Extreme, pivot.ConfirmedAtUtc, price);
    }

    private static CorrectiveMark? Corrective(M1ResearchAnchor anchor, DateTimeOffset end, NasdaqV4Market market,
        NasdaqObservedCandle[] rows, QualitySignal? signal, DateTimeOffset? reservation)
    {
        var buy = anchor.Direction == M5FvgDirection.Bullish;
        var sign = buy ? 1 : -1;
        var minutes = market.M1.Candles.Where(c => c.OpenTimeUtc >= anchor.AtUtc && c.CloseTimeUtc <= end).ToArray();
        for (var i = 3; i < minutes.Length; i++)
        {
            var c = minutes[i];
            var at = c.CloseTimeUtc;
            if (at >= reservation || sign * (c.Close - c.Open) <= 0 ||
                Reclaim(anchor, minutes[..(i + 1)]) is not { } turn) continue;
            var hourly = market.H4.Candles.Where(h => h.CloseTimeUtc <= at).Select(h =>
                new NasdaqObservedCandle(h, h.CloseTimeUtc, FormattableString.Invariant($"H4/{h.OpenTimeUtc:O}")));
            var study = NasdaqStructuralExit.Inspect(market.Day, c, anchor.Direction, null, [], rows.Concat(hourly),
                market.PacketSha256);
            var a = study.Choices.Single(x => x.Arm == 'B');
            var b = study.Choices.Single(x => x.Arm == 'C');
            var same = signal?.Attempt == turn.Attempt.Id;
            // A prospective mark, never an order. A waiting bar can already consume either target.
            var waiting = market.M1.Candles.SingleOrDefault(x => x.OpenTimeUtc == at);
            var open = same && at < signal?.Signal && at.AddMinutes(1) < anchor.WindowCloseUtc ?
                market.M1.Candles.SingleOrDefault(x => x.OpenTimeUtc == at.AddMinutes(1)) : null;
            decimal? Remaining(decimal? price) => waiting == null || open == null ||
                sign * (price - (buy ? waiting.High : waiting.Low)) <= 0 || sign * (price - open.Open) <= 0 ?
                null : sign * (price - open.Open);
            var risk = sign * (open?.Open - study.Stop);
            return new(turn.Attempt.Id, turn.Attempt.StartUtc, turn.Pivot.OpenTimeUtc, turn.Known, turn.Price,
                buy ? turn.Attempt.High : turn.Attempt.Low, at, c.Close, study.StopId, study.Stop, a, b, same,
                open?.Open, open?.CloseTimeUtc, risk, Remaining(a.Price), Remaining(b.Price),
                open == null ? "NoComparableOpening" : risk == null || risk <= 0 ? "NoProtection" :
                Remaining(b.Price) == null ? "NoRemainingB" : "BranchEligibilityUnproven");
        }
        return null;
    }

    internal static RetestMark Retest(RiskExit b, decimal level, DateTimeOffset end, IEnumerable<Candle> minutes)
    {
        foreach (var c in minutes.Where(c => c.OpenTimeUtc >= b.Entry && c.CloseTimeUtc <= b.Through)
                     .OrderBy(c => c.OpenTimeUtc))
        {
            var terminal = c.CloseTimeUtc == b.Through && (b.Fill != null || b.Reason.Contains("OrderUnknown"));
            var contactAtOpen = b.Buy ? c.Open <= level : c.Open >= level;
            if (terminal && (b.Buy ? c.Open >= b.Target || c.Open <= b.Stop : c.Open <= b.Target || c.Open >= b.Stop))
                break;
            if (!contactAtOpen && (b.Buy ? c.Low > level : c.High < level)) continue;
            return new(level, c.CloseTimeUtc, terminal && !contactAtOpen ? "TerminalOrderUnknown" :
                c.CloseTimeUtc >= end ? "Late" : contactAtOpen ? "AtOrBeyondOpen" : "ContactOnly");
        }
        return new(level, null, b.GrossR == null ? "Censored" : b.GrossR > 0 ? "DirectTarget" : "NoContact");
    }

    private static ProtectiveReference[] References(M5StructuralStopObservation snapshot, CandleSeries five,
        DateTimeOffset anchor, DateTimeOffset trigger, RiskExit trade)
    {
        var signal = snapshot.AsOfUtc;
        var current = NasdaqActiveStructuralStop.Select(snapshot, five);
        if (current == null || current.Id != trade.StopId || current.Price != trade.Stop)
            throw new InvalidDataException("SL-A selection drift.");
        var control = snapshot.ConfirmedSwings.Single(s => s.Pivot.Id == current.Id);
        var relation = trade.Buy ? M5StructuralRelation.HigherLow : M5StructuralRelation.LowerHigh;
        return snapshot.ConfirmedSwings.Where(s => s.Relation == relation).Select(s =>
        {
            var p = s.Pivot;
            var lost = NasdaqActiveStructuralStop.FirstAdverseClose(
                five.Candles.Where(c => c.CloseTimeUtc <= trade.Entry), p, trade.Buy)?.CloseTimeUtc;
            var sign = trade.Buy ? 1 : -1;
            var blocked = p.SimultaneousHighAndLow ? "Dual" :
                sign * (snapshot.CloseReference.Price - p.Price) <= 0 || sign * (trade.Price - p.Price) <= 0 ?
                "WrongSide" : NasdaqSessionAttemptReservationV2.CheckStop(p, trade.Buy, signal, five, trade.Entry);
            return new ProtectiveReference(p, s.Previous.Select(x => x.Id).ToArray(), lost, blocked,
                Independent(s, control, anchor, trigger));
        }).ToArray();
    }

    internal static bool Independent(M5StructuralClassification alternative, M5StructuralClassification current,
        DateTimeOffset anchor, DateTimeOffset trigger)
    {
        var p = alternative.Pivot;
        var c = current.Pivot;
        return p.Id != c.Id && alternative.Relation == current.Relation && !p.SimultaneousHighAndLow &&
            !c.SimultaneousHighAndLow && p.ExtremeOpenUtc >= anchor && p.ConfirmedAtUtc <= trigger &&
            c.ConfirmedAtUtc > trigger && p.ConfirmedAtUtc <= c.ExtremeOpenUtc.AddMinutes(-5) &&
            !alternative.Previous.Append(p).Select(x => x.Id).Intersect(current.Previous.Append(c).Select(x => x.Id)).Any();
    }

    private static RiskEvidence ObserveLoss(ScOriginBinding? sc, string? zone, QualitySignal signal,
        RiskExit b, ProfitMark[] marks, CandleSeries five, string packet)
    {
        var cursor = five.Candles[0].OpenTimeUtc;
        var bars = new List<Candle>();
        foreach (var c in five.Candles.TakeWhile(c => c.CloseTimeUtc <= b.Through))
        {
            if (c.OpenTimeUtc != cursor || c.CloseTimeUtc != cursor.AddMinutes(5)) break;
            bars.Add(c);
            cursor = c.CloseTimeUtc;
        }
        DateTimeOffset? gap = cursor.AddMinutes(5) <= b.Through ? cursor.AddMinutes(5) : null;
        if (cursor < signal.TriggerAt) throw new InvalidDataException("Missing trigger evidence.");
        DateTimeOffset? lost;
        DateTimeOffset? wick = null;
        decimal? boundary;
        string reference;
        if (sc != null)
        {
            if (sc.TriggerId != signal.TriggerId || sc.ObservedAtUtc != signal.TriggerAt || sc.Buy != b.Buy)
                throw new InvalidDataException("Unbound SC.");
            var rows = bars.Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc,
                FormattableString.Invariant($"M5/{c.OpenTimeUtc:O}"))).ToArray();
            lost = NasdaqScOrigin.Evaluate(sc, ScOriginPolicy.B1, rows, cursor).Lost;
            wick = NasdaqScOrigin.Evaluate(sc, ScOriginPolicy.B2, rows, cursor).Lost;
            reference = sc.Anchor.EvidenceId;
            boundary = sc.Extreme;
        }
        else
        {
            reference = zone ?? throw new InvalidDataException("Missing inversion.");
            var evidence = Inversion(five, cursor, reference, signal.TriggerAt, b.Buy, packet);
            lost = evidence.InvalidationUtc;
            boundary = b.Buy ? evidence.Formation.LowerBoundary : evidence.Formation.UpperBoundary;
        }
        var dual = StrictConfirmedPivots.Find(bars, 1, 1).Where(p => p.High && p.Low)
            .Select(p => p.ConfirmedAtUtc).ToHashSet();
        var losses = marks.Where(m => m.At > b.Entry && m.At == m.Confirmed && m.Pivot != null &&
            m.Price != null && !dual.Contains(m.At)).Select(m => (m.Pivot, At: bars.FirstOrDefault(c =>
                c.OpenTimeUtc >= m.At && (b.Buy ? c.Close < m.Price : c.Close > m.Price))?.CloseTimeUtc))
            .Where(x => x.At != null).OrderBy(x => x.At).FirstOrDefault();
        return new(reference, boundary, lost, wick, losses.At, losses.Pivot, cursor, gap);
    }

    internal static M5FvgLifecycle Inversion(CandleSeries five, DateTimeOffset at, string id,
        DateTimeOffset confirmed, bool buy, string packet)
    {
        var zone = new EvaluateM5FvgCandidateUseCase().Execute(new(five, five.Candles[0].OpenTimeUtc,
            at, NasdaqCausalCrossingM5Binding.Configuration.Profile, packet)).Zones.Single(z => z.Formation.Id == id);
        if (zone.InversionUtc != confirmed || (zone.InvertedDirection == M5FvgDirection.Bullish) != buy)
            throw new InvalidDataException("Different inversion.");
        return zone;
    }

    internal static RiskExit Static(string arm, string key, NasdaqResearchSimulationOutcome trade,
        IReadOnlyDictionary<DateTimeOffset, Candle> minutes, DateTimeOffset horizon)
    {
        var entry = trade.EntryPrice!.Value;
        var buy = trade.Direction == M5FvgDirection.Bullish;
        var sign = buy ? 1 : -1;
        var risk = sign * (entry - trade.Stop!.Value);
        var reward = sign * (trade.Target!.Value - entry);
        var points = sign * (trade.ExitPrice - entry);
        if (risk <= 0 || reward <= 0 || trade.GrossR != points / risk || trade.EntryUtc <= trade.AvailableAtUtc)
            throw new InvalidDataException("Unverified risk or opening.");
        return Excursion(new(arm, key, buy, trade.EntryUtc!.Value, entry, trade.StopPivotId!, trade.Stop.Value,
            trade.Target.Value, risk, 1, reward / risk, trade.Reason, trade.ExitEvidenceCloseUtc ?? horizon,
            trade.ExitPrice, points, trade.GrossR, 0, 0), minutes);
    }

    // Only known extrema while exposed. On the last minute only the open and established fill are usable.
    private static RiskExit Excursion(RiskExit result, IReadOnlyDictionary<DateTimeOffset, Candle> minutes)
    {
        decimal best = 0, worst = 0;
        void Mark(decimal price)
        {
            var r = (result.Buy ? 1 : -1) * (price - result.Price) / result.Risk;
            best = Math.Max(best, r);
            worst = Math.Min(worst, r);
        }
        for (var t = result.Entry; t < result.Through; t = t.AddMinutes(1))
        {
            if (!minutes.TryGetValue(t, out var c))
            {
                if (result.GrossR != null) throw new InvalidDataException("Missing resolved minute.");
                return result with { Through = t, Mfe = best, Mae = worst };
            }
            Mark(c.Open);
            if (c.CloseTimeUtc == result.Through && (result.Fill != null || result.Reason.Contains("OrderUnknown")))
            {
                if (result.Fill.HasValue) Mark(result.Fill.Value);
                break;
            }
            Mark(c.High);
            Mark(c.Low);
        }
        return result with { Mfe = best, Mae = worst };
    }

    internal static RiskExit Invalidate(RiskExit original, string arm, DateTimeOffset? lost, DateTimeOffset? hit,
        IReadOnlyDictionary<DateTimeOffset, Candle> minutes)
    {
        if (original.Partial != null || original.Arm is not ("A1" or "A2" or "B1" or "B2"))
            throw new ArgumentException("Only unsplit initial or protected exposure.");
        var result = original with { Arm = arm };
        if (lost is not { } at || at <= original.Entry || at > original.Through) return result;
        var phase = hit == null || at < hit ? "BeforeOrWithoutA" : hit == at ? "SameClose" : "AfterA";
        result = result with { LossAt = at, Phase = phase };
        var action = at.AddMinutes(1);
        if (action.AddMinutes(1) > original.Through || !minutes.TryGetValue(at, out var waiting) ||
            waiting.CloseTimeUtc != action || !minutes.TryGetValue(action, out var c) ||
            c.OpenTimeUtc != action || c.CloseTimeUtc != action.AddMinutes(1)) return result;
        var sign = original.Buy ? 1 : -1;
        var active = original.Activation <= action ? original.Price : original.Stop;
        if (sign * (c.Open - active) <= 0 || sign * (original.Target - c.Open) <= 0) return result;
        var points = sign * (c.Open - original.Price);
        return Excursion(result with
        {
            Action = action, Fill = c.Open, Through = c.CloseTimeUtc, Reason = "TriggerLostAtNextExecutableOpen",
            Points = points, GrossR = points / original.Risk,
            Activation = original.Activation <= action ? original.Activation : null
        }, minutes);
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
