using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.UnitTests.Research.Nasdaq.NasdaqCausalCrossingM5BindingTests;
using static MoneyWay.Application.Research.Nasdaq.NasdaqM5CausalMemory;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqM5CausalMemoryTests
{
    private static readonly DateOnly Day = new(2026, 7, 8);
    private static readonly DateTimeOffset Open = new(2026, 7, 8, 13, 30, 0, TimeSpan.Zero);

    private static NasdaqObservedCandle WithPrice(NasdaqObservedCandle row, decimal high, decimal low, decimal close)
    {
        var c = row.Candle;
        return row with { Candle = new(c.ProviderId, c.Symbol, c.Timeframe, c.OpenTimeUtc, c.CloseTimeUtc,
            100, high, low, close, null) };
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void IndependentOriginDoesNotEstablishPriority(bool sell)
    {
        var rows = Fixture(sell, true, 0, 102, 15).ToArray();
        var hit = rows.Single(r => r.EvidenceId == "1/0");
        var result = Inspect(Day, sell ? "AH" : "AL", hit, rows, Open.AddMinutes(15), "test");
        Assert.Equal("InversionWithoutScOrder", result.State);
        Assert.Equal("Inverted", Assert.Single(result.Inversions).State);
        Assert.False(result.EntryAuthorized || result.OperationalSignal || result.CanonicalAdmissionPermitted);
        Assert.Equal("BoundaryEquality", Remember(Day, hit, sell, rows, "test").State);
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(
            Inspect(Day, sell ? "AH" : "AL", hit, rows, Open.AddMinutes(5), "test")));
    }

    [Fact]
    public void CommonGapDuplicateAndLateSupportBlockBoth()
    {
        var rows = Fixture(gap: true, close: 102).ToArray();
        var hit = rows.Single(r => r.EvidenceId == "1/0");
        var bar = rows.Single(r => r.EvidenceId == "5/-5");
        foreach (var input in new[] { rows.Except([bar]), rows.Append(bar),
            rows.Except([bar]).Append(bar with { AvailableAtUtc = Open.AddMinutes(1) }) })
        {
            Assert.False(Remember(Day, hit, false, input, "test").Complete);
            Assert.False(Inspect(Day, "AL", hit, input, Open.AddMinutes(5), "test").Evaluable);
        }
        Assert.False(Inspect(Day, "AL", hit, rows.Where(r => r.EvidenceId != "1/-1"), Open.AddMinutes(5), "test").Evaluable);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EarlierPivotRequiresAllValiditySlotsAndCannotResurrect(bool sell)
    {
        var rows = Fixture(sell, crossing: 1).Select(r => r.EvidenceId switch
        {
            "5/-25" => sell ? WithPrice(r, 105, 93, 99) : WithPrice(r, 107, 95, 101),
            "5/-20" => sell ? WithPrice(r, 106, 95, 106) : WithPrice(r, 105, 94, 94),
            _ => r
        }).ToArray();
        var hit = rows.Single(r => r.EvidenceId == "1/1");
        var memory = Remember(Day, hit, sell, rows, "test");
        Assert.True(memory.Reusable);
        Assert.Contains(memory.References, r => r.State == "Live" && r.Confirmed == Open.AddMinutes(-15) &&
            r.Formed == Open.AddMinutes(-20) && r.Supported < hit.Candle.OpenTimeUtc);
        var equal = Remember(Day, rows.Single(r => r.EvidenceId == "1/0"), sell, rows, "test");
        Assert.False(equal.Reusable);
        Assert.Contains(equal.References, r => r.State == "ValidityUnknown");
        var broken = Remember(Day, hit, sell, rows.Select(r => r.EvidenceId != "5/-10" ? r :
            sell ? WithPrice(r, 105, 90, 91) : WithPrice(r, 110, 95, 109)), "test");
        Assert.False(broken.Reusable);
        Assert.Contains(broken.References, r => r.State == "Stale" && r.Broken == Open.AddMinutes(-5));
    }

    [Fact]
    public void LastConfirmationAtBoundaryAndRangeChangeCannotReplaceAnEarlierSlot()
    {
        var rows = Fixture().Select(r => r.EvidenceId switch
        {
            "5/-25" => WithPrice(r, 107, 95, 101),
            "5/-5" => WithPrice(r, 115, 94, 94),
            _ => r
        }).ToArray();
        var atStart = Remember(Day, rows.Single(r => r.EvidenceId == "1/0"), false, rows, "test");
        Assert.False(atStart.Complete);
        Assert.DoesNotContain(atStart.References, r => r.Price == 115 || r.Confirmed == Open);
        var later = Remember(Day, rows.Single(r => r.EvidenceId == "1/1"), false, rows, "test");
        Assert.Contains(later.References, r => r.Price == 115 && r.Confirmed == Open && r.State == "Live");
        Assert.Contains(later.References, r => r.Family == CompareContextualSwingScUseCase.Range && r.Price == 115);
    }

    [Theory]
    [InlineData(88, 105, "NoInversion", 2)]
    [InlineData(95, 151, "ActiveTargetReached", 1)]
    [InlineData(95, 151, "OppositeTakeObserved", 1, true)]
    [InlineData(88, 151, "MaterialEventsAtSameCut", 1)]
    public void RevisionAndOppositeAreBoundToTheirCut(int low, int high, string reason, int count, bool consumed = false)
    {
        var rows = Fixture(close: 100, duration: 15).Select(r =>
            consumed && r.Candle.OpenTimeUtc >= Open.AddMinutes(-5) && r.Candle.OpenTimeUtc < Open
                ? WithPrice(r, 150, 95, 100) :
            r.Candle.OpenTimeUtc >= Open.AddMinutes(5) && r.Candle.OpenTimeUtc < Open.AddMinutes(10)
                ? WithPrice(r, high, low, 100) : r).ToArray();
        var result = Inspect(Day, "AL", rows.Single(r => r.EvidenceId == "1/0"), rows, Open.AddMinutes(15), "test");
        Assert.Equal(reason, result.State);
        Assert.Equal(count, result.Anchors.Length);
        Assert.Equal(Open.AddMinutes(count == 2 ? 15 : 10), result.At);
    }
}
