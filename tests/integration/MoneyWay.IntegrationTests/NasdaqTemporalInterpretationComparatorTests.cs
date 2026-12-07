using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;
using Xunit;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqTemporalInterpretationComparatorTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 7, 13, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Cut = Start.AddHours(5);
    private static readonly string Hash = new('a', 64);

    [Fact]
    public void IdenticalObservationsAreReproducibleWithoutAuthorizingReplay()
    {
        var samples = new[] { Bar("H1", Start.AddHours(2), "101") };
        var result = Compare(samples, secondOffset: 7200);
        Assert.Equal("Invariant", result.Verdict);
        Assert.True(result.DiagnosticOnly);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.StartsWith("NotEvaluated", result.StrategyEvaluation);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(result),
            System.Text.Json.JsonSerializer.Serialize(Compare(samples, secondOffset: 7200)));
    }

    [Theory]
    [InlineData("H1", 60, 3600)]
    [InlineData("H4", 240, 14400)]
    [InlineData("M5", 5, 3600)]
    [InlineData("M1", 1, 3600)]
    public void DifferentMembersDivergeEvenThoughStrategyStatusMatches(string frame, int minutes, int shift)
    {
        var result = Compare([Bar(frame, Start.AddHours(2), "101"), Bar(frame, Start.AddHours(2).AddSeconds(shift), "105")],
            secondOffset: 7200 + shift, frame: frame, minutes: minutes);
        Assert.Equal("Divergent", result.Verdict);
        Assert.Contains("inventory", result.Differences);
        Assert.Contains("ModeledCloseOrdering", result.Differences);
        if (frame == "H1")
        {
            Assert.Equal(101m, result.Arms[0].Rules[0].High);
            Assert.Equal(105m, result.Arms[1].Rules[0].High);
        }
    }

    [Fact]
    public void CloseAfterReceiptIsNotVisibleAndCannotMakeCoverageComplete()
    {
        var bar = Bar("M1", Start.AddHours(2), "101") with { LocalReceiptClockLabel = Start.AddSeconds(30) };
        var result = Compare([bar], 7200, "M1", 1);
        Assert.Equal("InsufficientEvidence", result.Verdict);
        Assert.False(result.Arms[0].Rules[0].Members[0].ClosedAndVisible);
    }

    [Fact]
    public void FutureSuffixCannotRepairAnEarlierMissingInterval()
    {
        var sample = Bar("H1", Start.AddHours(2), "101");
        var late = Bar("H1", Start.AddHours(3), "105") with { LocalReceiptClockLabel = Cut.AddSeconds(1) };
        var prior = Compare([sample], 7200, minutes: 120);
        var later = Compare([sample, late], 7200, minutes: 120);
        Assert.Equal("InsufficientEvidence", later.Verdict);
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(prior), System.Text.Json.JsonSerializer.Serialize(later));
    }

    [Fact]
    public void DuplicatesAndInterruptedIntervalsAbstain()
    {
        var sample = Bar("H1", Start.AddHours(2), "101");
        Assert.Equal("InsufficientEvidence", Compare([sample, sample], 7200).Verdict);
        Assert.Equal("InsufficientEvidence", Compare([sample with { SpansInterruption = true }], 7200).Verdict);
        Assert.Equal("InsufficientEvidence", Compare([sample], 7200, completeSet: false).Verdict);
    }

    private static NasdaqTemporalComparison Compare(Mt5ReceiptCutSample[] samples, int secondOffset,
        string frame = "H1", int minutes = 60, bool completeSet = true)
    {
        var cut = new Mt5ReceiptCutReport(Mt5ReceiptCutDiagnostic.SupportedSource, "fixture",
            new(1, Hash), new(3, Hash), null, Cut, Hash, Mt5ReceiptStatus.Validated, "PriorScopeUnresolved",
            samples, [], [], [], [], [], []);
        return NasdaqTemporalInterpretationComparator.Compare(cut, Cut, completeSet ? ["A", "B"] : ["A", "B", "C"],
            [new("B", secondOffset, Start, Cut, Hash, "synthetic"), new("A", 7200, Start, Cut, Hash, "synthetic")],
            [new("inventory", frame, Start, Start.AddMinutes(minutes))]);
    }

    private static Mt5ReceiptCutSample Bar(string frame, DateTimeOffset native, string price) =>
        new(frame, new(native.ToUnixTimeSeconds(), native.ToString("yyyy.MM.dd HH:mm:ss")),
            new(new("record", Hash, 2, "run", 2, "test", "probe", Hash), 1,
                new(price, price, price, price), Mt5ReceiptStatus.Validated, true, true, true),
            null, Cut, false, 0);
}
