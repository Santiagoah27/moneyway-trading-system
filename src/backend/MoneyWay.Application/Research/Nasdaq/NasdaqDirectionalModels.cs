using MoneyWay.Domain.MarketData;
using Side = MoneyWay.Application.Research.Nasdaq.H4ResearchDirection;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record DirectionalState(Side? Direction, string Reason, bool Missing = false,
    DateTimeOffset? Established = null, decimal? Protection = null, string? Expansion = null,
    IReadOnlyList<string>? Evidence = null)
{
    public string Relative(Side side) => Missing ? "Unavailable" : Direction == null ? "Indeterminate" :
        Direction == side ? "Supported" : "Contradicted";
}

public sealed record DirectionalEvent(Side Side, decimal Level, DateTimeOffset CrossingAvailable,
    DateTimeOffset? Confirmation, bool Unique, DateTimeOffset? Invalidated, DateTimeOffset? Entry);

public static class NasdaqDirectionalModels
{
    public const string Id = "EXP-NQ-DIRECTIONAL-MODELS-V1";
    public static bool CanonicalAdmissionPermitted => false;
    public static bool GrantsStrategicProgression => false;

    public static bool Passes(string classification, DateTimeOffset at, DirectionalEvent e) =>
        (classification is "Supported" or "Bypass") && !(e.Invalidated <= at) && !(e.Entry <= at);

    private static bool Visible(NasdaqObservedCandle row, DateTimeOffset at) =>
        row.Candle.ProviderId.Value == "oanda-global-markets-mt5-demo" && row.Candle.Symbol.Value == "US100" &&
        row.AvailableAtUtc.Offset == TimeSpan.Zero && row.Candle.CloseTimeUtc <= row.AvailableAtUtc &&
        row.AvailableAtUtc <= at && !string.IsNullOrWhiteSpace(row.EvidenceId);

    public static DirectionalState Rejection(DirectionalEvent e, DateTimeOffset at, IEnumerable<NasdaqObservedCandle> rows)
    {
        if (e.CrossingAvailable > at || e.Confirmation is not { } close || close > at || !e.Unique ||
            e.CrossingAvailable >= close) return new(null, "NoUniqueSubsequentTrigger");
        var bars = rows.Where(r => Visible(r, at) && r.Candle.Timeframe == new Timeframe(5, TimeframeUnit.Minute)
            && r.Candle.CloseTimeUtc == close && r.Candle.OpenTimeUtc == close.AddMinutes(-5) &&
            r.AvailableAtUtc <= close).ToArray();
        if (bars.Length != 1) return new(null, "MissingTriggerClose", true);
        var price = bars[0].Candle.Close;
        var inside = e.Side == Side.Buy ? price > e.Level : price < e.Level;
        return new(inside ? e.Side : null, inside ? "SharedTriggerRejection" : "NoReturn", false,
            inside ? close : null, Evidence: [bars[0].EvidenceId]);
    }

    public static DirectionalState Adaptive(DirectionalState higher, DirectionalState hour,
        DirectionalState quarter, DirectionalState rejection)
    {
        if (hour.Missing || quarter.Missing) return new(null, "MissingIntraday", true);
        if (hour.Direction is not { } side || quarter.Direction == null) return new(null, "IncompleteStructure");
        if (quarter.Direction != side) return new(null, "IntradayConflict");
        if (higher.Direction == null) return new(side, "LimitedHigherContext");
        if (higher.Direction == side) return new(side, "Continuation");
        return rejection.Direction == side ? new(side, "PossibleReversalSharedTrigger") :
            new(null, "HigherConflict", rejection.Missing);
    }

    public static DirectionalState Structure(int minutes, DateTimeOffset start, DateTimeOffset at,
        IEnumerable<NasdaqObservedCandle> source)
    {
        if (minutes is not (15 or 60 or 240) || start.Offset != TimeSpan.Zero || at.Offset != TimeSpan.Zero ||
            start > at || start.Ticks % TimeSpan.TicksPerMinute != 0 || start.AddHours(3).ToUnixTimeSeconds() % (minutes * 60) != 0)
            throw new ArgumentException("Expected a native UTC+3 Development grid.");
        var width = TimeSpan.FromMinutes(minutes);
        var count = (int)((at - start).Ticks / width.Ticks);
        if (count < (minutes == 240 ? 10 : 5)) return new(null, "Warmup", true);
        var step = minutes == 15 ? 5 : minutes;
        var timeframe = step == 5 ? new Timeframe(5, TimeframeUnit.Minute) : new Timeframe(step / 60, TimeframeUnit.Hour);
        var end = start.AddMinutes(count * minutes);
        var rows = source.Where(r => Visible(r, at) && r.Candle.Timeframe == timeframe &&
            r.Candle.OpenTimeUtc >= start && r.Candle.CloseTimeUtc <= end).OrderBy(r => r.Candle.OpenTimeUtc).ToArray();
        if (rows.Length != count * (minutes / step) || rows.Where((r, i) =>
                r.Candle.OpenTimeUtc != start.AddMinutes(i * step) ||
                r.Candle.CloseTimeUtc != start.AddMinutes((i + 1) * step)).Any())
            return new(null, "MissingOrDuplicateSlot", true);
        var bars = rows.Chunk(minutes / step).Select(group =>
        {
            if (group.Length == 1) return group[0];
            var first = group[0].Candle;
            var last = group[^1].Candle;
            return new NasdaqObservedCandle(new Candle(first.ProviderId, first.Symbol,
                new Timeframe(15, TimeframeUnit.Minute), first.OpenTimeUtc, last.CloseTimeUtc, first.Open,
                group.Max(r => r.Candle.High), group.Min(r => r.Candle.Low), last.Close, null),
                group.Max(r => r.AvailableAtUtc), string.Join("+", group.Select(r => r.EvidenceId)));
        }).ToArray();
        return Fold(bars);
    }

    private static DirectionalState Fold(NasdaqObservedCandle[] bars)
    {
        var pivots = StrictConfirmedPivots.Find(bars.Select(r => r.Candle).ToArray(), 1, 1)
            .ToDictionary(p => p.ConfirmedAtUtc);
        var highs = new List<Candle>();
        var lows = new List<Candle>();
        var evidence = new List<string>();
        var state = new DirectionalState(null, "AwaitingPairs");
        var known = bars[0].AvailableAtUtc;
        decimal? broken = null;
        Side? expansion = null;
        string? diagnostic = null;
        for (var i = 0; i < bars.Length; i++)
        {
            var row = bars[i];
            var c = row.Candle;
            if (row.AvailableAtUtc > known) known = row.AvailableAtUtc;
            if (state.Direction == Side.Buy && c.Close < state.Protection ||
                state.Direction == Side.Sell && c.Close > state.Protection)
            {
                evidence.Add($"Invalidated/{row.EvidenceId}");
                state = new(null, "ProtectionBroken");
            }
            if (expansion == Side.Buy && c.Close < broken || expansion == Side.Sell && c.Close > broken)
            {
                diagnostic = $"Return/{row.EvidenceId}";
                expansion = null;
            }
            if (highs.Count > 0 && c.Close > highs[^1].High || lows.Count > 0 && c.Close < lows[^1].Low)
            {
                expansion = highs.Count > 0 && c.Close > highs[^1].High ? Side.Buy : Side.Sell;
                broken = expansion == Side.Buy ? highs[^1].High : lows[^1].Low;
                diagnostic = $"Break/{expansion}/{row.EvidenceId}";
            }
            if (!pivots.TryGetValue(c.CloseTimeUtc, out var p)) continue;
            if (p.High) highs.Add(p.Extreme);
            if (p.Low) lows.Add(p.Extreme);
            evidence.Add($"{(p.High && p.Low ? "Dual" : p.High ? "H" : "L")}/{bars[i - 1].EvidenceId}/{known:O}");
            if (p.High && p.Low) state = new(null, "Ambiguous");
            if (highs.Count < 2 || lows.Count < 2) continue;
            var h = highs[^1].High.CompareTo(highs[^2].High);
            var l = lows[^1].Low.CompareTo(lows[^2].Low);
            if (h == 0 || l == 0 || highs.TakeLast(2).Intersect(lows.TakeLast(2)).Any())
                state = new(null, "Ambiguous");
            else if (h != l)
                state = state with { Reason = state.Direction == null ? "Mixed" : "ProtectedCorrection" };
            else if (h > 0 && c.Close >= lows[^1].Low || h < 0 && c.Close <= highs[^1].High)
                state = new(h > 0 ? Side.Buy : Side.Sell, "ConfirmedPairs", false, known,
                    h > 0 ? lows[^1].Low : highs[^1].High);
            else state = new(null, "ProtectionBroken");
        }
        return state with { Expansion = diagnostic, Evidence = evidence };
    }
}
