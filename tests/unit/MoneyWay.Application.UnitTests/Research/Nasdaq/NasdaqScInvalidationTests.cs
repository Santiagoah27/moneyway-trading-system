using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqScInvalidationTests
{
    private static readonly DateTimeOffset Start = new(2026, 7, 20, 14, 15, 0, TimeSpan.Zero);

    private static NasdaqObservedCandle Bar(int i, int low, int close, int high = 110, bool sell = false)
    {
        var end = Start.AddMinutes(i * 5);
        decimal Price(int price) => sell ? 200 - price : price;
        return new(new(new("oanda-global-markets-mt5-demo"), new("US100"), new(5, TimeframeUnit.Minute),
            end.AddMinutes(-5), end, Price(close), Price(sell ? low : high), Price(sell ? high : low),
            Price(close), null), end, $"M5/{i}");
    }

    private static ScValidityCut Cut(int i, NasdaqObservedCandle[] rows, bool sell = false, bool missing = false)
    {
        var anchor = Bar(0, 90, 105, sell: sell);
        var source = Bar(-1, 96, 98, 100, sell);
        ContextualStructuralSelection? reference = missing ? null : new(100, sell ? "Low" : "High",
            [source.Candle], source.AvailableAtUtc, source.AvailableAtUtc, anchor.Candle.OpenTimeUtc);
        return NasdaqScInvalidation.Evaluate(anchor, anchor, reference,
            sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, rows, Start.AddMinutes(5 * i));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ClosedBreaksAreSymmetricTerminalAndOnlyAffectFutureDecisions(bool sell)
    {
        NasdaqObservedCandle[] path = [Bar(1, 103, 105, sell: sell), Bar(2, 101, 105, sell: sell),
            Bar(3, 104, 105, sell: sell), Bar(4, 99, 100, sell: sell), Bar(5, 98, 99, sell: sell),
            Bar(6, 102, 105, sell: sell), Bar(7, 88, 90, sell: sell), Bar(8, 88, 89, sell: sell)];
        for (var i = 0; i <= path.Length; i++) Assert.Equal(Cut(i, path[..i], sell), Cut(i, path, sell));
        Assert.Equal(ScValidity.Unresolved, Cut(2, path, sell).C.State);
        var decision = Cut(3, path, sell);
        Assert.Equal(ScValidity.Valid, decision.C.State);
        Assert.Equal(Start.AddMinutes(15), decision.PivotKnown);
        Assert.Equal(sell ? 99m : 101m, decision.Opposite);
        var opposite = Cut(4, path, sell);
        Assert.Equal("EqualClose", opposite.Interaction);
        Assert.Equal(ScValidity.Invalidated, opposite.C.State);
        Assert.Equal(ScValidity.Valid, opposite.D.State);
        Assert.Equal(ScValidity.Valid, opposite.A.State);
        var recovered = Cut(7, path, sell);
        Assert.Equal(Start.AddMinutes(25), recovered.A.InvalidatedAt);
        Assert.Equal(recovered.A, recovered.D);
        Assert.Equal(ScValidity.Valid, recovered.B.State);
        Assert.Equal(Start.AddMinutes(40), Cut(8, path, sell).B.InvalidatedAt);
        Assert.Equal(ScValidity.Unresolved, recovered.E.State);
        Assert.False(recovered.EntryAuthorized);
        Assert.False(recovered.CanonicalAdmissionPermitted);
    }

    [Fact]
    public void TouchWickReclaimAndAnchorLossAreDistinctWithoutAPivot()
    {
        NasdaqObservedCandle[] path = [Bar(1, 100, 105), Bar(2, 99, 104), Bar(3, 96, 98), Bar(4, 80, 89)];
        Assert.Equal("Touch", Cut(1, path).Interaction);
        Assert.Equal("Wick", Cut(2, path).Interaction);
        Assert.Equal(ScValidity.Valid, Cut(2, path).A.State);
        Assert.Equal(ScValidity.Invalidated, Cut(3, path).A.State);
        Assert.Equal(ScValidity.Valid, Cut(3, path).D.State);
        Assert.Equal(ScValidity.Unresolved, Cut(4, path).C.State);
        Assert.Equal(ScValidity.Invalidated, Cut(4, path).D.State);
    }

    [Fact]
    public void DualPivotIsNotConfirmationAndGapsCannotProveBreaks()
    {
        var first = Bar(1, 101, 105);
        var failed = Bar(2, 88, 89, 112);
        Assert.Equal(ScValidity.Unresolved, Cut(3, [first, failed, Bar(3, 102, 106)]).C.State);
        Assert.Equal(ScValidity.Unavailable, Cut(0, [], missing: true).A.State);
        Assert.Equal(ScValidity.Unavailable, Cut(2, [failed]).B.State);
        Assert.Equal(ScValidity.Unavailable, Cut(2, [first, failed, Bar(2, 101, 103)]).D.State);
        Assert.Equal(ScValidity.Unavailable, Cut(2, [first, failed with
            { AvailableAtUtc = Start.AddMinutes(11) }]).A.State);
        Assert.Equal(ScValidity.Invalidated, Cut(3, [first, failed]).B.State);
    }
}
