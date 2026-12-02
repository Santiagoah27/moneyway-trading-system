using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

internal static class StrictConfirmedPivots
{
    internal static IEnumerable<(Candle Extreme, DateTimeOffset ConfirmedAtUtc, bool High, bool Low)> Find(
        IReadOnlyList<Candle> candles, int leftBars, int rightBars) =>
        Inspect(candles, leftBars, rightBars, (a, b) => a.CloseTimeUtc == b.OpenTimeUtc,
            (a, b) => a.High.CompareTo(b.High), (a, b) => a.Low.CompareTo(b.Low))
            .Where(point => point.High || point.Low)
            .Select(point => (candles[point.Index], candles[point.Index + rightBars].CloseTimeUtc, point.High, point.Low));

    internal static IEnumerable<(int Index, bool High, bool Low)> Inspect<T>(
        IReadOnlyList<T> bars, int leftBars, int rightBars, Func<T, T, bool> adjacent,
        Comparison<T> compareHigh, Comparison<T> compareLow)
    {
        for (var index = leftBars; index < bars.Count - rightBars; index++)
        {
            var left = index - leftBars;
            var right = index + rightBars;
            var extreme = bars[index];
            var high = true;
            var low = true;
            var contiguous = true;
            for (var neighbor = left; neighbor <= right; neighbor++)
            {
                if (neighbor < right && !adjacent(bars[neighbor], bars[neighbor + 1]))
                {
                    contiguous = false;
                    break;
                }
                if (neighbor == index) continue;
                high &= compareHigh(extreme, bars[neighbor]) > 0;
                low &= compareLow(extreme, bars[neighbor]) < 0;
            }
            if (contiguous) yield return (index, high, low);
        }
    }
}
