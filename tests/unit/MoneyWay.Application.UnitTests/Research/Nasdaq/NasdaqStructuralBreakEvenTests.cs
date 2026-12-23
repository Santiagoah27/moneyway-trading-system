using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqStructuralBreakEven;
using static MoneyWay.Application.Research.Nasdaq.BreakEvenArm;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqStructuralBreakEvenTests
{
    private static DateTimeOffset T(int i) => new DateTimeOffset(2026, 8, 7, 14, 0, 0, TimeSpan.Zero).AddMinutes(i);
    private static NasdaqResearchSimulationOutcome Trade(bool sell = false) => new("signal", T(-1),
        sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, 1, sell ? 110 : 90, sell ? 80 : 120,
        NasdaqResearchTradeStatus.Incomplete, "Open", T(0), 100)
        { EntryEvidenceCloseUtc = T(1), StopPivotId = "sl", TargetReferenceIds = ["final"] };

    private static NasdaqObservedCandle Bar(int i, decimal o, decimal h, decimal l, decimal c,
        bool sell = false)
    {
        decimal Mirror(decimal v) => sell ? 200 - v : v;
        return new(new(new("oanda-global-markets-mt5-demo"), new("US100"), new(1, TimeframeUnit.Minute),
            T(i), T(i + 1), Mirror(o), Mirror(sell ? l : h), Mirror(sell ? h : l), Mirror(c), null),
            T(i + 1), $"minute-{i}");
    }

    private static BreakEvenLevel Mid(bool sell = false) => new(sell ? 95 : 105, ["near"], "Eligible");

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ExactTouchProtectsOnlyAFollowingIntervalAndRiskNeverChanges(bool sell)
    {
        var bars = new[] { Bar(0, 100, 104, 98, 102, sell), Bar(1, 102, 105, 101, 104, sell),
            Bar(2, 104, 108, 100, 106, sell), Bar(3, 106, 120, 106, 120, sell) };
        var early = Run(C2, Trade(sell), Mid(sell), bars, T(2));
        Assert.Null(early.Outcome.GrossR);
        Assert.Equal(T(2), early.DecisionAtUtc);
        Assert.Equal(T(2), early.EffectiveFromUtc);
        var path = Run(C2, Trade(sell), Mid(sell), bars, T(4));
        Assert.Equal(10m, path.InitialRisk);
        Assert.Equal(100m, path.ActiveStop);
        Assert.Equal(Trade(sell).Stop, path.Outcome.Stop);
        Assert.Equal(0m, path.Outcome.GrossR);
        Assert.Equal(T(3), path.Outcome.ExitEvidenceCloseUtc);
        Assert.Equal(JsonSerializer.Serialize(path),
            JsonSerializer.Serialize(Run(C2, Trade(sell), Mid(sell), bars[..3], T(3))));
        Assert.Equal(JsonSerializer.Serialize(path),
            JsonSerializer.Serialize(Run(C2, path.Outcome, Mid(sell), bars, T(4))));
        var paired = NasdaqBreakEvenStudy.Compare(path, Run(A2, Trade(sell), Mid(sell), bars, T(4)));
        Assert.Equal(2m, paired.SacrificedR);
        Assert.Equal("TakeProfit", paired.AfterProtectedExit);
        Assert.Null(path.NetR);
        Assert.False(path.EntryAuthorized || path.OperationalSignal || path.CanonicalAdmissionPermitted);
        Assert.Equal(JsonSerializer.Serialize(path.Outcome),
            JsonSerializer.Serialize(Run(C1, Trade(sell), Mid(sell), bars, T(4)).Outcome));
    }

    [Theory]
    [InlineData(120, 98, "TakeProfit")]
    [InlineData(106, 90, "StopLoss")]
    [InlineData(120, 90, "Unresolved")]
    public void UnorderedContactIsNotBackdated(int high, int low, string closeState)
    {
        var bars = new[] { Bar(0, 100, high, low, 101) };
        var immediate = Run(C1, Trade(), Mid(), bars, T(1));
        Assert.Equal(NasdaqResearchTradeStatus.Unresolved, immediate.Outcome.Status);
        Assert.Null(immediate.Outcome.GrossR);
        var closed = Run(C2, Trade(), Mid(), bars, T(1));
        Assert.Equal(closeState, closed.Outcome.Status.ToString());
        Assert.False(closed.Activated);
        Assert.NotNull(closed.Contact);
    }

    [Fact]
    public void PriorStopAndMarketableGapsEndThePosition()
    {
        var before = Run(C2, Trade(), Mid(), [Bar(0, 100, 102, 89, 98), Bar(1, 98, 121, 97, 120)], T(2));
        Assert.Null(before.Contact);
        Assert.Equal(-1m, before.Outcome.GrossR);
        var gap = Run(C1, Trade(), Mid(), [Bar(0, 100, 102, 99, 102), Bar(1, 125, 126, 88, 93)], T(2));
        Assert.Null(gap.Contact);
        Assert.Equal(2m, gap.Outcome.GrossR);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AdverseOpenCanLoseAfterProtection(bool sell)
    {
        var path = Run(C2, Trade(sell), Mid(sell),
            [Bar(0, 100, 106, 97, 104, sell), Bar(1, 97, 120, 96, 101, sell)], T(2));
        Assert.Equal(-0.3m, path.Outcome.GrossR);
        Assert.True(path.Activated);
        Assert.Equal("ProtectedStopAtOpen", path.Outcome.Reason);
    }

    [Fact]
    public void ContactInEntryMinuteCannotProtectEarlierPrices()
    {
        var first = Bar(0, 100, 106, 97, 104);
        var path = Run(C2, Trade(), Mid(), [first, Bar(1, 104, 120, 101, 119)], T(2));
        Assert.Equal(T(1), path.EffectiveFromUtc);
        Assert.Equal(2m, path.Outcome.GrossR);
        Assert.Null(Run(C1, Trade(), Mid(), [first], T(1)).Outcome.GrossR);
        Assert.Equal("IntrabarExecutionUnavailable",
            Run(C1, Trade(), Mid(), [Bar(0, 100, 106, 97, 99)], T(1)).Outcome.Reason);
        Assert.Null(Run(C2, Trade(), Mid(), [first, Bar(1, 103, 121, 99, 120)], T(2)).Outcome.GrossR);
    }

    [Fact]
    public void NoContactMissingLateDuplicateAndFutureEvidenceNeverGenerateZero()
    {
        var first = Bar(0, 100, 103, 97, 102);
        var touch = Bar(1, 102, 105, 101, 104);
        var late = touch with { AvailableAtUtc = T(3) };
        var cut = Run(C2, Trade(), Mid(), [first, touch], T(1));
        Assert.Equal(JsonSerializer.Serialize(cut),
            JsonSerializer.Serialize(Run(C2, Trade(), Mid(), [first], T(1))));
        Assert.Null(cut.Contact);
        foreach (var rows in new[] { new[] { first, late }, [first, touch, touch], [first, Bar(2, 102, 122, 91, 119)] })
        {
            var p = Run(C2, Trade(), Mid(), rows, T(3));
            Assert.Null(p.Outcome.GrossR);
            Assert.Equal(T(1), p.ThroughUtc);
            Assert.Null(p.Contact);
            Assert.Equal(NasdaqResearchTradeStatus.Incomplete, p.Outcome.Status);
        }
        Assert.Equal(JsonSerializer.Serialize(cut), JsonSerializer.Serialize(Run(C2, Trade(), Mid(), [first, late], T(1))));
    }

    [Theory]
    [InlineData(120, "CoincidentFinal")]
    [InlineData(121, "BeyondFinal")]
    [InlineData(103, "ConsumedBeforeOpen")]
    [InlineData(105, "Eligible")]
    public void IntermediateGeometryCannotRewriteTheFinalTarget(int price, string reason)
    {
        var level = Intermediate(Trade(), price, ["level"], Bar(-1, 100, 103, 97, 102).Candle);
        Assert.Equal(reason, level.State);
        var path = Run(C2, Trade(), level, [Bar(0, 100, 106, 99, 104)], T(1));
        Assert.Equal(reason == "Eligible", path.Activated);
        Assert.Equal(120m, path.Outcome.Target);
        Assert.Equal("NotFavorableAtOpen",
            Intermediate(Trade(), 99, ["level"], Bar(-1, 96, 98, 95, 97).Candle).State);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SessionRequiresTwoDistinctAvailableExtremes(bool sell)
    {
        var buy = !sell;
        var first = buy ? 120m : 80m;
        var last = buy ? 130m : 70m;
        var ids = new Dictionary<string, string> { ["final"] = buy ? "LH" : "LL", ["other"] = buy ? "AH" : "AL" };
        ExitLevel Ref(string id, decimal price) => new(id, "Session", price, T(-10), T(-4), true, "Untouched", null, false, []);
        var source = new QualitySignal("k", "IFVG", "id", T(-9), T(-4), "pull", T(-3), T(-2), T(-1),
            T(-1), T(-1), "m", "sl", Trade(sell).Stop!.Value, 100, T(-3), first, ["final"], [ids["final"]], null, []);
        (BreakEvenLevel Level, NasdaqResearchSimulationOutcome Final) Pick(ExitLevel other) =>
            NasdaqBreakEvenStudy.Session(Trade(sell), new(source, [Ref("final", first), other], [], []), ids,
                Bar(-1, 100, 103, 99, 101, sell).Candle);
        Assert.Equal("SharedFinal", Pick(Ref("other", first)).Level.State);
        Assert.False(Pick(Ref("other", last) with { Status = "Consumed" }).Level.Eligible);
        Assert.False(Pick(Ref("other", last) with { Known = T(1) }).Level.Eligible);
        var pair = Pick(Ref("other", last));
        Assert.Equal(last, pair.Final.Target);
        Assert.Equal(first, pair.Level.Price);
        Assert.Equal(Trade(sell).Stop, pair.Final.Stop);
    }
}
