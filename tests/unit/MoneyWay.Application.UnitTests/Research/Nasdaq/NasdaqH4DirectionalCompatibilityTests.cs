using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqH4DirectionalCompatibilityTests
{
    private static readonly DateTimeOffset End = new(2026, 12, 17, 14, 0, 0, TimeSpan.Zero);
    private const H4ClockBasis Clock = H4ClockBasis.DecemberReceiptPlusTwo;

    // Same strict-pivot sequences as H4MarketStructureCandidateTests. Bodies are neutral.
    private static NasdaqH4Source[] Series(bool rising, int shift = 0)
    {
        int[] highs = rising ? [10, 15, 11, 12, 16, 11, 12, 17, 11, 12] : [10, 17, 11, 12, 16, 11, 12, 15, 11, 12];
        int[] lows = rising ? [5, 4, 2, 5, 6, 3, 6, 7, 4, 8] : [8, 7, 4, 7, 6, 3, 6, 5, 2, 5];
        return Enumerable.Range(0, 10).Select(i =>
        {
            var open = End.AddHours(shift - 40 + i * 4);
            var candle = new Candle(new("oanda-global-markets-mt5-demo"), new("US100"), new(4, TimeframeUnit.Hour),
                open, open.AddHours(4), 9, highs[i], lows[i], 9, null);
            return new NasdaqH4Source(open.AddHours(2).ToUnixTimeSeconds(),
                new(candle, candle.CloseTimeUtc, $"bar/{shift}/{i}"));
        }).ToArray();
    }

    private static NasdaqH4DirectionReport Run(IEnumerable<NasdaqH4Source> rows, DateTimeOffset? at = null,
        H4ResearchDirection direction = H4ResearchDirection.Sell) =>
        NasdaqH4DirectionalCompatibility.Evaluate(at ?? End, Clock, rows, "fixture", new(direction, End, "M5"));

    [Theory]
    [InlineData(true, H4ResearchDirection.Buy, H4Compatibility.DirectionSupported)]
    [InlineData(true, H4ResearchDirection.Sell, H4Compatibility.DirectionContradicted)]
    [InlineData(false, H4ResearchDirection.Sell, H4Compatibility.DirectionSupported)]
    [InlineData(false, H4ResearchDirection.Buy, H4Compatibility.DirectionContradicted)]
    public void StructuralAgreementIsDiagnosticOnly(bool rising, H4ResearchDirection direction, H4Compatibility expected)
    {
        var report = Run(Series(rising), direction: direction);
        Assert.Equal(expected, report.Compatibility);
        Assert.Equal(H4Compatibility.InsufficientSpecification, report.StrategicEligibility);
        Assert.False(report.GrantsStrategicProgression);
        Assert.False(report.CanonicalAdmissionPermitted);
    }

    [Fact]
    public void DisagreementAndAbstentionDoNotBecomeVotes()
    {
        Assert.Equal(H4Compatibility.ConflictingEvidence, NasdaqH4DirectionalCompatibility.Compare(
            [H4ResearchDirection.Buy, H4ResearchDirection.Buy, H4ResearchDirection.Sell], H4ResearchDirection.Buy));
        Assert.Equal(H4Compatibility.DirectionIndeterminate, NasdaqH4DirectionalCompatibility.Compare([], H4ResearchDirection.Sell));
        var unavailable = NasdaqH4DirectionalCompatibility.Evaluate(End, Clock, Series(true), "fixture",
            new(H4ResearchDirection.Buy, End.AddSeconds(1), "future"));
        Assert.Null(unavailable.Probe);
        Assert.Equal(H4Compatibility.InsufficientSpecification, unavailable.Compatibility);
    }

    [Fact]
    public void MissingLateAndOffGridHistoryCannotSupplyDirection()
    {
        var rows = Series(true);
        Assert.Equal(H4Compatibility.InsufficientCoverage, Run(rows.Skip(1)).Compatibility);
        Assert.Equal("InvalidNativeH4Boundary", Run([.. rows[..9], rows[9] with { NativeOpen = rows[9].NativeOpen + 1 }]).Blocker);
        Assert.Equal("InvalidNativeH4Boundary", NasdaqH4DirectionalCompatibility.Evaluate(End.AddHours(3),
            H4ClockBasis.DevelopmentNominalPlusThree, rows, "wrong-offset").Blocker);
        rows[9] = rows[9] with { Observation = rows[9].Observation with { AvailableAtUtc = End.AddSeconds(7) } };
        Assert.Equal("MissingH4Slots", Run(rows).Blocker);
        Assert.Null(Run(rows, End.AddSeconds(7)).Blocker);
    }

    [Fact]
    public void FormingBarsAndLaterClassificationsCannotRewriteEarlierContext()
    {
        var early = Series(true);
        var combined = early.Concat(Series(false, 40)).ToArray();
        var initial = Run(early, End.AddHours(2));
        Assert.Equal(JsonSerializer.Serialize(initial), JsonSerializer.Serialize(Run(combined, End.AddHours(2))));
        Assert.Equal(H4Compatibility.DirectionContradicted, initial.Compatibility);
        Assert.Equal(H4Compatibility.DirectionSupported, Run(combined, End.AddHours(40)).Compatibility);
        var prep = NasdaqH4DirectionalCompatibility.Evaluate(End.AddHours(3), Clock, early, "fixture", preparationWindow: true);
        Assert.Equal(9, prep.RequiredBars);
        Assert.Equal(End, prep.ExpectedCloseUtc);
        Assert.Null(prep.Blocker);
    }
}
