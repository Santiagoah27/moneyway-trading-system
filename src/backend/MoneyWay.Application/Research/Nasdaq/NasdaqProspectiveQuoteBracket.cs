using MoneyWay.Application.MarketData.PriceLevels;

namespace MoneyWay.Application.Research.Nasdaq;

/// <summary>Applies the same inclusive bracket contacts as the OHLC simulator to an executable quote side.</summary>
public static class NasdaqProspectiveQuoteBracket
{
    public static (bool Stop, bool Target) Contacts(NasdaqResearchSimulationOutcome position, decimal low, decimal high)
    {
        var buy = position.Direction == M5FvgDirection.Bullish;
        return (
            PriceLevelTouchCalculator.Reaches(buy ? low : high, position.Stop!.Value,
                buy ? PriceLevelDirection.Lower : PriceLevelDirection.Upper),
            PriceLevelTouchCalculator.Reaches(buy ? high : low, position.Target!.Value,
                buy ? PriceLevelDirection.Upper : PriceLevelDirection.Lower));
    }

    public static NasdaqResearchSimulationOutcome ModelExit(NasdaqResearchSimulationOutcome position,
        DateTimeOffset cut, decimal executableQuotePrice, bool hitStop)
    {
        var risk = Math.Abs(position.EntryPrice!.Value - position.Stop!.Value);
        var change = executableQuotePrice - position.EntryPrice.Value;
        return position with
        {
            Status = hitStop ? NasdaqResearchTradeStatus.StopLoss : NasdaqResearchTradeStatus.TakeProfit,
            Reason = "ExecutableSideQuoteAtQualifiedContact",
            ExitEvidenceCloseUtc = cut,
            ExitPrice = executableQuotePrice,
            GrossR = (position.Direction == M5FvgDirection.Bullish ? change : -change) / risk
        };
    }
}
