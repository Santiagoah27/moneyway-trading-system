using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqTargetQuality;
using static MoneyWay.Application.Research.Nasdaq.QualityPolicy;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqTargetQualityTests
{
    private static DateTimeOffset At(int i) => new DateTimeOffset(2026, 8, 10, 14, 0, 0, TimeSpan.Zero).AddMinutes(i);
    private static ExitLevel Level(string id, decimal price, bool extension = false) =>
        new(id, "M5", price, At(-10), At(0), true, "Untouched", null, extension, []);
    private static ExitStudy Study(bool buy, params ExitLevel[] levels) =>
        new(At(0), 100, buy, "p", buy ? 90 : 110, "Active", [], null, levels, []);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnlyConfirmedIntactExtensionsCanDisplaceTheNearest(bool buy)
    {
        var sign = buy ? 1 : -1;
        var local = Level("near", 100 + sign * 3);
        var hh = Level("ext", 100 + sign * 8, true);
        var later = Level("future", 100 + sign * 4, true) with { Known = At(1) };
        var used = Level("used", 100 + sign * 6, true) with { FirstContact = At(0) };
        var study = Study(buy, local, used, later, hh, Level("far", 100 + sign * 12, true));
        var b = Choose(B, study, null);
        Assert.Equal(hh.Price, b.Selection.Price);
        Assert.Equal(local.Id, Assert.Single(b.Intermediate));
        Assert.Equal(local.Price, Choose(A, study, null).Selection.Price);
        Assert.Equal(Choose(B, Study(buy, local, hh), null).Selection.Geometry, b.Selection.Geometry);
        Assert.Equal("NearestFallback", Choose(B, Study(buy, local, used, later), null).Basis);
        Assert.Null(Choose(BOnly, Study(buy, local, used, later), null).Selection.Price);
        Assert.Null(Choose(B, Study(buy, Level("wrong", 100 - sign)), null).Selection.Geometry);
        Assert.Equal(1m, Choose(F, study, null).Selection.Geometry!.RewardToRisk);
    }

    private static ContextualLiquidityReference Reference(string id) => new(id, id, 120, true, new(2026, 8, 10),
        "oanda-global-markets-mt5-demo", "US100", "1h", [Bar(-3, 100, 120, 99)], At(-2), At(-2), "Complete", "packet");

    [Theory]
    [InlineData(C)]
    [InlineData(D)]
    public void SessionIdentityTiesCoverageAndConsumptionAreBinding(QualityPolicy arm)
    {
        var ah = Level("AH", 120) with { Frame = "Session", Known = At(-2) };
        var lh = ah with { Id = "LH" };
        var objective = new NasdaqConditionalLifecycleTarget(120, [Reference("LH"), Reference("AH")], At(-1));
        var selected = Choose(arm, Study(true, ah, lh), objective);
        Assert.Equal(120m, selected.Selection.Price);
        Assert.Equal(new[] { "AH", "LH" }, selected.Selection.Ids);
        Assert.Equal("IdentityConflict", Choose(arm, Study(true, ah, ah, lh), objective).Basis);
        Assert.Equal("ReferenceAbsent", Choose(arm, Study(true, ah), objective).Basis);
        Assert.Equal("InsufficientCoverage", Choose(arm, Study(true, ah, lh with { Status = "CoverageGap" }), objective).Basis);
        Assert.Equal("Consumed", Choose(arm, Study(true, ah, lh with { FirstContact = At(0) }), objective).Basis);
        Assert.Null(Choose(arm, Study(true, ah, lh), objective with { SelectedAtUtc = At(1) }).Selection.Geometry);
        Assert.Equal("StructuralCoordinateUnproven", Choose(D, Study(true, ah with { Frame = "H4" }), null).Basis);
    }

    private static Candle Bar(int i, int open, int high, int low) => new(new("oanda-global-markets-mt5-demo"),
        new("US100"), new(1, TimeframeUnit.Minute), At(i), At(i + 1), open, high, low, open, null);
    private static NasdaqResearchSimulationOutcome Control() => new("id", At(0), M5FvgDirection.Bullish, 1,
        90, 105, NasdaqResearchTradeStatus.TakeProfit, "TargetOnlyInMinute", At(1), 101, At(2), 105, 4m / 11)
        { EntryEvidenceCloseUtc = At(2), StopPivotId = "p" };

    [Fact]
    public void PairReusesTheExactOpeningAndStopAndBoundsTheExitMinute()
    {
        var minutes = new[] { Bar(0, 100, 104, 98), Bar(1, 101, 108, 97), Bar(2, 106, 116, 94),
            Bar(3, 106, 152, 40) }.ToDictionary(c => c.OpenTimeUtc);
        var choice = Choose(B, Study(true, Level("hh", 110, true)), null);
        var trade = Pair(Control(), choice, At(10), At(4), minutes).Outcome!;
        var observed = Observe(trade, choice.Selection.Geometry!, 105, At(4), minutes);
        Assert.Equal(9m / 11, trade.GrossR);
        Assert.Equal(90m, trade.Stop);
        Assert.Equal("p", trade.StopPivotId);
        Assert.Equal(1m, observed.AdverseDisplacement);
        Assert.Equal(9m, observed.Path.Mfe);
        Assert.Equal(4m, observed.Path.Mae);
        Assert.Equal(15m, observed.Path.MfeEnvelope);
        Assert.Equal(7m, observed.Path.MaeEnvelope);
        Assert.Equal(At(2), observed.Path.IntermediateAt);
        Assert.Equal(At(3), observed.Path.TargetAt);
        Assert.Equal(5m, observed.Path.AdvanceAfter);
        Assert.Null(observed.NetR);
        Assert.Equal("MonetarySpecificationOrVolumeUnavailable", observed.Costs);
        Assert.Equal(trade, Pair(Control(), choice, At(10), At(3), minutes).Outcome);
        Assert.Throws<ArgumentException>(() => Pair(Control() with { Stop = 89 }, choice, At(10), At(4), minutes));
    }

    [Fact]
    public void ExactContactBeforeEntryAndAmbiguityAfterEntryAreDifferent()
    {
        var m = new[] { Bar(0, 100, 110, 98), Bar(1, 101, 110, 90) }.ToDictionary(c => c.OpenTimeUtc);
        QualityPair Run() => Pair(Control(), Choose(A, Study(true, Level("near", 110)), null), At(10), At(3), m);
        Assert.Equal("AlternativeTargetConsumed", Run().Status);
        m[At(0)] = Bar(0, 100, 103, 98);
        Assert.Equal(NasdaqResearchTradeStatus.Unresolved, Run().Outcome!.Status);
        Assert.Null(Run().DeltaR);
        m[At(1)] = Bar(1, 101, 108, 99);
        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, Run().Outcome!.Status);
        Assert.Null(Run().Outcome!.GrossR);
        m.Remove(At(0));
        Assert.Equal("InsufficientCoverage", Run().Status);
    }
}
