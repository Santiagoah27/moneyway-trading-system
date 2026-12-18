using MoneyWay.Application.MarketData.StructuralBreaks;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum ScValidity { Valid, Invalidated, Unresolved, Unavailable }

public sealed record ScPolicyState(ScValidity State, DateTimeOffset? InvalidatedAt = null);

public sealed record ScValidityCut(DateTimeOffset At, string? Blocker, ScPolicyState A, ScPolicyState B,
    ScPolicyState C, ScPolicyState D, ScPolicyState E, decimal? Protection = null, decimal? Opposite = null,
    DateTimeOffset? PivotOpen = null, DateTimeOffset? PivotKnown = null, string? Interaction = null)
{
    public bool CanonicalAdmissionPermitted => false;
    public bool EntryAuthorized => false;
    public ScPolicyState[] Policies() => [A, B, C, D, E];
}

public static class NasdaqScInvalidation
{
    public const string Id = "EXP-NQ-CAUSAL-SC-INVALIDATION-V1";
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);
    private static readonly ScPolicyState Unknown = new(ScValidity.Unresolved);

    // A TP can be selected only at a realignment. Earlier visibility of its pivot is descriptive.
    public static StructuralTargetEvaluation DescribeTarget(CandleSeries five, Candle signal, M5FvgDirection side,
        string provenance)
    {
        var stop = new EvaluateM5StructuralStopLossCandidateUseCase().Execute(five, signal, side,
            NasdaqConditionalH1TradeSimulation.StopProfile, provenance);
        return NasdaqStructuralTakeProfitCandidate.Swings(stop, five, []);
    }

    public static ScValidityCut Evaluate(NasdaqObservedCandle anchor, NasdaqObservedCandle confirmation,
        ContextualStructuralSelection? reference, M5FvgDirection direction, IEnumerable<NasdaqObservedCandle> rows,
        DateTimeOffset at)
    {
        var trigger = confirmation.Candle;
        var start = trigger.CloseTimeUtc;
        var buy = direction == M5FvgDirection.Bullish;
        var calculator = new StructuralBodyCloseBreakCalculator();
        bool Against(Candle candle, decimal price) => calculator.Evaluate(candle, price,
            buy ? StructuralBreakDirection.Lower : StructuralBreakDirection.Upper).IsConfirmed;
        bool Visible(NasdaqObservedCandle r) => r.Candle.ProviderId == trigger.ProviderId &&
            r.Candle.Symbol == trigger.Symbol && r.Candle.Timeframe == Five &&
            r.Candle.CloseTimeUtc == r.Candle.OpenTimeUtc.AddMinutes(5) &&
            r.Candle.OpenTimeUtc.Ticks % TimeSpan.FromMinutes(5).Ticks == 0 &&
            r.AvailableAtUtc.Offset == TimeSpan.Zero && r.AvailableAtUtc >= r.Candle.CloseTimeUtc &&
            r.AvailableAtUtc <= at && !string.IsNullOrWhiteSpace(r.EvidenceId);
        ScValidityCut Missing(string reason)
        {
            var missing = new ScPolicyState(ScValidity.Unavailable);
            return new(at, reason, missing, missing, missing, missing, Unknown);
        }
        if (at.Offset != TimeSpan.Zero || !Enum.IsDefined(direction) || !Visible(anchor) || !Visible(confirmation) ||
            anchor.AvailableAtUtc > confirmation.AvailableAtUtc || anchor.Candle.CloseTimeUtc > start ||
            trigger.ProviderId.Value != "oanda-global-markets-mt5-demo" || trigger.Symbol.Value != "US100")
            return Missing("UnobservedAnchorOrTrigger");
        if (reference is null || reference.Sources.Count == 0 || reference.Side != (buy ? "High" : "Low") ||
            reference.SelectedAtUtc != anchor.Candle.OpenTimeUtc || reference.AvailableAtUtc > reference.SelectedAtUtc ||
            reference.Sources.Any(c => c.CloseTimeUtc > reference.AvailableAtUtc || c.ProviderId != trigger.ProviderId ||
                c.Symbol != trigger.Symbol || c.Timeframe != Five) ||
            (buy ? trigger.Close <= reference.Price : trigger.Close >= reference.Price))
            return Missing("InvalidStructuralBinding");

        var bars = rows.Where(r => Visible(r) && r.Candle.OpenTimeUtc >= start)
            .GroupBy(r => r.Candle.OpenTimeUtc).OrderBy(g => g.Key)
            .TakeWhile(g => g.Count() == 1).Select(g => g.Single()).ToArray();
        var protection = buy ? anchor.Candle.Low : anchor.Candle.High;
        var pivots = StrictConfirmedPivots.Find(bars.Select(r => r.Candle).ToArray(), 1, 1)
            .ToDictionary(p => p.ConfirmedAtUtc);
        DateTimeOffset? reclaim = null, lost = null, opposite = null, pivotOpen = null, known = null;
        decimal? level = null;
        string? interaction = null;
        var next = start;
        var available = confirmation.AvailableAtUtc;
        var gap = false;
        foreach (var row in bars)
        {
            var c = row.Candle;
            if (c.OpenTimeUtc != next || row.AvailableAtUtc < available ||
                row.AvailableAtUtc != c.CloseTimeUtc)
            {
                gap = true;
                break;
            }
            next = c.CloseTimeUtc;
            available = row.AvailableAtUtc;
            var extreme = buy ? c.Low : c.High;
            interaction = Against(c, reference.Price) ? "Reclaim" :
                c.Close == reference.Price ? "EqualClose" : extreme == reference.Price ? "Touch" :
                (buy ? extreme < reference.Price : extreme > reference.Price) ? "Wick" : "Favorable";
            if (interaction == "Reclaim") reclaim ??= available;
            if (Against(c, protection)) lost ??= available;
            if (level is { } prior && Against(c, prior)) opposite ??= available;

            // Right flank confirms the replacement only after the old reference was tested.
            if (opposite is null && pivots.TryGetValue(next, out var p) && (buy ? p.Low : p.High))
            {
                level = p.High && p.Low ? null : buy ? p.Extreme.Low : p.Extreme.High;
                pivotOpen = p.Extreme.OpenTimeUtc;
                known = available;
            }
        }
        gap |= next.AddMinutes(5) <= at;
        ScPolicyState Policy(DateTimeOffset? when, bool established = true) =>
            when.HasValue ? new(ScValidity.Invalidated, when) : gap ? new(ScValidity.Unavailable) :
            established ? new(ScValidity.Valid) : Unknown;
        DateTimeOffset? both = reclaim.HasValue && opposite.HasValue ? new[] { reclaim, opposite }.Max() : null;
        var contextual = new[] { lost, both }.Min();
        return new(at, gap ? "IncompleteOrLateM5" : null, Policy(reclaim), Policy(lost),
            Policy(opposite, level.HasValue), Policy(contextual), Unknown, protection, level, pivotOpen, known, interaction);
    }
}
