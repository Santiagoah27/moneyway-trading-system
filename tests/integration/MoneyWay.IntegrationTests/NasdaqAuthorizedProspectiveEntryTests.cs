using System.Collections.Concurrent;
using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.PaperTrading;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Domain.PaperTrading;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.TestFixtures;
using MoneyWay.Worker;
using static MoneyWay.TestFixtures.PaperSessionSyntheticFixture;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqAuthorizedProspectiveEntryTests
{
    [Theory]
    [InlineData(false, 101)]
    [InlineData(true, 100)]
    public async Task RequiresTwoQualifiedObservationsAndTheOriginalDurableRisk(bool sell, decimal price)
    {
        using var fixture = await Fixture.Create(sell: sell);
        var terms = fixture.ObserveTerms(Fixture.TermsCut);
        Assert.Equal(price, terms!.Bracket.EntryPrice);
        Assert.Equal(Fixture.TermsCut.AsOfUtc, terms.AvailableAtUtc);
        Assert.Null(fixture.ObserveTerms(Fixture.SignalCut));
        Assert.Equal("AwaitingProposedEntryCut", (await fixture.Run(Fixture.TermsCut)).Status);
        var result = await fixture.Run(Fixture.FillCut, [fixture.Fill, fixture.Fill]);
        Assert.Equal("AuthorizedQuoteBasedModeledEntry", result.Status);
        Assert.Equal(Fixture.FillCut.AsOfUtc, result.Position!.EntryUtc);
        Assert.Equal(price, result.Position.EntryPrice);
        Assert.Equal(Fixture.TermsCut.AsOfUtc.AddSeconds(2), result.AuthorizedAtUtc);
        Assert.Null(result.Position.GrossR);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.Equal(0, fixture.Store.PostCount);
        var suffix = fixture.Observation(Fixture.LaterCut);
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(await fixture.Run(Fixture.LaterCut, [fixture.Fill, suffix])));
        Assert.Equal(4, fixture.Store.Rows.Count);
        Assert.Equal("EntryDecisionConflict", (await fixture.Run(Fixture.FillCut,
            plan: fixture.Plan with { FillRiskReviewReference = "replacement" })).Status);
    }

    [Theory]
    [InlineData("unavailable-terms", "ExecutionQualificationNotYetObservable")]
    [InlineData("stop", "SelectedProtectiveStopInvalidated")]
    [InlineData("no-quote", "SubsequentQuoteUnavailable")]
    [InlineData("late", "SubsequentQuoteUnavailable")]
    [InlineData("different-price", "QuotedPriceDiffersFromAuthorizedTerms")]
    [InlineData("conflict", "SubsequentQuoteConflict")]
    [InlineData("disconnected", "EntryReceiptContinuityUnavailable")]
    [InlineData("missing-label", "EntryReceiptContinuityUnavailable")]
    [InlineData("sparse-ticks", "PreEntryExecutablePathUnavailable")]
    [InlineData("touch", "BracketTouchedBeforeModeledEntry")]
    [InlineData("risk-rejected", "PriorRiskOrFillReviewUnavailable")]
    [InlineData("risk-late", "PriorRiskOrFillReviewUnavailable")]
    [InlineData("risk-equal", "PriorRiskOrFillReviewUnavailable")]
    [InlineData("risk-same-quote-event", "QuoteNotProvenAfterRiskAuthorization")]
    [InlineData("review-overexposure", "PriorRiskOrFillReviewUnavailable")]
    [InlineData("review-risk-changed", "PriorRiskOrFillReviewUnavailable")]
    [InlineData("review-late", "PriorRiskOrFillReviewUnavailable")]
    [InlineData("revoked", "PriorRiskOrFillReviewUnavailable")]
    public async Task AbstainsOnIncompleteConflictingOrLateEvidence(string scenario, string status)
    {
        using var fixture = await Fixture.Create(scenario);
        var result = await fixture.Run(Fixture.FillCut);
        Assert.Equal(status, result.Status);
        Assert.Null(result.Position);
        Assert.Equal(0, fixture.Store.PostCount);
        Assert.Equal(result, await fixture.Run(Fixture.LaterCut, [fixture.Fill]));
    }

    [Fact]
    public async Task AQuoteUnavailableAtEntryCannotBeAddedOnRestart()
    {
        using var fixture = await Fixture.Create();
        var first = await fixture.Run(Fixture.FillCut, []);
        Assert.Equal("SubsequentQuoteUnavailable", first.Status);
        Assert.Equal(first, await fixture.Run(Fixture.LaterCut, [fixture.Fill]));
    }

    private sealed class Fixture(string scenario, bool sell) : IDisposable
    {
        private static readonly DateTimeOffset Signal = At.AddMinutes(-15);
        internal static readonly NasdaqProspectiveEntryCut SignalCut = Cut(10, 1);
        internal static readonly NasdaqProspectiveEntryCut TermsCut = Cut(20, 2);
        internal static readonly NasdaqProspectiveEntryCut FillCut = Cut(45, 3);
        internal static readonly NasdaqProspectiveEntryCut LaterCut = Cut(55, 4);
        private static readonly M5StructuralPivotProfile StopProfile = new(1, 1);
        private static readonly StructuralTargetProfile TargetProfile = new(StructuralTargetPolicy.NearestAuditedSessionExtreme, null);
        private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
        private static readonly MarketSymbol Symbol = new("US100");
        private static readonly PaperAccountScope Scope = new(NasdaqAuthorizedProspectiveEntry.Version, "1.0.0", PaperEvidenceClass.ConditionalOhlc);
        private readonly Dictionary<string, Mt5CorrelatedExecutionInput> quotes = [];
        private readonly PaperSessionSyntheticFixture evidence = new();
        internal readonly Store Store = new();
        private PaperPreEntryRiskGate gate = null!;
        internal NasdaqAuthorizedEntryPlan Plan { get; private set; } = null!;
        internal NasdaqProspectiveEntryAttempt Fill { get; private set; } = null!;

        internal static async Task<Fixture> Create(string scenario = "", bool sell = false)
        {
            var fixture = new Fixture(scenario, sell);
            try { await fixture.Initialize(); return fixture; }
            catch { fixture.Dispose(); throw; }
        }

        private async Task Initialize()
        {
            var terms = Observation(TermsCut, scenario == "unavailable-terms" ? "late" : null);
            Fill = Observation(FillCut, scenario == "late" ? "late" : null, changed: scenario == "different-price");
            var policy = new NasdaqProspectiveEntryRequest(NasdaqAuthorizedProspectiveEntry.Version, "H1", StopProfile.Id,
                TargetProfile.Id, Signal.AddMinutes(-1), new("fixture", Configuration.Sha256), []);
            var session = Guid.NewGuid();
            var signedPolicy = evidence.Add(PaperSessionEvidenceKind.RiskPolicy, new PaperPreEntryRiskPolicy(session, Store.Id, Scope,
                "US100", Configuration, "synthetic", "USD", "Balance", 100, 1000, TimeSpan.FromMinutes(2),
                PaperPlannedCostTreatment.IncludedWithEvidence, evidence.SignerSha256(PaperSessionEvidenceKind.Risk),
                Signal, FillCut.AsOfUtc.AddSeconds(1)), Signal);
            var policyBasis = new PaperProvenance(PaperPreEntryRiskGate.PolicySource, signedPolicy.Reference, signedPolicy.Hash);
            var binding = evidence.Add(PaperSessionEvidenceKind.Binding,
                new PaperSessionBinding(session, Store.Id, Scope, "US100", Configuration, policyBasis), Signal);
            var supervisor = new SupervisedPaperSession(Store, Store, evidence, evidence.Verifier());
            Assert.Equal(PaperSessionStatus.Recorded, (await supervisor.BindAsync(binding.Reference, Signal, default)).Status);
            var signedAt = scenario == "risk-equal" ? FillCut.AsOfUtc :
                scenario == "risk-same-quote-event" ? FillCut.AsOfUtc.AddSeconds(-4) : TermsCut.AsOfUtc.AddSeconds(2);
            var intent = new PaperPreEntryRiskIntent(binding.Hash, "position", FillCut.AsOfUtc,
                sell ? PaperPlannedDirection.Sell : PaperPlannedDirection.Buy, sell ? 100m : 101m,
                sell ? 110m : 90m, sell ? 80m : 120m, "USD", "Balance", 10_000m, TermsCut.AsOfUtc, 50m,
                10m, 12m, PaperPlannedCostTreatment.IncludedWithEvidence, 0m, 500m, FillCut.AsOfUtc,
                Configuration, Configuration with { Sha256 = terms.Quote.Evidence.Sha256 },
                Configuration with { Reference = "pivot" }, Configuration, Configuration, Configuration);
            var signedIntent = evidence.Add(PaperSessionEvidenceKind.RiskIntent, intent, TermsCut.AsOfUtc);
            var signedRisk = evidence.Add(PaperSessionEvidenceKind.Risk,
                new PaperSessionRisk(binding.Hash, PaperPreEntryRiskGate.AuthorizationId(session, "position"), "position",
                    "USD", scenario == "risk-rejected" ? 20m : 10m, signedAt, policyBasis)
                { PreEntryIntentSha256 = signedIntent.Hash }, scenario == "risk-late" ? FillCut.AsOfUtc.AddTicks(1) : signedAt);
            gate = new(Store, evidence, evidence.Verifier(), new FixedClock(signedAt));
            var authorized = await gate.EvaluateAsync(binding.Reference, signedIntent.Reference, signedRisk.Reference, default);
            var closingEvidence = intent with
            {
                EntryEvidence = intent.EntryEvidence with { Sha256 = Fill.Quote.Evidence.Sha256 },
                AccountBasisAtUtc = FillCut.AsOfUtc.AddSeconds(-1),
                CurrentExposure = scenario == "review-overexposure" ? 501m : 0m,
                InitialStopRisk = scenario == "review-risk-changed" ? 11m : 10m
            };
            var review = evidence.Add(PaperSessionEvidenceKind.FillRiskReview, closingEvidence,
                scenario == "review-late" ? FillCut.AsOfUtc.AddTicks(1) : FillCut.AsOfUtc);
            if (scenario == "revoked")
                evidence.Revoke(signedPolicy.Hash, FillCut.AsOfUtc, FillCut.AsOfUtc);
            Plan = new(session, Store.Id, DateOnly.FromDateTime(Signal.DateTime), policy, terms, FillCut,
                authorized.DecisionSha256 ?? "missing", review.Reference, new("coverage", Configuration.Sha256));
        }

        internal NasdaqAuthorizedEntryTerms? ObserveTerms(NasdaqProspectiveEntryCut frontier) =>
            NasdaqAuthorizedProspectiveEntry.ObserveTerms(Plan.Policy, Plan.Terms, frontier, 0, Replay, ReadQuote);

        internal Task<NasdaqAuthorizedEntryResult> Run(NasdaqProspectiveEntryCut frontier,
            NasdaqProspectiveEntryAttempt[]? observations = null, NasdaqAuthorizedEntryPlan? plan = null)
        {
            observations ??= scenario switch
            {
                "no-quote" => [],
                "conflict" => [Fill, Observation(FillCut, changed: true)],
                _ => [Fill]
            };
            var labels = new[] { SignalCut, TermsCut, FillCut }
                .Where(cut => scenario != "missing-label" || cut != TermsCut)
                .Select(cut => new Mt5LocalReceiptLabel(cut.Boundary.Sequence, cut.Boundary.RecordSha256!, cut.AsOfUtc.AddSeconds(-1)))
                .ToArray();
            return new NasdaqAuthorizedProspectiveEntry(Store, gate)
                .EvaluateAsync(plan ?? Plan, frontier, observations, Prefix(), labels, 0, Replay, ReadQuote, ReadCoverage, default);
        }

        private NasdaqProspectiveExecutableRange? ReadCoverage(NasdaqEvidenceFile pin)
        {
            if (scenario == "sparse-ticks") return null;
            var (trace, _) = NasdaqProspectiveEntry.Observe(Plan.Policy, Fill, FillCut, 0, Replay, ReadQuote);
            return new(trace.DecisionId!, Fill.Quote.Evidence.Sha256, Fill.Quote.Qualification.NativeQuoteTimeMs,
                SignalCut.AsOfUtc, FillCut.AsOfUtc, new(Provider, Symbol, "OANDA_Global-Demo-1"), sell ? "Ask" : "Bid",
                scenario == "touch" ? 90m : 99m, 102m, NasdaqProspectiveExit.CoverageMethod, pin);
        }

        internal NasdaqProspectiveEntryAttempt Observation(NasdaqProspectiveEntryCut cut, string? condition = null, bool changed = false)
        {
            var quote = NasdaqProspectiveEntryTests.Quote(cut.AsOfUtc, condition, ask: changed ? 102m : 101m);
            var q = quote.Qualification!;
            quotes[q.EvidenceSha256] = quote;
            return new(SignalCut, cut, new("position", new("evidence", q.EvidenceSha256), new("response", q.ResponseSha256),
                new("basis", q.BasisSha256), q));
        }

        private (Mt5CorrelatedExecutionInput?, string) ReadQuote(NasdaqProspectiveQuoteBinding binding, DateTimeOffset _) =>
            (quotes.GetValueOrDefault(binding.Evidence.Sha256), "QuoteMissing");

        private NasdaqCausalPreparationResult Replay(NasdaqProspectiveEntryCut cut, NasdaqProspectiveQuoteBinding? quote)
        {
            var quoted = quote is null ? null : quotes[quote.Evidence.Sha256].Evidence.At(cut.AsOfUtc, Provider, Symbol, quote.Qualification);
            var stop = sell ? 110m : 90m;
            var execution = quoted?.Input is not { } input ? null : new NasdaqProtectionFeasibilityAssessment(
                NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints, "SyntheticQualified",
                sell ? input.Quote.Bid : input.Quote.Ask, Quote: input.Quote, Specification: input.Specification);
            var pivot = new M5StructuralPivot("pivot", sell ? M5StructuralPivotKind.High : M5StructuralPivotKind.Low,
                stop, Signal.AddMinutes(-10), Signal.AddMinutes(-5), Signal, StopProfile.Id, false);
            var direction = sell ? M5FvgDirection.Bearish : M5FvgDirection.Bullish;
            var reference = new M1RealignmentCloseReference(new(Provider, Symbol, new(1, TimeframeUnit.Minute), Signal.AddMinutes(-1),
                Signal, 100, 101, 99, 100, null));
            var protective = new NasdaqProspectiveProtectionReview(StopProfile.Id,
                scenario == "stop" && cut == FillCut ? "SelectedProtectiveStopInvalidated" : "ActiveProtectionObserved",
                pivot, execution ?? (quoted is null ? null : new(NasdaqProtectionFeasibilityStatus.EvidenceUnavailable, quoted.Reason)), null);
            var target = new StructuralTargetEvaluation(reference, direction, TargetProfile, "synthetic", [], [], ["target"],
                sell ? 80m : 120m, 20m, StructuralTargetOutcome.TargetIdentified, "Synthetic");
            var marketEvent = new NasdaqProspectiveDecisionEvent("position", Signal, cut.AsOfUtc, [], null, null, "Synthetic", [target], [protective]);
            return new("ResearchDecisionEvaluated", null, cut.AsOfUtc, 7200, 1, cut.AsOfUtc.AddMinutes(1), [], [], [], [])
            {
                DecisionConsumer = new("ResearchDecisionEvaluated", null, cut.AsOfUtc, "synthetic", false, cut.Boundary,
                    [new("M1", new(1, "synthetic"), Signal, Signal.AddMinutes(-1), Signal, Signal.AddSeconds(5), 1,
                        SignalCut.Boundary.RecordSha256!, null)],
                    [new("H1", "ResearchOnly", null, [], [], [marketEvent])])
            };
        }

        private ValidatedMt5ReceiptPrefix Prefix()
        {
            var cuts = new[] { SignalCut, TermsCut, FillCut };
            var records = cuts.Select((cut, index) =>
            {
                var boundary = cut.Boundary;
                var previous = index == 0 ? null : cuts[index - 1].Boundary;
                var connected = scenario != "disconnected" || index != 1;
                var metadata = new Mt5CollectorMetadata(boundary.Sequence, "run", boundary.Sequence, "sample", 0, 1, 1, 1,
                    null, null, null, true, true, true, previous?.RecordFile, previous?.RecordSha256, null, null, null);
                var acquisition = new Mt5NativeAcquisition("synthetic", boundary.RecordFile!, boundary.RecordSha256!, metadata,
                    6411, "passed", connected, connected, null, null, null, [])
                { EvidenceKind = Mt5ReceiptEvidenceKind.AcquisitionSnapshot };
                return new Mt5ReceiptRecord(boundary.RecordFile, boundary.RecordSha256, true, Mt5ReceiptStatus.Validated,
                    Mt5ReceiptDisposition.New, acquisition, []);
            }).ToArray();
            return ValidatedMt5ReceiptPrefix.Select(new("synthetic", records, [], new("synthetic", [])), FillCut.Boundary).Prefix!;
        }

        private static NasdaqProspectiveEntryCut Cut(int seconds, long sequence) =>
            new(Signal.AddSeconds(seconds), new(sequence, sequence.ToString("x64")));

        public void Dispose() => evidence.Dispose();
    }

    private sealed class FixedClock(DateTimeOffset instant) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => instant;
    }

    private sealed class Store : IPaperSessionJournal, IPaperLedger
    {
        internal Guid Id { get; } = Guid.NewGuid();
        internal int PostCount { get; private set; }
        internal ConcurrentDictionary<(Guid, string), PaperSessionJournalEntry> Rows { get; } = new();
        public Task<PaperSessionJournalEntry?> ReadAsync(Guid id, string key, CancellationToken token) =>
            Task.FromResult(Rows.GetValueOrDefault((id, key)));
        public Task<PaperSessionJournalWrite> AppendAsync(PaperSessionJournalEntry row, CancellationToken token) =>
            Task.FromResult(Rows.TryAdd((row.SessionId, row.Key), row) ? PaperSessionJournalWrite.Recorded :
                Rows[(row.SessionId, row.Key)] == row ? PaperSessionJournalWrite.AlreadyRecorded : PaperSessionJournalWrite.Conflict);
        public Task<PaperLedgerSnapshot?> ReadAsync(Guid id, CancellationToken token) =>
            Task.FromResult<PaperLedgerSnapshot?>(id == Id
                ? new(Id, "USD", new(NasdaqAuthorizedProspectiveEntry.Version, "1.0.0", PaperEvidenceClass.ConditionalOhlc), 10_000m, 10_000m, []) : null);
        public Task<PaperOutcomeWriteStatus> PostOutcomeAsync(PaperAuthorizedOutcome request, CancellationToken token)
        {
            PostCount++;
            return Task.FromResult(PaperOutcomeWriteStatus.Recorded);
        }
        public Task<PaperLedgerSnapshot> InitializeAsync(PaperAccountOpening request, CancellationToken token) => throw new NotSupportedException();
        public Task PostValuationAsync(Guid id, PaperValuation request, CancellationToken token) => throw new NotSupportedException();
        public Task ReverseValuationAsync(Guid id, Guid reversal, Guid original, PaperProvenance provenance, CancellationToken token) =>
            throw new NotSupportedException();
    }
}
