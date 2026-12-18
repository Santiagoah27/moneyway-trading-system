using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record ObjectiveLevel(ContextualLiquidityReference Reference, string Status, bool Favorable,
    NasdaqObservedCandle? Contact, string? FirstGap = null);
public sealed record ObjectiveChoice(string Status, NasdaqConditionalLifecycleTarget? Selected = null)
{
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
}

public static class NasdaqSessionObjective
{
    public const string Id = "EXP-NQ-SESSION-OBJECTIVE-V1";
    private static readonly Timeframe Minute = new(1, TimeframeUnit.Minute);

    public static ObjectiveLevel[] Inventory(DateOnly day, DateTimeOffset at, decimal close, bool buy,
        IEnumerable<ContextualLiquidityReference> sessions, IEnumerable<NasdaqObservedCandle> input, string packet)
    {
        if (at.Offset != TimeSpan.Zero || at.Ticks % TimeSpan.TicksPerMinute != 0)
            throw new ArgumentException("UTC minute cutoff required.");
        var rows = input.Where(r => r.AvailableAtUtc <= at && r.Candle.CloseTimeUtc <= r.AvailableAtUtc &&
            r.AvailableAtUtc.Offset == TimeSpan.Zero && r.Candle.ProviderId.Value == "oanda-global-markets-mt5-demo" &&
            r.Candle.Symbol.Value == "US100" && !string.IsNullOrWhiteSpace(r.EvidenceId)).ToArray();
        var minutes = rows.Where(r => r.Candle.Timeframe == Minute).ToLookup(r => r.Candle.OpenTimeUtc);
        var result = new List<ObjectiveLevel>();
        void Add(ContextualLiquidityReference r, DateTimeOffset from, string? reason = null)
        {
            var favorable = r.HighSide == buy && (buy ? r.Price > close : r.Price < close);
            if (r.OperatingDate != day || r.Provider != "oanda-global-markets-mt5-demo" || r.Instrument != "US100" ||
                r.CoverageStatus != "Complete" || r.SourceCandles.Count == 0 ||
                r.SourceCandles.Any(c => c.CloseTimeUtc > r.AvailableAtUtc) || from > at)
                reason ??= "Unavailable";
            if (reason != null)
            {
                result.Add(new(r, reason, favorable, null));
                return;
            }
            for (var t = from; t < at; t = t.AddMinutes(1))
            {
                var slot = minutes[t].ToArray();
                if (slot.Length != 1 || slot[0].AvailableAtUtc != t.AddMinutes(1) ||
                    slot[0].Candle.CloseTimeUtc != slot[0].AvailableAtUtc)
                {
                    result.Add(new(r, slot.Length > 1 ? "Ambiguous" : "CoverageGap", favorable, null, t.ToString("O")));
                    return;
                }
                var bar = slot[0].Candle;
                if (r.HighSide ? bar.High >= r.Price : bar.Low <= r.Price)
                {
                    result.Add(new(r, "Consumed", favorable, slot[0]));
                    return;
                }
            }
            result.Add(new(r, "Intact", favorable, null));
        }

        foreach (var g in sessions.Where(r => r.AvailableAtUtc <= at).GroupBy(r => r.Id).OrderBy(g => g.Key, StringComparer.Ordinal))
            foreach (var r in g) Add(r, r.ObservationFromUtc, g.Count() > 1 ? "Conflict" : null);
        foreach (var hours in new[] { 1, 4 })
        {
            var frame = new Timeframe(hours, TimeframeUnit.Hour);
            var bars = rows.Where(r => r.Candle.Timeframe == frame).OrderBy(r => r.Candle.OpenTimeUtc).ToArray();
            var candles = bars.Select(r => r.Candle).ToArray();
            var lookup = bars.ToLookup(r => r.Candle.OpenTimeUtc);
            void Pivot(Candle extreme, bool high, Candle[] sources, string? reason)
            {
                var known = sources[^1].CloseTimeUtc;
                var price = high ? Math.Max(extreme.Open, extreme.Close) : Math.Min(extreme.Open, extreme.Close);
                var category = $"H{hours}{(high ? "H" : "L")}";
                if (sources.Any(c => lookup[c.OpenTimeUtc].Count() != 1 ||
                    lookup[c.OpenTimeUtc].First().AvailableAtUtc != c.CloseTimeUtc ||
                    c.OpenTimeUtc.AddHours(hours) != c.CloseTimeUtc)) reason = "Unavailable";
                Add(new(FormattableString.Invariant($"{Id}/{packet}/{category}/{extreme.OpenTimeUtc:O}"), category,
                    price, high, day, extreme.ProviderId.Value, extreme.Symbol.Value, $"H{hours}", sources,
                    extreme.CloseTimeUtc, known, reason ?? "Complete", packet), extreme.CloseTimeUtc, reason);
            }
            foreach (var p in StrictConfirmedPivots.Find(candles, 1, 1))
            {
                var i = Array.IndexOf(candles, p.Extreme);
                var reason = p.High && p.Low ? "Ambiguous" : null;
                if (p.High) Pivot(p.Extreme, true, candles[(i - 1)..(i + 2)], reason);
                if (p.Low) Pivot(p.Extreme, false, candles[(i - 1)..(i + 2)], reason);
            }
            if (candles.Length >= 2 && candles[^2].CloseTimeUtc == candles[^1].OpenTimeUtc)
            {
                if (candles[^1].High > candles[^2].High) Pivot(candles[^1], true, candles[^2..], "Pending");
                if (candles[^1].Low < candles[^2].Low) Pivot(candles[^1], false, candles[^2..], "Pending");
            }
        }
        return result.ToArray();
    }

    public static ObjectiveChoice Select(char arm, ObjectiveLevel[] levels, decimal close, DateTimeOffset at,
        DateTimeOffset opening)
    {
        if (arm is not ('B' or 'C' or 'D')) throw new ArgumentOutOfRangeException(nameof(arm));
        var sessions = levels.Where(x => x.Reference.Category is "AH" or "LH" or "AL" or "LL").ToArray();
        if (sessions.Length != 4 || sessions.Select(x => x.Reference.Category).Distinct().Count() != 4 ||
            sessions.Any(x => x.Status is not ("Intact" or "Consumed") || x.Reference.AvailableAtUtc > at))
            return new("UnknownSessionHistory");
        var ordered = sessions.Where(x => x.Favorable).OrderBy(x => Math.Abs(x.Reference.Price - close)).ToArray();
        var first = ordered.FirstOrDefault();
        if (first != null && ordered.Any(x => x.Reference.Price == first.Reference.Price &&
            x.Contact?.AvailableAtUtc > opening)) return new("OperationalContact");
        var candidates = ordered.Where(x => x.Status == "Intact").ToArray();
        var pool = arm switch
        {
            'B' => candidates,
            'C' when first?.Status == "Intact" => candidates,
            'D' when candidates.Length > 0 => candidates,
            _ => levels.Except(sessions).Where(x => x.Status == "Intact" && x.Favorable &&
                x.Reference.AvailableAtUtc <= at).OrderBy(x => Math.Abs(x.Reference.Price - close)).ToArray()
        };
        if (pool.Length == 0) return new("NoEligibleLevel");
        var price = pool[0].Reference.Price;
        var ties = pool.Where(x => x.Reference.Price == price).Select(x => x.Reference)
            .OrderBy(r => r.Id, StringComparer.Ordinal).ToArray();
        if (levels.Any(x => x.Reference.Price == price && x.Reference.HighSide == ties[0].HighSide &&
            x.Status == "Consumed" && sessions.Contains(x))) return new("ConsumedSharedLevel");
        return new("Tracking", new(price, ties, at));
    }
}
