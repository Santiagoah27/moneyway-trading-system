using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqIntegratedCausalLifecycleTests
{
    private static readonly DateOnly Day = new(2026, 7, 8);
    private static readonly DateTimeOffset Open = new(2026, 7, 8, 13, 30, 0, TimeSpan.Zero);
    private static readonly NasdaqIntegratedConfiguration Configuration = new(NasdaqIntegratedCoverage.StrictDevelopment);

    private static NasdaqIntegratedPrefix Frame(int minute, int close = 100, bool gap = false, int contact = -1,
        bool extend = false, string? missing = null, int crossing = 1)
    {
        var at = Open.AddMinutes(minute);
        NasdaqObservedCandle Edit(NasdaqObservedCandle row)
        {
            var c = row.Candle;
            var t = (int)(c.OpenTimeUtc - Open).TotalMinutes;
            if (t < 0) return row;
            var five = c.Timeframe == new Timeframe(5, TimeframeUnit.Minute);
            var touch = contact >= t && contact < t + (five ? 5 : 1);
            var low = extend && t is >= 5 and < 10 ? 88 : c.Low;
            var high = touch ? 150 : c.High;
            return row with { Candle = new Candle(c.ProviderId, c.Symbol, c.Timeframe, c.OpenTimeUtc, c.CloseTimeUtc,
                c.Open, high, low, c.Close, c.Volume) };
        }
        var rows = NasdaqCausalCrossingM5BindingTests.Fixture(gap: gap, crossing: crossing, close: close, duration: 20)
            .Where(r => r.EvidenceId != missing).Select(Edit).ToArray();
        NasdaqH4DirectionReport H4(DateTimeOffset time) => NasdaqH4DirectionalCompatibility.Evaluate(time,
            H4ClockBasis.DevelopmentNominalPlusThree, [], "fixture");
        return new(Day, at, minute, Configuration.Coverage, "fixture", rows, H4(Open.AddMinutes(-30)), H4(at), H4(at));
    }

    private static NasdaqIntegratedTrace Run(params NasdaqIntegratedPrefix[] frames) =>
        NasdaqIntegratedCausalLifecycle.Run(Day, Configuration, frames[^1].AsOfUtc, frames);

    private static NasdaqIntegratedReference Low(NasdaqIntegratedTrace trace) =>
        trace.Steps[^1].References.Single(r => r.Category == "AL");

    [Theory]
    [InlineData(false, 108, 1, 0)]
    [InlineData(true, 102, 0, 1)]
    [InlineData(true, 106, 1, 1)]
    [InlineData(true, 108, 2, 1)]
    public void DocumentaryArbitrationNeverAuthorizesStrategy(bool gap, int close, int sc, int inversion)
    {
        var trace = Run(Frame(5, close, gap));
        var lane = Low(trace);
        Assert.Equal(sc, lane.Persistence!.Arbitration.StructuralChanges.Count);
        Assert.Equal(inversion, lane.Persistence.Arbitration.Inversions.Count);
        Assert.Equal(sc + inversion == 1, lane.DocumentaryReady);
        if (sc == 1 && inversion == 1)
            Assert.Equal("BranchSpecificRequirements", lane.TriggerDependent!.Reason);
        Assert.Equal(H4Compatibility.InsufficientCoverage, lane.Window);
        Assert.Contains("H4/HumanDirectionRequired", lane.Blockers);
        Assert.False(lane.GrantsStrategicProgression);
        Assert.False(trace.EntryAuthorized);
        Assert.False(trace.CanonicalAdmissionPermitted);
    }

    [Fact]
    public void SelectionIsFrozenAcrossRevisionsAndExactContactCancels()
    {
        var trace = Run(Frame(2), Frame(5), Frame(10, extend: true), Frame(15, contact: 12, extend: true));
        var lanes = trace.Steps.Select(s => s.References.Single(r => r.Category == "AL")).ToArray();
        Assert.Single(lanes.Select(l => l.CandidateId).Distinct());
        Assert.Null(lanes[0].Target);
        Assert.Equal(150m, lanes[1].Target!.Selected!.Price);
        Assert.Equal(Open.AddMinutes(5), lanes[1].Target!.Selected!.SelectedAtUtc);
        Assert.True(lanes[2].Replaced);
        Assert.Same(lanes[1].Target!.Selected, lanes[^1].Target!.Selected);
        Assert.Equal("ActiveTargetReached", lanes[^1].Progress);
        Assert.True(lanes[^1].Invalidation!.Confirmed);
        Assert.False(lanes[^1].DocumentaryReady);
        Assert.Equal("1/12", lanes[^1].Target!.Contact!.EvidenceId);
    }

    [Fact]
    public void ConsumedTargetsCannotBeReselectedAndEqualityDoesNotPass()
    {
        var lane = Low(Run(Frame(5, contact: 3)));
        Assert.Equal("TargetReachedBeforeSelection", lane.Target!.Status);
        Assert.Null(lane.Target.Selected);
        Assert.Contains("TargetReachedBeforeSelection", lane.Blockers);
        var equal = Low(Run(Frame(5, crossing: 0)));
        Assert.Equal("StructuralAvailabilityUnavailable", equal.Progress);
        Assert.False(equal.DocumentaryReady);
    }

    [Fact]
    public void ContactAtRevisionBoundaryIsNotAssignedAnIntrabarOrder()
    {
        var lane = Low(Run(Frame(5), Frame(10, extend: true, contact: 9)));
        Assert.Equal("TargetOrderUnresolved", lane.Progress);
        Assert.False(lane.Invalidation!.Confirmed);
        Assert.False(lane.DocumentaryReady);
    }

    [Fact]
    public void CausalPrefixIsRepeatableAndGapsAndBoundaryStop()
    {
        var first = Frame(5);
        var prefix = first with { Rows = first.Rows.Where(r => r.AvailableAtUtc <= first.AsOfUtc).ToArray() };
        var a = JsonSerializer.Serialize(Run(prefix));
        Assert.Equal(a, JsonSerializer.Serialize(Run(first)));
        Assert.Equal(a, JsonSerializer.Serialize(NasdaqIntegratedCausalLifecycle.Run(Day, Configuration,
            first.AsOfUtc, [first, Frame(10, extend: true)])));
        foreach (var id in new[] { "1/2", "5/0", "60/-930" })
            Assert.Equal("InsufficientCoverage", Run(Frame(5, missing: id)).Stop);
        var end = Run(Frame(180));
        Assert.Equal("ExclusiveWindowEnd", end.Stop);
        Assert.Empty(end.Steps);
    }
}
