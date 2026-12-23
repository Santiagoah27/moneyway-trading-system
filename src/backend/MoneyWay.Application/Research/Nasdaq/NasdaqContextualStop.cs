using MoneyWay.Application.MarketData.Candles;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum StopArm { A, B1x1, B2x2, B3x3, C, D }

public sealed record StopSwing(M5StructuralPivot Pivot, M5StructuralRelation Relation,
    DateTimeOffset? PreviousOpen, DateTimeOffset? Lost, bool Protective)
{
    public DateTimeOffset Available => Pivot.ConfirmedAtUtc;
}

public sealed record StopSeed(DateTimeOffset Open, decimal Wick, DateTimeOffset EarliestConfirmation);
public sealed record StopScale(int Radius, StopSwing[] Swings, StopSeed[] Pending,
    M5StructuralPivot? Active, string Reason);
public sealed record StopTurn(DateTimeOffset[] Members, decimal Body, decimal Wick);
public sealed record ContextualStopChoice(StopArm Arm, M5StructuralPivot? Pivot, string Reason,
    bool Ambiguous, bool Invalidated, bool Pending);
public sealed record StopResolution(DateTimeOffset AsOfUtc, StopScale[] Profiles, StopTurn[][] Membership,
    ContextualStopChoice[] Choices, bool ProfileConflict)
{
    public decimal? ExecutablePrice => null;
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
}

// Research only. The anchor is a membership boundary, never an implicit protective price.
public static class NasdaqContextualStop
{
    public const string Id = "EXP-NQ-M5-CONTEXTUAL-STRUCTURAL-SL-RESOLUTION-V1";
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);

    internal static StopResolution Resolve(IEnumerable<NasdaqObservedCandle> input,
        NasdaqObservedCandle signal, M5FvgDirection direction, string packet,
        NasdaqObservedCandle anchor, M5MemorySnapshot memory)
    {
        var at = signal.Candle.CloseTimeUtc;
        var rows = input.Where(r => r.Candle.Timeframe == Five && r.AvailableAtUtc <= at &&
            r.Candle.CloseTimeUtc <= at).OrderBy(r => r.Candle.OpenTimeUtc).ToArray();
        if (at.Offset != TimeSpan.Zero || signal.AvailableAtUtc != at || rows.Length == 0 ||
            rows.Any(r => r.AvailableAtUtc != r.Candle.CloseTimeUtc || string.IsNullOrWhiteSpace(r.EvidenceId)) ||
            !rows.Contains(anchor) || anchor.Candle.OpenTimeUtc < memory.AnchorOpen ||
            memory.CrossingStart < memory.AnchorOpen || memory.CrossingStart >= memory.AnchorOpen.AddMinutes(5))
            throw new ArgumentException("Unbound or delayed structural evidence.");
        var bars = rows.Select(r => r.Candle).ToArray();
        var five = new CandleSeries(signal.Candle.ProviderId, signal.Candle.Symbol, Five, bars);
        var buy = direction == M5FvgDirection.Bullish;
        var kind = buy ? M5StructuralPivotKind.Low : M5StructuralPivotKind.High;
        var relation = buy ? M5StructuralRelation.HigherLow : M5StructuralRelation.LowerHigh;
        var sign = buy ? 1 : -1;
        decimal Wick(Candle c) => buy ? c.Low : c.High;
        var side = buy ? StructuralTurnBodyCoordinateSide.Lower : StructuralTurnBodyCoordinateSide.Upper;
        var geometry = new StructuralTurnGeometryCalculator();
        var scales = M5StructuralPivotProfile.Initial.Select(Inspect).ToArray();
        var turns = scales[0].Swings.TakeLast(2).Select(Turns).ToArray();
        var choices = new[] { Standard(StopArm.A, scales[0]), Standard(StopArm.B1x1, scales[0]),
            Standard(StopArm.B2x2, scales[1]), Standard(StopArm.B3x3, scales[2]), Context(), Memory() };
        return new(at, scales, turns, choices, scales.Select(s => s.Active).OfType<M5StructuralPivot>()
            .DistinctBy(p => (p.ExtremeOpenUtc, p.Price)).Count() > 1);

        StopScale Inspect(M5StructuralPivotProfile profile)
        {
            var result = new EvaluateM5StructuralStopLossCandidateUseCase().Execute(five, signal.Candle,
                direction, profile, packet);
            if (result.SourceGaps.Count != 0 || result.Outcome == M5StructuralStopOutcome.MissingSourceEvidence)
                throw new ArgumentException("Incomplete M5 inventory.");
            var all = result.ConfirmedSwings.Where(c => c.Pivot.Kind == kind).Select(c =>
                new StopSwing(c.Pivot, c.Relation, c.Previous.Count == 1 ? c.Previous[0].ExtremeOpenUtc : null,
                    NasdaqActiveStructuralStop.FirstAdverseClose(bars, c.Pivot, buy)?.CloseTimeUtc,
                    sign * (signal.Candle.Close - c.Pivot.Price) > 0)).ToArray();
            var active = NasdaqActiveStructuralStop.Select(result, five);
            var relevant = all.Where(x => x.Relation == relation).ToArray();
            var reason = active != null ? "Active" : all.Length < 2 ? "MissingPredecessor" :
                all.Any(x => x.Relation == M5StructuralRelation.Ambiguous) ? "Ambiguous" :
                relevant.Length == 0 ? "NoRelation" : relevant.All(x => x.Lost != null) ? "AllBroken" :
                "LatestNotProtective";
            var pending = new List<StopSeed>();
            var radius = profile.LeftBars;
            for (var i = Math.Max(radius, bars.Length - radius); i < bars.Length; i++)
            {
                var price = Wick(bars[i]);
                if (bars[(i - radius)..].All(c => c == bars[i] || sign * (Wick(c) - price) > 0))
                    pending.Add(new(bars[i].OpenTimeUtc, price, bars[i].CloseTimeUtc.AddMinutes(5 * radius)));
            }
            return new(radius, all, pending.ToArray(), active, reason);
        }

        StopTurn[] Turns(StopSwing swing)
        {
            var index = Array.FindIndex(bars, c => c.OpenTimeUtc == swing.Pivot.ExtremeOpenUtc);
            return NasdaqH4CausalStructuralTurnMembership.Clusters(bars, index - 1, index, index + 1,
                side, swing.Pivot.Price).Select(ids =>
                {
                    var result = geometry.Evaluate(ids.Select(i => bars[i]).ToArray(), side);
                    return new StopTurn(ids.Select(i => bars[i].OpenTimeUtc).ToArray(),
                        result.StructuralPrice, result.ProtectionAnchor);
                }).ToArray();
        }

        ContextualStopChoice Standard(StopArm arm, StopScale scale) => new(arm, scale.Active, scale.Reason,
            scale.Reason == "Ambiguous", scale.Swings.Any(s => s.Relation == relation && s.Lost != null),
            scale.Pending.Length > 0);

        ContextualStopChoice Context()
        {
            var latest = scales[0].Swings.TakeLast(2).ToArray();
            ContextualStopChoice End(string reason, M5StructuralPivot? p = null, bool ambiguous = false) =>
                new(StopArm.C, p, reason, ambiguous, latest.LastOrDefault()?.Lost != null ||
                    reason == "BrokenPredecessor", scales[0].Pending.Length > 0);
            if (!memory.Complete) return End("IncompleteMemory");
            if (latest.Length != 2) return End("MissingPredecessor");
            var last = latest[1];
            if (last.Pivot.ExtremeOpenUtc < anchor.Candle.OpenTimeUtc) return End("OutsideScenario");
            if (latest.Any(x => x.Pivot.SimultaneousHighAndLow || x.Relation == M5StructuralRelation.Ambiguous) ||
                turns.Any(t => t.Length != 1) || turns[0][0].Members.Intersect(turns[1][0].Members).Any())
                return End("AmbiguousMembership", ambiguous: true);
            if (latest[0].Lost <= turns[1][0].Members[0]) return End("BrokenPredecessor");
            if (sign * (turns[1][0].Body - turns[0][0].Body) <= 0) return End("NoBodyRelation");
            if (last.Lost != null) return End("BrokenTurn");
            if (!last.Protective) return End("LatestNotProtective");
            if (turns[1][0].Wick != last.Pivot.Price) throw new InvalidOperationException("Wrong wick.");
            return End(buy ? "BodyHigherLow" : "BodyLowerHigh", last.Pivot);
        }

        ContextualStopChoice Memory()
        {
            var prior = scales.Skip(1).Select(s => s.Swings.LastOrDefault(x =>
                x.Available < memory.CrossingStart && !(x.Lost < memory.CrossingStart) &&
                (x.Relation == relation || x.Relation == M5StructuralRelation.Ambiguous))).ToArray();
            ContextualStopChoice End(string reason, M5StructuralPivot? p = null, bool ambiguous = false) =>
                new(StopArm.D, p, reason, ambiguous, prior.Any(s => s?.Lost != null), false);
            if (!memory.Complete) return End("IncompleteMemory");
            if (prior[0] is not { } left || prior[1] is not { } right) return End("MissingPriorScale");
            var p = right.Pivot;
            if (prior.Any(s => s!.Pivot.SimultaneousHighAndLow || s.Relation != relation) ||
                left.Pivot.ExtremeOpenUtc != p.ExtremeOpenUtc || left.Pivot.Price != p.Price)
                return End("ScaleConflict", ambiguous: true);
            if (left.Lost != null || right.Lost != null) return End("BrokenMemory");
            if (!right.Protective) return End("LatestNotProtective");
            var bar = bars.Single(c => c.OpenTimeUtc == p.ExtremeOpenUtc);
            var body = geometry.Evaluate([bar], side).StructuralPrice;
            var touch = Wick(anchor.Candle);
            if (sign * (touch - p.Price) < 0 || sign * (body - touch) < 0) return End("NoAnchorRetest");
            if (scales[0].Reason == "Ambiguous" ||
                scales[0].Active is { } other && other.ExtremeOpenUtc != p.ExtremeOpenUtc)
                return End("ControlConflict", ambiguous: true);
            return End("RetestedMemory", p);
        }
    }
}
