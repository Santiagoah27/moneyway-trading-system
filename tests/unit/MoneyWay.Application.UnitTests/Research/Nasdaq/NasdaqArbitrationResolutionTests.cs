using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqArbitrationResolution;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqArbitrationResolutionTests
{
    private static readonly DateTimeOffset Close = new(2026, 7, 8, 13, 35, 0, TimeSpan.Zero);

    private static NasdaqDownstreamReport Tied(bool sell)
    {
        var rows = NasdaqCausalCrossingM5BindingTests.Fixture(sell, true, 1, 106).ToArray();
        var h = NasdaqH4DirectionalCompatibility.Evaluate(Close, H4ClockBasis.DevelopmentNominalPlusThree, [], "fixture");
        var prep = h with { AsOfUtc = Close.AddMinutes(-35) };
        var day = new DateOnly(2026, 7, 8);
        var frame = new NasdaqIntegratedPrefix(day, Close, 5, NasdaqIntegratedCoverage.StrictDevelopment,
            "fixture", rows, prep, h, h);
        var trace = NasdaqIntegratedCausalLifecycle.Run(day, new(frame.Coverage), Close, [frame]);
        return NasdaqIntegratedDownstream.Run(trace, sell ? "AH" : "AL", [frame], Close);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SameSetupKeepsBothObligationsAndCannotReserve(bool sell)
    {
        var report = Tied(sell);
        var decision = Resolve(report.Source, Close);
        Assert.True(decision.Shared && decision.Independent);
        Assert.Equal("EqualCloseUnknownOrder", decision.Ordering);
        Assert.False(decision.GrantsStrategicProgression || decision.CanonicalAdmissionPermitted || decision.AttemptReserved);
        var sc = report.Branches.Single(b => b.Trigger.Kind == M5ConfirmationKind.StructuralChange);
        var inv = report.Branches.Single(b => b.Trigger.Kind == M5ConfirmationKind.IFVG);
        Assert.Equal("ScInvalidationUndefined", sc.TriggerValidity);
        Assert.Contains(inv.Cuts.Single().Diagnostics, d => d.Reason == "OriginatingInvertedZone");
        Assert.Equal("TriggerArbitrationUnresolved", NasdaqIntegratedEntry.Evaluate(report, Close).State);
        Assert.False(Resolve(report.Source with { Crossing = null }, Close).Independent);
        Assert.False(Resolve(report.Source, Close.AddTicks(-1)).Independent);
        var invalid = inv.Cuts.Single() with { State = "TriggerContextInvalidated", AsOfUtc = Close.AddMinutes(5) };
        var updated = inv with { Cuts = [inv.Cuts.Single(), invalid, invalid with
            { State = "WaitingForContinuationFvg", AsOfUtc = Close.AddMinutes(10) }] };
        var after = report with { Branches = [sc, updated] };
        Assert.Null(Observe(after, sc, Close.AddMinutes(10)).Invalidated);
        Assert.Equal(invalid.AsOfUtc, Observe(after, updated, Close.AddMinutes(10)).Invalidated);
        Assert.Equal(Observe(report, inv, Close), Observe(after, updated, Close));
    }

    [Theory]
    [InlineData(M5ConfirmationKind.StructuralChange)]
    [InlineData(M5ConfirmationKind.IFVG)]
    public void FirstNeedsClosedCompletePrefixAndStrictSupport(M5ConfirmationKind kind)
    {
        var branches = Tied(false).Branches;
        var first = branches.Single(b => b.Trigger.Kind == kind).MarketEvent.Assertions.First();
        var second = branches.Single(b => b.Trigger.Kind != kind).MarketEvent.Assertions.First();
        var time = Close.AddMinutes(5);
        var c = second.Evidence.Candle;
        var later = second with { AvailableAtUtc = time, Evidence = second.Evidence with
        {
            ConfirmedAtUtc = time, Candle = new Candle(c.ProviderId, c.Symbol, c.Timeframe, Close, time,
                c.Open, c.High, c.Low, c.Close, c.Volume)
        } };
        Assert.Equal(kind.ToString(), First(time, [later, first], true));
        Assert.Equal(kind.ToString(), First(Close, [later, first, first], true));
        Assert.Equal("Unavailable", First(Close.AddTicks(-1), [first], true));
        Assert.Equal("IncompletePrefix", First(time, [first], false));
        Assert.Equal("LateSupport", First(time, [first with { AvailableAtUtc = time }, later], true));
        Assert.Equal("EqualCloseUnknownOrder", First(Close, [first, second], true));
        Assert.Equal("Unverified", First(Close, [first with { Context = null }], true));
    }

    [Fact]
    public void EqualPricesDoNotUnifyDifferentObligationsOrCandidates()
    {
        var key = new ArbitrationDecisionKey("AL", "anchor", "SC", "reference", "unresolved", "zone",
            Close, "signal", "stop", new(M5FvgDirection.Bullish, 100, 90, 120, 10, 20, 2));
        Assert.Equal("NoDecision", Reconcile([key], Close.AddTicks(-1)));
        Assert.Equal("SingleIdentityOnly", Reconcile([key, key], Close));
        Assert.Equal("BranchConflict", Reconcile([key, key with { Event = "IFVG" }], Close));
        Assert.Equal("BranchConflict", Reconcile([key, key with { Reference = "different" }], Close));
        Assert.Equal("BranchConflict", Reconcile([key, key with { Geometry = key.Geometry with { Stop = 89 } }], Close));
        Assert.Equal("CompetingCandidates", Reconcile([key, key with { Candidate = "LL" }], Close));
    }
}
