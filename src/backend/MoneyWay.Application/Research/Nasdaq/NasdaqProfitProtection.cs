using MoneyWay.Application.MarketData.PriceLevels;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqStructuralBreakEven;

namespace MoneyWay.Application.Research.Nasdaq;

internal sealed record ProfitMark(DateTimeOffset At, string? Pivot, decimal? Price, DateTimeOffset? Confirmed,
    bool SupportsEntry, string[] Extensions);
internal sealed record ProfitLeg(decimal Volume, string Status, DateTimeOffset Through, decimal? R,
    decimal? Lower, decimal? Upper, string Reason);
internal sealed record ProfitExit(string Arm, ProfitLeg[] Legs, DateTimeOffset? Activation, string? Pivot)
{
    public decimal? GrossR => Weighted(x => x.R);
    public decimal? Lower => Weighted(x => x.Lower);
    public decimal? Upper => Weighted(x => x.Upper);
    public decimal? PartialRealized => Legs.Length == 2 && Legs[0].Status == "TakeProfit" ?
        Legs[0].Volume * Legs[0].R : null;
    public DateTimeOffset Through => Legs.Max(l => l.Through);
    public string Status => Legs.Any(x => x.Status == "Unresolved") ? "Unresolved" :
        GrossR == null ? "Incomplete" : GrossR > 0 ? "Win" : GrossR < 0 ? "Loss" : "BreakEven";

    private decimal? Weighted(Func<ProfitLeg, decimal?> result)
    {
        if (Legs.Length is < 1 or > 2 || Legs.Any(l => l.Volume <= 0) || Legs.Sum(l => l.Volume) != 1)
            throw new ArgumentException("One initial unit of risk required.");
        decimal? total = 0;
        foreach (var leg in Legs) total += leg.Volume * result(leg);
        return total;
    }
}

internal sealed record ProfitContext(DateTimeOffset Signal, string Trigger, string Side, string Liquidity,
    string H4, string? Continuation, DateTimeOffset StopConfirmed, decimal? PlannedA, decimal PlannedB,
    decimal? RewardA, decimal RewardB, decimal? Separation, string[] Barriers, string[] BetweenM5, string Selection);

internal sealed record ProfitAudit(string Key, DateTimeOffset Reservation, string[] Keys, string Realignment,
    DateTimeOffset Entry, decimal Price, decimal Stop, string StopId, decimal Risk, decimal? A, decimal B,
    ProfitContext Context, DateTimeOffset? HitA, DateTimeOffset? HitB, bool SameMinute,
    QualityExcursion OriginalPath, DateTimeOffset? FirstReturn, decimal? WorstAfterAInR,
    int NewExtremes, int OpposingBodies, ProfitMark[] Structure, DateTimeOffset? MissingM5,
    ProfitExit[] Exits)
{
    public bool BrokerExecution => false;
    public bool CanonicalAdmissionPermitted => false;
    public decimal? NetR => null;
}

internal static class NasdaqProfitProtection
{
    internal const string Id = "EXP-NQ-CONTEXTUAL-TP-STRUCTURAL-PROTECTION-V1";

    // Signal-only selector. The actual opening and the eventual excursion are not inputs.
    internal static ProfitContext Describe(QualityInventory inventory, string h4, string liquidity, bool buy)
    {
        var signal = inventory.Source;
        var a = inventory.Choices.Single(x => x.Policy == QualityPolicy.A).Selection.Price;
        var b = inventory.Choices.Single(x => x.Policy == QualityPolicy.B).Selection.Price
            ?? throw new InvalidOperationException("Missing planned extension.");
        var sign = buy ? 1 : -1;
        var risk = sign * (signal.Close - signal.Stop);
        if (risk <= 0 || signal.Protection > signal.Signal || signal.TriggerAt > signal.Signal)
            throw new InvalidDataException("Unavailable signal geometry.");
        var visible = inventory.Levels.Where(l => l.Known <= signal.Signal && l.Favorable &&
            l.Status == "Untouched" && l.FirstContact == null && sign * (l.Price - a) >= 0 &&
            sign * (b - l.Price) > 0).ToArray();
        string[] Ids(bool local) => visible.Where(l => local ? l.Frame == "M5" : l.Frame is "H1" or "Session")
            .Select(l => l.Id).Distinct().Order(StringComparer.Ordinal).ToArray();
        var barriers = Ids(false);
        return new(signal.Signal, signal.Trigger, buy ? "Buy" : "Sell", liquidity, h4, signal.Support,
            signal.Protection, a, b, sign * (a - signal.Close) / risk, sign * (b - signal.Close) / risk,
            sign * (b - a), barriers, Ids(true), barriers.Length == 0 ? "B" : "A");
    }

    internal static bool Supports(M5StructuralPivot? pivot, NasdaqResearchSimulationOutcome trade,
        DateTimeOffset contact, DateTimeOffset at) =>
        pivot != null && pivot.ConfirmedAtUtc == at && at > contact && pivot.ExtremeCloseUtc < at &&
        !pivot.SimultaneousHighAndLow && pivot.Id != trade.StopPivotId &&
        (trade.Direction == M5FvgDirection.Bullish ?
            pivot.Kind == M5StructuralPivotKind.Low && pivot.Price >= trade.EntryPrice :
            pivot.Kind == M5StructuralPivotKind.High && pivot.Price <= trade.EntryPrice);

    internal static ProfitLeg Leg(BreakEvenPath path)
    {
        var o = path.Outcome;
        var uncertain = o.Status == NasdaqResearchTradeStatus.Unresolved;
        var bound = path.Activated ? 0m : -1m;
        return new(1, o.Status.ToString(), path.ThroughUtc, o.GrossR,
            uncertain ? bound : o.GrossR, uncertain ? path.InitialRewardRisk : o.GrossR, o.Reason);
    }

    internal static ProfitExit Split(string label, ProfitLeg? first, ProfitExit remainder, decimal fraction)
    {
        if (fraction <= 0 || fraction >= 1 || remainder.Legs.Length != 1)
            throw new ArgumentException("A single position and two positive weights are required.");
        if (first == null) return remainder with { Arm = label };
        var last = remainder.Legs[0];
        return new(label, [first with { Volume = fraction }, last with { Volume = 1 - fraction }],
            remainder.Activation, remainder.Pivot);
    }

    // Once a structural confirmation is available, only subsequent minutes may touch the new stop.
    internal static ProfitLeg ProtectedSuffix(NasdaqResearchSimulationOutcome trade, DateTimeOffset effective,
        IEnumerable<Candle> bars, DateTimeOffset horizon)
    {
        var entry = trade.EntryPrice!.Value;
        var target = trade.Target!.Value;
        var sign = trade.Direction == M5FvgDirection.Bullish ? 1 : -1;
        var risk = Math.Abs(entry - trade.Stop!.Value);
        var reward = sign * (target - entry) / risk;
        var adverse = sign > 0 ? PriceLevelDirection.Lower : PriceLevelDirection.Upper;
        var favorable = sign > 0 ? PriceLevelDirection.Upper : PriceLevelDirection.Lower;
        var through = effective;
        ProfitLeg Fill(string state, decimal? r, string reason) =>
            new(1, state, through, r, r, r, reason);
        foreach (var c in bars)
        {
            if (c.OpenTimeUtc < effective) continue;
            if (c.OpenTimeUtc != through || c.CloseTimeUtc != through.AddMinutes(1) || c.CloseTimeUtc > horizon)
                break;
            through = c.CloseTimeUtc;
            if (PriceLevelTouchCalculator.Reaches(c.Open, entry, adverse))
                return Fill("StopLoss", sign * (c.Open - entry) / risk, "ProtectedStopAtOpen");
            if (PriceLevelTouchCalculator.Reaches(c.Open, target, favorable))
                return Fill("TakeProfit", reward, "TargetAtMarketableOpen");
            var stop = PriceLevelTouchCalculator.ReachesCandle(c, entry, adverse);
            var final = PriceLevelTouchCalculator.ReachesCandle(c, target, favorable);
            if (stop && final) return new(1, "Unresolved", through, null, 0, reward, "IntrabarOrderUnknown");
            if (stop) return Fill("StopLoss", 0, "ProtectedStopOnlyInMinute");
            if (final) return Fill("TakeProfit", reward, "TargetOnlyInMinute");
        }
        return Fill("Incomplete", null, "NoExitBeforeContinuousCut");
    }

    internal static ProfitAudit Evaluate(V5EconomicRow first, V5EconomicRow last, bool standalone,
        ProfitContext context, CandleSeries one, CandleSeries five, DateTimeOffset horizon)
    {
        var slot = last.Source.Slot;
        var trade = slot.Outcome!;
        var paired = first.Source.Opened;
        if (!last.Source.Opened || standalone == paired || slot.Reserved != trade.AvailableAtUtc ||
            context.Signal != slot.Reserved || last.Key == null || !slot.Keys.Contains(last.Key) ||
            context.PlannedB != trade.Target || first.Source.Day != last.Source.Day ||
            first.Source.Window != last.Source.Window || first.Source.Packet != last.Source.Packet ||
            last.Source.Horizon != horizon || first.Source.Horizon != horizon)
            throw new InvalidDataException("Unbound reservation or horizon.");
        if (paired) NasdaqIntegratedV5.RequireSameEntry(first.Source.Slot, slot);
        else if (first.Source.Slot.Reserved != slot.Reserved || !first.Source.Slot.Keys.SequenceEqual(slot.Keys))
            throw new InvalidDataException("A standalone target cannot replace a reservation.");
        var opening = Opening(trade);
        var at = opening.EntryUtc!.Value;
        var entry = opening.EntryPrice!.Value;
        var buy = trade.Direction == M5FvgDirection.Bullish;
        var sign = buy ? 1 : -1;
        var bars = one.Candles.Where(c => c.CloseTimeUtc <= horizon).ToArray();
        var rows = bars.Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc, $"M1/{c.OpenTimeUtc:O}")).ToArray();
        var a = paired ? first.Source.Slot.Outcome : null;
        var level = a == null ? new BreakEvenLevel(null, [], "Unpaired") :
            Intermediate(opening, a.Target!.Value, a.TargetReferenceIds.ToArray(),
                bars.Single(c => c.OpenTimeUtc == opening.AvailableAtUtc));
        if (paired && (context.PlannedA != a!.Target || (!level.Eligible && level.State != "CoincidentFinal")))
            throw new InvalidDataException("Unexpected intermediate target.");
        BreakEvenPath Static(BreakEvenArm arm, NasdaqResearchSimulationOutcome frozen)
        {
            var path = Run(arm, Opening(frozen), level, rows, horizon);
            if (path.Outcome != frozen) throw new InvalidDataException("Static replay mismatch.");
            return path;
        }
        var oldA = a == null ? null : Static(BreakEvenArm.A1, a);
        var oldB = Static(BreakEvenArm.A2, trade);
        var direct = Run(BreakEvenArm.C2, opening, level, rows, horizon);
        var hit = oldA?.Outcome.Status == NasdaqResearchTradeStatus.TakeProfit ? oldA.ThroughUtc : (DateTimeOffset?)null;
        var hitB = oldB.Outcome.Status == NasdaqResearchTradeStatus.TakeProfit ? oldB.ThroughUtc : (DateTimeOffset?)null;
        var b1 = new ProfitExit("B1", [Leg(direct)], direct.EffectiveFromUtc, null);
        var b2 = new ProfitExit("B2", [Leg(oldB)], null, null);
        var marks = new List<ProfitMark>();
        DateTimeOffset? missing = null, returned = null;
        decimal? worst = null, extreme = null;
        int newExtremes = 0, opposing = 0;
        var start = NasdaqOptionalContinuation.Boundary(last.Source.Day, new TimeOnly(2, 0));
        var fiveIndex = five.Candles.ToDictionary(c => c.CloseTimeUtc);
        for (var t = start.AddMinutes(5); t <= oldB.ThroughUtc; t = t.AddMinutes(5))
            if (!fiveIndex.TryGetValue(t, out var bar) || bar.OpenTimeUtc != t.AddMinutes(-5))
            {
                missing = t;
                break;
            }

        // The static path bounds a diagnostic twin. Stop looking for activation at the first
        // valid confirmation, and never use a swing published at or after an already known exit.
        foreach (var c in bars.Where(c => c.OpenTimeUtc >= at && c.CloseTimeUtc <= oldB.ThroughUtc))
        {
            var t = c.CloseTimeUtc;
            var terminal = t == oldB.Outcome.ExitEvidenceCloseUtc;
            var best = buy ? c.High : c.Low;
            var adverse = buy ? c.Low : c.High;
            if (terminal)
            {
                var fill = oldB.Outcome.ExitPrice ?? c.Open;
                best = sign * (fill - c.Open) > 0 ? fill : c.Open;
                adverse = sign * (fill - c.Open) < 0 ? fill : c.Open;
            }
            if (t == hit) extreme = best;
            if (c.OpenTimeUtc >= hit)
            {
                var excursion = sign * (adverse - entry) / oldB.InitialRisk;
                worst = Math.Min(worst ?? excursion, excursion);
                if (excursion <= 0) returned ??= t;
                if (sign * (best - extreme) > 0) { newExtremes++; extreme = best; }
                if (!terminal && sign * (c.Close - c.Open) < 0) opposing++;
            }
            if (terminal || t.Minute % 5 != 0 || t >= missing) continue;
            var snapshot = NasdaqPersistenceGeometry.Observe(five, c, trade.Direction, last.Source.Packet);
            var pivot = NasdaqActiveStructuralStop.Select(snapshot, five);
            var supports = hit is { } visible && level.Eligible && Supports(pivot, opening, visible, t);
            var extensions = snapshot.ConfirmedSwings.Where(s => s.Pivot.ConfirmedAtUtc == t &&
                !s.Pivot.SimultaneousHighAndLow && s.Relation == (buy ? M5StructuralRelation.HigherHigh :
                M5StructuralRelation.LowerLow)).Select(s => s.Pivot.Id).ToArray();
            marks.Add(new(t, pivot?.Id, pivot?.Price, pivot?.ConfirmedAtUtc, supports, extensions));
            if (supports && b2.Activation == null)
                b2 = new("B2", [ProtectedSuffix(opening, t, bars, horizon)], t, pivot!.Id);
        }

        var near = level.Eligible ? Leg(oldA!) : null;
        var plain = new ProfitExit("Static", [Leg(oldB)], null, null);
        var contextual = context.Selection == "A" && near != null ? new ProfitExit("C", [near], null, null)
            : plain with { Arm = "C" };
        ProfitExit[] exits = [b1, b2, contextual, Split("D25", near, plain, 0.25m),
            Split("D50", near, plain, 0.5m), Split("D75", near, plain, 0.75m),
            Split("D+B1", near, b1, 0.5m), Split("D+B2", near, b2, 0.5m)];
        foreach (var result in exits)
        {
            if (result.Through > horizon || result.Activation <= at ||
                result.Activation != null && (hit == null || result.Activation < hit))
                throw new InvalidDataException("Invalid management timing.");
            _ = result.GrossR;
        }
        return new(last.Key, slot.Reserved!.Value, slot.Keys, trade.RealignmentId, at, entry,
            trade.Stop!.Value, trade.StopPivotId!, oldB.InitialRisk, a?.Target, trade.Target!.Value,
            context, hit, hitB, hit != null && hit == hitB && level.Eligible,
            last.Path!, returned, worst, newExtremes, opposing, marks.ToArray(), missing, exits);
    }
}
