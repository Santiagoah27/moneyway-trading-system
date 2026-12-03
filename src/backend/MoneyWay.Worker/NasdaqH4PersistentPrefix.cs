using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

internal static class NasdaqH4PersistentPrefix
{
    internal const string CandidateId = "EXP-NQ-H4-PERSISTENT-EPISODE-V1";

    internal static NasdaqResearchReplayRequest Extend(NasdaqResearchReplayRequest baseline, CandleSeries authorized,
        DateTimeOffset preparation)
    {
        var closed = authorized.Candles.TakeWhile(candle => candle.CloseTimeUtc <= preparation).ToArray();
        if (closed.Length == 0 || baseline.H4HistoryStartUtc is not { } frozenStart)
            return baseline;

        // A broken episode cannot roll old state into the current one. The frozen minimum
        // coverage is retained so a recent unknown gap cannot be hidden by reinitializing.
        var first = closed.Length - 1;
        while (first > 0 && closed[first - 1].CloseTimeUtc == closed[first].OpenTimeUtc)
            first--;
        var start = closed[first].OpenTimeUtc;
        if (start >= frozenStart)
            return baseline;

        var extended = new CandleSeries(authorized.ProviderId, authorized.Symbol, authorized.Timeframe, closed[first..]);
        return baseline with
        {
            H4HistoryStartUtc = start,
            OriginalSources = baseline.OriginalSources.Select(series => series.Timeframe == extended.Timeframe ? extended : series).ToArray()
        };
    }
}
