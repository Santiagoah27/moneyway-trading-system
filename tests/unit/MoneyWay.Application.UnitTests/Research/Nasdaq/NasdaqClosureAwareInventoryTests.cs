using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.Liquidity;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqClosureAwareInventoryTests
{
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly Timeframe H1 = new(1, TimeframeUnit.Hour), M5 = new(5, TimeframeUnit.Minute), M1 = new(1, TimeframeUnit.Minute);
    private static readonly DateOnly Day = new(2026, 12, 8);
    private static readonly DateTimeOffset Prep = new(2026, 12, 8, 13, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Asia = Prep.AddHours(-15), London = Prep.AddHours(-6), Effective = Prep.AddSeconds(5);

    [Fact]
    public void FullScheduleMatchesExistingInventoryAndLeavesControlUnchanged()
    {
        var hours = Hours(0);
        var baseline = new NasdaqSessionLiquidityCalculator().CalculateExplicitSessions(hours, Day, Effective);
        var prepared = NasdaqClosureAwareInventory.Evaluate(hours, Day, Effective, [new(Asia, Prep)], new HashSet<DateTimeOffset>());
        Assert.Equal(baseline.Select(Core), prepared.Sessions.Select(Core));
        Assert.All(prepared.Slots, slot => Assert.Equal("FullyQuoted", slot.Coverage));
        Assert.All(baseline, reference => Assert.Null(reference.ResearchCoveragePolicy));
        static (decimal?, decimal?, int, int, int) Core(NasdaqSessionReference reference) =>
            (reference.High, reference.Low, reference.ExpectedCount, reference.HighCandles.Count, reference.LowCandles.Count);
    }

    [Fact]
    public void DecemberSevenIllustrationSharesExactEightAsiaAndSixLondonCandlesWithLiquidityAndTargets()
    {
        var hours = Hours(1);
        var m5 = new CandleSeries(Provider, Symbol, M5, Enumerable.Range(0, 82).Select(i => Bar(M5, London.AddMinutes(i * 5), 5, 101)));
        var at = Prep.AddMinutes(50);
        var prepared = NasdaqClosureAwareInventory.Evaluate(hours, Day, Effective,
            [new(Asia.AddHours(1).AddMinutes(1), Prep)], new HashSet<DateTimeOffset>());
        var tracking = new TrackContextualLiquidityUseCase().Execute(hours, m5, Day, London, at,
            M5ResearchDataOrigin.Synthetic, "closure fixture", preparedInventory: prepared);
        var target = NasdaqStructuralTakeProfitCandidate.Sessions(new(Bar(M1, at.AddMinutes(-1), 1, 102)),
            M5FvgDirection.Bullish, m5, prepared.Sessions, "closure fixture", []);
        Assert.Equal(new[] { 8, 6 }, prepared.Sessions.Select(session => session.SourceCandles.Count));
        Assert.Equal("ConfirmedClosed", prepared.Slots[0].Coverage);
        Assert.Equal("PartiallyQuoted", prepared.Slots[1].Coverage);
        Assert.Same(prepared.Sessions[0], tracking.LondonHistoricalContext.Asia);
        foreach (var (category, session) in new[] { ("AH", "Asia"), ("LH", "London") })
        {
            var liquidity = tracking.References.Single(row => row.Reference.Category == category).Reference;
            var tp = target.Candidates.Single(row => row.Session!.Session == session);
            Assert.Equal(liquidity.Price, tp.Price);
            Assert.Same(liquidity.SourceCandles, tp.Session!.ExtremeCandles);
            Assert.Equal(Effective, liquidity.AvailableAtUtc);
            Assert.Equal(Effective, tp.AvailableAtUtc);
        }
        var prior = NasdaqStructuralTakeProfitCandidate.Sessions(new(Bar(M1, Prep.AddMinutes(-1), 1, 102)),
            M5FvgDirection.Bullish, m5, prepared.Sessions, "closure fixture", []);
        Assert.All(prior.Candidates, row => Assert.Equal(StructuralTargetReason.NotYetObservable, row.Reason));
        Assert.False(new NasdaqSessionLiquidityCalculator().CalculateExplicitSessions(hours, Day, Effective)[0].IsComplete);
    }

    private static CandleSeries Hours(int skip) => new(Provider, Symbol, H1,
        Enumerable.Range(skip, 15 - skip).Select(i => Bar(H1, Asia.AddHours(i), 60, i < 9 ? 110 : 120)));

    private static Candle Bar(Timeframe frame, DateTimeOffset open, int minutes, decimal high) =>
        new(Provider, Symbol, frame, open, open.AddMinutes(minutes), 100, high, 90, 100, null);
}
