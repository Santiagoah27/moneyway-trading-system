using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqM5StructuralAvailabilityResearchTests
{
    private static readonly DateTimeOffset Open = new(2026, 7, 8, 13, 30, 0, TimeSpan.Zero);
    private static readonly DateOnly Day = new(2026, 7, 8);

    private static StructuralAvailabilityComparison Run(IEnumerable<NasdaqObservedCandle> rows,
        bool high = false, int seconds = 300)
    {
        var report = NasdaqM5StructuralAvailabilityResearch.Compare(Day, Open.AddSeconds(seconds),
            new("oanda-global-markets-mt5-demo"), new("US100"), rows, "synthetic-availability");
        Assert.False(report.GrantsStrategicProgression);
        return report.References.Single(r => r.Category == (high ? "AH" : "AL"));
    }

    private static IEnumerable<NasdaqObservedCandle> Rows(int delay, bool high = false) =>
        NasdaqCausalCrossingM5BindingTests.Fixture(high, gap: true, crossing: 1)
            .Select(r => r.EvidenceId switch
            {
                "5/-5" => r with { AvailableAtUtc = Open.AddSeconds(delay) },
                "1/1" => r with { AvailableAtUtc = Open.AddSeconds(135) },
                _ => r
            });

    [Theory]
    [InlineData(0, true, true, true)]
    [InlineData(9, false, true, true)]
    [InlineData(60, false, false, true)]
    [InlineData(90, false, false, true)]
    [InlineData(120, false, false, true)]
    [InlineData(125, false, false, true)]
    [InlineData(135, false, false, true)]
    [InlineData(180, false, false, true)]
    [InlineData(300, false, false, true)]
    [InlineData(301, false, false, false)]
    public void AllDependenciesMustPrecedeTheLowerBoundRegardlessOfPublication(int delay, bool a, bool b, bool c)
    {
        foreach (var high in new[] { false, true })
        {
            var result = Run(Rows(delay, high), high, 310);
            Assert.Equal(a, result.A.ContextEvaluated);
            Assert.Equal(b, result.B.ContextEvaluated);
            Assert.Equal(c, result.C.ContextEvaluated);
            Assert.Equal(Open.AddSeconds(60), result.EarliestPossibleCrossingUtc);
            Assert.Equal(Open.AddSeconds(120), result.LatestPossibleCrossingUtc);
            Assert.Equal(Open.AddSeconds(135), result.Crossing!.AvailableAtUtc);
            Assert.Equal(Open.AddSeconds(delay), result.LastStructuralDependency!.AvailableAtUtc);
            Assert.Equal(delay < 60 ? StructuralSupportOrder.BeforeInterval :
                delay <= 120 ? StructuralSupportOrder.BoundaryOrOverlap : StructuralSupportOrder.AfterInterval, result.SupportOrder);
            Assert.Null(result.TriggerFormationUtc);
            Assert.True(result.C.DiagnosticUpperBound);
            Assert.False(result.C.GrantsStrategicProgression);
            if (b)
            {
                Assert.Equal(Open.AddMinutes(5), result.B.ConfirmationEvidence!.Candle.CloseTimeUtc);
                Assert.True(result.B.Arbitration.ArbitrationUnresolved);
                Assert.All(result.B.Binding.Claims!, claim =>
                    Assert.Equal(high ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, claim.Direction));
            }
        }
    }

    [Fact]
    public void EarlierDependenciesAndSharedBoundariesAreCheckedEvenWhenTheLastBarIsTimely()
    {
        var early = Rows(0).Single(r => r.EvidenceId == "5/-10");
        Assert.True(early.AvailableAtUtc < Open);
        Assert.True(Run(Rows(0)).A.ContextEvaluated);
        var changed = Rows(0).Select(r => r.EvidenceId == early.EvidenceId
            ? r with { AvailableAtUtc = Open.AddSeconds(70) } : r);
        var result = Run(changed);
        Assert.False(result.B.ContextEvaluated);
        Assert.True(result.C.ContextEvaluated);
        var simultaneous = Run(NasdaqCausalCrossingM5BindingTests.Fixture(gap: true));
        Assert.True(simultaneous.A.ContextEvaluated);
        Assert.False(simultaneous.B.ContextEvaluated);
        Assert.Equal(simultaneous.EarliestPossibleCrossingUtc, simultaneous.LastStructuralDependency!.AvailableAtUtc);
    }

    [Fact]
    public void MissingOrUnclosedEvidenceAndFutureRowsCannotChangeThePrefix()
    {
        var rows = Rows(9).ToArray();
        var early = Run(rows, seconds: 135);
        Assert.NotNull(early.Crossing);
        Assert.Equal(Open, early.AnchorOpenUtc);
        Assert.Equal(Open.AddMinutes(5), early.AnchorCloseUtc);
        Assert.Null(early.B.Binding.Anchor);
        Assert.False(early.C.ContextEvaluated);
        Assert.Equal(JsonSerializer.Serialize(early),
            JsonSerializer.Serialize(Run(rows.Where(r => r.AvailableAtUtc <= Open.AddSeconds(135)), seconds: 135)));
        var future = NasdaqCausalCrossingM5BindingTests.Fixture(duration: 10).Where(r => r.Candle.OpenTimeUtc >= Open.AddMinutes(5));
        Assert.Equal(JsonSerializer.Serialize(Run(rows)), JsonSerializer.Serialize(Run(rows.Concat(future))));
        foreach (var id in new[] { "5/-10", "5/-5", "60/-930", "1/0" })
        {
            var missing = Run(rows.Where(r => r.EvidenceId != id));
            Assert.All(new[] { missing.A, missing.B, missing.C }, arm =>
                Assert.Equal(CrossingM5Order.InsufficientCoverage, arm.Binding.Order));
        }
        var invalid = rows.Select(r => r.EvidenceId == "5/-5" ? r with { AvailableAtUtc = Open.AddSeconds(-1) } : r);
        Assert.False(Run(invalid).B.ContextEvaluated);
    }
}
