using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.StrategyReplay;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

internal static class NasdaqIntegratedLifecycleEvidence
{
    // Only the authorized nominal UTC+3 Development projection uses close-time availability.
    internal static NasdaqIntegratedPrefix FromDevelopment(DateOnly day, StrategyReplayContext context, string provenance)
    {
        if (context.ProviderId != NasdaqEvidenceSources.Provider || context.Symbol != NasdaqEvidenceSources.Instrument)
            throw new ArgumentException("Original US100 Development frames required.");
        var prep = NasdaqRetrospectiveScope.Preparation(day);
        var rows = new List<NasdaqObservedCandle>();
        var h4 = new List<NasdaqH4Source>();
        foreach (var name in new[] { "H4", "H1", "M5", "M1" })
        {
            if (!context.TryGetFrame(NasdaqEvidenceCoverage.Timeframes[name], out var frame) || frame is null) continue;
            foreach (var c in frame.AvailableCandles)
            {
                var raw = c.OpenTimeUtc.AddHours(3).ToUnixTimeSeconds();
                var row = new NasdaqObservedCandle(c, c.CloseTimeUtc, FormattableString.Invariant($"{name}/{raw}"));
                if (name == "H4") h4.Add(new(raw, row));
                else if (name == "H1" ? c.OpenTimeUtc >= prep.AddHours(-15) && c.CloseTimeUtc <= prep :
                    c.OpenTimeUtc >= prep.AddHours(-6)) rows.Add(row);
            }
        }
        return Create(day, context.AsOfUtc, context.Step, NasdaqIntegratedCoverage.StrictDevelopment, provenance, rows, h4);
    }

    internal static NasdaqIntegratedPrefix Create(DateOnly day, DateTimeOffset at, long sequence,
        NasdaqIntegratedCoverage coverage, string provenance, IReadOnlyList<NasdaqObservedCandle> rows,
        IReadOnlyList<NasdaqH4Source> h4, NasdaqPreparedH1Inventory? inventory = null, string? blocker = null)
    {
        var clock = coverage == NasdaqIntegratedCoverage.ConditionalReceipt ?
            H4ClockBasis.DecemberReceiptPlusTwo : H4ClockBasis.DevelopmentNominalPlusThree;
        var preparation = NasdaqH4DirectionalCompatibility.Evaluate(NasdaqRetrospectiveScope.Preparation(day),
            clock, h4, provenance, preparationWindow: true);
        var (window, episode) = NasdaqH4ReceiptCompatibility.Compare(day, at, clock, h4, provenance, null);
        return new(day, at, sequence, coverage, provenance, rows, preparation, window, episode, blocker) { Inventory = inventory };
    }
}
