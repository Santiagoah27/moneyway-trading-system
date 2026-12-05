using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class Mt5CorrelatedExecutionEvidenceTests
{
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly DateTimeOffset At = new(2026, 12, 3, 14, 15, 0, TimeSpan.Zero);

    [Fact]
    public void CaptureRetainsOriginalReadBracketsAndSpreadWithoutClaimingAtomicityOrUtc()
    {
        var input = Fixture(At, 19743.5m, 19743.9m, .1m, .1m, 5);
        var raw = input.Evidence.CaptureDiagnostic.Capture!;
        Assert.Equal(.4m, raw.ObservedSpread);
        Assert.Equal(1006, raw.QuoteBeforeMs);
        Assert.Equal(1007, raw.QuoteAfterMs);
        Assert.True(raw.Before.StopsLevel.AfterMs <= raw.QuoteBeforeMs);
        Assert.True(raw.After.TickSize.BeforeMs >= raw.QuoteAfterMs);
        Assert.False(raw.AtomicSnapshot);
        Assert.Equal(At.AddSeconds(-2), raw.ReceiptHostUtcCandidate);
        Assert.NotEqual(At.ToUnixTimeMilliseconds(), raw.NativeQuoteTimeMs);
        var unresolved = input.Evidence.At(At, Provider, Symbol);
        Assert.Equal(Mt5ExecutionEvidenceStatus.TemporallyUnqualified, unresolved.Status);
        Assert.Null(unresolved.Capture);
        Assert.Null(unresolved.Input);
        var qualified = input.Evidence.At(At, Provider, Symbol, input.Qualification);
        Assert.Equal(Mt5ExecutionEvidenceStatus.Available, qualified.Status);
        Assert.Equal(5, qualified.Input!.Specification.StopsLevelPoints);
        Assert.Equal(input.Qualification!.QualificationAvailableByUtc, qualified.Input.Quote.Window.AvailableAtUtc);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void QualifiedQuoteUsesTheExistingMirroredStopSideAndExactMinimum(bool sell)
    {
        var input = Fixture(At, sell ? 100m : 99m, sell ? 101m : 100m, .25m, .5m, 2);
        var result = input.Assess(At, Provider, Symbol, !sell, sell ? 102m : 98m, 100m);
        Assert.Equal(NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints, result.Status);
        Assert.Equal(1m, result.DistanceFromTriggerSide);
        Assert.Equal(1m, result.RequiredStopDistance);
        Assert.Equal(sell ? 101m : 99m, result.StopTriggerSide);
        Assert.Equal("MinimumStopDistanceNotMet", input.Assess(At, Provider, Symbol, !sell, sell ? 101.75m : 98.25m, 100m).Reason);

        var zero = Fixture(At, sell ? 100m : 99m, sell ? 101m : 100m, .25m, .5m, 0);
        Assert.Equal(NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints,
            zero.Assess(At, Provider, Symbol, !sell, sell ? 101.25m : 98.75m, 100m).Status);
        Assert.Equal("StopAtOrBeyondTriggerQuote", zero.Assess(At, Provider, Symbol, !sell, sell ? 101m : 99m, 100m).Reason);
    }

    [Theory]
    [InlineData("tick_size")]
    [InlineData("point")]
    [InlineData("stops_level")]
    public void AFailedIndividualPropertyReadRemainsUnavailableEvenWhenTheQuoteExists(string property)
    {
        var input = Fixture(At, change: response =>
        {
            var leaf = Extension(response)["spec_after"]![property]!;
            leaf["ok"] = false;
            leaf["error"] = 4303;
            leaf["value"] = null;
        });
        Assert.Equal(Mt5ExecutionEvidenceStatus.Unavailable, input.Evidence.At(At, Provider, Symbol).Status);
        Assert.Equal(1m, input.Evidence.CaptureDiagnostic.Capture!.ObservedSpread);
    }

    [Theory]
    [InlineData("tick_size", "0", "ExecutionPropertyValueInvalid")]
    [InlineData("point", "0", "ExecutionPropertyValueInvalid")]
    [InlineData("stops_level", "-1", "ExecutionPropertyValueInvalid")]
    [InlineData("stops_level", "3", "SpecificationChangedAcrossQuote")]
    public void InvalidValuesAndObservedSpecificationChangesFailClosed(string property, string value, string reason)
    {
        var input = Fixture(At, change: response => Extension(response)["spec_after"]![property]!["value"] = value);
        Assert.Equal(reason, input.Evidence.At(At, Provider, Symbol).Reason);
        Assert.Null(input.Evidence.At(At, Provider, Symbol, input.Qualification).Input);
    }

    [Fact]
    public void InvalidPricesSourceOrderAndHashAreRejected()
    {
        Assert.Equal("QuoteOffTickGrid", Fixture(At, 100.1m, 101m).Evidence.CaptureDiagnostic.Reason);
        Assert.Equal("CaptureQuoteInvalid", Fixture(At, 102m, 101m).Evidence.CaptureDiagnostic.Reason);
        Assert.Equal("CaptureSourceOrManifestMismatch", Fixture(At,
            change: response => response["source"]!["server"] = "other").Evidence.CaptureDiagnostic.Reason);
        Assert.Equal("CaptureSourceOrManifestMismatch", Fixture(At,
            change: response => response["source"]!["symbol"] = "US30").Evidence.CaptureDiagnostic.Reason);
        Assert.Equal("CaptureObservationOrderInvalid", Fixture(At,
            change: response => Extension(response)["quote_after_ms"] = 1008).Evidence.CaptureDiagnostic.Reason);
        Assert.Equal("ExecutionSourceMismatch", Fixture(At).Evidence.At(At, new("other"), Symbol).Reason);
        Assert.Equal("ExecutionSourceMismatch", Fixture(At).Evidence.At(At, Provider, new("US30")).Reason);
        Assert.Equal("CaptureHashOrSizeMismatch", Mt5CorrelatedExecutionEvidence.Read("{}"u8.ToArray(), new string('a', 64),
            "{}"u8.ToArray(), new string('a', 64)).CaptureDiagnostic.Reason);
    }

    [Fact]
    public void DiagnosticSchemaCannotProvideDecisionOrRiskInputsEvenWithMatchingQualification()
    {
        var input = Fixture(At, evidenceSchema: "moneyway.mt5-unqualified-diagnostic-tick-evidence");
        var result = input.Evidence.At(At, Provider, Symbol, input.Qualification);
        Assert.Equal(Mt5ExecutionEvidenceStatus.Invalid, result.Status);
        Assert.Equal("CaptureResponseBindingMismatch", result.Reason);
        Assert.Null(result.Capture);
        Assert.Null(result.Input);
    }

    [Fact]
    public void AggregateBoundAdmitsExpandedReportAndKeepsStandaloneResponseBound()
    {
        Assert.Equal(Mt5ExecutionEvidenceStatus.TemporallyUnqualified, Fixture(At, evidenceLength: 41950).Evidence.CaptureDiagnostic.Status);
        Assert.Equal(Mt5ExecutionEvidenceStatus.TemporallyUnqualified,
            Fixture(At, evidenceLength: 65536, responseLength: 32768).Evidence.CaptureDiagnostic.Status);
        Assert.Equal("CaptureHashOrSizeMismatch", Fixture(At, evidenceLength: 65537).Evidence.CaptureDiagnostic.Reason);
        Assert.Equal("CaptureHashOrSizeMismatch", Fixture(At, responseLength: 32769).Evidence.CaptureDiagnostic.Reason);
    }

    [Fact]
    public void DelayedFutureExpiredAndWrongDecisionQualificationsProduceNoInputs()
    {
        var input = Fixture(At);
        var proof = input.Qualification!;
        var late = proof with { QualificationAvailableByUtc = At.AddTicks(1) };
        var future = proof with { ObservationUpperUtc = At.AddSeconds(1), CaptureAvailableByUtc = At.AddSeconds(2),
            QualificationAvailableByUtc = At.AddSeconds(3) };
        Assert.Equal(Mt5ExecutionEvidenceStatus.NotYetObservable, input.Evidence.At(At, Provider, Symbol, late).Status);
        var futureResult = input.Evidence.At(At, Provider, Symbol, future);
        Assert.Equal(Mt5ExecutionEvidenceStatus.NotYetObservable, futureResult.Status);
        Assert.Null(futureResult.Capture);
        Assert.Null(futureResult.Input);
        Assert.Equal(Mt5ExecutionEvidenceStatus.Stale, input.Evidence.At(At, Provider, Symbol, proof with { QuoteValidUntilUtc = At }).Status);
        Assert.Equal(Mt5ExecutionEvidenceStatus.Stale, input.Evidence.At(At, Provider, Symbol, proof with { SpecificationValidUntilUtc = At }).Status);
        Assert.Equal("QualificationObservationOrderInvalid", input.Evidence.At(At, Provider, Symbol,
            proof with { CaptureAvailableByUtc = proof.ObservationUpperUtc.AddTicks(-1) }).Reason);
        Assert.Equal("QualificationDoesNotCoverDecision", input.Evidence.At(At, Provider, Symbol, proof with { DecisionAtUtc = At.AddTicks(1) }).Reason);
        Assert.Equal("QualificationBindingMismatch", input.Evidence.At(At, Provider, Symbol, proof with { NativeQuoteTimeMs = 1 }).Reason);
    }

    [Fact]
    public void LegacyAndDisconnectedCapturesAreUnavailableAndCannotBorrowLaterSpecifications()
    {
        var legacy = Fixture(At, change: response => response.Remove("execution_evidence"));
        Assert.Equal("LegacyCaptureWithoutExecutionProperties", legacy.Evidence.At(At, Provider, Symbol).Reason);
        var disconnected = Fixture(At, change: response =>
        {
            response["outcome"] = "data_unavailable";
            response["source"]!["connected"] = false;
        });
        Assert.Equal(Mt5ExecutionEvidenceStatus.Unavailable, disconnected.Evidence.At(At, Provider, Symbol).Status);
        var recoveredAt = At.AddMinutes(1);
        var recovered = Fixture(recoveredAt, point: .25m);
        Assert.Equal(Mt5ExecutionEvidenceStatus.NotYetObservable, recovered.Evidence.At(At, Provider, Symbol, recovered.Qualification).Status);
        Assert.Equal(Mt5ExecutionEvidenceStatus.Available, recovered.Evidence.At(recoveredAt, Provider, Symbol, recovered.Qualification).Status);
        Assert.Equal(Mt5ExecutionEvidenceStatus.Unavailable, disconnected.Evidence.At(At, Provider, Symbol, recovered.Qualification).Status);
        Assert.Equal(Fixture(recoveredAt, point: .25m).Evidence.CaptureDiagnostic, recovered.Evidence.CaptureDiagnostic);
    }

    internal static Mt5CorrelatedExecutionInput Fixture(DateTimeOffset decision, decimal bid = 99m, decimal ask = 100m,
        decimal tick = .25m, decimal point = .5m, int stops = 2, Action<JsonObject>? change = null,
        int responseLength = 0, int evidenceLength = 0, string evidenceSchema = "moneyway.mt5-correlated-tick-evidence")
    {
        var nonce = new string('a', 64);
        var nativeMs = decision.AddHours(2).AddSeconds(-4).ToUnixTimeMilliseconds();
        var response = new JsonObject
        {
            ["schema"] = "moneyway.mt5-correlated-tick-response", ["version"] = 1, ["nonce"] = nonce,
            ["outcome"] = "captured", ["event"] = "OnTick", ["tick_error"] = 0, ["canonical_utc_conversion_authorized"] = false,
            ["source"] = new JsonObject { ["company"] = "OANDA Global Markets Limited", ["server"] = "OANDA_Global-Demo-1",
                ["symbol"] = "US100", ["demo"] = true, ["algo_trading_enabled"] = false, ["connected"] = true },
            ["ready_token"] = "997-100-1", ["request_sha256"] = new string('b', 64), ["started_ms"] = 997,
            ["armed_ms"] = 999, ["handler_ms"] = 1000, ["finished_ms"] = 1014, ["callback_count"] = 2, ["armed_callback_count"] = 1,
            ["baseline"] = new JsonObject { ["time_msc"] = nativeMs - 1 },
            ["tick"] = new JsonObject { ["time_msc"] = nativeMs, ["time"] = new JsonObject { ["raw"] = nativeMs / 1000 },
                ["bid"] = Raw(bid), ["ask"] = Raw(ask) },
            ["execution_evidence"] = new JsonObject { ["version"] = 1, ["read_method"] = "sequential_brackets",
                ["quote_before_ms"] = 1006, ["quote_after_ms"] = 1007,
                ["spec_before"] = Specification(1000), ["spec_after"] = Specification(1007) }
        };
        change?.Invoke(response);
        var responseBytes = Serialize(response, responseLength);
        var responseHash = Hash(responseBytes);
        var evidence = new JsonObject
        {
            ["schema"] = evidenceSchema, ["version"] = 1, ["nonce"] = nonce,
            ["outcome"] = response["outcome"]!.DeepClone(), ["canonical_utc_conversion_authorized"] = false,
            ["files"] = new JsonArray(new JsonObject { ["file_name"] = "response.json", ["sha256"] = responseHash }),
            ["response"] = response, ["bounds"] = new JsonObject { ["monotonic_frequency"] = 1000,
                ["request_publish_before"] = Boundary(-5, 500), ["receipt_after"] = Boundary(-2, 3500) }
        };
        var evidenceBytes = Serialize(evidence, evidenceLength);
        var evidenceHash = Hash(evidenceBytes);

        static byte[] Serialize(JsonObject json, int length)
        {
            var body = json.ToJsonString();
            return Encoding.UTF8.GetBytes(length == 0 ? body : body.PadRight(length));
        }
        return new(Mt5CorrelatedExecutionEvidence.Read(evidenceBytes, evidenceHash, responseBytes, responseHash),
            new(evidenceHash, responseHash, nonce, nativeMs, new string('c', 64), decision, decision.AddSeconds(-3),
                decision.AddSeconds(-2), decision.AddSeconds(-1), decision.AddSeconds(10), decision.AddSeconds(10)));

        JsonObject Specification(int start) => new() { ["tick_size"] = Read(start, Raw(tick)), ["point"] = Read(start + 2, Raw(point)),
            ["stops_level"] = Read(start + 4, stops.ToString(CultureInfo.InvariantCulture)) };
        JsonObject Boundary(int seconds, int monotonic) => new() { ["utc_candidate"] = decision.AddSeconds(seconds), ["monotonic"] = monotonic };
    }

    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static string Raw(decimal value) => ((double)value).ToString("E16", CultureInfo.InvariantCulture);
    private static JsonNode Extension(JsonObject response) => response["execution_evidence"]!;
    private static JsonObject Read(int at, string value) => new() { ["before_ms"] = at, ["after_ms"] = at + 1,
        ["ok"] = true, ["error"] = 0, ["value"] = value };
}
