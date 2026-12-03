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
            !visible.Any(bar => bar.OpenTimeUtc >= swing.Pivot.ConfirmedAtUtc &&
                (buy ? bar.Close < swing.Pivot.Price : bar.Close > swing.Pivot.Price)));
        var latest = EvaluateM5StructuralStopLossCandidateUseCase.Latest(survivors, relation);
        if (latest.Count != 1 || latest[0].Relation != relation)
            return null;

        var pivot = latest[0].Pivot;
        return (buy ? pivot.Price < observation.CloseReference.Price : pivot.Price > observation.CloseReference.Price)
            ? pivot : null;
    }
}
