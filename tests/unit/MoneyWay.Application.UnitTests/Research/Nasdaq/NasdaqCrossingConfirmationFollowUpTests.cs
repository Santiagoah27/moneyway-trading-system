using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqCrossingConfirmationFollowUpTests
{
    private static readonly DateOnly Day = new(2026, 7, 8);
    private static readonly DateTimeOffset Open = new(2026, 7, 8, 13, 30, 0, TimeSpan.Zero);

    private static NasdaqFollowUpCut Cut(int minute, int confirm = 15, int close = 108, bool gap = false,
        bool cancel = false, Func<IEnumerable<NasdaqObservedCandle>, IEnumerable<NasdaqObservedCandle>>? edit = null)
    {
        NasdaqObservedCandle Change(NasdaqObservedCandle row)
        {
            var c = row.Candle;
            var start = (int)(c.OpenTimeUtc - Open).TotalMinutes;
            if (start < 5) return row;
            var high = cancel && start is >= 5 and < 10 ? 151 : 105;
            var last = 100;
            if (start >= confirm - 5 && start < confirm)
            {
                high = Math.Max(high, close);
                if (c.CloseTimeUtc == Open.AddMinutes(confirm)) last = close;
            }
            return row with { Candle = new Candle(c.ProviderId, c.Symbol, c.Timeframe, c.OpenTimeUtc,
                c.CloseTimeUtc, 100, high, 95, last, null) };
        }
        var rows = NasdaqCausalCrossingM5BindingTests.Fixture(gap: gap, crossing: 1,
            close: confirm == 5 ? close : 100, duration: Math.Max(20, minute)).Select(Change);
        return NasdaqCrossingConfirmationFollowUp.Evaluate(Day, Open.AddMinutes(minute), minute, "AL",
            new("oanda-global-markets-mt5-demo"), new("US100"), edit?.Invoke(rows) ?? rows, "synthetic");
    }

    [Theory]
    [InlineData(5, 108, false, true, false)]
    [InlineData(15, 108, false, true, false)]
    [InlineData(15, 102, true, false, true)]
    [InlineData(15, 108, true, true, true)]
    public void FirstCompatibleCloseRetainsAnchorAndAllBranches(int minute, int close, bool gap, bool sc, bool inversion)
    {
        IEnumerable<NasdaqFollowUpCut> Prefixes()
        {
            for (var t = 5; t <= minute; t += 5) yield return Cut(t, minute, close, gap);
            throw new InvalidOperationException("Read past the first confirmation.");
        }
        var result = NasdaqCrossingConfirmationFollowUp.Follow(Day, Prefixes());
        Assert.Equal("DocumentaryConfirmation", result.Stop);
        var first = result.FirstCompatible!;
        Assert.Equal(minute / 5, result.Cuts.Count);
        Assert.Equal(Open, first.Binding.Anchor!.Candle.OpenTimeUtc);
        Assert.Equal(Open.AddMinutes(minute), first.EvaluatedM5!.Candle.CloseTimeUtc);
        Assert.Equal(sc, first.Arbitration.StructuralChanges.Count > 0);
        Assert.Equal(inversion, first.Arbitration.Inversions.Count > 0);
        Assert.Equal(sc && inversion, first.Arbitration.ArbitrationUnresolved);
        Assert.All(first.Binding.Claims!.Where(c => c.Kind == M5ConfirmationKind.IFVG), c => Assert.NotNull(c.OriginZone));
        Assert.Null(result.FirstStrategicallyEligible);
        Assert.Equal("unresolved", result.CandidateValidity);
        Assert.False(result.GrantsStrategicProgression);
    }

    [Fact]
    public void InterruptionsAndOppositeTakesCannotBeBypassed()
    {
        NasdaqFollowUpReport Run(NasdaqFollowUpCut next) =>
            NasdaqCrossingConfirmationFollowUp.Follow(Day, [Cut(5), next, Cut(15)]);
        Assert.Equal("OppositeTakeObserved", Run(Cut(10, cancel: true)).Stop);
        Assert.Equal("MaterialEventsAtSameCut", Run(Cut(10, 10, cancel: true)).Stop);
        Assert.Equal("MissingM5Cut", Run(Cut(15)).Stop);
        Assert.Equal("InsufficientCoverage", Run(Cut(10, edit: rows => rows.Where(r => r.EvidenceId != "1/6"))).Stop);
        Assert.Equal("InsufficientCoverage", Run(Cut(10, edit: rows => rows.Select(r => r.EvidenceId == "5/5"
            ? r with { AvailableAtUtc = Open.AddMinutes(11) } : r))).Stop);
        Assert.Equal("ChangedEvidence", Run(Cut(10, edit: rows => rows.Select(r => r.EvidenceId == "5/-5"
            ? r with { EvidenceId = "replacement" } : r))).Stop);
    }

    [Fact]
    public void FutureEvidenceAndExclusiveBoundaryNeverSupplyAConfirmation()
    {
        Assert.Equal(JsonSerializer.Serialize(Cut(5)), JsonSerializer.Serialize(Cut(5,
            edit: rows => rows.Where(r => r.AvailableAtUtc <= Open.AddMinutes(5)))));
        var result = NasdaqCrossingConfirmationFollowUp.Follow(Day, [Cut(180, 180)]);
        Assert.Equal("ExclusiveWindowEnd", result.Stop);
        Assert.Empty(result.Cuts);
        Assert.Null(result.FirstCompatible);
    }
}
