using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqDemoExecutionCostsTests
{
    private static readonly DateTimeOffset Entry = new(2026, 12, 4, 14, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Exit = Entry.AddMinutes(2);
    private static readonly DateTimeOffset Cut = Exit.AddSeconds(2);
    private static readonly NasdaqProtectionSource Source = new(new("oanda-global-markets-mt5-demo"), new("US100"), "OANDA_Global-Demo-1");

    [Theory]
    [InlineData(false, false, -4)]
    [InlineData(false, true, 0)]
    [InlineData(true, false, -4)]
    [InlineData(true, true, 0)]
    public void UsesSidesAndCountsSlippageOnlyInFillPrices(bool sell, bool favorable, int fillProfit)
    {
        var row = Outcome(sell);
        var input = Evidence(sell);
        var closing = input.ExitFill! with { Price = sell ? (favorable ? 100 : 102) : (favorable ? 102 : 100) };
        var actual = NasdaqDemoExecutionCosts.Evaluate(row, Cut, input with { ExitFill = closing });
        Assert.Equal(-2, actual.QuoteProfit);
        Assert.Equal(fillProfit, actual.FillProfit);
        Assert.Equal(20, actual.InitialRisk);
        Assert.Equal(fillProfit - 2m, actual.NetProfit);
        Assert.Equal((fillProfit - 2m) / 20m, actual.Outcome.NetR);
        Assert.Equal(row.GrossR, actual.Outcome.GrossR);
        Assert.False(actual.OperationalSignal);
        Assert.False(actual.CanonicalAdmissionPermitted);
        Assert.False(actual.IndependentDatasetQualified);
    }

    [Fact]
    public void CfdLeveragePreservesCreditAndDebitCurrencyConversion()
    {
        var input = Evidence();
        var converted = input with
        {
            Contract = input.Contract with { CalculationMode = "SYMBOL_CALC_MODE_CFDLEVERAGE", ProfitCurrency = "EUR" },
            EntryConversion = new("demo", "EUR", "USD", 1.2m, 1.3m, Window(Entry)),
            ExitConversion = new("demo", "EUR", "USD", 1.4m, 1.5m, Window(Exit))
        };
        Assert.Equal(-3m, NasdaqDemoExecutionCosts.Evaluate(Outcome(), Cut, converted).FillProfit);
        Assert.Equal(2.8m, NasdaqDemoExecutionCosts.Evaluate(Outcome(), Cut,
            converted with { ExitFill = converted.ExitFill! with { Price = 103m } }).FillProfit);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void CfdLeverageUsesExecutableSidesAtFractionalVolume(bool sell, bool profitable)
    {
        const decimal price = 26795m;
        var open = Mt5MonetaryInstrumentTests.LeverageSample(Entry, sell ? price : price - .2m, sell ? price + .2m : price);
        open = open with { Qualification = open.Qualification! with { SpecificationValidUntilUtc = Cut.AddSeconds(1) } };
        var exitPrice = price + (sell == profitable ? -4m : 4m);
        var close = Mt5MonetaryInstrumentTests.LeverageSample(Exit, sell ? exitPrice - .2m : exitPrice,
            sell ? exitPrice : exitPrice + .2m);
        var contract = NasdaqDemoContract.FromCorrelated(open, Entry, Source, "demo", .5m, Window(Entry))!;
        Assert.Equal("SYMBOL_CALC_MODE_CFDLEVERAGE", contract.CalculationMode);
        var row = Outcome(sell) with { EntryPrice = price, Stop = sell ? price + 10m : price - 10m, ExitPrice = exitPrice };
        var input = new NasdaqDemoCostEvidence(contract, .13m, open, close);
        var measured = NasdaqDemoExecutionCosts.Evaluate(row, Cut, input);
        Assert.Equal(1.30m, measured.InitialRisk);
        Assert.Equal(profitable ? .52m : -.52m, measured.QuoteProfit);
        Assert.Null(measured.Outcome.NetR);
        var future = close with { Qualification = close.Qualification! with { QualificationAvailableByUtc = Exit.AddTicks(1) } };
        Assert.Null(NasdaqDemoExecutionCosts.Evaluate(row, Cut, input with { ExitQuote = future }).QuoteProfit);
    }

    [Fact]
    public void MissingOrLateEvidenceNeverSubstitutesZeroOrReplacesAnEarlierResult()
    {
        var row = Outcome();
        var input = Evidence();
        Assert.Null(NasdaqDemoExecutionCosts.Evaluate(row, Exit.AddTicks(-1), input).Outcome.GrossR);
        var proxy = NasdaqDemoExecutionCosts.Evaluate(row, Cut, input with { EntryFill = null });
        Assert.Equal(-2, proxy.QuoteProfit);
        Assert.Null(proxy.Outcome.NetR);
        var late = input.CashFlows! with { Window = Window(Exit, available: Cut.AddTicks(1)) };
        var missing = NasdaqDemoExecutionCosts.Evaluate(row, Cut, input with { CashFlows = late });
        Assert.Equal(NasdaqDemoExecutionCosts.Evaluate(row, Cut, input with { CashFlows = null }), missing);
        Assert.NotNull(missing.FillProfit);
        Assert.Null(missing.Outcome.NetR);
        var stale = input.ExitFill! with { Window = Window(Exit, until: Cut) };
        Assert.Null(NasdaqDemoExecutionCosts.Evaluate(row, Cut, input with { ExitFill = stale }).Outcome.NetR);
        var futureQuote = Mt5CorrelatedExecutionEvidenceTests.Fixture(Exit.AddMinutes(1));
        Assert.Null(NasdaqDemoExecutionCosts.Evaluate(row, Cut, input with { ExitQuote = futureQuote }).QuoteProfit);
        Assert.Equal(NasdaqDemoExecutionCosts.Evaluate(row, Cut, input), NasdaqDemoExecutionCosts.Evaluate(row, Cut, input));
        var series = new ResearchSeriesIdentity("dataset", "config", "clock", "arm", "lane", "evidence");
        var covered = NasdaqDemoExecutionCosts.Evaluate(row, Cut, input).Outcome;
        var sessions = new[] { new ResearchSession(new(2026, 12, 4), ResearchSessionState.Evaluated,
            [covered, missing.Outcome with { MarketEventId = "missing-cost" }]) };
        Assert.Null(QuantitativeSessionMetrics.Evaluate(series, sessions).Net);
    }

    [Fact]
    public void ExplicitZeroAndSignedCarryAreAccountCurrencyCashFlows()
    {
        var input = Evidence();
        var cash = input.CashFlows! with { Commission = Cost("Commission", "0"), Fee = Cost("Fee", "0"),
            Financing = Cost("Financing", "-3"), Adjustment = Cost("Adjustment", "+5") };
        var converted = input with { Contract = input.Contract with { ProfitCurrency = "EUR" }, CashFlows = cash,
            EntryConversion = new("demo", "EUR", "USD", 1.2m, 1.3m, Window(Entry)),
            ExitConversion = new("demo", "EUR", "USD", 1.4m, 1.5m, Window(Exit)) };
        var result = NasdaqDemoExecutionCosts.Evaluate(Outcome(), Cut, converted);
        Assert.Equal(26m, result.InitialRisk);
        Assert.Equal(-3m, result.FillProfit);
        Assert.Equal(-1m, result.NetProfit);
        Assert.Equal(-1m / 26m, result.Outcome.NetR);
        Assert.Null(NasdaqDemoExecutionCosts.Evaluate(Outcome(), Cut, converted with { ExitConversion = null }).Outcome.NetR);
        var unknownFee = cash with { Fee = Cost("Fee", null) };
        Assert.Null(NasdaqDemoExecutionCosts.Evaluate(Outcome(), Cut, converted with { CashFlows = unknownFee }).Outcome.NetR);
    }

    [Fact]
    public void RejectsUnsupportedSpecificationsVolumeAndRiskAndRetainsUnresolvedOutcomes()
    {
        var input = Evidence();
        var row = Outcome();
        foreach (var bad in new[] { input with { Lots = .15m }, input with { Lots = .05m }, input with { Lots = 2m },
            input with { Contract = input.Contract with { CalculationMode = "unknown" } },
            input with { Contract = input.Contract with { ContractSize = 0 } },
            input with { Contract = input.Contract with { TickValueLoss = 0 } },
            input with { Contract = input.Contract with { Window = Window(Entry.AddTicks(1)) } } })
            Assert.Null(NasdaqDemoExecutionCosts.Evaluate(row, Cut, bad).InitialRisk);
        Assert.NotNull(NasdaqDemoExecutionCosts.Evaluate(row, Cut, input with { Lots = .1m }).InitialRisk);
        Assert.NotNull(NasdaqDemoExecutionCosts.Evaluate(row, Cut, input with { Lots = 1m }).InitialRisk);
        Assert.Null(NasdaqDemoExecutionCosts.Evaluate(row, Cut, null).InitialRisk);
        foreach (var stop in new[] { 100m, 101m })
            Assert.Equal("InitialRiskNotPositive", NasdaqDemoExecutionCosts.Evaluate(row with { Stop = stop }, Cut, input).Status);
        Assert.Equal(ResearchOutcomeState.Incomplete, NasdaqDemoExecutionCosts.Evaluate(row with { Status = NasdaqResearchTradeStatus.Incomplete }, Cut, input).Outcome.State);
        Assert.Equal(ResearchOutcomeState.Ambiguous, NasdaqDemoExecutionCosts.Evaluate(row with { Status = NasdaqResearchTradeStatus.Unresolved }, Cut, input).Outcome.State);
    }

    private static NasdaqResearchSimulationOutcome Outcome(bool sell = false) => new("event", Entry,
        sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, 1, sell ? 110m : 90m, sell ? 90m : 110m,
        NasdaqResearchTradeStatus.TakeProfit, "synthetic", Entry, 100m, Exit, 110m, 1m);

    private static NasdaqDemoCostEvidence Evidence(bool sell = false) => new(
        new(Source, "demo", "SYMBOL_CALC_MODE_CFDINDEX", "USD", "USD", 2m, .25m, .5m, .5m, .1m, 1m, .1m, 1m, Window(Entry)),
        1m, Mt5CorrelatedExecutionEvidenceTests.Fixture(Entry, 100, 101), Mt5CorrelatedExecutionEvidenceTests.Fixture(Exit, 100, 101),
        new("event", Source, "demo", 1m, sell ? 100m : 102m, Window(Entry)),
        new("event", Source, "demo", 1m, 101m, Window(Exit)), CashFlows:
        new("event", Source, "demo", Cost("Commission", "-1.5"), Cost("Fee", "-0.5"), Cost("Financing", "0"), Cost("Adjustment", "0"), Window(Exit)));

    private static NasdaqReportedMonetaryCost Cost(string category, string? amount) => new(category, "synthetic-statement")
        { Amount = amount, Currency = "USD", OriginalSignMeaning = "SignedCashFlow" };

    private static NasdaqProtectionEvidenceWindow Window(DateTimeOffset observed, DateTimeOffset? available = null,
        DateTimeOffset? until = null) => new(observed, available ?? observed, until ?? Cut.AddMinutes(1), "synthetic-evidence");
}
