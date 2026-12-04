using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public static class NasdaqActiveStructuralStop
{
    public const string CandidateId = "EXP-NQ-M5-ACTIVE-STRUCTURAL-STOP-V1";

    internal static M5StructuralPivot? Select(M5StructuralStopObservation observation, CandleSeries m5)
    {
        var signal = observation.CloseReference.Candle;
        if (m5.Timeframe != new Timeframe(5, TimeframeUnit.Minute) ||
            m5.ProviderId != signal.ProviderId || m5.Symbol != signal.Symbol)
            throw new ArgumentException("Active stop evidence must match the original M5 research series.", nameof(m5));

        var buy = observation.Direction == M5FvgDirection.Bullish;
        var kind = buy ? M5StructuralPivotKind.Low : M5StructuralPivotKind.High;
        var relation = buy ? M5StructuralRelation.HigherLow : M5StructuralRelation.LowerHigh;
        var visible = m5.Candles.TakeWhile(bar => bar.CloseTimeUtc <= observation.AsOfUtc).ToArray();
        var survivors = observation.ConfirmedSwings.Where(swing =>
            swing.Pivot.Kind == kind && swing.Pivot.ConfirmedAtUtc <= observation.AsOfUtc &&
            FirstAdverseClose(visible, swing.Pivot, buy) is null);
        var latest = EvaluateM5StructuralStopLossCandidateUseCase.Latest(survivors, relation);
        if (latest.Count != 1 || latest[0].Relation != relation)
            return null;

        var pivot = latest[0].Pivot;
        return (buy ? pivot.Price < observation.CloseReference.Price : pivot.Price > observation.CloseReference.Price)
            ? pivot : null;
    }

    internal static Candle? FirstAdverseClose(IEnumerable<Candle> closed, M5StructuralPivot pivot, bool buy) =>
        closed.FirstOrDefault(bar => bar.OpenTimeUtc >= pivot.ConfirmedAtUtc &&
            (buy ? bar.Close < pivot.Price : bar.Close > pivot.Price));
}
