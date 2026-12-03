using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqH4PersistentPrefixTests
{
    private static readonly DateTimeOffset Start = new(2026, 10, 5, 13, 0, 0, TimeSpan.Zero);
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly Timeframe H4 = new(4, TimeframeUnit.Hour);

    [Fact]
    public void EarlierConfirmedPivotPersistsButFutureBarsCannotChangeThePrefix()
    {
        var bars = Enumerable.Range(0, 16).Select(i => Bar(i, i == 2 ? 20 : 10)).ToArray();
        var prep = Start.AddHours(64);
        var baseline = Request(prep, bars[6..]);
        var candidate = NasdaqH4PersistentPrefix.Extend(baseline, Series(bars), prep);
        var future = NasdaqH4PersistentPrefix.Extend(baseline, Series([.. bars, Bar(16, 100)]), prep);
        Assert.Equal(Start, candidate.H4HistoryStartUtc);
        Assert.Equal(candidate.H4HistoryStartUtc, future.H4HistoryStartUtc);
        Assert.Equal(candidate.OriginalSources[0].Candles.ToArray(), future.OriginalSources[0].Candles.ToArray());

        H4MarketStructureObservation Structure(NasdaqResearchReplayRequest input) =>
            new EvaluateH4MarketStructureCandidateUseCase().Execute(new(input.OriginalSources[0],
                input.H4HistoryStartUtc!.Value, prep, H4PivotProfile.InitialResearchProfiles[0], "synthetic"));
        Assert.Empty(Structure(baseline).ConfirmedPivots);
        var pivot = Assert.Single(Structure(candidate).ConfirmedPivots);
        Assert.Equal(Start.AddHours(8), pivot.ExtremeOpenUtc);
        Assert.Equal(Start.AddHours(16), pivot.ConfirmedAtUtc);
    }

    [Fact]
    public void UnclassifiedGapResetsTheEpisodeAndCannotBypassTheFrozenCoverageGate()
    {
        var bars = Enumerable.Range(0, 16).Select(i => Bar(i, 10)).ToArray();
        var prep = Start.AddHours(64);
        var baseline = Request(prep, bars[6..]);
        var oldGap = NasdaqH4PersistentPrefix.Extend(baseline, Series(bars.Where((_, i) => i != 3)), prep);
        Assert.Equal(Start.AddHours(16), oldGap.H4HistoryStartUtc);
        Assert.Equal(Start.AddHours(16), oldGap.OriginalSources[0].Candles[0].OpenTimeUtc);
        var recent = Request(prep, bars[6..].Where((_, i) => i != 3));
        Assert.Same(recent, NasdaqH4PersistentPrefix.Extend(recent, Series(bars.Where((_, i) => i != 9)), prep));
    }

    private static NasdaqResearchReplayRequest Request(DateTimeOffset prep, IEnumerable<Candle> bars) =>
        new("synthetic", DateOnly.FromDateTime(prep.UtcDateTime), prep, [Series(bars)], prep.AddHours(-40), "synthetic");

    private static CandleSeries Series(IEnumerable<Candle> bars) => new(Provider, Symbol, H4, bars);
    private static Candle Bar(int index, decimal high) => new(Provider, Symbol, H4, Start.AddHours(index * 4),
        Start.AddHours((index + 1) * 4), 5, high, 1, 5, null);
}
