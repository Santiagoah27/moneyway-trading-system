using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqObservableCrossingStatus
{
    NoDemonstratedCrossing,
    UnresolvedOrder,
    InsufficientCoverage,
    DemonstratedCrossing,
    ExcludedObservedPreWindowExceedance
}

public sealed record NasdaqObservableCrossingContrast(
    NasdaqLiquidityLevelComparison Evidence,
    NasdaqLiquidityObservation? FirstDemonstratedCrossing,
    int DemonstratedCrossingIntervals,
    bool UnresolvedOrderBeforeFirstDemonstratedCrossing,
    NasdaqObservableCrossingStatus RequireCrossing,
    NasdaqObservableCrossingStatus RequireCrossingAndExcludeObservedPreWindowExceedance);

public sealed record NasdaqObservableLiquidityCrossingReport(
    NasdaqLiquidityEligibilityReport BaselineEvidence,
    IReadOnlyList<NasdaqObservableCrossingContrast> Contrasts)
{
    public bool GrantsTradeEligibility => false;
}

public static class NasdaqObservableLiquidityCrossingCandidate
{
    public const string CandidateId = "EXP-NQ-OBSERVABLE-LIQUIDITY-CROSSING-V1";

    public static NasdaqObservableLiquidityCrossingReport Compare(
        MarketDataProviderId provider, MarketSymbol instrument,
        DateTimeOffset windowStart, DateTimeOffset windowEnd, DateTimeOffset asOfUtc,
        IReadOnlyList<NasdaqLiquidityLevel> levels, IEnumerable<NasdaqObservedCandle> candles,
        IEnumerable<NasdaqObservedM5Confirmation> confirmations)
    {
        var baseline = NasdaqLiquidityTakeEligibility.Compare(
            provider, instrument, windowStart, windowEnd, asOfUtc, levels, candles, confirmations);
        return new(baseline, baseline.Levels.Select(CompareLevel).ToArray());

        NasdaqObservableCrossingContrast CompareLevel(NasdaqLiquidityLevelComparison level)
        {
            var windowEvidence = level.Observations.Where(row => row.Evidence.Candle.CloseTimeUtc < windowEnd);
            var demonstrated = windowEvidence.Where(row => row.Relation is NasdaqLiquidityPriceRelation.NewCrossing
                or NasdaqLiquidityPriceRelation.ReturnAndNewCrossing).ToArray();
            var first = demonstrated.FirstOrDefault();
            var unresolved = windowEvidence.Any(row => row.Relation == NasdaqLiquidityPriceRelation.IntraminuteOrderUnresolved &&
                (first is null || row.Evidence.Candle.OpenTimeUtc < first.Evidence.Candle.OpenTimeUtc));
            var required = CrossingStatus(baseline, first, unresolved);
            var excludePrior = required == NasdaqObservableCrossingStatus.DemonstratedCrossing &&
                level.Observations.Any(row => row.Relation == NasdaqLiquidityPriceRelation.PreWindowExceedance)
                    ? NasdaqObservableCrossingStatus.ExcludedObservedPreWindowExceedance
                    : required;
            return new(level, first, demonstrated.Length, unresolved, required, excludePrior);
        }
    }

    private static NasdaqObservableCrossingStatus CrossingStatus(NasdaqLiquidityEligibilityReport baseline,
        NasdaqLiquidityObservation? first, bool unresolved)
    {
        if (!baseline.CompleteWindowCoverage || !baseline.M1M5AggregationMatches)
            return NasdaqObservableCrossingStatus.InsufficientCoverage;
        if (first is not null) return NasdaqObservableCrossingStatus.DemonstratedCrossing;
        return unresolved ? NasdaqObservableCrossingStatus.UnresolvedOrder : NasdaqObservableCrossingStatus.NoDemonstratedCrossing;
    }
}
