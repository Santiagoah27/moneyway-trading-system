using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqResearchTradeSimulation;

namespace MoneyWay.Application.Research.Nasdaq;

public enum QualityPolicy { A, B, BOnly, C, D, F }

public sealed record QualityChoice(QualityPolicy Policy, string Basis, ExitChoice Selection, string[] Intermediate);
public sealed record QualityExcursion(DateTimeOffset Through, double Minutes, decimal Mfe, decimal Mae,
    decimal MfeR, decimal MaeR, decimal MfeEnvelope, decimal MaeEnvelope, decimal? Capture, decimal? CaptureLower,
    DateTimeOffset? IntermediateAt, DateTimeOffset? TargetAt, DateTimeOffset? StopAt,
    decimal? AdvanceAfter, decimal? RetracementAfter, double? ExtraMinutes);

public sealed record QualityObservation(NasdaqEntryGeometry Planned, NasdaqEntryGeometry Effective,
    decimal AdverseDisplacement, QualityExcursion Path, string Costs, decimal? NetR = null);

public sealed record QualityPair(string Status, string Reason, NasdaqResearchSimulationOutcome? Outcome,
    decimal? DeltaR);

public static class NasdaqTargetQuality
{
    public const string Id = "EXP-NQ-STRUCTURAL-TARGET-QUALITY-ENTRY-ECONOMICS-V1";

    internal static string SessionState(ExitStudy study, NasdaqConditionalLifecycleTarget? objective)
    {
        if (objective == null || objective.References.Count == 0)
        {
            var fallback = study.Levels.Where(x => x.Frame is "H1" or "H4" && x.Favorable && x.Known <= study.At).ToArray();
            if (fallback.Length == 0) return "ReferenceAbsent";
            if (fallback.Any(x => x.Status is "CoverageGap" or "Unavailable")) return "InsufficientCoverage";
            if (fallback.Any(x => x.Status == "Ambiguous")) return "StructuralIndeterminate";
            return fallback.Any(x => x.Status == "Untouched") ? "StructuralCoordinateUnproven" : "ReferenceUnavailable";
        }
        if (objective.SelectedAtUtc > study.At) return "LateSelection";
        if (objective.References.Select(r => r.Id).Distinct().Count() != objective.References.Count)
            return "IdentityConflict";
        foreach (var r in objective.References)
        {
            if (r.AvailableAtUtc > objective.SelectedAtUtc || r.CoverageStatus != "Complete") return "InsufficientCoverage";
            var levels = study.Levels.Where(x => x.Id == r.Id && x.Frame == "Session").ToArray();
            if (levels.Length == 0) return "ReferenceAbsent";
            if (levels.Length != 1 || levels[0].Price != objective.Price || r.Price != objective.Price ||
                r.HighSide != study.Buy || levels[0].Known != r.AvailableAtUtc ||
                !(study.Buy ? r.Category is "AH" or "LH" : r.Category is "AL" or "LL")) return "IdentityConflict";
            var item = levels[0];
            if (item.Status is "Conflict" or "Ambiguous") return "IdentityConflict";
            if (item.Status is "CoverageGap" or "Unknown" or "Unavailable") return "InsufficientCoverage";
            if (item.FirstContact <= study.At || item.Status == "Consumed") return "Consumed";
            if (item.Status != "Untouched") return "StructuralIndeterminate";
            if (!item.Favorable) return "Unfavorable";
        }
        return "Session";
    }

    internal static QualityChoice Choose(QualityPolicy policy, ExitStudy study, NasdaqConditionalLifecycleTarget? objective)
    {
        var code = policy switch
        {
            QualityPolicy.A => 'B',
            QualityPolicy.B or QualityPolicy.BOnly => 'C',
            QualityPolicy.C or QualityPolicy.D => 'E',
            QualityPolicy.F => 'F',
            _ => throw new ArgumentOutOfRangeException(nameof(policy))
        };
        var chosen = NasdaqStructuralExit.Choose(code, study.Levels, study.At, study.Signal, study.Buy, study.Stop, objective);
        var selected = study.Levels.Where(x => chosen.Ids.Contains(x.Id)).ToArray();
        var basis = policy switch
        {
            QualityPolicy.A => "Nearest",
            QualityPolicy.F => "SymmetricSignalRisk",
            QualityPolicy.C or QualityPolicy.D => SessionState(study, objective),
            _ when selected.Any(x => x.Extension) => "Extension",
            QualityPolicy.BOnly => "ExtensionAbsent",
            _ => "NearestFallback"
        };
        if (basis == "ExtensionAbsent" || policy is QualityPolicy.C or QualityPolicy.D && basis != "Session")
            chosen = new(code, null, [], basis, null);
        var middle = study.Levels.Where(l => l.Frame == "M5" && l.Known <= study.At && l.FirstContact == null &&
            l.Favorable && l.Status == "Untouched" && (study.Buy ? l.Price > study.Signal && l.Price < chosen.Price :
                l.Price < study.Signal && l.Price > chosen.Price)).Select(l => l.Id).Order(StringComparer.Ordinal).ToArray();
        return new(policy, basis, chosen, middle);
    }

    // Exit-only comparison. Never replace a frozen entry by the first opening of the alternative lane.
    internal static QualityPair Pair(NasdaqResearchSimulationOutcome control, QualityChoice choice,
        DateTimeOffset end, DateTimeOffset horizon, IReadOnlyDictionary<DateTimeOffset, Candle> minutes)
    {
        var target = choice.Selection;
        if (control.EntryUtc == null || control.Stop == null || control.EntryPrice == null)
            throw new ArgumentException("Frozen position required.");
        if (target.Geometry == null)
            return new(target.State switch
            {
                "IdentityConflict" or "StructuralIndeterminate" => "AlternativeTargetAmbiguous",
                "Consumed" => "AlternativeTargetConsumed",
                "InsufficientCoverage" => "InsufficientCoverage",
                _ => "AlternativeTargetUnavailable"
            }, target.State, null, null);
        if (target.Geometry.Stop != control.Stop || target.Geometry.Direction != control.Direction ||
            target.Price != target.Geometry.Target || target.Ids.Length == 0)
            throw new ArgumentException("Unbound target geometry.");
        var setup = new NasdaqResearchSimulationOutcome(control.RealignmentId, control.AvailableAtUtc, control.Direction,
            control.SupportingPathCount, control.Stop, target.Price, NasdaqResearchTradeStatus.Rejected, "GeometryPrepared")
        {
            StopPivotId = control.StopPivotId, TargetReferenceIds = target.Ids
        };
        var approved = EvaluateEntry(setup, end, horizon, minutes, false);
        if (approved.EntryUtc == null)
            return new(approved.Reason == "TargetTouchedBeforeModeledEntry" ? "AlternativeTargetConsumed" :
                approved.Status == NasdaqResearchTradeStatus.Incomplete ? "InsufficientCoverage" : "OtherMaterialBlocker",
                approved.Reason, null, null);
        if (approved.EntryUtc != control.EntryUtc || approved.EntryPrice != control.EntryPrice ||
            approved.EntryEvidenceCloseUtc != control.EntryEvidenceCloseUtc)
            throw new InvalidOperationException("Paired opening drift.");
        var result = ResolveOutcome(approved, horizon, minutes);
        return new("Comparable", result.Reason, result, result.GrossR - control.GrossR);
    }

    // Guaranteed excursion includes completed pre-exit bars, then only the terminal open and known fill.
    // The terminal envelope may include post-exit movement. Measure no intrabar chronology from it.
    internal static QualityExcursion Excursion(NasdaqResearchSimulationOutcome trade, decimal? intermediate,
        DateTimeOffset horizon, IReadOnlyDictionary<DateTimeOffset, Candle> minutes)
    {
        var open = trade.EntryUtc!.Value;
        var entry = trade.EntryPrice!.Value;
        var sign = trade.Direction == M5FvgDirection.Bullish ? 1 : -1;
        var risk = sign * (entry - trade.Stop!.Value);
        if (risk <= 0 || trade.ExitEvidenceCloseUtc > horizon) throw new ArgumentException("Invalid exposure.");
        var boundary = trade.ExitEvidenceCloseUtc ?? horizon;
        var through = open;
        decimal mfe = 0, mae = 0, upper = 0, lower = 0;
        DateTimeOffset? middle = null, target = null, stop = null;
        decimal? advance = null, retreat = null;
        for (var t = open; t.AddMinutes(1) <= boundary; t = t.AddMinutes(1))
        {
            if (!minutes.TryGetValue(t, out var c) || c.OpenTimeUtc != t || c.CloseTimeUtc != t.AddMinutes(1)) break;
            through = c.CloseTimeUtc;
            var best = sign == 1 ? c.High : c.Low;
            var worst = sign == 1 ? c.Low : c.High;
            upper = Math.Max(upper, sign * (best - entry));
            lower = Math.Max(lower, sign * (entry - worst));
            if (trade.ExitEvidenceCloseUtc == through)
            {
                var fill = trade.ExitPrice ?? c.Open;
                best = sign * (fill - c.Open) > 0 ? fill : c.Open;
                worst = sign * (fill - c.Open) < 0 ? fill : c.Open;
                if (trade.Status == NasdaqResearchTradeStatus.TakeProfit) target = through;
                if (trade.Status == NasdaqResearchTradeStatus.StopLoss) stop = through;
            }
            mfe = Math.Max(mfe, sign * (best - entry));
            mae = Math.Max(mae, sign * (entry - worst));
            if (intermediate is not { } level || sign * (level - entry) <= 0 ||
                sign * (trade.Target!.Value - level) < 0) continue;
            if (middle != null)
            {
                advance = Math.Max(advance ?? 0, sign * (best - level));
                retreat = Math.Max(retreat ?? 0, sign * (level - worst));
            }
            if (sign * (best - level) >= 0) middle ??= through;
        }
        decimal? gain = trade.GrossR > 0 ? trade.GrossR * risk : null;
        return new(through, (through - open).TotalMinutes, mfe, mae, mfe / risk, mae / risk, upper, lower,
            mfe > 0 ? gain / mfe : null, upper > 0 ? gain / upper : null,
            middle, target, stop, advance, retreat, (through - middle)?.TotalMinutes);
    }

    internal static QualityObservation Observe(NasdaqResearchSimulationOutcome position, NasdaqEntryGeometry planned,
        decimal? intermediate, DateTimeOffset horizon, IReadOnlyDictionary<DateTimeOffset, Candle> minutes)
    {
        var actual = NasdaqIntegratedEntry.Measure(position.Direction, position.EntryPrice!.Value,
            position.Stop!.Value, position.Target!.Value) ?? throw new InvalidOperationException("Invalid opening.");
        if (actual.Stop != planned.Stop || actual.Target != planned.Target || actual.Direction != planned.Direction)
            throw new InvalidOperationException("Bracket drift.");
        var costs = NasdaqDemoExecutionCosts.Evaluate(position, horizon, null);
        if (costs.NetProfit != null) throw new InvalidOperationException("Unqualified costs.");
        return new(planned, actual, actual.RiskPoints - planned.RiskPoints,
            Excursion(position, intermediate, horizon, minutes), costs.Status);
    }
}
