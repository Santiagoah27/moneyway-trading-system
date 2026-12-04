using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum Mt5ExecutionEvidenceStatus { Available, Unavailable, Invalid, NotYetObservable, Stale, TemporallyUnqualified }

public sealed record Mt5ExecutionPropertyRead(long BeforeMs, long AfterMs, bool Ok, int Error, string? Value);

public sealed record Mt5ExecutionSpecificationReads(Mt5ExecutionPropertyRead TickSize, Mt5ExecutionPropertyRead Point,
    Mt5ExecutionPropertyRead StopsLevel);

public sealed record Mt5MonetaryInstrument(string CalculationMode, decimal ContractSize, decimal TickValueProfit,
    decimal TickValueLoss, string ProfitCurrency, string AccountCurrency, decimal VolumeMin, decimal VolumeMax,
    decimal VolumeStep, decimal VolumeLimit);

public sealed record Mt5MonetaryInstrumentAssessment(string Reason, Mt5MonetaryInstrument? Instrument = null);

public sealed record Mt5ExecutionCapture(string Nonce, string EvidenceSha256, string ResponseSha256, string RequestSha256,
    string ReadyToken, NasdaqProtectionSource Source, long NativeQuoteTimeMs, string RawBid, string RawAsk,
    decimal Bid, decimal Ask, long QuoteBeforeMs, long QuoteAfterMs, Mt5ExecutionSpecificationReads Before,
    Mt5ExecutionSpecificationReads After, DateTimeOffset RequestHostUtcCandidate, DateTimeOffset ReceiptHostUtcCandidate,
    long RequestHostMonotonic, long ReceiptHostMonotonic, long HostMonotonicFrequency)
{
    public decimal ObservedSpread => Ask - Bid;
    public string ObservationMethod => "SequentialBrackets";
    public bool AtomicSnapshot => false;
    public Mt5MonetaryInstrumentAssessment Monetary { get; init; } = new("MonetaryPropertiesMissing");
}

/// <summary>Separately reviewed causal support. The CorrelatedTick reader never derives it from local clock labels.</summary>
public sealed record Mt5ExecutionReplayQualification(string EvidenceSha256, string ResponseSha256, string Nonce,
    long NativeQuoteTimeMs, string BasisSha256, DateTimeOffset DecisionAtUtc, DateTimeOffset ObservationUpperUtc,
    DateTimeOffset CaptureAvailableByUtc, DateTimeOffset QualificationAvailableByUtc,
    DateTimeOffset QuoteValidUntilUtc, DateTimeOffset SpecificationValidUntilUtc)
{
    public string? MonetarySpecificationBasisSha256 { get; init; }
}

public sealed record Mt5ExecutionEvidenceResult(Mt5ExecutionEvidenceStatus Status, string Reason,
    Mt5ExecutionCapture? Capture = null, NasdaqReservationExecutionEvidence? Input = null);

public sealed record Mt5CorrelatedExecutionInput(Mt5CorrelatedExecutionEvidence Evidence, Mt5ExecutionReplayQualification? Qualification)
{
    internal NasdaqProtectionFeasibilityAssessment Assess(DateTimeOffset asOfUtc, MarketDataProviderId provider,
        MarketSymbol symbol, bool buy, decimal stop, decimal modeledEntry)
    {
        var observation = Evidence.At(asOfUtc, provider, symbol, Qualification);
        return observation.Input is { } input
            ? NasdaqExecutableStructuralProtection.AssessExecution(asOfUtc, buy, stop, modeledEntry, input.Quote, input.Specification)
            : new(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, observation.Reason);
    }
}

/// <summary>Consumes the hash-pinned evidence and original response retained by the existing CorrelatedTick workflow.</summary>
public sealed class Mt5CorrelatedExecutionEvidence
{
    private const int MaxEvidenceBytes = 64 * 1024;
    private const int MaxResponseBytes = 32 * 1024;
    private static readonly NasdaqProtectionSource Source = new(new("oanda-global-markets-mt5-demo"), new("US100"), "OANDA_Global-Demo-1");
    private readonly Mt5ExecutionEvidenceResult captured;

    /// <summary>Offline audit only. Use At to consume the evidence in a replay decision.</summary>
    public Mt5ExecutionEvidenceResult CaptureDiagnostic => captured;

    private Mt5CorrelatedExecutionEvidence(Mt5ExecutionEvidenceResult captured) => this.captured = captured;

    public static Mt5CorrelatedExecutionEvidence Read(ReadOnlyMemory<byte> evidenceBytes, string evidenceSha256,
        ReadOnlyMemory<byte> responseBytes, string responseSha256)
    {
        if (evidenceBytes.IsEmpty || responseBytes.IsEmpty)
            return new(new(Mt5ExecutionEvidenceStatus.Unavailable, "CaptureArtifactMissing"));
        if (evidenceBytes.Length > MaxEvidenceBytes || responseBytes.Length > MaxResponseBytes || !Matches(evidenceBytes, evidenceSha256) ||
            !Matches(responseBytes, responseSha256))
            return Invalid("CaptureHashOrSizeMismatch");

        try
        {
            using var evidence = JsonDocument.Parse(evidenceBytes);
            using var response = JsonDocument.Parse(responseBytes);
            var artifact = evidence.RootElement;
            var record = response.RootElement;
            var nonce = String(record, "nonce");
            if (!Schema(artifact, "moneyway.mt5-correlated-tick-evidence") || !Schema(record, "moneyway.mt5-correlated-tick-response") ||
                !IsSha256(nonce) || String(artifact, "nonce") != nonce)
                return Invalid("CaptureResponseBindingMismatch");
            if (String(artifact, "outcome") == "data_unavailable" && artifact.GetProperty("response").ValueKind == JsonValueKind.Null)
                return new(new(Mt5ExecutionEvidenceStatus.Unavailable, "CorrelatedTickUnavailable"));
            if (String(artifact, "outcome") != String(record, "outcome") ||
                !JsonElement.DeepEquals(artifact.GetProperty("response"), record))
                return Invalid("CaptureResponseBindingMismatch");
            var manifest = artifact.GetProperty("files").EnumerateArray().Where(file => String(file, "file_name") == "response.json").ToArray();
            var source = record.GetProperty("source");
            if (manifest.Length != 1 || String(manifest[0], "sha256") != responseSha256 ||
                String(source, "company") != "OANDA Global Markets Limited" || String(source, "server") != Source.Server ||
                String(source, "symbol") != Source.Symbol.Value || !source.GetProperty("demo").GetBoolean() ||
                source.GetProperty("algo_trading_enabled").GetBoolean())
                return Invalid("CaptureSourceOrManifestMismatch");
            if (String(record, "outcome") == "data_unavailable")
                return new(new(Mt5ExecutionEvidenceStatus.Unavailable, "CorrelatedTickUnavailable"));
            if (!source.GetProperty("connected").GetBoolean() || String(record, "outcome") != "captured" ||
                String(record, "event") != "OnTick" || record.GetProperty("tick_error").GetInt32() != 0)
                return Invalid("CaptureEventInvalid");
            if (!record.TryGetProperty("execution_evidence", out var extension))
                return new(new(Mt5ExecutionEvidenceStatus.Unavailable, "LegacyCaptureWithoutExecutionProperties"));
            if (extension.GetProperty("version").GetInt32() != 1 || String(extension, "read_method") != "sequential_brackets")
                return Invalid("UnsupportedExecutionCaptureContract");

            var before = ReadSpecification(extension.GetProperty("spec_before"));
            var after = ReadSpecification(extension.GetProperty("spec_after"));
            var quoteBefore = Long(extension, "quote_before_ms");
            var quoteAfter = Long(extension, "quote_after_ms");
            long[] order = [Long(record, "started_ms"), Long(record, "armed_ms"), Long(record, "handler_ms"), .. Times(before), quoteBefore, quoteAfter,
                .. Times(after), Long(record, "finished_ms")];
            var bounds = artifact.GetProperty("bounds");
            var request = bounds.GetProperty("request_publish_before");
            var receipt = bounds.GetProperty("receipt_after");
            var requestUtc = request.GetProperty("utc_candidate").GetDateTimeOffset();
            var receiptUtc = receipt.GetProperty("utc_candidate").GetDateTimeOffset();
            var requestMono = Long(request, "monotonic");
            var receiptMono = Long(receipt, "monotonic");
            var frequency = Long(bounds, "monotonic_frequency");
            if (order[0] < 0 || !order.SequenceEqual(order.Order()) || Long(record, "armed_callback_count") < 0 ||
                Long(record, "callback_count") <= Long(record, "armed_callback_count") || requestMono < 0 || receiptMono < requestMono || frequency <= 0 ||
                requestUtc.Offset != TimeSpan.Zero || receiptUtc.Offset != TimeSpan.Zero || receiptUtc < requestUtc)
                return Invalid("CaptureObservationOrderInvalid");

            var tick = record.GetProperty("tick");
            var tickMs = Long(tick, "time_msc");
            var baselineMs = Long(record.GetProperty("baseline"), "time_msc");
            var bid = String(tick, "bid");
            var ask = String(tick, "ask");
            var requestSha = String(record, "request_sha256");
            var readyToken = String(record, "ready_token");
            if (!IsSha256(requestSha) || string.IsNullOrWhiteSpace(readyToken) || baselineMs <= 0 || tickMs <= baselineMs ||
                tickMs / 1000 != Long(tick.GetProperty("time"), "raw") ||
                !TryPrice(bid, out var bidValue) || !TryPrice(ask, out var askValue) || bidValue <= 0 || askValue < bidValue)
                return Invalid("CaptureQuoteInvalid");

            var capture = new Mt5ExecutionCapture(nonce!, evidenceSha256, responseSha256, requestSha!, readyToken, Source, tickMs,
                bid!, ask!, bidValue, askValue, quoteBefore, quoteAfter, before, after, requestUtc, receiptUtc, requestMono, receiptMono, frequency)
            {
                Monetary = ReadMonetary(extension, before.StopsLevel.AfterMs, quoteBefore, after.StopsLevel.AfterMs, order[^1])
            };
            var properties = Reads(before).Concat(Reads(after)).ToArray();
            if (properties.Any(read => !read.Ok || read.Error != 0))
                return new(new(Mt5ExecutionEvidenceStatus.Unavailable, "ExecutionPropertyReadUnavailable", capture));
            if (!TrySpecification(before, out var beforeValues) || !TrySpecification(after, out var afterValues))
                return Invalid("ExecutionPropertyValueInvalid", capture);
            if (beforeValues != afterValues)
                return Invalid("SpecificationChangedAcrossQuote", capture);
            if (bidValue % beforeValues.TickSize != 0 || askValue % beforeValues.TickSize != 0)
                return Invalid("QuoteOffTickGrid", capture);
            return new(new(Mt5ExecutionEvidenceStatus.TemporallyUnqualified, "CausalQualificationMissing", capture));
        }
        catch (Exception error) when (error is JsonException or InvalidOperationException or KeyNotFoundException or FormatException or OverflowException)
        {
            return Invalid("MalformedCaptureArtifact");
        }
    }

    public Mt5ExecutionEvidenceResult At(DateTimeOffset asOfUtc, MarketDataProviderId provider, MarketSymbol symbol,
        Mt5ExecutionReplayQualification? qualification = null)
    {
        if (provider != Source.Provider || symbol != Source.Symbol)
            return new(Mt5ExecutionEvidenceStatus.Invalid, "ExecutionSourceMismatch");
        var diagnostic = captured with { Capture = null };
        if (captured.Status != Mt5ExecutionEvidenceStatus.TemporallyUnqualified || captured.Capture is not { } capture)
            return diagnostic;
        if (qualification is null) return diagnostic;
        if (qualification.EvidenceSha256 != capture.EvidenceSha256 || qualification.ResponseSha256 != capture.ResponseSha256 ||
            qualification.Nonce != capture.Nonce || qualification.NativeQuoteTimeMs != capture.NativeQuoteTimeMs ||
            !IsSha256(qualification.BasisSha256))
            return diagnostic with { Status = Mt5ExecutionEvidenceStatus.Invalid, Reason = "QualificationBindingMismatch" };
        var observed = qualification.ObservationUpperUtc;
        var received = qualification.CaptureAvailableByUtc;
        var available = qualification.QualificationAvailableByUtc;
        var quoteUntil = qualification.QuoteValidUntilUtc;
        var specUntil = qualification.SpecificationValidUntilUtc;
        if (new[] { asOfUtc, qualification.DecisionAtUtc, observed, received, available, quoteUntil, specUntil }
            .Any(value => value.Offset != TimeSpan.Zero || value == default) || observed > received || received > available ||
            quoteUntil <= observed || specUntil <= observed)
            return diagnostic with { Status = Mt5ExecutionEvidenceStatus.Invalid, Reason = "QualificationObservationOrderInvalid" };
        // A later review may support later decisions only. Do not expose future capture values at this decision.
        if (available > asOfUtc) return new(Mt5ExecutionEvidenceStatus.NotYetObservable, "ExecutionQualificationNotYetObservable");
        if (asOfUtc >= quoteUntil || asOfUtc >= specUntil)
            return diagnostic with { Status = Mt5ExecutionEvidenceStatus.Stale, Reason = "ExecutionValidityExpired" };
        if (qualification.DecisionAtUtc != asOfUtc)
            return diagnostic with { Reason = "QualificationDoesNotCoverDecision" };

        _ = TrySpecification(capture.Before, out var specification);
        var id = $"CorrelatedTick/{capture.Nonce}/{capture.ResponseSha256}/{qualification.BasisSha256}";
        return new(Mt5ExecutionEvidenceStatus.Available, "QualifiedResearchExecutionEvidence", capture,
            new(new(Source, capture.Bid, capture.Ask, new(observed, available, quoteUntil, id)),
                new(Source, specification.TickSize, specification.Point, specification.StopsLevel,
                    new(observed, available, specUntil, id))));
    }

    private static Mt5CorrelatedExecutionEvidence Invalid(string reason, Mt5ExecutionCapture? capture = null) =>
        new(new(Mt5ExecutionEvidenceStatus.Invalid, reason, capture));

    private static bool IsSha256(string? value) => value is { Length: 64 } && value.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
    private static bool Matches(ReadOnlyMemory<byte> bytes, string hash) => IsSha256(hash) && Convert.ToHexStringLower(SHA256.HashData(bytes.Span)) == hash;
    private static string? String(JsonElement item, string name) => item.GetProperty(name).GetString();
    private static long Long(JsonElement item, string name) => item.GetProperty(name).GetInt64();
    private static bool Schema(JsonElement item, string name) => String(item, "schema") == name && item.GetProperty("version").GetInt32() == 1 &&
        item.GetProperty("canonical_utc_conversion_authorized").ValueKind == JsonValueKind.False;

    private static Mt5ExecutionSpecificationReads ReadSpecification(JsonElement item) =>
        new(Read(item.GetProperty("tick_size")), Read(item.GetProperty("point")), Read(item.GetProperty("stops_level")));

    private static Mt5ExecutionPropertyRead Read(JsonElement item) =>
        new(Long(item, "before_ms"), Long(item, "after_ms"), item.GetProperty("ok").GetBoolean(),
            item.GetProperty("error").GetInt32(), String(item, "value"));

    private static readonly string[] MonetaryFields = ["calculation_mode", "contract_size", "tick_value_profit",
        "tick_value_loss", "profit_currency", "account_currency", "volume_min", "volume_max", "volume_step", "volume_limit"];

    private static Mt5MonetaryInstrumentAssessment ReadMonetary(JsonElement extension, long beforeStart, long beforeEnd,
        long afterStart, long afterEnd)
    {
        try
        {
            if (!extension.GetProperty("spec_before").TryGetProperty("monetary", out var before) ||
                !extension.GetProperty("spec_after").TryGetProperty("monetary", out var after)) return new("MonetaryPropertiesMissing");
            var first = Phase(before, beforeStart, beforeEnd);
            var second = Phase(after, afterStart, afterEnd);
            if (first != second) return new("MonetaryPropertiesChangedAcrossQuote");
            return new("MonetaryPropertiesObserved", first);
        }
        catch (Exception error) when (error is InvalidOperationException or KeyNotFoundException or FormatException or OverflowException)
        {
            return new("MonetaryPropertyInvalidOrUnavailable");
        }

        static Mt5MonetaryInstrument Phase(JsonElement item, long start, long end)
        {
            if (Long(item, "version") != 1) throw new FormatException();
            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var name in MonetaryFields)
            {
                var read = Read(item.GetProperty(name));
                if (!read.Ok || read.Error != 0 || read.BeforeMs < start || read.AfterMs < read.BeforeMs ||
                    read.AfterMs > end || string.IsNullOrWhiteSpace(read.Value)) throw new FormatException();
                values.Add(name, read.Value);
                start = read.AfterMs;
            }
            var mode = values["calculation_mode"];
            var profit = values["profit_currency"];
            var account = values["account_currency"];
            if (!mode.StartsWith("SYMBOL_CALC_MODE_", StringComparison.Ordinal) || mode.Length <= 17 ||
                !Currency(profit) || !Currency(account)) throw new FormatException();
            var min = Number("volume_min");
            var max = Number("volume_max");
            if (max < min) throw new FormatException();
            return new(mode, Number("contract_size"), Number("tick_value_profit"), Number("tick_value_loss"),
                profit, account, min, max, Number("volume_step"), Number("volume_limit", allowZero: true));

            decimal Number(string name, bool allowZero = false) => TryPrice(values[name], out var value) &&
                (value > 0 || allowZero && value == 0) ? value : throw new FormatException();
            static bool Currency(string value) => value.Length == 3 && value.All(c => c is >= 'A' and <= 'Z');
        }
    }

    private static IEnumerable<Mt5ExecutionPropertyRead> Reads(Mt5ExecutionSpecificationReads reads) => [reads.TickSize, reads.Point, reads.StopsLevel];
    private static IEnumerable<long> Times(Mt5ExecutionSpecificationReads reads) => Reads(reads).SelectMany(read => new[] { read.BeforeMs, read.AfterMs });

    private static bool TrySpecification(Mt5ExecutionSpecificationReads reads, out (decimal TickSize, decimal Point, int StopsLevel) value)
    {
        value = default;
        if (!TryPrice(reads.TickSize.Value, out var tick) || tick <= 0 || !TryPrice(reads.Point.Value, out var point) || point <= 0 ||
            !int.TryParse(reads.StopsLevel.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var stops) ||
            point > decimal.MaxValue / Math.Max(1, stops)) return false;
        value = (tick, point, stops);
        return true;
    }

    // The EA retains a 17-digit double. Take the shortest decimal that round-trips to the same value, never a grid-snapped price.
    private static bool TryPrice(string? raw, out decimal price)
    {
        price = 0;
        return double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var binary) && double.IsFinite(binary) &&
            decimal.TryParse(binary.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out price) &&
            double.Parse(price.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) == binary;
    }
}
