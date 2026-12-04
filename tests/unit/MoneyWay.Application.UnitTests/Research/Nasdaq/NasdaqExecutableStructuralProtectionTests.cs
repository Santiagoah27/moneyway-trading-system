using MoneyWay.Application.MarketData.Replay;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqExecutableStructuralProtectionTests
{
    private static readonly DateTimeOffset Start = new(2025, 5, 6, 11, 55, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Signal = new(2025, 5, 6, 14, 16, 0, TimeSpan.Zero);
    private static readonly NasdaqProtectionSource Source = new(new("oanda-global-markets-mt5-demo"), new("US100"), "OANDA_Global-Demo-1");
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);
    private static readonly M5StructuralPivotProfile Profile = new(1, 1);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void May06FrozenGeometryRemainsButBrokenPivotCannotSupplyProtection(bool sell)
    {
        var fixture = Fixture(sell, breached: true);
        var result = Assess(Frame(fixture, Signal), sell);
        Assert.Equal(Mirror(19743m, sell), result.Structure.Reference!.Selected!.Pivot.Price);
        Assert.True(result.Structure.Reference.OnProtectiveSide);
        Assert.Equal(Start.AddMinutes(25), result.Structure.Reference.Selected.Pivot.ConfirmedAtUtc);
        Assert.Equal(Start.AddMinutes(40), result.Structure.InvalidatingClose!.CloseTimeUtc);
        Assert.Equal(Mirror(19727.9m, sell), result.Structure.InvalidatingClose.Close);
        Assert.Equal(NasdaqStructuralProtectionStatus.Invalidated, result.Structure.Status);
        Assert.Null(result.Structure.Selected);
        Assert.Equal(NasdaqProtectionFeasibilityStatus.NotAssessed, result.Execution.Status);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PriorWickContactDoesNotInvalidateAndClosedFutureBreachCannotChangeDecision(bool sell)
    {
        var fixture = Fixture(sell);
        var extraClose = Bar(Signal.AddMinutes(4), M5, 19726m, 19727.9m, sell);
        var baseline = Assess(Frame(fixture, Signal), sell);
        var withSuffix = Assess(Frame(fixture, Signal, extraClose), sell);
        Assert.Equal(NasdaqStructuralProtectionStatus.Valid, baseline.Structure.Status);
        Assert.Equal(.9m, baseline.Structure.ModeledRiskPoints);
        Assert.Equal(baseline.Structure.Selected, withSuffix.Structure.Selected);
        Assert.Equal(baseline.Execution, withSuffix.Execution);
        Assert.Equal(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, baseline.Execution.Status);

        var later = Assess(Frame(fixture, Signal), sell, assessment: Frame(fixture, Signal.AddMinutes(4), extraClose));
        Assert.Equal(NasdaqStructuralProtectionStatus.Invalidated, later.Structure.Status);
        Assert.Equal("SelectedPivotBreachedBeforeAssessment", later.Structure.Reason);
        Assert.Same(extraClose, later.Structure.InvalidatingClose);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void QuoteSideAndExactMinimumStopDistanceAreMirrored(bool sell)
    {
        var frame = Frame(Fixture(sell), Signal);
        var quote = Quote(sell);
        var exact = Assess(frame, sell, quote: quote, spec: Spec(5));
        Assert.Equal(NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints, exact.Execution.Status);
        Assert.Equal(.5m, exact.Execution.DistanceFromTriggerSide);
        Assert.Equal(Mirror(19743.9m, sell), exact.Execution.QuotedEntry);
        Assert.Equal(Mirror(19743.5m, sell), exact.Execution.StopTriggerSide);
        Assert.Equal(.9m, exact.Execution.QuotedRiskPoints);
        Assert.Equal(quote, exact.Execution.Quote);
        Assert.Equal("MinimumStopDistanceNotMet", Assess(frame, sell, quote: quote, spec: Spec(6)).Execution.Reason);
        var at = sell ? quote with { Ask = Mirror(19743m, true) } : quote with { Bid = 19743m };
        Assert.Equal("StopAtOrBeyondTriggerQuote", Assess(frame, sell, quote: at, spec: Spec(0)).Execution.Reason);
    }

    [Fact]
    public void UsesCorrelatedExecutionEvidenceOnlyWhenQualifiedForTheAssessment()
    {
        var frame = Frame(Fixture(false), Signal);
        var correlated = Mt5CorrelatedExecutionEvidenceTests.Fixture(Signal, 19743.5m, 19743.9m, .1m, .1m, 5);
        NasdaqExecutableStructuralProtectionResult Run(Mt5CorrelatedExecutionInput input) =>
            NasdaqExecutableStructuralProtection.Evaluate(frame, Signal, M5FvgDirection.Bullish, Profile, "synthetic",
                19743.9m, correlatedExecution: input);
        var available = Run(correlated);
        var missing = Run(correlated with { Qualification = null });
        Assert.Equal(NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints, available.Execution.Status);
        Assert.Equal(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, missing.Execution.Status);
        Assert.Equal("CausalQualificationMissing", missing.Execution.Reason);
        Assert.Equal(available.Structure.Selected, missing.Structure.Selected);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ZeroAndWrongSideRiskFailWithoutAConfiguredMinimum(bool sell)
    {
        var frame = Frame(Fixture(sell), Signal);
        foreach (var entry in new[] { Mirror(19743m, sell), Mirror(19742.9m, sell) })
            Assert.Equal(NasdaqStructuralProtectionStatus.InvalidGeometry, Assess(frame, sell, entry).Structure.Status);
        var small = Assess(frame, sell, Mirror(19743.01m, sell));
        Assert.Equal(NasdaqStructuralProtectionStatus.Valid, small.Structure.Status);
        Assert.Equal(.01m, small.Structure.ModeledRiskPoints);
        Assert.Equal(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, small.Execution.Status);
    }

    [Fact]
    public void TickAndPointAreDistinctAndThereIsNoSilentRequantization()
    {
        var frame = Frame(Fixture(false), Signal);
        Assert.Equal("ModeledEntryOrStopOffTickGrid", Assess(frame, false, 19743.95m, Quote(false), Spec(0)).Execution.Reason);
        Assert.Equal("QuoteOffTickGrid", Assess(frame, false, quote: Quote(false) with { Ask = 19743.95m },
            spec: Spec(0)).Execution.Reason);
        var grid = Assess(frame, false, 19746m, Quote(false) with { Bid = 19744m, Ask = 19746m },
            Spec(0) with { TickSize = 2m });
        Assert.Equal("ModeledEntryOrStopOffTickGrid", grid.Execution.Reason);
        Assert.Equal(19743m, grid.Structure.Selected!.Price);
    }

    [Fact]
    public void MissingStaleFutureOrMismatchedExecutionEvidenceKeepsStructuralResult()
    {
        var frame = Frame(Fixture(false), Signal);
        var quote = Quote(false);
        var spec = Spec(5);
        var stale = new NasdaqProtectionEvidenceWindow(Signal.AddSeconds(-2), Signal.AddSeconds(-1), Signal, "stale");
        var future = new NasdaqProtectionEvidenceWindow(Signal.AddSeconds(1), Signal.AddSeconds(1), Signal.AddSeconds(2), "future");
        var late = quote.Window with { AvailableAtUtc = Signal.AddTicks(1) };
        foreach (var result in new[]
        {
            Assess(frame, false, quote: quote),
            Assess(frame, false, spec: spec),
            Assess(frame, false, quote: quote with { Window = stale }, spec: spec),
            Assess(frame, false, quote: quote with { Window = future }, spec: spec),
            Assess(frame, false, quote: quote with { Window = late }, spec: spec),
            Assess(frame, false, quote: quote, spec: spec with { Window = future }),
            Assess(frame, false, quote: quote, spec: spec with { Window = stale }),
            Assess(frame, false, quote: quote with { Source = Source with { Symbol = new("US30") } }, spec: spec),
            Assess(frame, false, quote: quote, spec: spec with { Source = Source with { Provider = new("different") } }),
            Assess(frame, false, quote: quote, spec: spec with { Source = Source with { Server = "other" } })
        })
        {
            Assert.Equal(NasdaqStructuralProtectionStatus.Valid, result.Structure.Status);
            Assert.Equal(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, result.Execution.Status);
            Assert.Null(result.Execution.QuotedEntry);
        }
    }

    [Fact]
    public void MissingClosedM5AfterSignalPreventsExecution()
    {
        var fixture = Fixture(false);
        var later = Frame(fixture, Signal.AddMinutes(4));
        var result = Assess(Frame(fixture, Signal), false, quote: Quote(false), spec: Spec(0), assessment: later);
        Assert.Equal("PostSignalM5CoverageGap", result.Structure.Reason);
        Assert.Equal(NasdaqProtectionFeasibilityStatus.NotAssessed, result.Execution.Status);
        Assert.Equal("SignalVisibilityBoundaryUnavailable", Assess(later, false).Structure.Reason);
    }

    [Fact]
    public void ASetupBlockedAtSignalCannotSelectProtectionFromLateHistoricalBars()
    {
        var fixture = Fixture(false);
        var incomplete = (fixture.Signal, fixture.M5[^2..], fixture.Sell);
        var subsequent = Bar(Signal.AddMinutes(4), M5, 19745m, 19749m, false);
        var signalFrame = Frame(incomplete, Signal);
        var later = Frame(fixture, Signal.AddMinutes(4), subsequent);

        var result = Assess(signalFrame, false, assessment: later);

        Assert.Equal(NasdaqStructuralProtectionStatus.EvidenceUnavailable, result.Structure.Status);
        Assert.Null(result.Structure.Selected);
        Assert.Equal(NasdaqProtectionFeasibilityStatus.NotAssessed, result.Execution.Status);
    }

    private static NasdaqExecutableStructuralProtectionResult Assess(CanonicalMultiTimeframeReplayFrame frame,
        bool sell, decimal? entry = null, NasdaqProtectionQuote? quote = null, NasdaqProtectionSpecification? spec = null,
        CanonicalMultiTimeframeReplayFrame? assessment = null) =>
        NasdaqExecutableStructuralProtection.Evaluate(frame, Signal, sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish,
            Profile, "synthetic", entry ?? Mirror(19743.9m, sell), quote, spec, assessment);

    private static NasdaqProtectionQuote Quote(bool sell) => new(Source,
        Mirror(sell ? 19743.9m : 19743.5m, sell), Mirror(sell ? 19743.5m : 19743.9m, sell), Window("quote"));
    private static NasdaqProtectionSpecification Spec(int stops) => new(Source, .1m, .1m, stops, Window("spec"));
    private static NasdaqProtectionEvidenceWindow Window(string id) => new(Signal.AddSeconds(-2), Signal, Signal.AddSeconds(1), id);

    private static (Candle Signal, Candle[] M5, bool Sell) Fixture(bool sell, bool breached = false)
    {
        var candles = Enumerable.Range(0, 28).Select(i =>
        {
            var low = i switch
            {
                1 => 19730m,
                3 => 19743m,
                6 => 19742.5m,
                > 6 => breached ? 19726m : 19742.5m,
                _ => 19745m
            };
            return Bar(Start.AddMinutes(i * 5 + 5), M5, low, i > 6 && breached ? 19727.9m : 19749m, sell);
        }).ToArray();
        var signal = new Candle(Source.Provider, Source.Symbol, M1, Signal.AddMinutes(-1), Signal, Mirror(19738.2m, sell),
            Mirror(sell ? 19737.4m : 19751.3m, sell), Mirror(sell ? 19751.3m : 19737.4m, sell), Mirror(19744.2m, sell), null);
        return (signal, candles, sell);
    }

    private static CanonicalMultiTimeframeReplayFrame Frame((Candle Signal, Candle[] M5, bool Sell) fixture,
        DateTimeOffset at, params Candle[] suffix)
    {
        Candle[] m1 = at == Signal ? [fixture.Signal] : [fixture.Signal, Bar(at, M1, 19740m, 19747m, fixture.Sell)];
        var cursor = new CanonicalMultiTimeframeReplayCursor([
            new(Source.Provider, Source.Symbol, M1, m1),
            new(Source.Provider, Source.Symbol, M5, [.. fixture.M5, .. suffix])
        ]);
        while (cursor.TryAdvance(out var frame))
            if (frame!.AsOfUtc == at) return frame;
        throw new InvalidOperationException("Missing fixture replay boundary.");
    }

    private static Candle Bar(DateTimeOffset close, Timeframe tf, decimal low, decimal last, bool sell) =>
        new(Source.Provider, Source.Symbol, tf, close.AddMinutes(-tf.Amount), close, Mirror(last, sell),
            Mirror(sell ? low : 19755m, sell), Mirror(sell ? 19755m : low, sell), Mirror(last, sell), null);

    private static decimal Mirror(decimal price, bool sell) => sell ? 40000m - price : price;
}
