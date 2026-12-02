using MoneyWay.Application.MarketData.Receipt;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqNativeResearchBar(Mt5NativeTimestamp Open, long FirstUsableReceiptSequence,
    decimal High, decimal Low);

public sealed record NasdaqNativeResearchPivot(Mt5NativeTimestamp ExtremeOpen, bool High, bool Low,
    long RightNeighborNominalCloseNativeRaw, long FirstUsableThroughReceiptSequence,
    IReadOnlyList<Mt5NativeTimestamp> Neighborhood);

public sealed record NasdaqNativeResearchFrame(string Timeframe, int PeriodSeconds, string Status,
    int EligibleBars, int ExcludedPrecision, int ContiguousNeighborhoods, IReadOnlyList<NasdaqNativeResearchPivot> Pivots);

public static class NasdaqNativeReceiptPivotResearch
{
    public const string CandidateId = "EXP-NQ-MT5-RECEIPT-PIVOTS-V1";
    public const int LeftBars = 1;
    public const int RightBars = 1;

    public static NasdaqNativeResearchFrame Evaluate(string timeframe, int periodSeconds, long cutSequence,
        IReadOnlyList<NasdaqNativeResearchBar> bars, int excludedPrecision, bool nativeOrderAmbiguous)
    {
        if (periodSeconds <= 0 || cutSequence <= 0 || bars.Any(b => b.FirstUsableReceiptSequence <= 0 ||
                b.FirstUsableReceiptSequence > cutSequence))
            throw new ArgumentException("Research inputs must belong to the explicit receipt cut.");
        var ordered = bars.OrderBy(b => b.Open.Raw).ToArray();
        if (nativeOrderAmbiguous || ordered.Select(b => b.Open.Raw).Distinct().Count() != ordered.Length)
            return new(timeframe, periodSeconds, "NativeOrderAmbiguous", ordered.Length, excludedPrecision, 0, []);

        var neighborhoods = StrictConfirmedPivots.Inspect(ordered, LeftBars, RightBars,
            (before, after) => after.Open.Raw - before.Open.Raw == periodSeconds,
            (a, b) => a.High.CompareTo(b.High), (a, b) => a.Low.CompareTo(b.Low)).ToArray();
        var pivots = neighborhoods.Where(n => n.High || n.Low).Select(n =>
        {
            var members = ordered[(n.Index - LeftBars)..(n.Index + RightBars + 1)];
            return new NasdaqNativeResearchPivot(ordered[n.Index].Open, n.High, n.Low,
                checked(members[^1].Open.Raw + periodSeconds), members.Max(b => b.FirstUsableReceiptSequence),
                Array.AsReadOnly(members.Select(b => b.Open).ToArray()));
        }).ToArray();
        return new(timeframe, periodSeconds, neighborhoods.Length == 0 ? "InsufficientContiguousCoverage" : "Evaluated",
            ordered.Length, excludedPrecision, neighborhoods.Length, Array.AsReadOnly(pivots));
    }
}
