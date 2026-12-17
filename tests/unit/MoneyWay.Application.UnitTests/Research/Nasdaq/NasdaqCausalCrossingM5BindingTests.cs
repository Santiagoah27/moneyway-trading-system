using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqCausalCrossingM5BindingTests
{
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly DateOnly Day = new(2026, 7, 8);
    private static readonly DateTimeOffset Open = new(2026, 7, 8, 13, 30, 0, TimeSpan.Zero);

    private static CrossingM5Binding Evaluate(IEnumerable<NasdaqObservedCandle> rows, int minutes = 5, bool high = false) =>
        NasdaqCausalCrossingM5Binding.Evaluate(Day, Open.AddMinutes(minutes), Provider, Symbol, rows, "synthetic-binding")
            .Bindings.Single(b => b.Category == (high ? "AH" : "AL"));

    internal static IEnumerable<NasdaqObservedCandle> Fixture(bool high = false, bool gap = false,
        int crossing = 0, int close = 108, int duration = 5)
    {
        NasdaqObservedCandle Bar(int start, int length, int top = 105, int bottom = 95, int last = 100, int first = 100)
        {
            var frame = length == 60 ? new Timeframe(1, TimeframeUnit.Hour) : new Timeframe(length, TimeframeUnit.Minute);
            var end = Open.AddMinutes(start + length);
            var candle = new Candle(Provider, Symbol, frame, Open.AddMinutes(start), end,
                high ? 200 - first : first, high ? 200 - bottom : top, high ? 200 - top : bottom,
                high ? 200 - last : last, null);
            return new(candle, end, $"{length}/{start}");
        }
        for (var i = -930; i < -30; i += 60) yield return Bar(i, 60, 150, 90);
        for (var i = -390; i < duration; i++)
        {
            var start = i - (i % 5 + 5) % 5;
            var eventBar = start == crossing / 5 * 5;
            NasdaqObservedCandle Row(int length)
            {
                if (gap && start == -20) return Bar(i, length, 106, 101, 103, 103);
                if (gap && start == -15) return Bar(i, length, 105, 96, 99);
                if (gap && start == -10) return Bar(i, length, 100, 95, 99);
                if (!eventBar) return Bar(i, length);
                return Bar(i, length, Math.Max(105, close), length == 5 || i == crossing ? 89 : 95,
                    length == 5 || i == start + 4 ? close : 100);
            }
            yield return Row(1);
            if (i == start) yield return Row(5);
        }
    }

    [Theory]
    [InlineData(false, false, 108, true, false)]
    [InlineData(true, false, 108, true, false)]
    [InlineData(false, true, 102, false, true)]
    [InlineData(true, true, 102, false, true)]
    [InlineData(false, true, 108, true, true)]
    [InlineData(false, false, 100, false, false)]
    public void BranchesUseStrictCompatibleCloses(bool high, bool gap, int close, bool sc, bool inversion)
    {
        var b = Evaluate(Fixture(high, gap, close: close), high: high);
        Assert.Equal(sc, b.Claims!.Any(c => c.Kind == M5ConfirmationKind.StructuralChange));
        Assert.Equal(inversion, b.Claims!.Any(c => c.Kind == M5ConfirmationKind.IFVG));
        Assert.Equal(sc && inversion, b.ArbitrationUnresolved);
        Assert.Equal(sc || inversion ? CrossingM5Order.CrossingBeforeConfirmation : CrossingM5Order.ConfirmationUnavailable, b.Order);
        Assert.All(b.Claims!, c =>
        {
            Assert.Equal(high ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, c.Direction);
            Assert.Equal(Open.AddMinutes(5), c.ConfirmedAtUtc);
            if (c.FrozenStructuralReference is { } reference) Assert.True(reference.AvailableAtUtc <= Open);
        });
        Assert.False(b.GrantsTradeEligibility);
        Assert.Null(b.TriggerFormationUtc);
    }

    [Fact]
    public void OnlyTheExactConditionalSlotMayBeAbsentAndStrictCallersStillRequireIt()
    {
        var full = Fixture(gap: true).ToArray();
        var preparation = Open.AddMinutes(-30);
        var first = preparation.AddHours(-15);
        var rows = full.Where(r => r.Candle.OpenTimeUtc != first).ToArray();
        Assert.Equal(CrossingM5Order.InsufficientCoverage, Evaluate(rows).Order);
        Assert.Equal(CrossingM5Order.CrossingBeforeConfirmation, Evaluate(full).Order);

        CrossingM5Binding Conditional(NasdaqObservedCandle[] input)
        {
            var h1 = new Timeframe(1, TimeframeUnit.Hour);
            var hours = new CandleSeries(Provider, Symbol, h1,
                input.Where(r => r.Candle.Timeframe == h1 && r.AvailableAtUtc <= preparation).Select(r => r.Candle));
            var inventory = NasdaqPreparedH1Inventory.Build(hours, Day, preparation,
                [new(first.AddHours(1), preparation)], new HashSet<DateTimeOffset>(),
                NasdaqPreparedH1Inventory.ConditionalClosureId, NasdaqPreparedH1Inventory.ConditionalClosureId);
            return NasdaqCausalCrossingM5Binding.EvaluatePrepared(Day, Open.AddMinutes(5), Provider, Symbol, input,
                "synthetic-conditional", inventory).Bindings.Single(b => b.Category == "AL");
        }

        var valid = Conditional(rows);
        foreach (var (provider, symbol) in new[] { (new MarketDataProviderId("other"), Symbol), (Provider, new MarketSymbol("OTHER")) })
        {
            var wrong = NasdaqCausalCrossingM5Binding.Evaluate(Day, Open.AddMinutes(5), provider, symbol, full, "wrong-source");
            Assert.All(wrong.Bindings, b => Assert.Equal(CrossingM5Order.InsufficientCoverage, b.Order));
        }
        Assert.True(valid.ArbitrationUnresolved);
        Assert.Equal(CrossingM5Order.CrossingBeforeConfirmation, valid.Order);
        Assert.Equal(CrossingM5Order.InsufficientCoverage, Conditional(full).Order);
        foreach (var missing in new[] { "60/-870", "1/1", "5/0" })
            Assert.Equal(CrossingM5Order.InsufficientCoverage, Conditional(rows.Where(r => r.EvidenceId != missing).ToArray()).Order);
        Assert.Equal(CrossingM5Order.InsufficientCoverage, Conditional(full.Where(r => r.EvidenceId != "60/-870").ToArray()).Order);
        Assert.Equal(CrossingM5Order.InsufficientCoverage,
            Conditional(rows.Where(r => r.Candle.OpenTimeUtc > first.AddHours(2)).ToArray()).Order);
        Assert.Equal(CrossingM5Order.InsufficientCoverage, Conditional(rows.Select(r => r.EvidenceId == "60/-870"
            ? r with { AvailableAtUtc = preparation.AddSeconds(1) } : r).ToArray()).Order);
        var future = Fixture(duration: 10).Where(r => r.Candle.OpenTimeUtc >= Open.AddMinutes(5));
        Assert.Equal(JsonSerializer.Serialize(valid), JsonSerializer.Serialize(Conditional([.. rows, .. future])));
    }

    [Fact]
    public void LastMinuteSharesBoundaryAndRequiresHumanEvidence()
    {
        var b = Evaluate(Fixture(crossing: 4));
        Assert.Equal(CrossingM5Order.OrderingUnresolved, b.Order);
        Assert.True(b.HumanValidationRequired);
        Assert.Equal(Open.AddMinutes(5), b.FirstSupportingCutUtc);
    }

    [Fact]
    public void ClosedAnchorAndItsPrefixMustBeAvailable()
    {
        var rows = Fixture(gap: true).ToArray();
        var early = Evaluate(rows, 1);
        Assert.Null(early.Anchor);
        Assert.Equal(Open.AddMinutes(1), early.FirstSupportingCutUtc);
        Assert.Equal(JsonSerializer.Serialize(early),
            JsonSerializer.Serialize(Evaluate(rows.Where(r => r.AvailableAtUtc <= Open.AddMinutes(1)), 1)));
        foreach (var id in new[] { "5/-5", "5/-15", "1/1", "60/-930" })
            Assert.Equal(CrossingM5Order.InsufficientCoverage, Evaluate(rows.Where(r => r.EvidenceId != id)).Order);
        var late = rows.Select(r => r.EvidenceId == "5/0" ? r with { AvailableAtUtc = Open.AddSeconds(305) } : r);
        Assert.Equal(CrossingM5Order.InsufficientCoverage, Evaluate(late).Order);
        Assert.Equal(Open.AddSeconds(305), Evaluate(late.Append(Fixture(duration: 6).Single(r => r.EvidenceId == "1/5")), 6)
            .ConfirmationSupportingCutUtc);
        var stale = rows.Select(r => r.EvidenceId == "5/-5" ? r with { AvailableAtUtc = Open.AddSeconds(1) } : r);
        Assert.Equal(CrossingM5Order.InsufficientCoverage, Evaluate(stale).Order);
    }

    [Fact]
    public void FutureRowsCannotChangeClosedClaimsOrSupplyAnEarlierGap()
    {
        var rows = Fixture(gap: true, duration: 15).ToArray();
        var prefix = rows.Where(r => r.AvailableAtUtc <= Open.AddMinutes(5));
        Assert.Equal(JsonSerializer.Serialize(Evaluate(prefix)), JsonSerializer.Serialize(Evaluate(rows)));
        var missing = rows.Where(r => r.EvidenceId != "5/-15");
        Assert.Equal(CrossingM5Order.InsufficientCoverage, Evaluate(missing).Order);
    }

    [Fact]
    public void ExclusiveEndAdmitsNeitherClosingConfirmationNorFinalMinuteCrossing()
    {
        var b = Evaluate(Fixture(crossing: 175, duration: 180), 180);
        Assert.Equal(CrossingM5Order.ConfirmationUnavailable, b.Order);
        Assert.Null(b.ConfirmationSupportingCutUtc);
        Assert.Equal(CrossingM5Order.NoDemonstratedCrossing, Evaluate(Fixture(crossing: 179, duration: 180), 180).Order);
    }
}
