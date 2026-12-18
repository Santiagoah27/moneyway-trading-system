using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqSessionObjectiveTests
{
    private static readonly DateOnly Day = new(2026, 7, 20);
    private static readonly DateTimeOffset Open = new(2026, 7, 20, 13, 30, 0, TimeSpan.Zero);

    private static NasdaqObservedCandle Bar(int minute, int high = 102, int low = 98, bool hour = false, int close = 100)
    {
        var end = Open.AddMinutes(minute);
        return new(new(new("oanda-global-markets-mt5-demo"), new("US100"),
            new(1, hour ? TimeframeUnit.Hour : TimeframeUnit.Minute), end.AddMinutes(hour ? -60 : -1), end,
            100, high, low, close, null), end, $"{hour}/{minute}");
    }

    private static ContextualLiquidityReference[] Sessions(bool tie = false) =>
        new[] { ("AH", 110), ("LH", tie ? 110 : 120), ("AL", 90), ("LL", tie ? 90 : 80) }
            .Select(x => new ContextualLiquidityReference(x.Item1, x.Item1, x.Item2, x.Item2 > 100, Day,
                "oanda-global-markets-mt5-demo", "US100", "1h", [Bar(-2, 120, 80, true).Candle],
                Open.AddMinutes(-2), Open.AddMinutes(-2), "Complete", "synthetic")).ToArray();

    private static ObjectiveLevel[] Read(NasdaqObservedCandle[] rows, bool buy = true, bool tie = false) =>
        NasdaqSessionObjective.Inventory(Day, Open.AddMinutes(1), 100, buy, Sessions(tie), rows, "fixture");

    private static ObjectiveChoice Select(ObjectiveLevel[] rows, char arm = 'B') =>
        NasdaqSessionObjective.Select(arm, rows, 100, Open.AddMinutes(1), Open);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void FirstExactTouchBeforeOpeningPermitsOnlyUntestedAlternative(bool buy)
    {
        var touch = Bar(0, 110, 90);
        var rows = Read([Bar(-1), touch, Bar(1)], buy);
        var choice = Select(rows);
        Assert.Equal(buy ? 120 : 80, choice.Selected!.Price);
        Assert.False(choice.EntryAuthorized);
        Assert.False(choice.CanonicalAdmissionPermitted);
        Assert.Equal("OperationalContact", Select(Read([Bar(-1), Bar(0), Bar(1, 110, 90)], buy)).Status);
        Assert.Null(Select(Read([Bar(-1), Bar(0, 120, 80), Bar(1)], buy)).Selected);
    }

    [Fact]
    public void EqualLevelsKeepBothIdentitiesAndFutureTouchCannotReplaceSelection()
    {
        var rows = Read([Bar(-1), Bar(0), Bar(1)], tie: true);
        var future = Read([Bar(-1), Bar(0), Bar(1), Bar(2, 110), Bar(3, 125)], tie: true);
        Assert.Equal(JsonSerializer.Serialize(rows), JsonSerializer.Serialize(future));
        Assert.Equal(2, Select(rows).Selected!.References.Count);
        Assert.Equal(JsonSerializer.Serialize(Select(rows)), JsonSerializer.Serialize(Select(future)));
        var conflict = rows.Append(rows[0]).ToArray();
        Assert.Null(Select(conflict).Selected);
    }

    [Fact]
    public void DuplicateMissingAndDelayedHistoryNeverProveAvailability()
    {
        Assert.Null(Select(Read([Bar(-1), Bar(1)])).Selected);
        Assert.Null(Select(Read([Bar(-1), Bar(0), Bar(0), Bar(1)])).Selected);
        Assert.Null(Select(Read([Bar(-1), Bar(0) with { AvailableAtUtc = Open.AddMinutes(2) }, Bar(1)])).Selected);
    }

    [Fact]
    public void StructuralFallbackRequiresRightFlankAndContinuousUntouchedBodyHistory()
    {
        var left = Bar(-150, 108, 95, true);
        var pivot = Bar(-90, 132, 96, true, 125);
        var right = Bar(-30, 108, 96, true);
        var minutes = Enumerable.Range(-89, 91).Select(i => i == 0 ? Bar(i, 110) : Bar(i)).ToArray();
        var pending = Read([left, pivot, .. minutes]);
        Assert.Contains(pending, x => x.Status == "Pending");
        Assert.Null(Select(pending, 'C').Selected);
        var ready = Read([left, pivot, right, .. minutes]);
        Assert.Equal(125, Select(ready, 'C').Selected!.Price);
        Assert.Equal(120, Select(ready, 'D').Selected!.Price);
        Assert.Null(Select(Read([left, pivot, right, .. minutes[1..]]), 'C').Selected);
        minutes[0] = Bar(-89, 125);
        Assert.Null(Select(Read([left, pivot, right, .. minutes]), 'C').Selected);
    }
}
