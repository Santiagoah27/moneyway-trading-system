using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal static class NasdaqH4ReceiptCompatibility
{
    internal static (NasdaqH4DirectionReport Window, NasdaqH4DirectionReport Episode) Evaluate(
        DateOnly date, DateTimeOffset asOfUtc, Mt5ReceiptCutReport cut,
        IReadOnlyList<Mt5LocalReceiptLabel> labels, NasdaqH4DirectionProbe? probe, bool preparationWindow = false)
    {
        var rows = ReadRows(date, asOfUtc, cut, labels);
        return Compare(date, asOfUtc, H4ClockBasis.DecemberReceiptPlusTwo, rows, cut.PrefixManifestSha256!, probe, preparationWindow);
    }

    internal static IReadOnlyList<NasdaqH4Source> ReadRows(DateOnly date, DateTimeOffset asOfUtc,
        Mt5ReceiptCutReport cut, IReadOnlyList<Mt5LocalReceiptLabel> labels)
    {
        if (NasdaqMt5ReceiptResearch.ScopeBlockers(cut, labels, date).Count > 0 ||
            NasdaqProspectiveShadowResearch.HasProtectedHistory(cut, date) ||
            cut.CutLocalReceiptClockLabel is not { } at || at > asOfUtc ||
            cut.Timeframes.Any(t => t.Timeframe == "H4" && t.HeadRegressions > 0) ||
            string.IsNullOrWhiteSpace(cut.PrefixManifestSha256))
            throw new ArgumentException("A verified native receipt prefix and ordered clock labels are required.");
        var rows = new List<NasdaqH4Source>();
        foreach (var sample in cut.Samples.Where(s => s.Timeframe == "H4"))
        {
            var first = sample.FirstUsableHistorical;
            if (first.SourcePosition <= 0 || !first.Usable || first.Receipt.Sequence > cut.Boundary.Sequence ||
                sample.LocalReceiptClockLabel is not { } available || available > at ||
                first.Values.ExactOhlc() is not { } price) continue;
            var raw = sample.OpenTimeNative.Raw;
            var open = DateTimeOffset.FromUnixTimeSeconds(raw - NasdaqConditionalProviderClosure.OffsetSeconds);
            var candle = new Candle(NasdaqEvidenceSources.Provider, NasdaqEvidenceSources.Instrument,
                NasdaqEvidenceCoverage.Timeframes["H4"], open, open.AddHours(4), price.Open, price.High, price.Low, price.Close, null);
            rows.Add(new(raw, new(candle, available, FormattableString.Invariant(
                $"{first.Receipt.Sequence}/{first.Receipt.RecordSha256}/{first.Receipt.ProbeSha256}/H4/{raw}"))));
        }
        return rows;
    }

    internal static (NasdaqH4DirectionReport Window, NasdaqH4DirectionReport Episode) Compare(
        DateOnly date, DateTimeOffset asOfUtc, H4ClockBasis clock, IReadOnlyList<NasdaqH4Source> rows,
        string provenance, NasdaqH4DirectionProbe? probe, bool preparationWindow = false)
    {
        var window = NasdaqH4DirectionalCompatibility.Evaluate(asOfUtc, clock, rows, provenance, probe, preparationWindow);
        if (window.Blocker is not null || preparationWindow) return (window, window);
        var series = new CandleSeries(NasdaqEvidenceSources.Provider, NasdaqEvidenceSources.Instrument,
            NasdaqEvidenceCoverage.Timeframes["H4"], rows.Where(r => r.Observation.AvailableAtUtc <= asOfUtc &&
                r.Observation.Candle.CloseTimeUtc <= asOfUtc).Select(r => r.Observation.Candle).OrderBy(c => c.OpenTimeUtc));
        var baseline = new NasdaqResearchReplayRequest(NasdaqH4PersistentPrefix.CandidateId, date, asOfUtc,
            [series], window.ExpectedCloseUtc.AddHours(-40), provenance);
        var episode = NasdaqH4PersistentPrefix.Extend(baseline, series, window.ExpectedCloseUtc);
        return (window, NasdaqH4DirectionalCompatibility.EvaluateCore(asOfUtc, clock, rows, provenance, probe,
            false, episode.H4HistoryStartUtc));
    }
}
