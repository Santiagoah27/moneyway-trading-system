using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqActiveStructuralTargetTests
{
    private static readonly MarketDataProviderId Provider = new("fixture");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly DateTimeOffset Start = new(2026, 7, 1, 13, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ContactUsesClosedBarsAtTheBoundaryAndKeepsGapsExplicit(bool buy)
    {
        Candle Bar(Timeframe frame, int start, int duration, int movement) => new(Provider, Symbol, frame,
            Start.AddMinutes(start), Start.AddMinutes(start + duration), 10,
            buy ? 10 + movement : 10, buy ? 10 : 10 - movement, 10, null);
        var m5 = new CandleSeries(Provider, Symbol, M5, [Bar(M5, 0, 5, 1), Bar(M5, 5, 5, 3)]);
        var m1 = new CandleSeries(Provider, Symbol, M1, [Bar(M1, 5, 1, 2), Bar(M1, 7, 1, 3)]);
        var target = buy ? 12 : 8;

        Assert.Equal("Untouched", NasdaqActiveStructuralTarget.ObserveContact(m5, m1, Start, Start.AddMinutes(5), target, buy));
        Assert.Equal("Reached", NasdaqActiveStructuralTarget.ObserveContact(m5, m1, Start, Start.AddMinutes(6), target, buy));
        Assert.Equal("Exceeded", NasdaqActiveStructuralTarget.ObserveContact(m5, m1, Start, Start.AddMinutes(10), target, buy));
        Assert.Equal("Unknown", NasdaqActiveStructuralTarget.ObserveContact(m5, m1, Start, Start.AddMinutes(7), buy ? 14 : 6, buy));
    }

    [Theory]
    [InlineData(true, 20)]
    [InlineData(false, 30)]
    public void SelectionPrioritizesSessionAndRetainsEqualPriceEvidence(bool buy, int expected)
    {
        NasdaqTargetEvidence Level(string id, string source, int price, string status = "Eligible") =>
            new(id, source, price, Start, Start, "fixture", "Untouched", status);
        var evidence = new[] { Level("Z", "H4", expected), Level("A", "Session", 20), Level("B", "Session", 30),
            Level("C", "H1", 25), Level("D", "Session", 25, "UntouchedRequired") };
        var result = NasdaqActiveStructuralTarget.Rank(evidence, buy);
        Assert.Equal(expected, result.Price);
        Assert.Equal(new[] { buy ? "A" : "B", "Z" }, result.Ids);
        Assert.Equal(result.Ids, NasdaqActiveStructuralTarget.Rank(evidence.Reverse().ToArray(), buy).Ids);
        Assert.Null(NasdaqActiveStructuralTarget.Rank([evidence[^1]], buy).Price);
    }
}
