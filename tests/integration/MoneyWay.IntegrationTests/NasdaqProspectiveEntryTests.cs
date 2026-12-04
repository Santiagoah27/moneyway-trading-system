using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqProspectiveEntryTests
{
    private static readonly DateTimeOffset Signal = new(2026, 12, 4, 13, 40, 0, TimeSpan.Zero);
    private static readonly NasdaqProspectiveEntryCut Decision = Cut(10, 2);
    private static readonly NasdaqProspectiveEntryCut Entry = Cut(20, 3);
    private static readonly M5StructuralPivotProfile Profile = new(1, 1);
    private static readonly StructuralTargetProfile TargetProfile = new(StructuralTargetPolicy.NearestAuditedSessionExtreme, null);
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");

    [Theory]
    [InlineData(false, 101)]
    [InlineData(true, 100)]
    public void LaterQualifiedQuoteProducesOneModeledPositionAndNoVerifiedReturn(bool sell, decimal price)
    {
        var first = Attempt("first", Entry);
        var later = Attempt("later", Cut(30, 4));
        var future = Attempt("future", Cut(40, 5));
        var at = Cut(30, 4);
        var result = Run(sell, at, [later, first, first]);
        Assert.Equal("QuoteBasedModeledEntry", result.Status);
        Assert.Equal(Entry.AsOfUtc, result.ReservedAtUtc);
        var entry = result.Attempts[0];
        Assert.Equal(Signal, entry.SignalUtc);
        Assert.Equal(Signal.AddSeconds(5), entry.SignalAvailableByUtc);
        Assert.Equal(Decision.AsOfUtc, entry.Decision.AsOfUtc);
        Assert.Equal(Entry.AsOfUtc, entry.ModeledPosition!.EntryUtc);
        Assert.Equal(price, entry.ModeledPosition.EntryPrice);
        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, entry.ModeledPosition.Status);
        Assert.Equal("RiskPolicyUnavailable", entry.Risk!.Status);
        Assert.Equal("ResolvedOutcomeUnavailableAtCut", entry.Cost!.Status);
        Assert.Null(result.NetR);
        Assert.False(result.ExecutionReady);
        Assert.Equal("SessionEntryAlreadyReserved", result.Attempts[1].Status);
        Assert.Null(result.Attempts[1].ModeledPosition);
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(Run(sell, at, [first, later, future])));
    }

    [Theory]
    [InlineData("retroactive", "EntryDecisionOrderInvalid")]
    [InlineData("stale", "ExecutionValidityExpired")]
    [InlineData("late", "ExecutionQualificationNotYetObservable")]
    [InlineData("missing", "DecisionQuoteUnavailable")]
    [InlineData("stop", "SelectedProtectiveStopInvalidated")]
    [InlineData("target", "SelectedTargetNoLongerEligible")]
    [InlineData("closed", "OutsideTradingWindow")]
    [InlineData("same-quote", "PostDecisionQuoteObservationUnproven")]
    public void IneligibleEntryDoesNotReserve(string scenario, string reason)
    {
        var attempt = Attempt("event", Entry);
        if (scenario == "retroactive") attempt = attempt with { Entry = Decision };
        var result = Run(false, Entry, [attempt], scenario);
        Assert.Equal(reason, Assert.Single(result.Attempts).Status);
        Assert.Null(result.ReservedAtUtc);
    }

    [Fact]
    public void CompetingEligibleEntriesAbstainAndCannotBeResolvedByLaterEvidence()
    {
        var later = Attempt("later", Cut(30, 4));
        var result = Run(false, later.Entry, [Attempt("a", Entry), later, Attempt("b", Entry)]);
        Assert.Null(result.ReservedAtUtc);
        Assert.Equal(new[] { "SimultaneousEligibleEntries", "SimultaneousEligibleEntries", "EarlierSimultaneousEligibleEntriesUnresolved" },
            result.Attempts.Select(trace => trace.Status));
    }

    private static NasdaqProspectiveEntryResult Run(bool sell, NasdaqProspectiveEntryCut frontier,
        NasdaqProspectiveEntryAttempt[] attempts, string? scenario = null)
    {
        var direction = sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish;
        var pivot = new M5StructuralPivot("p", sell ? M5StructuralPivotKind.High : M5StructuralPivotKind.Low,
            sell ? 110 : 90, Signal.AddMinutes(-10), Signal.AddMinutes(-5), Signal, Profile.Id, false);
        var reference = new M1RealignmentCloseReference(new(Provider, Symbol, new(1, TimeframeUnit.Minute), Signal.AddMinutes(-1),
            Signal, 100, 101, 99, 100, null));
        var basis = new NasdaqEvidenceFile("synthetic", new string('c', 64));
        var bindings = attempts.Distinct().ToDictionary(attempt => attempt.Quote.RealignmentId,
            attempt => Quote(attempt.Entry.AsOfUtc, scenario));
        var request = new NasdaqProspectiveEntryRequest(NasdaqProspectiveEntry.Version, "H1", Profile.Id, TargetProfile.Id,
            Signal.AddHours(-1), basis, attempts);
        return NasdaqProspectiveEntry.Evaluate(request, frontier, 0, Replay, (binding, _) =>
            scenario == "missing" ? (null, "DecisionQuoteUnavailable") : (bindings[binding.RealignmentId], "PinnedExecutionEvidenceLoaded"));

        NasdaqCausalPreparationResult Replay(NasdaqProspectiveEntryCut cut, NasdaqProspectiveQuoteBinding? quote)
        {
            var assessment = quote is null ? null : bindings[quote.RealignmentId].Evidence.At(cut.AsOfUtc, Provider, Symbol,
                bindings[quote.RealignmentId].Qualification);
            var feasible = assessment?.Input is { } executable
                ? new NasdaqProtectionFeasibilityAssessment(NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints,
                    "SyntheticQualified", sell ? executable.Quote.Bid : executable.Quote.Ask, Quote: executable.Quote,
                    Specification: executable.Specification)
                : assessment is null ? null : new(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, assessment.Reason);
            var stop = new NasdaqProspectiveProtectionReview(Profile.Id, quote is not null && scenario == "stop"
                ? "SelectedProtectiveStopInvalidated" : "ActiveProtectionObserved", pivot, feasible);
            var tp = new StructuralTargetEvaluation(reference, direction, TargetProfile, "synthetic", [], [], ["tp"],
                quote is not null && scenario == "target" ? 100 : sell ? 80 : 120, 20,
                StructuralTargetOutcome.TargetIdentified, "Synthetic");
            var events = attempts.Select(attempt => attempt.Quote.RealignmentId).Distinct().Select(id =>
                new NasdaqProspectiveDecisionEvent(id, Signal, cut.AsOfUtc, [], null, null, "Synthetic", [tp], [stop])).ToArray();
            var result = new NasdaqCausalPreparationResult("ResearchDecisionEvaluated", null, cut.AsOfUtc, 7200, 1,
                cut.AsOfUtc.AddMinutes(1), [], [], [], []);
            if (quote is not null && scenario == "closed") return result with { Status = "Abstained", Reason = "OutsideTradingWindow" };
            return result with
            {
                DecisionConsumer = new("ResearchDecisionEvaluated", null, cut.AsOfUtc, "synthetic", false, cut.Boundary,
                    [new("M1", new(Signal.ToUnixTimeSeconds() + 7200, "synthetic"), Signal, Signal.AddMinutes(-1), Signal,
                        Signal.AddSeconds(5), 2, new string('a', 64), new string('b', 64))],
                    [new("H1", "ResearchOnly", null, [], [], events)])
            };
        }
    }

    private static NasdaqProspectiveEntryCut Cut(int seconds, long sequence) =>
        new(Signal.AddSeconds(seconds), new Mt5ReceiptPrefixBoundary(sequence, sequence.ToString("x64", CultureInfo.InvariantCulture)));

    private static NasdaqProspectiveEntryAttempt Attempt(string id, NasdaqProspectiveEntryCut at)
    {
        var input = Quote(at.AsOfUtc, null);
        var q = input.Qualification!;
        return new(Decision, at, new(id, new("evidence", q.EvidenceSha256), new("response", q.ResponseSha256),
            new("basis", q.BasisSha256), q));
    }

    private static Mt5CorrelatedExecutionInput Quote(DateTimeOffset at, string? scenario)
    {
        var nonce = new string('a', 64);
        var native = at.AddHours(2).AddSeconds(scenario == "same-quote" ? -12 : -4).ToUnixTimeMilliseconds();
        var request = new string('b', 64);
        var response = new
        {
            schema = "moneyway.mt5-correlated-tick-response", version = 1, nonce, outcome = "captured", @event = "OnTick",
            tick_error = 0, canonical_utc_conversion_authorized = false,
            source = new { company = "OANDA Global Markets Limited", server = "OANDA_Global-Demo-1", symbol = "US100",
                demo = true, algo_trading_enabled = false, connected = true },
            ready_token = "997-100-1", request_sha256 = request, started_ms = 997, armed_ms = 999, handler_ms = 1000,
            finished_ms = 1014, callback_count = 2, armed_callback_count = 1,
            baseline = new { time_msc = native - 1 }, tick = new { time_msc = native, time = new { raw = native / 1000 },
                bid = "1.0000000000000000E+002", ask = "1.0100000000000000E+002" },
            execution_evidence = new { version = 1, read_method = "sequential_brackets", quote_before_ms = 1006, quote_after_ms = 1007,
                spec_before = Specification(1000), spec_after = Specification(1007) }
        };
        var raw = JsonSerializer.SerializeToUtf8Bytes(response);
        var responseHash = Digest(raw);
        var evidence = JsonSerializer.SerializeToUtf8Bytes(new
        {
            schema = "moneyway.mt5-correlated-tick-evidence", version = 1, nonce, outcome = "captured",
            canonical_utc_conversion_authorized = false, files = new[] { new { file_name = "response.json", sha256 = responseHash } },
            response, bounds = new { monotonic_frequency = 1000,
                request_publish_before = new { utc_candidate = at.AddSeconds(-5), monotonic = 500 },
                receipt_after = new { utc_candidate = at.AddSeconds(-2), monotonic = 3500 } }
        });
        var hash = Digest(evidence);
        return new(Mt5CorrelatedExecutionEvidence.Read(evidence, hash, raw, responseHash),
            new(hash, responseHash, nonce, native, new string('c', 64), at, at.AddSeconds(-3),
                at.AddSeconds(-2), at.AddSeconds(scenario == "late" ? 1 : -1), at.AddSeconds(scenario == "stale" ? 0 : 10), at.AddSeconds(10)));

        static object Specification(int start) => new { tick_size = Read(start, "2.5000000000000000E-001"),
            point = Read(start + 2, "5.0000000000000000E-001"), stops_level = Read(start + 4, "2") };
        static object Read(int at, string value) => new { before_ms = at, after_ms = at + 1, ok = true, error = 0, value };
        static string Digest(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    }
}
