using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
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
    private static readonly NasdaqProtectionSource Source = new(Provider, Symbol, "OANDA_Global-Demo-1");

    [Fact]
    public void ApprovedV2RequiresLiveSignalAndApprovedRiskBeforeSimulatedReservation()
    {
        var attempt = Attempt("first", Entry);
        var frontier = Cut(27, 4);
        var approved = Run(false, frontier, [attempt], size: true, closureAware: true);
        Assert.Equal(Entry.AsOfUtc, approved.ReservedAtUtc);
        Assert.Equal(0.01m, Assert.Single(approved.Attempts).Risk!.AdmissibleLots);
        Assert.False(approved.CanonicalAdmissionPermitted);
        Assert.False(approved.OperationalSignal);

        var historical = Run(false, frontier, [attempt], "historical", size: true, closureAware: true);
        Assert.Null(historical.ReservedAtUtc);
        Assert.Equal("StrategyDecisionOrSignalReceiptUnavailable", Assert.Single(historical.Attempts).Status);
        var margin = Run(false, frontier, [attempt], "missing-margin", size: true, closureAware: true);
        Assert.Null(margin.ReservedAtUtc);
        Assert.Equal("ClosureAwareResearchRiskUnavailable", Assert.Single(margin.Attempts).Status);
    }

    [Fact]
    public void LowerWarmupCannotSupplyASetupTransitionAndLiveReceiptsMustSupportItsOrder()
    {
        var take = Signal.AddMinutes(-7);
        var trigger = Signal.AddMinutes(-2);
        var pullback = Signal.AddMinutes(-1);
        var path = new NasdaqLiquidityResearchProgress("episode", "fixture", M1RealignmentProfile.BodyDirectionTurn,
            "asia", "take", NasdaqLiquidityResearchStage.Realignment, "fixture", take, trigger, pullback, Signal,
            [], [], "pullback", "entry", null, true, true, []);
        var live = new[] { Candle("M5", take), Candle("M5", trigger), Candle("M1", pullback), Candle("M1", Signal) }
            .ToDictionary(bar => (bar.Timeframe, bar.NominalClose));
        var effective = Signal.AddMinutes(-20);
        Assert.Equal(path, NasdaqProspectiveDecisionConsumer.RequireLiveProgress(path, live, effective, 1));
        live[("M5", take)] = live[("M5", take)] with { HistoricalWarmup = true };
        Assert.Equal("TrackedTransitionRequiresLiveEvidence", NasdaqProspectiveDecisionConsumer.RequireLiveProgress(path, live, effective, 1).FirstBlock);
        live[("M5", take)] = Candle("M5", take) with { AvailableBy = trigger };
        var ambiguous = NasdaqProspectiveDecisionConsumer.RequireLiveProgress(path, live, effective, 1);
        Assert.Equal("TrackedTransitionOrderAmbiguous", ambiguous.FirstBlock);
        Assert.Null(ambiguous.MarketRealignmentId);

        static NasdaqProspectiveDecisionCandle Candle(string frame, DateTimeOffset at) =>
            new(frame, new(at.ToUnixTimeSeconds(), "synthetic"), at, at.AddMinutes(-5), at.AddMilliseconds(1),
                at.AddSeconds(1), 2, new string('a', 64), new string('b', 64));
    }

    [Theory]
    [InlineData(false, 120, 121, NasdaqResearchTradeStatus.TakeProfit, 120)]
    [InlineData(false, 88, 89, NasdaqResearchTradeStatus.StopLoss, 88)]
    [InlineData(true, 79, 80, NasdaqResearchTradeStatus.TakeProfit, 80)]
    [InlineData(true, 110, 112, NasdaqResearchTradeStatus.StopLoss, 112)]
    public void QualifiedExitKeepsOriginalRiskAndUsesExecutableSide(bool sell, decimal bid, decimal ask,
        NasdaqResearchTradeStatus outcome, decimal price)
    {
        var cut = Cut(27, 4);
        var entryResult = Run(sell, cut, [Attempt("first", Entry)], size: true);
        var entry = Assert.Single(entryResult.Attempts);
        var fixture = ExitFixture(entry, cut, bid, ask);
        var result = Exit(entryResult, cut, [fixture, fixture]);
        Assert.Equal(outcome, result.Outcome);
        Assert.Single(result.Observations);
        Assert.Equal(price, result.ModeledExitPrice);
        var original = entry.ModeledPosition!;
        var initial = sell ? 10m : 11m;
        var points = sell ? 100m - price : price - 101m;
        Assert.Equal(initial, result.InitialRiskPoints);
        Assert.Equal(points / initial, result.ModeledQuoteR);
        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, original.Status);
        Assert.Equal("StopOnlyCostsUnknown", entry.Risk!.Status);
        Assert.Equal(1m, entry.Risk.AdmissibleLots);
        Assert.Equal(initial * 2, result.Financial!.InitialRisk);
        Assert.Equal(points * 2, result.Financial.QuoteProfit);
        Assert.Null(result.FrozenOhlcGrossR);
        Assert.Null(result.VerifiedNetR);
        Assert.False(result.ExecutionReady);
        Assert.Equal(entry.Entry.AsOfUtc, entryResult.ReservedAtUtc);
    }

    [Fact]
    public void SparseAndBothSideContactsStayIncompleteOrAmbiguousWithNoReentry()
    {
        var cut = Cut(27, 4);
        var later = Cut(29, 5);
        var entries = Run(false, later, [Attempt("first", Entry), Attempt("second", later)]);
        var entry = entries.Attempts[0];
        var high = ExitFixture(entry, cut, 120, 121);
        var low = ExitFixture(entry, later, 89, 90);
        var inside = ExitFixture(entry, cut, 119, 120);
        var wide = high with { Range = high.Range! with { Low = 89 } };
        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, Exit(entries, cut, []).Outcome);
        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, Exit(entries, cut, [inside]).Outcome);
        var sparse = Exit(entries, cut, [high with { Range = null }]);
        Assert.Equal("CrossingObservedBeforeOrderCanBeProven", sparse.Status);
        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, sparse.Outcome);
        var futureCoverage = high with { Observation = high.Observation with { CoverageAvailableByUtc = later.AsOfUtc } };
        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, Exit(entries, cut, [futureCoverage]).Outcome);
        Assert.Equal(NasdaqResearchTradeStatus.Unresolved, Exit(entries, cut, [wide]).Outcome);
        Assert.Equal(NasdaqResearchTradeStatus.Unresolved, Exit(entries, later, [high with { Range = null }, low with { Range = null }]).Outcome);
        Assert.Equal("SessionEntryAlreadyReserved", entries.Attempts[1].Status);
        var resolved = Exit(entries, cut, [high]);
        Assert.Null(resolved.Financial!.QuoteProfit);
        Assert.Equal(JsonSerializer.Serialize(resolved), JsonSerializer.Serialize(Exit(entries, cut, [low, high])));
        Assert.Equal(JsonSerializer.Serialize(resolved), JsonSerializer.Serialize(Exit(entries, later, [low, high])));
    }

    [Theory]
    [InlineData("late", "ExecutionQualificationNotYetObservable")]
    [InlineData("stale", "ExecutionValidityExpired")]
    [InlineData("same-quote", "PostEntryQuoteObservationUnproven")]
    [InlineData("gap", "CollectorClockOrRunDiscontinuity")]
    public void LateOrGapSeparatedEvidenceDoesNotCloseThePosition(string scenario, string reason)
    {
        var cut = Cut(27, 4);
        var entries = Run(false, cut, [Attempt("first", Entry)]);
        var candidate = ExitFixture(entries.Attempts[0], cut, 120, 121, scenario);
        var result = Exit(entries, cut, [candidate], gap: scenario == "gap");
        Assert.Equal(NasdaqResearchTradeStatus.Incomplete, result.Outcome);
        Assert.Equal(reason, Assert.Single(result.Observations).Status);
        Assert.Null(result.ModeledExitPrice);
    }

    [Fact]
    public void ActualFillAndCompleteChargesAreSeparateAndCannotLeakIntoAnEarlierCut()
    {
        var cut = Cut(27, 4);
        var reportedAt = Cut(29, 5);
        var entries = Run(false, reportedAt, [Attempt("first", Entry)], size: true);
        var entry = entries.Attempts[0];
        var candidate = ExitFixture(entry, cut, 120, 121);
        var window = new NasdaqProtectionEvidenceWindow(cut.AsOfUtc, reportedAt.AsOfUtc, reportedAt.AsOfUtc.AddSeconds(10), "broker");
        var cash = new NasdaqProspectiveExitCashEvidence(entry.EntryId!, candidate.Observation.Quote.Evidence.Sha256, reportedAt.AsOfUtc,
            EntryFill: new(entry.EventId, Source, "fixture", 1, 101, window with { ObservedAtUtc = Entry.AsOfUtc }),
            ExitFill: new(entry.EventId, Source, "fixture", 1, 119, window),
            CashFlows: new(entry.EventId, Source, "fixture", Cost("Commission", "-1"), Cost("Fee", "0"),
                Cost("Financing", "0"), Cost("Adjustment", "0"), window));
        var earlier = Exit(entries, cut, [candidate], accounting: cash);
        Assert.Null(earlier.VerifiedNetR);
        Assert.Null(earlier.Financial!.FillProfit);
        var verified = Exit(entries, reportedAt, [candidate], accounting: cash);
        Assert.Equal(38m, verified.Financial!.QuoteProfit);
        Assert.Equal(36m, verified.Financial.FillProfit);
        Assert.Equal(35m / 22m, verified.VerifiedNetR);
        Assert.Equal(cut.AsOfUtc, verified.ModeledExitAtUtc);
        Assert.Equal(120m, verified.ModeledExitPrice);

        static NasdaqReportedMonetaryCost Cost(string category, string amount) =>
            new(category, "synthetic-broker") { Amount = amount, Currency = "USD", OriginalSignMeaning = "SignedCashFlow" };
    }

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

    private static (NasdaqProspectiveExitObservation Observation, Mt5CorrelatedExecutionInput Input, NasdaqProspectiveExecutableRange? Range)
        ExitFixture(NasdaqProspectiveEntryTrace entry, NasdaqProspectiveEntryCut cut, decimal bid, decimal ask, string? scenario = null)
    {
        var input = Quote(cut.AsOfUtc, scenario, bid, ask);
        var q = input.Qualification!;
        var position = entry.ModeledPosition!;
        var buy = position.Direction == M5FvgDirection.Bullish;
        var price = buy ? bid : ask;
        var binding = new NasdaqProspectiveQuoteBinding(entry.EventId, new("evidence", q.EvidenceSha256), new("response", q.ResponseSha256),
            new("basis", q.BasisSha256), q);
        var pin = new NasdaqEvidenceFile("coverage", q.EvidenceSha256);
        var range = new NasdaqProspectiveExecutableRange(entry.EntryId!, q.EvidenceSha256, q.NativeQuoteTimeMs, entry.Entry.AsOfUtc,
            cut.AsOfUtc, Source, buy ? "Bid" : "Ask", Math.Min(price, 100m), Math.Max(price, 101m),
            NasdaqProspectiveExit.CoverageMethod, new("synthetic-complete-executable-side", new string('d', 64)));
        return (new(cut, binding, pin, cut.AsOfUtc), input, range);
    }

    private static NasdaqProspectiveExitResult Exit(NasdaqProspectiveEntryResult entries, NasdaqProspectiveEntryCut cut,
        (NasdaqProspectiveExitObservation Observation, Mt5CorrelatedExecutionInput Input, NasdaqProspectiveExecutableRange? Range)[] samples,
        bool gap = false, NasdaqProspectiveExitCashEvidence? accounting = null)
    {
        var request = new NasdaqProspectiveExitRequest(NasdaqProspectiveExit.Version, samples.Select(row => row.Observation).ToArray(),
            accounting is null ? null : new(accounting.AvailableByUtc, new("accounting", new string('f', 64))));
        return NasdaqProspectiveExit.Evaluate(request, entries, cut, 0,
            bound => new(gap ? "Abstained" : "CausalClockAvailable", gap ? "CollectorClockOrRunDiscontinuity" : null,
                bound.AsOfUtc, 7200, 1, cut.AsOfUtc, [], [], [], []),
            (binding, _) => (samples.First(row => row.Observation.Quote == binding).Input, "Synthetic"),
            pin => samples.First(row => row.Observation.Coverage == pin).Range, _ => accounting);
    }

    private static NasdaqProspectiveEntryResult Run(bool sell, NasdaqProspectiveEntryCut frontier,
        NasdaqProspectiveEntryAttempt[] attempts, string? scenario = null, bool size = false, bool closureAware = false)
    {
        var direction = sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish;
        var pivot = new M5StructuralPivot("p", sell ? M5StructuralPivotKind.High : M5StructuralPivotKind.Low,
            sell ? 110 : 90, Signal.AddMinutes(-10), Signal.AddMinutes(-5), Signal, Profile.Id, false);
        var reference = new M1RealignmentCloseReference(new(Provider, Symbol, new(1, TimeframeUnit.Minute), Signal.AddMinutes(-1),
            Signal, 100, 101, 99, 100, null));
        var basis = new NasdaqEvidenceFile("synthetic", new string('c', 64));
        if (size)
        {
            var window = new NasdaqProtectionEvidenceWindow(Signal, Signal, frontier.AsOfUtc.AddSeconds(5), "synthetic-policy");
            attempts = attempts.Select(attempt => attempt with { Risk = new(new(Source, "fixture", "USD", direction,
                closureAware ? 1 : sell ? 20 : 22, closureAware ? 0.01m : 2,
                closureAware && scenario != "missing-margin" ? 0.01m : null, window), 2, window) }).ToArray();
        }
        var bindings = attempts.Distinct().ToDictionary(attempt => attempt.Quote.RealignmentId,
            attempt => Quote(attempt.Entry.AsOfUtc, scenario, monetary: size, tinyLots: closureAware));
        var arm = closureAware ? NasdaqClosureAwareInventory.ProfileId : "H1";
        var request = new NasdaqProspectiveEntryRequest(NasdaqProspectiveEntry.Version, arm, Profile.Id, TargetProfile.Id,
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
                ? "SelectedProtectiveStopInvalidated" : "ActiveProtectionObserved", pivot, feasible,
                new(direction, reference, Profile, "synthetic", 1, Signal.AddMinutes(-10), [], [], [], null,
                    true, 10, M5StructuralStopOutcome.StructuralReferenceIdentified, "Synthetic"));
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
                        Signal.AddSeconds(5), 2, new string('a', 64), new string('b', 64)) { HistoricalWarmup = scenario == "historical" }],
                    [new(arm, "ResearchOnly", null, [], [], events)])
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

    internal static Mt5CorrelatedExecutionInput Quote(DateTimeOffset at, string? scenario, decimal bid = 100m, decimal ask = 101m,
        bool monetary = false, bool tinyLots = false, int offsetHours = 2, string contractSize = "2")
    {
        var nonce = new string('a', 64);
        var native = at.AddHours(offsetHours).AddSeconds(scenario == "same-quote" ? -12 : -4).ToUnixTimeMilliseconds();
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
                bid = ((double)bid).ToString("E16", CultureInfo.InvariantCulture), ask = ((double)ask).ToString("E16", CultureInfo.InvariantCulture) },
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
                at.AddSeconds(-2), at.AddSeconds(scenario == "late" ? 1 : -1), at.AddSeconds(scenario == "stale" ? 0 : 10),
                at.AddSeconds(10)) { MonetarySpecificationBasisSha256 = monetary ? new string('c', 64) : null });

        object Specification(int start)
        {
            var spec = new Dictionary<string, object> { ["tick_size"] = Read(start, "2.5000000000000000E-001"),
                ["point"] = Read(start + 2, "5.0000000000000000E-001"), ["stops_level"] = Read(start + 4, "2") };
            if (!monetary) return spec;
            var fields = new Dictionary<string, string> { ["calculation_mode"] = "SYMBOL_CALC_MODE_CFDINDEX", ["contract_size"] = contractSize,
                ["tick_value_profit"] = "0.5", ["tick_value_loss"] = "0.6", ["profit_currency"] = "USD", ["account_currency"] = "USD",
                ["volume_min"] = tinyLots ? "0.01" : "0.1", ["volume_max"] = "2", ["volume_step"] = tinyLots ? "0.01" : "0.1", ["volume_limit"] = "3" };
            var phase = fields.ToDictionary(item => item.Key, item => (object)new { before_ms = start + 5, after_ms = start + 5,
                ok = true, error = 0, value = item.Value });
            phase["version"] = 1;
            spec["monetary"] = phase;
            return spec;
        }
        static object Read(int at, string value) => new { before_ms = at, after_ms = at + 1, ok = true, error = 0, value };
        static string Digest(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    }
}
