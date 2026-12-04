using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqDemoRiskSizingTests
{
    private static readonly DateTimeOffset Signal = new(2026, 12, 4, 14, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Cut = Signal.AddMinutes(1);
    private static readonly NasdaqProtectionSource Source = new(new("oanda-global-markets-mt5-demo"), new("US100"), "OANDA_Global-Demo-1");
    private static readonly NasdaqProtectionEvidenceWindow Window = new(Signal, Signal, Cut.AddMinutes(1), "fixture");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SizesMirroredDirectionsWithoutChangingReservationOrGrossR(bool sell)
    {
        var request = Request(sell, 37m);
        var result = NasdaqDemoRiskSizing.Evaluate(request);
        Assert.Equal(20m, result.StopRiskPerLot);
        Assert.Equal(1.85m, result.TheoreticalLots);
        Assert.Equal(1.8m, result.AdmissibleLots);
        Assert.Equal(36m, result.ModeledRisk);
        Assert.Equal(1m, result.RemainingBudget);
        Assert.Equal(72m, result.GrossReward);
        Assert.Equal("StopOnlyCostsUnknown", result.Status);
        Assert.False(result.MarginCapApplied);
        Assert.False(result.ExecutionReady);
        Assert.False(result.OperationalSignal);
        Assert.Equal("first", request.Reservation.SimulatedEntryId);
        Assert.Equal(2m, NasdaqDemoExecutionCosts.Baseline(request.Reservation.Events[0].Outcome).GrossR);
        Assert.Equal(result, NasdaqDemoRiskSizing.Evaluate(request));
    }

    [Fact]
    public void CfdLeverageSizesOneDollarOnTheObservedVolumeGridWithoutMarginEvidence()
    {
        var original = Request(false, 1m);
        var quote = Mt5MonetaryInstrumentTests.LeverageSample(Cut, 99.8m, 100m);
        var request = original with { Basis = NasdaqDemoSizingBasis.QualifiedQuote, Correlated = quote };
        var unit = NasdaqDemoRiskSizing.Evaluate(request);
        Assert.Equal(.10m, unit.AdmissibleLots);
        Assert.Equal(1m, unit.ModeledRisk);
        Assert.Equal("StopOnlyCostsUnknown", unit.Status);
        Assert.False(unit.MarginCapApplied);
        Assert.False(unit.ExecutionReady);

        var lower = NasdaqDemoRiskSizing.Evaluate(request with { Allowance = request.Allowance with { Budget = .95m } });
        Assert.Equal(.095m, lower.TheoreticalLots);
        Assert.Equal(.09m, lower.AdmissibleLots);
        Assert.Equal(.90m, lower.ModeledRisk);
        Assert.Equal("MinimumVolumeExceedsBudgetOrCapacity", NasdaqDemoRiskSizing.Evaluate(
            request with { Allowance = request.Allowance with { Budget = .09m } }).Status);
        Assert.Null(NasdaqDemoRiskSizing.Evaluate(request with { ObservedRemainingDirectionalLots = -1m }).AdmissibleLots);
        Assert.Null(NasdaqDemoRiskSizing.Evaluate(request with { Correlated = quote with { Qualification = null } }).AdmissibleLots);
        Assert.Null(NasdaqDemoRiskSizing.Evaluate(request with
        {
            Correlated = quote with { Qualification = quote.Qualification! with { QualificationAvailableByUtc = Cut.AddTicks(1) } }
        }).AdmissibleLots);
    }

    [Fact]
    public void ExactGridCostsAndHypotheticalGapAreExplicit()
    {
        var request = Request(false, 45m);
        var sized = NasdaqDemoRiskSizing.Evaluate(request with { Costs = Cost(request, 1m, 2m), HypotheticalGapExit = 85m });
        Assert.Equal(2m, sized.AdmissibleLots);
        Assert.Equal(45m, sized.ModeledRisk);
        Assert.Equal(0m, sized.RemainingBudget);
        Assert.Equal(65m, sized.GapScenarioLoss);
        Assert.True(sized.GapExceedsBudget);
        Assert.True(sized.CostsIncluded);
        var zero = NasdaqDemoRiskSizing.Evaluate(request with { Costs = Cost(request, 0, 0) });
        Assert.True(zero.CostsIncluded);
        Assert.Equal(2.2m, zero.AdmissibleLots);
        var hypothetical = Cost(request, 0, 1) with { Hypothetical = true };
        Assert.True(NasdaqDemoRiskSizing.Evaluate(request with { Costs = hypothetical }).HypotheticalCosts);
    }

    [Fact]
    public void EnforcesMaximumDirectionalCapacityExposureAndOptionalMarginWithoutInventingSufficiency()
    {
        var request = Request(false, 100m);
        var capped = request with { SyntheticContract = request.SyntheticContract! with { MaximumLots = 2m } };
        Assert.Equal(2m, NasdaqDemoRiskSizing.Evaluate(capped).AdmissibleLots);
        Assert.Equal(1.3m, NasdaqDemoRiskSizing.Evaluate(capped with { ObservedRemainingDirectionalLots = 1.39m }).AdmissibleLots);
        Assert.Equal(1.1m, NasdaqDemoRiskSizing.Evaluate(capped with { Allowance = request.Allowance with { MaximumExposureLots = 1.19m } }).AdmissibleLots);
        var margin = NasdaqDemoRiskSizing.Evaluate(capped with { Allowance = request.Allowance with { MaximumMarginLots = .8m } });
        Assert.Equal(.8m, margin.AdmissibleLots);
        Assert.True(margin.MarginCapApplied);
        Assert.False(margin.ExecutionReady);
        Assert.Null(NasdaqDemoRiskSizing.Evaluate(Request(false, 1.99m)).AdmissibleLots);
        Assert.Equal(.1m, NasdaqDemoRiskSizing.Evaluate(Request(false, 2m)).AdmissibleLots);
        Assert.Null(NasdaqDemoRiskSizing.Evaluate(request with { ObservedRemainingDirectionalLots = 0 }).AdmissibleLots);
    }

    [Fact]
    public void UnqualifiedAndMismatchedEvidenceCannotSizeAQuoteAndUnknownCostsRemainProvisional()
    {
        var request = Request(false, 40m);
        var absent = NasdaqDemoRiskSizing.Evaluate(request with { SyntheticContract = null });
        Assert.Null(absent.AdmissibleLots);
        var quote = request with { Basis = NasdaqDemoSizingBasis.QualifiedQuote, Allowance = request.Allowance with { Currency = "EUR" },
            Conversion = new("demo", "USD", "EUR", .8m, 1.2m, Window), ObservedRemainingDirectionalLots = 3m,
            Correlated = Mt5MonetaryInstrumentTests.Sample(Cut) };
        Assert.Equal("QualifiedQuoteProtectionUnavailable", NasdaqDemoRiskSizing.Evaluate(quote).Status); // Ask differs from the modeled entry.
        var supported = NasdaqDemoRiskSizing.Evaluate(quote with { Correlated = Mt5MonetaryInstrumentTests.Sample(Cut, bid: 99, ask: 100) });
        Assert.Equal(1.6m, supported.AdmissibleLots);
        Assert.False(supported.ExecutionReady);
        Assert.Null(NasdaqDemoRiskSizing.Evaluate(quote with { Correlated = Mt5MonetaryInstrumentTests.Sample(Cut.AddTicks(1)) }).AdmissibleLots);
        var fx = request with { SyntheticContract = request.SyntheticContract! with { ProfitCurrency = "EUR" },
            Conversion = new("demo", "EUR", "USD", .8m, 1.2m, Window) };
        Assert.Equal(24m, NasdaqDemoRiskSizing.Evaluate(fx).StopRiskPerLot);
        Assert.Null(NasdaqDemoRiskSizing.Evaluate(fx with { Conversion = null }).AdmissibleLots);
        var future = Cost(request, 4, 1) with { Window = Window with { AvailableAtUtc = Cut.AddTicks(1) } };
        Assert.Equal(NasdaqDemoRiskSizing.Evaluate(request), NasdaqDemoRiskSizing.Evaluate(request with { Costs = future }));
        Assert.Equal(NasdaqDemoRiskSizing.Evaluate(request), NasdaqDemoRiskSizing.Evaluate(request with
            { Costs = Cost(request, 4, 1) with { AccountScope = "other" } }));
    }

    [Fact]
    public void ProspectiveQuoteAtItsAvailabilityCutSizesWithoutChangingTheHistoricalMinuteContract()
    {
        var original = Request(false, 40m);
        var entry = original.Reservation.Events[0];
        var request = original with
        {
            Basis = NasdaqDemoSizingBasis.QualifiedQuote,
            Allowance = original.Allowance with { Currency = "EUR" },
            Conversion = new("demo", "USD", "EUR", .8m, 1.2m, Window),
            ObservedRemainingDirectionalLots = 3m,
            Correlated = Mt5MonetaryInstrumentTests.Sample(Cut, bid: 99, ask: 100),
            Reservation = original.Reservation with
            {
                ReservedAtUtc = Cut,
                EntryEvidenceCloseUtc = null,
                Events = [entry with { Outcome = entry.Outcome with { EntryUtc = Cut, Status = NasdaqResearchTradeStatus.Incomplete,
                    EntryEvidenceCloseUtc = null, ExitEvidenceCloseUtc = null, ExitPrice = null, GrossR = null } }]
            }
        };
        Assert.Equal("UniqueVisibleReservedEntryRequired", NasdaqDemoRiskSizing.Evaluate(request).Status);
        var sized = NasdaqDemoRiskSizing.EvaluateProspectiveQuoteEntry(request);
        Assert.Equal(1.6m, sized.AdmissibleLots);
        Assert.Equal("StopOnlyCostsUnknown", sized.Status);
        Assert.False(sized.ExecutionReady);
        Assert.Null(NasdaqDemoRiskSizing.EvaluateProspectiveQuoteEntry(request with { Correlated = null }).AdmissibleLots);
    }

    [Fact]
    public void InvalidProtectionAndMultipleEntriesAbstainWithoutReentryOrFutureOutcomeLeakage()
    {
        var request = Request(false, 40m);
        var row = request.Reservation.Events[0];
        NasdaqDemoRiskSizingRequest WithStop(decimal? stop) => request with
        { Reservation = request.Reservation with { Events = [row with { Outcome = row.Outcome with { Stop = stop } }] } };
        Assert.Equal("InitialRiskNotPositive", NasdaqDemoRiskSizing.Evaluate(WithStop(100m)).Status);
        Assert.Equal("InitialRiskNotPositive", NasdaqDemoRiskSizing.Evaluate(WithStop(101m)).Status);
        Assert.Null(NasdaqDemoRiskSizing.Evaluate(request with { Protection = request.Protection with
            { Structure = request.Protection.Structure with { Status = NasdaqStructuralProtectionStatus.Invalidated } } }).AdmissibleLots);
        Assert.Null(NasdaqDemoRiskSizing.Evaluate(request with { AsOfUtc = Cut.AddTicks(-1) }).AdmissibleLots);
        var second = row with { Outcome = row.Outcome with { RealignmentId = "second" } };
        Assert.Null(NasdaqDemoRiskSizing.Evaluate(request with { Reservation = request.Reservation with { Events = [row, second] } }).AdmissibleLots);
        var resolvedLater = row with { Outcome = row.Outcome with
            { Status = NasdaqResearchTradeStatus.StopLoss, GrossR = -8, ExitEvidenceCloseUtc = Cut.AddHours(1) } };
        Assert.Equal(NasdaqDemoRiskSizing.Evaluate(request), NasdaqDemoRiskSizing.Evaluate(request with
            { Reservation = request.Reservation with { Events = [resolvedLater] } }));
    }

    private static NasdaqDemoRiskSizingRequest Request(bool sell, decimal budget)
    {
        var side = sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish;
        var stop = sell ? 110m : 90m;
        var pivot = new M5StructuralPivot("pivot", sell ? M5StructuralPivotKind.High : M5StructuralPivotKind.Low,
            stop, Signal.AddMinutes(-10), Signal.AddMinutes(-5), Signal, "fixture", false);
        var bar = new Candle(Source.Provider, Source.Symbol, new(1, TimeframeUnit.Minute), Signal.AddMinutes(-1), Signal,
            100m, 101m, 99m, 100m, null);
        var structural = new M5StructuralStopObservation(side, new(bar), new(1, 1), "fixture", 1, Signal.AddMinutes(-10),
            [], [], [], null, true, 10m, M5StructuralStopOutcome.StructuralReferenceIdentified, "fixture");
        var row = new NasdaqResearchSimulationOutcome("first", Signal, side, 1, stop, sell ? 80m : 120m,
            NasdaqResearchTradeStatus.TakeProfit, "fixture", Signal, 100m, Cut, 120m, 2m)
        { EntryEvidenceCloseUtc = Cut, StopPivotId = pivot.Id };
        return new(Cut, NasdaqDemoSizingBasis.Synthetic, new([new(row, true, "fixture", false, null)], row.RealignmentId,
            Signal, Cut, [], [], false), new(Cut, new(NasdaqStructuralProtectionStatus.Valid, "fixture", structural, pivot),
            new(NasdaqProtectionFeasibilityStatus.NotAssessed, "fixture")), new(Source, "demo", "USD", side, budget, 4, null, Window),
            4m, Window, new(Source, "demo", "SYMBOL_CALC_MODE_CFDINDEX", "USD", "USD", 2, .1m, .2m, .2m, .1m, 4, .1m, 4, Window));
    }

    private static NasdaqDemoRiskCostAllowance Cost(NasdaqDemoRiskSizingRequest request, decimal fixedAmount, decimal perLot) =>
        new(Source, "demo", request.Allowance.Currency, request.Allowance.Direction, fixedAmount, perLot, false, Window);
}
