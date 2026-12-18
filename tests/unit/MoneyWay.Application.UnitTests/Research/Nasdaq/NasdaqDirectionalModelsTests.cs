using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using Side = MoneyWay.Application.Research.Nasdaq.H4ResearchDirection;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqDirectionalModelsTests
{
    private static readonly DateTimeOffset Start = new(2026, 7, 8, 7, 0, 0, TimeSpan.Zero);
    private static readonly int[] Path = [10, 14, 9, 16, 11, 13, 12, 17, 13, 8, 12, 7, 11];

    private static NasdaqObservedCandle[] Bars(bool invert = false, int slices = 1)
    {
        var size = slices == 1 ? 60 : 5;
        return Path.SelectMany((value, index) => Enumerable.Range(0, slices).Select(part =>
        {
            var price = invert ? 40 - value : value;
            var time = Start.AddMinutes((index * slices + part) * size);
            var frame = slices == 1 ? new Timeframe(1, TimeframeUnit.Hour) : new Timeframe(5, TimeframeUnit.Minute);
            var c = new Candle(new MarketDataProviderId("oanda-global-markets-mt5-demo"), new MarketSymbol("US100"),
                frame, time, time.AddMinutes(size), price, price + 1, price - 1, price, null);
            return new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{index}/{part}");
        })).ToArray();
    }

    [Theory]
    [InlineData(false, Side.Buy, Side.Sell)]
    [InlineData(true, Side.Sell, Side.Buy)]
    public void ConfirmationCorrectionBreakFailureAndReversal(bool invert, Side initial, Side opposite)
    {
        var bars = Bars(invert);
        DirectionalState At(int i) => NasdaqDirectionalModels.Structure(60, Start, Start.AddHours(i), bars);
        Assert.True(At(4).Missing);
        Assert.Null(At(5).Direction);
        Assert.Equal(initial, At(6).Direction);
        Assert.Equal(Start.AddHours(6), At(6).Established);
        Assert.Equal(initial, At(7).Direction);
        Assert.Equal("ProtectedCorrection", At(7).Reason);
        Assert.StartsWith("Break/", At(8).Expansion);
        Assert.StartsWith("Return/", At(9).Expansion);
        Assert.StartsWith("Break/", At(10).Expansion);
        Assert.Null(At(10).Direction);
        Assert.Equal(opposite, At(13).Direction);
        for (var i = 5; i <= bars.Length; i++)
            Assert.Equal(JsonSerializer.Serialize(At(i)), JsonSerializer.Serialize(
                NasdaqDirectionalModels.Structure(60, Start, Start.AddHours(i), bars.Take(i))));
    }

    [Fact]
    public void ExactQuarterRequiresThreeConsecutiveAvailableM5Bars()
    {
        var rows = Bars(slices: 3);
        var at = Start.AddMinutes(90);
        DirectionalState Read(IEnumerable<NasdaqObservedCandle> input) =>
            NasdaqDirectionalModels.Structure(15, Start, at, input);
        Assert.True(Read(rows.Where((_, i) => i != 4)).Missing);
        Assert.True(Read(rows.Append(rows[1])).Missing);
        Assert.True(Read(rows.Select((r, i) => i == 14 ? r with { AvailableAtUtc = at.AddTicks(1) } : r)).Missing);
        Assert.Null(NasdaqDirectionalModels.Structure(15, Start, at.AddTicks(-1), rows).Direction);
        Assert.Equal(Side.Buy, Read(rows).Direction);
        Assert.Contains(Read(rows).Evidence!, x => x.Contains("4/0+4/1+4/2"));
        Assert.Throws<ArgumentException>(() => NasdaqDirectionalModels.Structure(15, Start.AddMinutes(1), at, rows));
    }

    [Theory]
    [InlineData(Side.Buy, 11)]
    [InlineData(Side.Sell, 13)]
    public void CrossingAloneNeverSufficesAndConfirmationIsShared(Side side, int level)
    {
        var rows = Bars(slices: 3);
        var trigger = rows[18].AvailableAtUtc;
        var e = new DirectionalEvent(side, level, trigger.AddMinutes(-4), trigger, true, null, null);
        DirectionalState At(DirectionalEvent ev, DateTimeOffset t) => NasdaqDirectionalModels.Rejection(ev, t, rows);
        Assert.Null(At(e, trigger.AddTicks(-1)).Direction);
        Assert.Null(At(e with { Unique = false }, trigger).Direction);
        Assert.Null(At(e with { Level = 12 }, trigger).Direction);
        Assert.Null(At(e with { CrossingAvailable = trigger }, trigger).Direction);
        Assert.Equal(side, At(e, trigger).Direction);
        Assert.Equal("SharedTriggerRejection", At(e, trigger).Reason);
        Assert.True(NasdaqDirectionalModels.Rejection(e, trigger, rows.Take(18)).Missing);
        var after = trigger.AddMinutes(5);
        Assert.True(NasdaqDirectionalModels.Passes("Bypass", trigger, e));
        Assert.False(NasdaqDirectionalModels.Passes("Supported", trigger, e with { Invalidated = trigger }));
        Assert.False(NasdaqDirectionalModels.Passes("Bypass", after, e with { Entry = trigger }));
        Assert.False(NasdaqDirectionalModels.Passes("Supported", after, e with { Invalidated = trigger }));
        Assert.False(NasdaqDirectionalModels.CanonicalAdmissionPermitted || NasdaqDirectionalModels.GrantsStrategicProgression);
    }

    [Fact]
    public void AdaptiveCannotVoteThroughDisagreementOrUseLateSupport()
    {
        var buy = new DirectionalState(Side.Buy, "Pairs");
        var sell = new DirectionalState(Side.Sell, "Pairs");
        var none = new DirectionalState(null, "Waiting");
        Assert.Null(NasdaqDirectionalModels.Adaptive(buy, buy, sell, buy).Direction);
        Assert.Null(NasdaqDirectionalModels.Adaptive(sell, buy, buy, none).Direction);
        Assert.Equal(Side.Buy, NasdaqDirectionalModels.Adaptive(sell, buy, buy, buy).Direction);
        Assert.True(NasdaqDirectionalModels.Adaptive(buy, buy, none with { Missing = true }, buy).Missing);
        var ev = new DirectionalEvent(Side.Buy, 10, Start.AddHours(7), null, false, Start.AddHours(10), Start.AddHours(11));
        var earlier = NasdaqDirectionalModels.Structure(60, Start, Start.AddHours(6), Bars());
        var later = NasdaqDirectionalModels.Structure(60, Start, Start.AddHours(13), Bars());
        Assert.True(earlier.Established < ev.CrossingAvailable);
        Assert.True(later.Established > ev.Entry);
        Assert.False(NasdaqDirectionalModels.Passes(later.Relative(Side.Sell), Start.AddHours(13), ev));
    }
}
