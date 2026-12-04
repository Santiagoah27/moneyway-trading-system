using System.Text.Json.Nodes;
using MoneyWay.Application.Research.Nasdaq;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class Mt5MonetaryInstrumentTests
{
    private static readonly DateTimeOffset Entry = new(2026, 12, 4, 14, 0, 0, TimeSpan.Zero);
    private static readonly NasdaqProtectionSource Source = new(new("oanda-global-markets-mt5-demo"), new("US100"), "OANDA_Global-Demo-1");
    private static readonly NasdaqProtectionEvidenceWindow Capacity = new(Entry, Entry, Entry.AddSeconds(1), "capacity");

    [Fact]
    public void CapturedValuesFeedQuoteResearchWithoutInventingFxOrNet()
    {
        var entry = Sample(Entry);
        var spec = Contract(entry)!;
        Assert.Equal(2m, spec.ContractSize);
        Assert.Equal(.5m, spec.TickValueProfit);
        Assert.Equal(.6m, spec.TickValueLoss);
        Assert.Equal("USD", spec.ProfitCurrency);
        Assert.Equal("EUR", spec.AccountCurrency);
        Assert.Equal(.1m, spec.MinimumLots);
        Assert.Equal(2m, spec.MaximumLots);
        Assert.Equal(.1m, spec.LotStep);
        var exit = Entry.AddSeconds(4);
        var row = new NasdaqResearchSimulationOutcome("event", Entry, M5FvgDirection.Bullish, 1, 90, 110,
            NasdaqResearchTradeStatus.TakeProfit, "synthetic", Entry, 100, exit, 110, 1m);
        var inputs = new NasdaqDemoCostEvidence(spec, 1m, entry, Sample(exit));
        Assert.Null(NasdaqDemoExecutionCosts.Evaluate(row, exit, inputs).InitialRisk);
        var result = NasdaqDemoExecutionCosts.Evaluate(row, exit, inputs with
        {
            EntryConversion = new("test", "USD", "EUR", 1, 1, Capacity),
            ExitConversion = new("test", "USD", "EUR", 1, 1, new(exit, exit, exit.AddSeconds(1), "fx"))
        });
        Assert.Equal(20m, result.InitialRisk);
        Assert.Equal(-2m, result.QuoteProfit);
        Assert.Equal(1m, result.Outcome.GrossR);
        Assert.Null(result.Outcome.NetR);
    }

    [Theory]
    [InlineData("calculation_mode", "unknown")]
    [InlineData("contract_size", "0")]
    [InlineData("tick_value_profit", "0")]
    [InlineData("tick_value_loss", "NaN")]
    [InlineData("profit_currency", "us")]
    [InlineData("account_currency", "")]
    [InlineData("volume_min", "0")]
    [InlineData("volume_max", "0.01")]
    [InlineData("volume_step", "0")]
    [InlineData("volume_limit", "-1")]
    public void MissingAndMalformedMonetaryFieldsPreserveTheLegacyQuoteContract(string field, string invalid)
    {
        foreach (var edit in new Action<JsonObject>[] { node => node.Remove(field), node => node[field]!["value"] = invalid })
        {
            var input = Sample(Entry, edit);
            Assert.Null(Contract(input));
            Assert.Equal("MonetaryPropertyInvalidOrUnavailable", input.Evidence.CaptureDiagnostic.Capture!.Monetary.Reason);
            Assert.NotNull(input.Evidence.At(Entry, Source.Provider, Source.Symbol, input.Qualification).Input);
        }
    }

    [Fact]
    public void CoverageAndCapacityAreExplicitAndNewObservationsCannotAuthorizeThePast()
    {
        var first = Sample(Entry);
        Assert.Equal(3m, first.Evidence.CaptureDiagnostic.Capture!.Monetary.Instrument!.VolumeLimit);
        Assert.NotNull(Contract(first, 3));
        Assert.Null(Contract(first, 3.1m));
        Assert.Null(Contract(first with { Qualification = null }));
        Assert.Null(Contract(first with { Qualification = first.Qualification! with { MonetarySpecificationBasisSha256 = null } }));
        Assert.Null(Contract(first with { Qualification = first.Qualification! with { QualificationAvailableByUtc = Entry.AddTicks(1) } }));
        Assert.Null(Contract(Sample(Entry, node => node["contract_size"]!["value"] = "3")));
        Assert.Null(Contract(Sample(Entry.AddSeconds(1))));
        Assert.Equal(Contract(first), Contract(Sample(Entry)));
        Assert.Null(Contract(Sample(Entry, beforeAndAfter: node => node["calculation_mode"]!["value"] = "SYMBOL_CALC_MODE_FOREX")));
        Assert.Equal(0m, Sample(Entry, beforeAndAfter: node => node["volume_limit"]!["value"] = "0")
            .Evidence.CaptureDiagnostic.Capture!.Monetary.Instrument!.VolumeLimit);
        Assert.Null(Contract(Mt5CorrelatedExecutionEvidenceTests.Fixture(Entry)));
    }

    private static NasdaqDemoContract? Contract(Mt5CorrelatedExecutionInput input, decimal remaining = 1m) =>
        NasdaqDemoContract.FromCorrelated(input, Entry, Source, "test", remaining, Capacity);

    internal static Mt5CorrelatedExecutionInput Sample(DateTimeOffset at, Action<JsonObject>? after = null,
        Action<JsonObject>? beforeAndAfter = null, decimal bid = 100m, decimal ask = 101m,
        decimal tick = .25m, decimal point = .5m, int stops = 2)
    {
        var input = Mt5CorrelatedExecutionEvidenceTests.Fixture(at, bid, ask, tick, point, stops, change: response =>
        {
            var extension = response["execution_evidence"]!;
            var first = Phase(1005);
            var second = Phase(1012);
            beforeAndAfter?.Invoke(first);
            beforeAndAfter?.Invoke(second);
            after?.Invoke(second);
            extension["spec_before"]!["monetary"] = first;
            extension["spec_after"]!["monetary"] = second;
        });
        return input with { Qualification = input.Qualification! with { MonetarySpecificationBasisSha256 = new string('d', 64) } };
    }

    internal static Mt5CorrelatedExecutionInput LeverageSample(DateTimeOffset at, decimal bid, decimal ask) =>
        Sample(at, bid: bid, ask: ask, tick: .1m, point: .1m, stops: 5, beforeAndAfter: phase =>
        {
            phase["calculation_mode"]!["value"] = "SYMBOL_CALC_MODE_CFDLEVERAGE";
            phase["contract_size"]!["value"] = "1";
            phase["tick_value_profit"]!["value"] = "0.10";
            phase["tick_value_loss"]!["value"] = "0.10";
            phase["account_currency"]!["value"] = "USD";
            phase["volume_min"]!["value"] = "0.01";
            phase["volume_max"]!["value"] = "300";
            phase["volume_step"]!["value"] = "0.01";
            phase["volume_limit"]!["value"] = "1000";
        });

    private static JsonObject Phase(int time)
    {
        var obj = new JsonObject { ["version"] = 1 };
        foreach (var (field, value) in new (string, string)[] { ("calculation_mode", "SYMBOL_CALC_MODE_CFDINDEX"),
            ("contract_size", "2"), ("tick_value_profit", "0.5"), ("tick_value_loss", "0.6"), ("profit_currency", "USD"),
            ("account_currency", "EUR"), ("volume_min", "0.1"), ("volume_max", "2"), ("volume_step", "0.1"), ("volume_limit", "3") })
            obj[field] = new JsonObject { ["before_ms"] = time, ["after_ms"] = time, ["ok"] = true, ["error"] = 0, ["value"] = value };
        return obj;
    }
}
