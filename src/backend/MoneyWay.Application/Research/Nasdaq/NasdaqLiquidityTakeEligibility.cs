using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqLiquidityLevel(string Id, decimal Price, bool IsHigh);
public sealed record NasdaqObservedCandle(Candle Candle, DateTimeOffset AvailableAtUtc, string EvidenceId);
public sealed record NasdaqObservedM5Confirmation(string Id, M5ConfirmationKind Kind, M5FvgDirection Direction,
    DateTimeOffset ConfirmedAtUtc, DateTimeOffset AvailableAtUtc);

public enum NasdaqLiquidityPriceRelation
{
    PreWindowExceedance, OpeningAlreadyBeyond, ContinuedPenetration, NewCrossing, ReturnAndNewCrossing,
    IntraminuteOrderUnresolved
}

public enum NasdaqLiquidityOrdering
{
    CrossingBeforeM5Confirmation, M5ConfirmationBeforeCrossing, IntervalOrderUnresolved, InsufficientEvidence
}

public sealed record NasdaqLiquidityObservation(NasdaqLiquidityPriceRelation Relation, NasdaqObservedCandle Evidence);
public sealed record NasdaqLiquidityOrderComparison(NasdaqLiquidityObservation Observation,
    NasdaqObservedM5Confirmation Confirmation, NasdaqLiquidityOrdering Ordering);
public sealed record NasdaqLiquidityLevelComparison(NasdaqLiquidityLevel Level, NasdaqObservedCandle? FirstE2M5Penetration,
    IReadOnlyList<NasdaqLiquidityObservation> Observations, IReadOnlyList<NasdaqLiquidityOrderComparison> Ordering);
public sealed record NasdaqLiquidityEligibilityReport(bool CompleteWindowCoverage, bool M1M5AggregationMatches,
    IReadOnlyList<NasdaqLiquidityLevelComparison> Levels)
{
    public bool GrantsTradeEligibility => false;
}

public static class NasdaqLiquidityTakeEligibility
{
    private static readonly Timeframe Minute = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe FiveMinutes = new(5, TimeframeUnit.Minute);

    public static NasdaqLiquidityEligibilityReport Compare(MarketDataProviderId provider, MarketSymbol instrument,
        DateTimeOffset windowStart, DateTimeOffset windowEnd, DateTimeOffset asOfUtc,
        IReadOnlyList<NasdaqLiquidityLevel> levels, IEnumerable<NasdaqObservedCandle> candles,
        IEnumerable<NasdaqObservedM5Confirmation> confirmations)
    {
        if (windowStart.Offset != TimeSpan.Zero || windowEnd.Offset != TimeSpan.Zero || asOfUtc.Offset != TimeSpan.Zero ||
            windowStart >= windowEnd || (windowEnd - windowStart).Ticks % TimeSpan.FromMinutes(5).Ticks != 0 ||
            windowStart.Ticks % TimeSpan.FromMinutes(1).Ticks != 0)
            throw new ArgumentException("A UTC research window aligned to the supplied bar intervals is required.");

        var visible = candles.Where(row => row.Candle.ProviderId == provider && row.Candle.Symbol == instrument &&
            row.Candle.CloseTimeUtc <= windowEnd &&
            row.AvailableAtUtc.Offset == TimeSpan.Zero && row.Candle.CloseTimeUtc <= row.AvailableAtUtc &&
            row.AvailableAtUtc <= asOfUtc && !string.IsNullOrWhiteSpace(row.EvidenceId)).ToArray();
        var (m1, minuteConflict) = Select(visible, Minute, 1);
        var (m5, fiveConflict) = Select(visible.Where(row => row.Candle.OpenTimeUtc >= windowStart), FiveMinutes, 5);
        var through = asOfUtc < windowEnd ? asOfUtc : windowEnd;
        var windowMinutes = m1.Values.Where(row => row.Candle.OpenTimeUtc >= windowStart && row.Candle.CloseTimeUtc <= through)
            .OrderBy(row => row.Candle.OpenTimeUtc).ToArray();
        var windowFive = m5.Values.Where(row => row.Candle.OpenTimeUtc >= windowStart && row.Candle.CloseTimeUtc <= through)
            .OrderBy(row => row.Candle.OpenTimeUtc).ToArray();
        var expectedMinutes = Math.Max(0, (long)(through - windowStart).TotalMinutes);
        var complete = expectedMinutes > 0 && windowMinutes.Length == expectedMinutes && windowFive.Length == expectedMinutes / 5 &&
            windowFive.Select((row, index) => row.Candle.OpenTimeUtc == windowStart.AddMinutes(index * 5)).All(match => match) &&
            !minuteConflict && !fiveConflict;
        var matches = complete && windowFive.All(row => Aggregates(row.Candle, m1));
        var byClose = windowFive.ToDictionary(row => row.Candle.CloseTimeUtc);
        var triggers = confirmations.Where(item => item.AvailableAtUtc.Offset == TimeSpan.Zero &&
            item.AvailableAtUtc <= asOfUtc && byClose.TryGetValue(item.ConfirmedAtUtc, out var bar) &&
            bar.AvailableAtUtc <= item.AvailableAtUtc && Enum.IsDefined(item.Kind) && !string.IsNullOrWhiteSpace(item.Id))
            .Distinct().OrderBy(item => item.ConfirmedAtUtc).ThenBy(item => item.Id, StringComparer.Ordinal).ToArray();
        return new(complete, matches, levels.Select(CompareLevel).ToArray());

        NasdaqLiquidityLevelComparison CompareLevel(NasdaqLiquidityLevel level)
        {
            bool Beyond(decimal value) => level.IsHigh ? value > level.Price : value < level.Price;
            bool Opposite(decimal value) => level.IsHigh ? value < level.Price : value > level.Price;
            var observations = new List<NasdaqLiquidityObservation>();
            var before = m1.Values.Where(row => row.Candle.CloseTimeUtc <= windowStart &&
                Beyond(level.IsHigh ? row.Candle.High : row.Candle.Low)).OrderBy(row => row.Candle.OpenTimeUtc).FirstOrDefault();
            if (before is not null) observations.Add(new(NasdaqLiquidityPriceRelation.PreWindowExceedance, before));
            var seenBeyond = before is not null;
            foreach (var row in windowMinutes)
            {
                var c = row.Candle;
                if (!Beyond(level.IsHigh ? c.High : c.Low)) continue;
                var opensBeyond = Beyond(c.Open);
                var reachesOpposite = Opposite(level.IsHigh ? c.Low : c.High);
                if (c.OpenTimeUtc == windowStart && opensBeyond)
                    observations.Add(new(NasdaqLiquidityPriceRelation.OpeningAlreadyBeyond, row));
                var crossing = Opposite(c.Open) || (opensBeyond && reachesOpposite && Beyond(c.Close));
                var relation = crossing
                    ? seenBeyond || opensBeyond ? NasdaqLiquidityPriceRelation.ReturnAndNewCrossing : NasdaqLiquidityPriceRelation.NewCrossing
                    : Beyond(level.IsHigh ? c.Low : c.High) ? NasdaqLiquidityPriceRelation.ContinuedPenetration
                    : NasdaqLiquidityPriceRelation.IntraminuteOrderUnresolved;
                observations.Add(new(relation, row));
                seenBeyond = true;
            }
            var e2 = windowFive.FirstOrDefault(row => row.Candle.CloseTimeUtc < windowEnd &&
                AnalyzeLondonAsiaInteractionUseCase.ObserveSide(row.Candle, level.Price, level.IsHigh).StrictPenetration);
            var order = from observation in observations
                        where observation.Relation is NasdaqLiquidityPriceRelation.NewCrossing or
                            NasdaqLiquidityPriceRelation.ReturnAndNewCrossing or NasdaqLiquidityPriceRelation.IntraminuteOrderUnresolved
                        from trigger in triggers
                        where trigger.Direction == (level.IsHigh ? M5FvgDirection.Bearish : M5FvgDirection.Bullish)
                        select new NasdaqLiquidityOrderComparison(observation, trigger,
                            !matches ? NasdaqLiquidityOrdering.InsufficientEvidence :
                            observation.Relation == NasdaqLiquidityPriceRelation.IntraminuteOrderUnresolved ? NasdaqLiquidityOrdering.IntervalOrderUnresolved :
                            observation.Evidence.Candle.CloseTimeUtc < trigger.ConfirmedAtUtc ? NasdaqLiquidityOrdering.CrossingBeforeM5Confirmation :
                            observation.Evidence.Candle.OpenTimeUtc > trigger.ConfirmedAtUtc ? NasdaqLiquidityOrdering.M5ConfirmationBeforeCrossing :
                            NasdaqLiquidityOrdering.IntervalOrderUnresolved);
            return new(level, e2, observations.ToArray(), order.ToArray());
        }
    }

    private static (Dictionary<DateTimeOffset, NasdaqObservedCandle> Bars, bool Conflict) Select(
        IEnumerable<NasdaqObservedCandle> rows, Timeframe timeframe, int minutes)
    {
        var bars = new Dictionary<DateTimeOffset, NasdaqObservedCandle>();
        var conflict = false;
        foreach (var group in rows.Where(row => row.Candle.Timeframe == timeframe &&
                     row.Candle.CloseTimeUtc - row.Candle.OpenTimeUtc == TimeSpan.FromMinutes(minutes) &&
                     row.Candle.OpenTimeUtc.Ticks % TimeSpan.FromMinutes(1).Ticks == 0).GroupBy(row => row.Candle.OpenTimeUtc))
        {
            var first = group.OrderBy(row => row.AvailableAtUtc).ThenBy(row => row.EvidenceId, StringComparer.Ordinal).First();
            if (group.Any(row => Prices(row.Candle) != Prices(first.Candle))) conflict = true;
            else bars.Add(group.Key, first);
        }
        return (bars, conflict);
    }

    private static (decimal Open, decimal High, decimal Low, decimal Close) Prices(Candle c) => (c.Open, c.High, c.Low, c.Close);

    private static bool Aggregates(Candle bar, IReadOnlyDictionary<DateTimeOffset, NasdaqObservedCandle> minutes)
    {
        var members = Enumerable.Range(0, 5).Select(index => minutes.GetValueOrDefault(bar.OpenTimeUtc.AddMinutes(index))?.Candle).ToArray();
        return members.All(member => member is not null) &&
            Prices(bar) == (members[0]!.Open, members.Max(member => member!.High), members.Min(member => member!.Low), members[^1]!.Close);
    }
}
