using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqStructuralExitTests
{
    private static readonly DateTimeOffset At = new(2026, 7, 20, 14, 0, 0, TimeSpan.Zero);

    private static ExitLevel Level(string id, decimal price, string status = "Untouched", bool extension = false,
        string frame = "M5") => new(id, frame, price, At.AddMinutes(-15), At.AddMinutes(-5), true, status,
            status == "Reached" ? At : null, extension, []);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AvailabilityPrecedesDistanceOnlyForAlternativeAndIdentityIsFrozen(bool buy)
    {
        decimal Price(int distance) => 100 + (buy ? distance : -distance);
        ExitChoice Pick(char arm, params ExitLevel[] rows) =>
            NasdaqStructuralExit.Choose(arm, rows, At, 100, buy, Price(-10), null);
        var touched = Level("nearest", Price(1), "Reached");
        var candidate = Level("next", Price(5));
        var extension = Level("external", Price(7), extension: true);
        var later = Level("later", Price(2)) with { Known = At.AddMinutes(1) };
        Assert.Equal("StructuralTargetConsumed", Pick('A', touched, candidate).State);
        Assert.Null(Pick('B', touched, later, Level("unknown", Price(3), "Unknown")).Geometry);
        var selected = Pick('B', touched, candidate, extension);
        Assert.Equal(Price(5), selected.Price);
        Assert.Equal(0.5m, selected.Geometry!.RewardToRisk);
        Assert.Equal(selected.Geometry, Pick('B', later, extension, candidate, touched).Geometry);
        Assert.Equal(Price(7), Pick('C', extension, candidate).Price);
        Assert.Equal(new[] { "next", "other" }, Pick('B', candidate with { Id = "other" }, candidate).Ids);
        Assert.Null(Pick('B', Level("wrong", Price(-2)), Level("equal", 100)).Geometry);
        var h1 = Level("higher", Price(4), frame: "H1");
        Assert.Equal(Price(4), Pick('D', touched, h1).Price);
        Assert.Equal(Price(5), Pick('D', candidate, h1).Price);
        Assert.Null(Pick('E', h1, Level("session", Price(6), frame: "Session")).Geometry);
        Assert.Equal(1m, Pick('F').Geometry!.RewardToRisk);
        Assert.Null(NasdaqStructuralExit.Choose('F', [], At, 100, buy, null, null).Geometry);
        Assert.Null(NasdaqStructuralExit.Choose('F', [], At, 100, buy, Price(3), null).Geometry);
    }

    [Fact]
    public void ClosedMinuteGridIsRequiredAndFutureSuffixCannotChangeHistory()
    {
        var start = At.AddHours(-7);
        NasdaqObservedCandle Bar(int minute, int width)
        {
            var end = start.AddMinutes(minute);
            return new(new(new("oanda-global-markets-mt5-demo"), new("US100"), new(width, TimeframeUnit.Minute),
                end.AddMinutes(-width), end, 100, 101, 99, minute == 420 ? 101 : 100, null), end, $"{minute}/{width}");
        }
        var rows = Enumerable.Range(1, 420).Select(i => Bar(i, 1))
            .Concat(Enumerable.Range(1, 84).Select(i => Bar(i * 5, 5))).ToArray();
        ExitStudy Run(IEnumerable<NasdaqObservedCandle> input) => NasdaqStructuralExit.Inspect(new(2026, 7, 20),
            rows[419].Candle, M5FvgDirection.Bullish, null, [], input, "fixture");
        Assert.Throws<ArgumentException>(() => Run(rows.Skip(1)));
        Assert.Throws<ArgumentException>(() => Run(rows.Append(rows[0])));
        Assert.Throws<ArgumentException>(() => Run(rows.Skip(1).Append(rows[0] with { AvailableAtUtc = At })));
        var result = Run(rows);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(result),
            System.Text.Json.JsonSerializer.Serialize(Run(rows.Append(Bar(421, 1)))));
        Assert.False(result.EntryAuthorized);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.All(result.Choices, choice => Assert.Null(choice.Geometry));
    }
}
