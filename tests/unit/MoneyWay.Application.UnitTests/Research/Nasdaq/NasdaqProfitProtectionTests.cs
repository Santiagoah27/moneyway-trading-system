using static MoneyWay.Application.Research.Nasdaq.NasdaqProfitProtection;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqStructuralBreakEven;
using static MoneyWay.Application.Research.Nasdaq.BreakEvenArm;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqProfitProtectionTests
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
    [InlineData(false)]
    [InlineData(true)]
    public void OppositeSidesProtectOnlyAfterObservedContact(bool sell)
    {
        var trade = Trade(sell);
        var rows = new[] { Bar(0, 100, 104, 92, 103, sell), Bar(1, 103, 105, 98, 103, sell),
            Bar(2, 103, 104, 99, 103, sell), Bar(3, 103, 120, 102, 116, sell) };
        Assert.Null(Run(C2, trade, Mid(sell), rows, T(1)).EffectiveFromUtc);
        var direct = Run(C2, trade, Mid(sell), rows, T(3));
        Assert.Equal(T(2), direct.EffectiveFromUtc);
        Assert.Equal(0, direct.Outcome.GrossR);
        Assert.Equal(trade.Stop, direct.Outcome.Stop);
        Assert.Equal(10, direct.InitialRisk);
        Assert.Equal(direct, Run(C2, trade, direct.Level, rows, T(4)));
        Assert.Equal(2, Run(A2, trade, Mid(sell), rows, T(4)).Outcome.GrossR);
        var candles = rows.Select(x => x.Candle);
        Assert.Equal(0, ProtectedSuffix(trade, T(2), candles, T(4)).R);
        Assert.Equal(2, ProtectedSuffix(trade, T(3), candles, T(4)).R);
        Assert.Null(ProtectedSuffix(trade, T(2), candles.Skip(3), T(4)).R);
        Assert.Null(ProtectedSuffix(trade, T(2), candles, T(2)).R);
        Assert.Equal(-0.2m, ProtectedSuffix(trade, T(2), [Bar(2, 98, 120, 90, 105, sell).Candle], T(3)).R);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RequireNewActiveSideAndStrictlyLaterConfirmation(bool sell)
    {
        var pivot = new M5StructuralPivot("new", sell ? M5StructuralPivotKind.High : M5StructuralPivotKind.Low,
            100, T(0), T(5), T(10), "original", false);
        bool Eligible(M5StructuralPivot? p) => Supports(p, Trade(sell), T(9), T(10));
        Assert.True(Eligible(pivot));
        Assert.False(Supports(pivot, Trade(sell), T(10), T(10)));
        Assert.False(Eligible(null));
        Assert.False(Eligible(pivot with { Id = "sl" }));
        Assert.False(Eligible(pivot with { SimultaneousHighAndLow = true }));
        Assert.False(Eligible(pivot with { ConfirmedAtUtc = T(15) }));
        Assert.False(Eligible(pivot with { Price = sell ? 101 : 99 }));
        Assert.False(Eligible(pivot with { Kind = sell ? M5StructuralPivotKind.Low : M5StructuralPivotKind.High }));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SameMinutePassiveTargetsNeverTriggerRetroactiveProtection(bool sell)
    {
        var trade = Trade(sell);
        var near = trade with { Target = Mid(sell).Price };
        var rows = new[] { Bar(0, 100, 120, 99, 114, sell) };
        var direct = Run(C2, trade, Mid(sell), rows, T(1));
        Assert.Null(direct.EffectiveFromUtc);
        var first = Leg(Run(A1, near, Mid(sell), rows, T(1)));
        var total = Split("D+B1", first, new("B1", [Leg(direct)], null, null), 0.5m);
        Assert.Equal(1.25m, total.GrossR);
        Assert.Equal(0.25m, total.PartialRealized);
        Assert.Equal(T(1), total.Through);
        var ambiguous = Bar(0, 100, 120, 90, 101, sell);
        var uncertain = Leg(Run(C2, trade, Mid(sell), [ambiguous], T(1)));
        Assert.Null(uncertain.R);
        Assert.Equal(-1, uncertain.Lower);
        Assert.Equal(2, uncertain.Upper);
        var conflict = ProtectedSuffix(trade, T(1), [Bar(1, 106, 120, 90, 110, sell).Candle], T(2));
        Assert.Null(conflict.R);
        Assert.Equal(0, conflict.Lower);
        Assert.Equal(2, conflict.Upper);
    }

    [Theory]
    [InlineData(25)]
    [InlineData(50)]
    [InlineData(75)]
    public void OneRiskAndOneIncompletePositionUntilRemainderCloses(int fraction)
    {
        var f = fraction / 100m;
        var stop = new ProfitLeg(1, "StopLoss", T(4), -1, -1, -1, "initial");
        var prior = new ProfitExit("B", [stop], null, null);
        var win = new ProfitLeg(1, "TakeProfit", T(1), 2, 2, 2, "A");
        Assert.Equal(-1, Split("D", stop, prior, f).GrossR);
        Assert.Single(Split("D", null, prior, f).Legs);
        var both = Split("D", win, prior, f);
        Assert.Equal(1, both.Legs.Sum(x => x.Volume));
        Assert.Equal(f * 2 - (1 - f), both.GrossR);
        var pending = Split("D", win, prior with { Legs = [new(1, "Incomplete", T(3), null, null, null, "cut")] }, f);
        Assert.Null(pending.GrossR);
        Assert.Equal(2 * f, pending.PartialRealized);
        Assert.Equal("Incomplete", pending.Status);
        Assert.Throws<ArgumentException>(() => Split("D", win, both, f));
        Assert.Throws<ArgumentException>(() => Split("D", win, prior, 1));
        Assert.Throws<ArgumentException>(() => (prior with { Legs = [stop, stop] }).GrossR);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SelectorUsesOnlyIntactKnownReferencesAndFallsBackToB(bool sell)
    {
        var trade = Trade(sell);
        var signal = new QualitySignal("one", "SC", "trigger", T(-6), T(-5), "attempt", T(-4), T(-3), T(-2),
            T(-1), T(-1), "minute", "sl", trade.Stop!.Value, 100, T(-2), trade.Target!.Value, [], [], null, []);
        var level = new ExitLevel("hour", "H1", Mid(sell).Price!.Value, T(-61), T(-1), true, "Untouched", null, false, []);
        QualityChoice Choice(QualityPolicy p, decimal? price) =>
            new(p, "fixture", new('A', price, ["selected"], "Selected", null), []);
        ProfitContext Select(params ExitLevel[] levels) => Describe(new(signal, levels, [],
            [Choice(QualityPolicy.A, level.Price), Choice(QualityPolicy.B, trade.Target)]), "Conflict", "AH", !sell);
        Assert.Equal("A", Select(level).Selection);
        Assert.Equal("A", Select(level, level with { Id = "future", Known = T(1) }).Selection);
        Assert.Equal("B", Select(level with { FirstContact = T(-2) }).Selection);
        Assert.Equal("B", Select(level with { Frame = "M5" }).Selection);
        Assert.Equal("B", Select(level with { Known = T(0) }).Selection);
        Assert.Equal("B", Select(level with { Price = trade.Target.Value }).Selection);
        Assert.Equal("B", Select().Selection);
    }

    [Fact]
    public void StructuralActivationNeedsContiguousClosedPrefixAndCannotReenter()
    {
        var day = new DateOnly(2026, 8, 7);
        var horizon = T(22);
        var rows = new[] { Bar(-1, 99, 101, 98, 100), Bar(0, 100, 106, 99, 105) }
            .Concat(Enumerable.Range(1, 19).Select(i => Bar(i, 105, 107, i == 10 ? 101 : 103, 105)))
            .Append(Bar(20, 105, 107, 99, 106)).Append(Bar(21, 106, 120, 105, 118)).ToArray();
        var one = new CandleSeries(new("oanda-global-markets-mt5-demo"), new("US100"),
            new(1, TimeframeUnit.Minute), rows.Select(r => r.Candle));
        var bars = Enumerable.Range(-84, 89).Select(j =>
        {
            var low = j switch { -2 => 90, < 0 => 97, 0 or 4 => 99, 2 => 101, _ => 103 };
            return new Candle(one.ProviderId, one.Symbol, new(5, TimeframeUnit.Minute),
                T(j * 5), T(j * 5 + 5), j <= 0 ? 100 : 105, j < 0 ? 101 : 107, low, j < 0 ? 100 : 105, null);
        }).ToArray();
        var context = new ProfitContext(T(-1), "SC", "Buy", "AL", "Conflict", null, T(-5),
            105, 120, 0.5m, 2, 15, [], [], "B");
        V5EconomicRow Control(decimal target)
        {
            var actual = Run(A2, Trade() with { Target = target }, Mid(), rows, horizon).Outcome;
            var path = NasdaqTargetQuality.Excursion(actual, 105, horizon, one.Candles.ToDictionary(c => c.OpenTimeUtc));
            var slot = new ContinuationSlot(T(-1), ["one"], actual.Reason, actual);
            return new("test", new(day, "packet", horizon, NasdaqV4Window.AuditedWindow, NasdaqV4Objective.B,
                1, 1, null, slot, true, []), "one", "SC", path, null);
        }
        var a = Control(105);
        var b = Control(120);
        ProfitAudit Observe(IEnumerable<Candle> five, V5EconomicRow first) =>
            NasdaqProfitProtection.Evaluate(first, b, false, context, one,
                new(one.ProviderId, one.Symbol, new(5, TimeframeUnit.Minute), five), horizon);
        var full = Observe(bars, a);
        var second = full.Exits.Single(e => e.Arm == "B2");
        Assert.Equal(T(20), second.Activation);
        Assert.NotNull(second.Pivot);
        Assert.Equal(T(21), second.Through);
        Assert.Equal(0, second.GrossR);
        Assert.Equal(0.25m, full.Exits.Single(e => e.Arm == "D+B2").GrossR);
        Assert.Equal(1.25m, full.Exits.Single(e => e.Arm == "D50").GrossR);
        Assert.Equal("one", Assert.Single(full.Keys));
        Assert.Equal(T(-1), full.Reservation);
        Assert.Equal(90m, full.Stop);
        Assert.Equal(10m, full.Risk);
        var bounded = Observe(bars[..^1], a);
        Assert.Equal(second.Pivot, bounded.Exits.Single(e => e.Arm == "B2").Pivot);
        var gap = Observe(bars.Where(c => c.CloseTimeUtc != T(15)), a);
        Assert.Equal(T(15), gap.MissingM5);
        Assert.Null(gap.Exits.Single(e => e.Arm == "B2").Activation);
        Assert.Equal(2, gap.Exits.Single(e => e.Arm == "B2").GrossR);
        var swapped = a with { Source = a.Source with { Slot = a.Source.Slot with { Keys = ["another"] } } };
        Assert.Throws<InvalidOperationException>(() => Observe(bars, swapped));
    }
}
