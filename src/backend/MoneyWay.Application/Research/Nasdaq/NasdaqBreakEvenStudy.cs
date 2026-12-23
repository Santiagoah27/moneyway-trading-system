using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqStructuralBreakEven;
using static MoneyWay.Application.Research.Nasdaq.BreakEvenArm;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record BreakEvenComparison(BreakEvenPath Path, BreakEvenArm Control, decimal? PairedDeltaR,
    double ExposureChange, decimal? AvoidedR, decimal? SacrificedR, string? AfterProtectedExit);

public sealed record BreakEvenStructure(DateTimeOffset At, string[] Extensions, string? ActiveStop, decimal? Price);

public sealed record BreakEvenContinuation(DateTimeOffset ContactAvailable, DateTimeOffset Through,
    int NewFavorableExtremes, int OppositeBodies, DateTimeOffset? FirstReturnToEntry,
    DateTimeOffset? FiveThrough, BreakEvenStructure[] Changes);

public sealed record BreakEvenStudy(string Key, string Trigger, string TriggerId, string Attempt,
    DateTimeOffset Reservation, string[] Keys, BreakEvenComparison[] Comparisons,
    BreakEvenContinuation? Continuation)
{
    public bool BrokerExecution => false;
    public bool CanonicalAdmissionPermitted => false;
}

public static class NasdaqBreakEvenStudy
{
    internal static (BreakEvenLevel Level, NasdaqResearchSimulationOutcome Final) Session(
        NasdaqResearchSimulationOutcome selected, QualityInventory inventory,
        IReadOnlyDictionary<string, string> categories, Candle waiting)
    {
        var buy = selected.Direction == M5FvgDirection.Bullish;
        var sign = buy ? 1 : -1;
        var levels = inventory.Levels.Where(l => l.Frame == "Session" &&
            (buy ? categories.GetValueOrDefault(l.Id) is "AH" or "LH" :
                categories.GetValueOrDefault(l.Id) is "AL" or "LL")).OrderBy(l => sign * l.Price).ToArray();
        (BreakEvenLevel, NasdaqResearchSimulationOutcome) Skip(string why) =>
            (new(null, [], why), selected);
        if (levels.Length != 2 || levels.Select(x => categories[x.Id]).Distinct().Count() != 2)
            return Skip("MissingOrConflictingSessionPair");
        var first = levels[0];
        var last = levels[1];
        if (first.Price == last.Price) return Skip("SharedFinal");
        if (levels.Any(x => x.Known > selected.AvailableAtUtc || x.Status != "Untouched" ||
            x.FirstContact != null || !x.Favorable)) return Skip("SessionPairUnavailable");
        if (selected.Target != first.Price || !selected.TargetReferenceIds.SequenceEqual(new[] { first.Id }) ||
            inventory.Source.SelectedAt < first.Known || inventory.Source.SelectedAt > selected.AvailableAtUtc)
            return Skip("SessionIdentityMismatch");
        var final = selected with { Target = last.Price, TargetReferenceIds = new[] { last.Id } };
        var level = Intermediate(final, first.Price, [first.Id], waiting);
        return (level, level.Eligible ? final : selected);
    }

    internal static BreakEvenComparison Compare(BreakEvenPath path, BreakEvenPath control)
    {
        var a = path.Outcome;
        var b = control.Outcome;
        if (a.RealignmentId != b.RealignmentId || a.AvailableAtUtc != b.AvailableAtUtc ||
            a.EntryUtc != b.EntryUtc || a.EntryPrice != b.EntryPrice || a.Direction != b.Direction ||
            a.Stop != b.Stop || a.StopPivotId != b.StopPivotId || a.Target != b.Target ||
            !a.TargetReferenceIds.SequenceEqual(b.TargetReferenceIds))
            throw new InvalidOperationException("Unpaired management decision.");
        var protectedExit = path.Activated && a.Status == NasdaqResearchTradeStatus.StopLoss;
        var delta = a.GrossR - b.GrossR;
        return new(path, control.Arm, delta, path.Minutes - control.Minutes,
            protectedExit && b.GrossR < 0 && a.GrossR >= 0 ? -b.GrossR : null,
            protectedExit && b.GrossR > 0 ? b.GrossR : null,
            protectedExit && a.ExitEvidenceCloseUtc < b.ExitEvidenceCloseUtc ? b.Status.ToString() :
            protectedExit && b.Status == NasdaqResearchTradeStatus.Incomplete ? "Censored" : null);
    }

    public static BreakEvenStudy Evaluate(QualityArm[] arms, QualityInventory inventory,
        IReadOnlyDictionary<string, string> categories, NasdaqV4Market market, DateTimeOffset horizon,
        DateTimeOffset acquisitionEnd)
    {
        var a = arms.Single(x => x.Policy == QualityPolicy.A).Slot;
        var b = arms.Single(x => x.Policy == QualityPolicy.B).Slot;
        var c = arms.Single(x => x.Policy == QualityPolicy.C).Slot;
        var s = inventory.Source;
        var frozen = b.Outcome!;
        if (frozen.EntryUtc == null || b.Reserved != s.Signal || b.Keys.Length != 1 || b.Keys[0] != s.Key ||
            s.Stop != frozen.Stop || s.StopId != frozen.StopPivotId || s.Protection > s.Signal ||
            frozen.EntryUtc >= acquisitionEnd || horizon < frozen.EntryEvidenceCloseUtc ||
            new[] { a, b, c }.Any(slot => !SameEntry(slot)))
            throw new ArgumentException("Unverified baseline position.");
        bool SameEntry(ContinuationSlot slot) => slot.Reserved == b.Reserved && slot.Keys.SequenceEqual(b.Keys) &&
            slot.Outcome is { } o && o.RealignmentId == frozen.RealignmentId && o.Direction == frozen.Direction &&
            o.EntryUtc == frozen.EntryUtc && o.EntryPrice == frozen.EntryPrice && o.Stop == frozen.Stop &&
            o.StopPivotId == frozen.StopPivotId && o.AvailableAtUtc == s.Signal;
        var rows = market.M1.Candles.Where(m => m.OpenTimeUtc >= s.Signal && m.CloseTimeUtc <= horizon)
            .Select(m => new NasdaqObservedCandle(m, m.CloseTimeUtc,
                FormattableString.Invariant($"M1/{m.OpenTimeUtc.ToUnixTimeSeconds()}"))).ToArray();
        var closed = rows.ToDictionary(r => r.Candle.OpenTimeUtc, r => r.Candle);
        var waiting = closed[s.Signal];
        foreach (var x in arms.Where(x => x.Policy is QualityPolicy.A or QualityPolicy.B or QualityPolicy.C))
        {
            var trade = x.Slot.Outcome!;
            var choice = inventory.Choices.Single(q => q.Policy == x.Policy).Selection;
            if (choice.Price != trade.Target || !choice.Ids.SequenceEqual(trade.TargetReferenceIds) ||
                choice.Ids.Any(id => !inventory.Levels.Any(l => l.Id == id && l.Known <= s.Signal &&
                    l.Favorable && l.Price == choice.Price && l.Status == "Untouched" && l.FirstContact == null)))
                throw new InvalidOperationException("Frozen target unavailable.");
        }
        var local = Intermediate(frozen, a.Outcome!.Target!.Value, a.Outcome.TargetReferenceIds.ToArray(), waiting);
        var session = Session(Opening(c.Outcome!), inventory, categories, waiting);
        var results = new List<BreakEvenComparison>();
        BreakEvenPath Static(BreakEvenArm arm, NasdaqResearchSimulationOutcome trade, BreakEvenLevel? level = null)
        {
            var expected = NasdaqResearchTradeSimulation.ResolveOutcome(Opening(trade), horizon, closed);
            var path = Run(arm, trade, level ?? new(null, [], "Static"), rows, horizon);
            if (path.Outcome != expected || arm != B0 && path.Outcome != trade)
                throw new InvalidOperationException("Static outcome drift.");
            results.Add(Compare(path, path));
            return path;
        }
        Static(A1, a.Outcome);
        var extension = Static(A2, frozen);
        Static(A3, c.Outcome!);
        var second = Static(B0, session.Final, session.Level);
        results.Add(Compare(Run(B, session.Final, session.Level, rows, horizon), second));
        foreach (var arm in new[] { C1, C2 })
            results.Add(Compare(Run(arm, frozen, local, rows, horizon), extension));
        var contact = results.Single(x => x.Path.Arm == C2).Path.Contact;
        var diagnostic = contact == null ? null : Follow(market, extension, contact, acquisitionEnd);
        return new(s.Key, s.Trigger, s.TriggerId, s.Attempt, s.Signal, b.Keys, results.ToArray(), diagnostic);
    }

    // Read only the static twin after the intermediate contact. Never feeds the management decision.
    private static BreakEvenContinuation Follow(NasdaqV4Market market, BreakEvenPath twin,
        BreakEvenContact contact, DateTimeOffset end)
    {
        var at = contact.AvailableAtUtc;
        var position = twin.Outcome;
        var buy = position.Direction == M5FvgDirection.Bullish;
        var sign = buy ? 1 : -1;
        var peak = buy ? contact.High : contact.Low;
        var peaks = 0;
        var corrections = 0;
        DateTimeOffset? returned = null;
        DateTimeOffset? fiveThrough = null;
        var changes = new List<BreakEvenStructure>();
        var previous = position.StopPivotId;
        foreach (var c in market.M1.Candles.Where(c => c.OpenTimeUtc >= at && c.CloseTimeUtc <= twin.ThroughUtc))
        {
            var terminal = c.CloseTimeUtc == position.ExitEvidenceCloseUtc;
            var best = buy ? c.High : c.Low;
            var worst = buy ? c.Low : c.High;
            if (terminal)
            {
                var fill = position.ExitPrice ?? c.Open;
                best = sign * (fill - c.Open) > 0 ? fill : c.Open;
                worst = sign * (fill - c.Open) < 0 ? fill : c.Open;
            }
            if (sign * (best - peak) > 0) { peak = best; peaks++; }
            if (!terminal && sign * (c.Close - c.Open) < 0) corrections++;
            if (sign * (worst - position.EntryPrice) <= 0) returned ??= c.CloseTimeUtc;
            if (terminal || c.CloseTimeUtc >= end || c.CloseTimeUtc.Minute % 5 != 0) continue;
            fiveThrough = c.CloseTimeUtc;
            var snapshot = NasdaqPersistenceGeometry.Observe(market.M5, c, position.Direction, market.PacketSha256);
            var extensions = snapshot.ConfirmedSwings.Where(p => p.Pivot.ConfirmedAtUtc == c.CloseTimeUtc &&
                !p.Pivot.SimultaneousHighAndLow && p.Relation == (buy ? M5StructuralRelation.HigherHigh :
                    M5StructuralRelation.LowerLow)).Select(p => p.Pivot.Id).ToArray();
            var stop = NasdaqActiveStructuralStop.Select(snapshot, market.M5);
            if (extensions.Length != 0 || previous != stop?.Id)
                changes.Add(new(c.CloseTimeUtc, extensions, stop?.Id, stop?.Price));
            previous = stop?.Id;
        }
        return new(at, twin.ThroughUtc, peaks, corrections, returned, fiveThrough, changes.ToArray());
    }
}
