using static MoneyWay.Application.Research.Nasdaq.NasdaqEntryRisk;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqEntryRiskTests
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


    private static Dictionary<DateTimeOffset, Candle> Path(bool sell, decimal atOpen = 98, bool collision = false)
    {
        NasdaqObservedCandle[] bars = [Bar(0, 100, 103, 99, 102, sell), Bar(1, 102, 106, 97, 99, sell),
            Bar(2, 99, 100, 95, 96, sell), Bar(3, atOpen, 122, collision ? 89 : 94, 120, sell)];
        return bars.ToDictionary(x => x.Candle.OpenTimeUtc, x => x.Candle);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DelayedActionRespectsOriginalRiskAndIgnoresTerminalRange(bool sell)
    {
        var path = Path(sell);
        var trade = Trade(sell);
        var frozen = Static("A2", "setup", NasdaqResearchTradeSimulation.ResolveOutcome(trade, T(4), path), path, T(4));
        Assert.Equal(2m, frozen.GrossR);
        var g = Invalidate(frozen, "G1-B", T(2), T(3), path);
        Assert.Equal(T(3), g.Action);
        Assert.Equal(T(4), g.Through);
        Assert.Equal(-0.2m, g.GrossR);
        Assert.Equal(-2m, g.Points);
        Assert.Equal(0.6m, g.Mfe);
        Assert.Equal(-0.5m, g.Mae);
        Assert.Equal("BeforeOrWithoutA", g.Phase);
        Assert.Equal(frozen.Risk, g.Risk);
        Assert.Equal(frozen.Key, g.Key);
        Assert.Equal("AfterA", Invalidate(frozen, "G1-B", T(2), T(1), path).Phase);
        Assert.Equal("SameClose", Invalidate(frozen, "G1-B", T(2), T(2), path).Phase);
        Assert.Null(Invalidate(frozen, "G1-B", T(3), null, path).Action);
        Assert.Null(Invalidate(frozen, "G1-B", T(0), null, path).Action);
        var other = Path(sell, collision: true);
        var uncertain = Static("A2", "setup", NasdaqResearchTradeSimulation.ResolveOutcome(trade, T(4), other), other, T(4));
        Assert.Null(uncertain.GrossR);
        Assert.Null(Invalidate(uncertain, "G1-B", T(3), null, other).GrossR);
        Assert.Equal(g, Invalidate(uncertain, "G1-B", T(2), T(3), other));
        Assert.Throws<ArgumentException>(() => Invalidate(frozen with { Partial = 0.5m }, "G", T(2), null, path));
        var protectedAtOpen = frozen with { Arm = "B1", Activation = T(3), GrossR = -0.2m };
        Assert.Null(Invalidate(protectedAtOpen, "G1+B1", T(2), T(2), path).Action);
        Assert.Null(Invalidate(frozen, "G1-B", T(2), null, Path(sell, 120)).Action);
        path.Remove(T(2));
        Assert.Null(Invalidate(frozen, "G1-B", T(2), null, path).Action);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EarlierCorrectiveBreakRequiresOwnStrictPivotAndAvailableConfirmation(bool sell)
    {
        var anchor = new M1ResearchAnchor(new(2026, 8, 7), T(0),
            sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, T(-30), T(120));
        Candle[] bars = [Bar(0, 109, 110, 105, 106, sell).Candle, Bar(1, 105, 105, 100, 101, sell).Candle,
            Bar(2, 104, 106, 98, 99, sell).Candle, Bar(3, 99, 102, 96, 97, sell).Candle,
            Bar(4, 97, 109, 96, 107, sell).Candle];
        var mark = Reclaim(anchor, bars);
        Assert.NotNull(mark);
        Assert.Equal(T(4), mark.Value.Known);
        Assert.Equal(T(2), mark.Value.Pivot.OpenTimeUtc);
        Assert.Equal(sell ? 94 : 106, mark.Value.Price);
        Assert.Equal(M1AttemptStatus.WaitingForRealignment, mark.Value.Attempt.Status);
        Assert.Null(Reclaim(anchor, bars[..4]));
        Assert.Null(Reclaim(anchor, [.. bars[..4], Bar(4, 97, 109, 96, 106, sell).Candle]));
        Assert.Null(Reclaim(anchor, [.. bars[..4], Bar(4, 97, 112, 96, 111, sell).Candle]));
        Assert.Null(Reclaim(anchor, [bars[0], .. bars[2..]]));
        Assert.Null(Reclaim(anchor with { WindowCloseUtc = T(5) }, bars));
    }

    [Fact]
    public void RetestIsNeverAnExecutionAndTerminalOrderCannotBeInferred()
    {
        var path = Path(false);
        var trade = Static("A2", "setup", NasdaqResearchTradeSimulation.ResolveOutcome(Trade(), T(4), path), path, T(4));
        Assert.Equal("DirectTarget", Retest(trade, 92, T(5), path.Values).State);
        Assert.Equal("TerminalOrderUnknown", Retest(trade, 94, T(5), path.Values).State);
        Assert.Equal("Late", Retest(trade, 95, T(3), path.Values).State);
        Assert.Equal("ContactOnly", Retest(trade, 95, T(5), path.Values).State);
        Assert.Equal("AtOrBeyondOpen", Retest(trade, 100, T(5), path.Values).State);
    }

    [Fact]
    public void AlternateMustBeIndependentAndKnownByTrigger()
    {
        M5StructuralPivot Pivot(int open) => new($"sl-{open}", M5StructuralPivotKind.Low, 90, T(open),
            T(open + 5), T(open + 10), "1/1", false);
        M5StructuralClassification Swing(int open) => new(Pivot(open), [Pivot(open - 10)], M5StructuralRelation.HigherLow);
        var prior = Swing(0);
        var current = Swing(20);
        Assert.True(Independent(prior, current, T(0), T(10)));
        Assert.False(Independent(prior, current, T(1), T(10)));
        Assert.False(Independent(prior, current, T(0), T(9)));
        Assert.False(Independent(prior, current with { Previous = [prior.Pivot] }, T(0), T(10)));
        Assert.False(Independent(prior, current, T(0), T(30)));
        Assert.False(Independent(prior, Swing(10), T(0), T(10)));
        Assert.False(Independent(prior with { Pivot = prior.Pivot with { SimultaneousHighAndLow = true } },
            current, T(0), T(10)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InvertedZoneMustMatchAndCannotBeLostAtEquality(bool sell)
    {
        Candle M5(int i, decimal h, decimal l, decimal close)
        {
            var mark = Bar(i, close, h, l, close, sell).Candle;
            return new(mark.ProviderId, mark.Symbol, new(5, TimeframeUnit.Minute), T(i), T(i + 5),
                mark.Open, mark.High, mark.Low, mark.Close, null);
        }
        Candle[] bars = [M5(-20, 110, 105, 106), M5(-15, 106, 99, 100), M5(-10, 103, 99, 101),
            M5(-5, 109, 101, 107), M5(0, 108, 101, 103), M5(5, 105, 100, 102)];
        var five = new CandleSeries(bars[0].ProviderId, bars[0].Symbol, bars[0].Timeframe, bars);
        var id = new EvaluateM5FvgCandidateUseCase().Execute(new(five, T(-20), T(0),
            M5FvgProfile.MiddleCloseConfirmation, "packet")).Zones.First().Formation.Id;
        Assert.Null(Inversion(five, T(5), id, T(0), !sell, "packet").InvalidationUtc);
        Assert.Equal(T(10), Inversion(five, T(10), id, T(0), !sell, "packet").InvalidationUtc);
        Assert.Throws<InvalidDataException>(() => Inversion(five, T(10), id, T(5), !sell, "packet"));
        Assert.Throws<InvalidOperationException>(() => Inversion(five, T(10), "other", T(0), !sell, "packet"));
    }

    private static readonly DateTimeOffset Start = T(15);

    private static NasdaqObservedCandle FiveBar(int i, decimal low, decimal close, decimal high = 110,
        bool sell = false, int size = 5)
    {
        var end = Start.AddMinutes(size * i);
        decimal P(decimal price) => sell ? 200 - price : price;
        return new(new(new("oanda-global-markets-mt5-demo"), new("US100"), new(size, TimeframeUnit.Minute),
            end.AddMinutes(-size), end, P(close), P(sell ? low : high), P(sell ? high : low),
            P(close), null), end, $"M{size}/{i}");
    }

    private static ScOriginBinding Sc(bool sell = false)
    {
        var previous = FiveBar(-3, 95, 97, 100, sell);
        var active = FiveBar(-1, 90, 96, sell: sell);
        return new("key", "cross", "sc", "packet", sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish,
            [FiveBar(-2, 93, 97, sell: sell), active], FiveBar(0, 96, 105, sell: sell),
            new(100, sell ? "Low" : "High", [previous.Candle], previous.AvailableAtUtc, previous.AvailableAtUtc,
                active.Candle.OpenTimeUtc));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ScWickIsNotTheExitAndLaterCloseCannotLeak(bool sell)
    {
        var binding = Sc(sell);
        NasdaqObservedCandle[] rows = [FiveBar(1, 89, 94, sell: sell), FiveBar(2, 88, 90, sell: sell),
            FiveBar(3, 86, 89, sell: sell)];
        DateTimeOffset? Loss(int i, ScOriginPolicy policy) =>
            NasdaqScOrigin.Evaluate(binding, policy, rows, rows[i].AvailableAtUtc).Lost;
        Assert.Equal(T(20), Loss(0, ScOriginPolicy.B2));
        Assert.Null(Loss(1, ScOriginPolicy.B1));
        Assert.Equal(T(30), Loss(2, ScOriginPolicy.B1));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void NewBracketChangesInitialRiskWithoutChangingTheUnderlyingPoints(bool sell)
    {
        var path = Path(sell);
        var trade = Trade(sell);
        var alternate = trade with { Stop = sell ? 120 : 80, StopPivotId = "independent" };
        RiskExit Evaluate(NasdaqResearchSimulationOutcome initial) => Static("A2", "setup",
            NasdaqResearchTradeSimulation.ResolveOutcome(initial, T(4), path), path, T(4));
        var a = Evaluate(trade);
        var b = Evaluate(alternate);
        Assert.Equal(a.Points, b.Points);
        Assert.Equal(a.Risk * 2, b.Risk);
        Assert.Equal(a.GrossR / 2, b.GrossR);
        var first = FiveBar(0, 90, 95, sell: sell).Candle;
        var pivot = new M5StructuralPivot("old", sell ? M5StructuralPivotKind.High : M5StructuralPivotKind.Low,
            sell ? 110 : 90, T(10), T(15), T(20), "1/1", false);
        var five = new CandleSeries(first.ProviderId, first.Symbol, first.Timeframe,
            [first, FiveBar(1, 92, 97, sell: sell).Candle, FiveBar(2, 89, 91, sell: sell).Candle,
             FiveBar(3, 88, 89, sell: sell).Candle]);
        string? Check(int signal, int entry) => NasdaqSessionAttemptReservationV2.CheckStop(
            pivot, !sell, T(signal), five, T(entry));
        Assert.Equal("ConfirmedProtectiveStopUnavailable", Check(19, 20));
        Assert.Null(Check(20, 25));
        Assert.Equal("SelectedProtectiveStopInvalidated", Check(25, 30));
    }
}
