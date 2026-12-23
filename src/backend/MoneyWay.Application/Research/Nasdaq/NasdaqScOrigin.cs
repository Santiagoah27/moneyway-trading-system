using MoneyWay.Application.MarketData.StructuralBreaks;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum ScOriginPolicy { Control, A, B1, B2, C1, C2, Body, Prior, B2Minute }

public sealed record ScOriginBinding(string CandidateId, string CrossingId, string TriggerId, string Packet,
    M5FvgDirection Direction, NasdaqObservedCandle[] Anchors, NasdaqObservedCandle Confirmation,
    ContextualStructuralSelection Broken)
{
    public NasdaqObservedCandle Anchor => Anchors[^1];
    public bool Buy => Direction == M5FvgDirection.Bullish;
    public decimal Extreme => Buy ? Anchor.Candle.Low : Anchor.Candle.High;
    public decimal Body => Buy ? Math.Min(Anchor.Candle.Open, Anchor.Candle.Close) : Math.Max(Anchor.Candle.Open, Anchor.Candle.Close);
    public DateTimeOffset EffectiveAtUtc => Confirmation.Candle.CloseTimeUtc;
    public DateTimeOffset ObservedAtUtc => Confirmation.AvailableAtUtc;
}

public sealed record ScOriginLevel(decimal Price, DateTimeOffset Open, DateTimeOffset Known);
public sealed record ScOriginEvent(string EvidenceId, DateTimeOffset EffectiveAtUtc, DateTimeOffset ObservedAtUtc,
    ScOriginLevel Reference, string Interaction, decimal Extreme, decimal Close);
public sealed record ScOriginCut(ScOriginPolicy Policy, DateTimeOffset AsOfUtc, string State, ScOriginLevel? Level,
    ScOriginEvent[] Events, DateTimeOffset? Lost, string? Stage, bool Collision, bool Recovered)
{
    public bool Veto => Lost != null || State == "Unavailable";
    public bool Conditional => State == "ReferencePending";
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
}

public static class NasdaqScOrigin
{
    public const string Id = "EXP-NQ-M5-SC-ORIGIN-STRUCTURAL-INVALIDATION-V1";
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe One = new(1, TimeframeUnit.Minute);

    // Rebind a reproduced first SC from the same bounded M5 decisions used by the integrated lifecycle.
    public static ScOriginBinding Bind(DateOnly day, string key, string packet, IReadOnlyList<NasdaqFollowUpCut> cuts)
    {
        var history = NasdaqCausalCandidateValidity.Compare(day, cuts).Transitions;
        if (history.Count == 0 || history.Count != cuts.Count || history.SkipLast(1).Any(h => h.B.Terminal))
            throw new ArgumentException("Incomplete or non-first trigger.");
        var active = history[^1].B;
        var cross = cuts[0].Binding.Contrast!.FirstDemonstratedCrossing!.Evidence;
        if (!active.Compatible || active.Arbitration.StructuralChanges.Count != 1 ||
            active.Arbitration.Inversions.Count != 0 || active.Arbitration.ArbitrationUnresolved ||
            key != FormattableString.Invariant($"{day:yyyyMMdd}/{cuts[0].Binding.Category}/{cross.EvidenceId}") ||
            cuts.Any(c => c.Provenance != packet))
            throw new ArgumentException("Expected a unique SC and original lineage.");
        var trigger = active.Arbitration.StructuralChanges.Single();
        var evidence = trigger.Assertions[0].Evidence;
        var claim = active.Claims.First(x => x.Id == evidence.ConfirmationId);
        var anchors = history.Where(t => t.Replaced).Select(t => t.B.Anchor).Prepend(cuts[0].Binding.Anchor!).ToArray();
        if (anchors[^1].EvidenceId != active.Anchor.EvidenceId || claim.Kind != M5ConfirmationKind.StructuralChange ||
            claim.ConfirmedAtUtc != cuts[^1].EvaluatedM5!.Candle.CloseTimeUtc ||
            trigger.Assertions.Any(a => a.Context?.Crossing.EvidenceId != cross.EvidenceId ||
                a.Context.Provenance != packet || a.AvailableAtUtc > claim.ConfirmedAtUtc))
            throw new ArgumentException("SC lineage mismatch.");
        return new(key, cross.EvidenceId, trigger.MarketEventId, packet, claim.Direction,
            anchors, cuts[^1].EvaluatedM5!, claim.FrozenStructuralReference!);
    }

    public static ContinuationSlot PairedSlot(ContinuationSlot frozen, IReadOnlyDictionary<string, ScOriginCut> decisions)
    {
        if (frozen.Outcome?.EntryUtc is not { } open) return frozen;
        foreach (var key in frozen.Keys)
        {
            if (!decisions.TryGetValue(key, out var cut)) continue; // IFVG has no SC veto.
            if (cut.AsOfUtc != open) throw new ArgumentException("Compare only at the entry boundary.");
            if (cut.Veto) return frozen with { Outcome = null, Reason = cut.Collision ? "OrderUnresolved" : cut.State };
        }
        return frozen;
    }

    public static ScOriginCut Evaluate(ScOriginBinding sc, ScOriginPolicy policy, IEnumerable<NasdaqObservedCandle> rows,
        DateTimeOffset at, DateTimeOffset? pullback = null, DateTimeOffset? alignment = null, DateTimeOffset? entry = null)
    {
        if (!Enum.IsDefined(policy) || at.Offset != TimeSpan.Zero) throw new ArgumentException("Expected UTC and known policy.");
        if (entry < at) at = entry.Value;
        ScOriginCut Missing() => new(policy, at, "Unavailable", null, [], null, null, false, false);
        if (sc.Anchors.Length == 0 || sc.Broken == null || sc.ObservedAtUtc > at ||
            sc.ObservedAtUtc != sc.EffectiveAtUtc || sc.Anchors.Any(a => a.Candle.ProviderId != sc.Confirmation.Candle.ProviderId || a.Candle.Symbol != sc.Confirmation.Candle.Symbol) || sc.Anchors.Any(a => a.AvailableAtUtc != a.Candle.CloseTimeUtc ||
                a.AvailableAtUtc > sc.ObservedAtUtc || a.Candle.Timeframe != Five) ||
            sc.Anchors.Zip(sc.Anchors.Skip(1)).Any(p => p.First.AvailableAtUtc >= p.Second.AvailableAtUtc ||
                (sc.Buy ? p.Second.Candle.Low >= p.First.Candle.Low : p.Second.Candle.High <= p.First.Candle.High)) ||
            new[] { sc.Packet, sc.TriggerId, sc.CandidateId, sc.CrossingId }.Any(string.IsNullOrWhiteSpace) ||
            NasdaqScInvalidation.Evaluate(sc.Anchor, sc.Confirmation, sc.Broken, sc.Direction, [], sc.ObservedAtUtc)
                .Blocker != null) return Missing();

        var start = sc.ObservedAtUtc;
        if (policy == ScOriginPolicy.Control)
            return new(policy, at, "ScInvalidationUndefined", null, [], null, null, false, false);
        var minute = policy == ScOriginPolicy.B2Minute;
        var wick = minute || policy == ScOriginPolicy.B2;
        var origin = sc.Anchor.Candle;
        var before = policy == ScOriginPolicy.Prior;
        DateTimeOffset from = before ? new DateTimeOffset(start.UtcDateTime.Date.AddHours(7)) : start;
        var step = TimeSpan.FromMinutes(minute ? 1 : 5);
        var visible = rows.Where(r => r.AvailableAtUtc <= at && r.Candle.Timeframe == (minute ? One : Five) &&
            r.Candle.OpenTimeUtc >= from && r.Candle.CloseTimeUtc <= at).ToLookup(r => r.Candle.OpenTimeUtc);
        var bars = new List<NasdaqObservedCandle>();
        var gap = false;
        for (var t = from; t + step <= at; t += step)
        {
            var group = visible[t].ToArray();
            if (group.Length != 1 || group[0].Candle.CloseTimeUtc != t + step || group[0].AvailableAtUtc != t + step ||
                group[0].AvailableAtUtc.Offset != TimeSpan.Zero || string.IsNullOrWhiteSpace(group[0].EvidenceId) ||
                group[0].Candle.ProviderId != origin.ProviderId || group[0].Candle.Symbol != origin.Symbol)
            {
                gap = true;
                if (t < start) return Missing();
                break;
            }
            bars.Add(group[0]);
        }

        var calculator = new StructuralBodyCloseBreakCalculator();
        bool LostClose(Candle c, decimal price) => calculator.Evaluate(c, price,
            sc.Buy ? StructuralBreakDirection.Lower : StructuralBreakDirection.Upper).IsConfirmed;
        bool Beyond(decimal p, decimal level) => sc.Buy ? p < level : p > level;
        decimal Edge(Candle c) => sc.Buy ? c.Low : c.High;
        var pivots = StrictConfirmedPivots.Find(bars.Select(b => b.Candle).ToArray(), 1, 1)
            .Where(p => sc.Buy ? p.Low : p.High).ToDictionary(p => p.ConfirmedAtUtc);
        ScOriginLevel? level = policy switch
        {
            ScOriginPolicy.A => new(sc.Broken.Price, sc.Broken.FormationAtUtc, sc.Broken.AvailableAtUtc),
            ScOriginPolicy.Body => new(sc.Body, origin.OpenTimeUtc, sc.Anchor.AvailableAtUtc),
            ScOriginPolicy.B1 or ScOriginPolicy.B2 or ScOriginPolicy.B2Minute =>
                new(sc.Extreme, origin.OpenTimeUtc, sc.Anchor.AvailableAtUtc),
            _ => null
        };
        if (before)
        {
            var previous = pivots.Values.Where(p => p.ConfirmedAtUtc <= origin.OpenTimeUtc).OrderBy(p => p.ConfirmedAtUtc);
            foreach (var (left, right) in previous.Zip(previous.Skip(1)))
            {
                var price = Edge(right.Extreme);
                if (right.High && right.Low || left.High && left.Low || !Beyond(Edge(left.Extreme), price) ||
                    !Beyond(price, sc.Confirmation.Candle.Close) ||
                    bars.Any(b => b.Candle.OpenTimeUtc >= right.ConfirmedAtUtc && b.Candle.CloseTimeUtc <= start &&
                        LostClose(b.Candle, price))) continue;
                level = new(price, right.Extreme.OpenTimeUtc, right.ConfirmedAtUtc);
            }
        }

        DateTimeOffset? lost = null;
        ScOriginLevel? pending = null;
        var log = new List<ScOriginEvent>();
        var recovered = false;
        foreach (var row in bars.Where(b => b.Candle.OpenTimeUtc >= start))
        {
            var c = row.Candle;
            var now = row.AvailableAtUtc;
            if (level is { } current)
            {
                var price = current.Price;
                var adverse = LostClose(c, price);
                var penetration = Beyond(Edge(c), price);
                var recovery = lost < now && Beyond(price, c.Close);
                var kind = adverse ? "AdverseClose" : c.Close == price ? "EqualClose" :
                    penetration ? "Wick" : Edge(c) == price ? "Touch" : recovery ? "Recovery" : "Clear";
                log.Add(new(row.EvidenceId, c.CloseTimeUtc, now, current, kind, Edge(c), c.Close));
                recovered |= recovery;
                if (wick ? penetration : adverse) lost ??= now;
            }
            if (lost != null) continue;
            if (pending != null)
            {
                if (LostClose(c, pending.Price)) pending = null;
                else if (sc.Buy ? c.Close > sc.Confirmation.Candle.High : c.Close < sc.Confirmation.Candle.Low)
                {
                    level = pending with { Known = now };
                    pending = null;
                }
            }
            if (!pivots.TryGetValue(now, out var p)) continue;
            var pivot = new ScOriginLevel(Edge(p.Extreme), p.Extreme.OpenTimeUtc, now);
            if (policy == ScOriginPolicy.C1) level = p.High && p.Low ? null : pivot;
            if (policy == ScOriginPolicy.C2 && level == null && pending == null && !(p.High && p.Low) &&
                Beyond(sc.Extreme, pivot.Price)) pending = pivot;
        }
        var collision = lost != null && (lost == entry || lost == alignment);
        var stage = lost == null ? null : lost == entry ? "EntryCollision" : lost == alignment ? "Realignment" :
            lost > alignment ? "WaitingOpen" : pullback == null || lost < pullback ? "BeforePullback" : "Pullback";
        var state = lost != null ? "Invalidated" : gap ? "Unavailable" :
            level == null ? "ReferencePending" : "NoLossObserved";
        return new(policy, at, state, level, log.ToArray(), lost, stage, collision, recovered);
    }
}
