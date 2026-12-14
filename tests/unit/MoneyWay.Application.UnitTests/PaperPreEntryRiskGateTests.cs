using System.Collections.Concurrent;
using MoneyWay.Application.PaperTrading;
using MoneyWay.Domain.PaperTrading;
using MoneyWay.TestFixtures;
using static MoneyWay.TestFixtures.PaperSessionSyntheticFixture;

namespace MoneyWay.Application.UnitTests;

public sealed class PaperPreEntryRiskGateTests
{
    [Fact]
    public async Task AuthorizesExactCapAndRecoversTheOriginalDecisionWithoutPosting()
    {
        using var scenario = await Scenario.Create();
        var first = await scenario.Evaluate();
        Assert.Equal(PaperPreEntryRiskStatus.Authorized, first.Status);
        Assert.Equal(PaperPreEntryRiskGate.AuthorizationId(scenario.SessionId, "position"), first.AuthorizationId);
        Assert.Equal(At.AddMinutes(4), first.ObservedAtUtc);
        scenario.Clock.UtcNow = At.AddMinutes(5);
        Assert.Equal(first, await scenario.Evaluate());
        Assert.Equal(3, scenario.Store.Rows.Count);
        Assert.Equal(0, scenario.Store.Posts);

        // A signed publication entry cannot consume this policy without the durable decision digest.
        scenario.Clock.UtcNow = Cut;
        Assert.Equal(PaperSessionStatus.RiskAuthorizationUnavailable, (await scenario.RecordEntry(null)).Status);
        Assert.Equal(PaperSessionStatus.RiskAuthorizationUnavailable, (await scenario.RecordEntry(Configuration.Sha256)).Status);
        Assert.Equal(PaperSessionStatus.RiskAuthorizationUnavailable, (await scenario.RecordEntry(first.DecisionSha256, 94m)).Status);
        Assert.Equal(PaperSessionStatus.PublishedPositionOpen, (await scenario.RecordEntry(first.DecisionSha256)).Status);
        Assert.Equal(0, scenario.Store.Posts);
        Assert.Equal(PaperPreEntryRiskStatus.TooLate, (await scenario.Evaluate()).Status);
    }

    [Theory]
    [InlineData("policy", PaperPreEntryRiskStatus.PolicyUnavailable)]
    [InlineData("unapproved", PaperPreEntryRiskStatus.PolicyUnavailable)]
    [InlineData("account", PaperPreEntryRiskStatus.PolicyUnavailable)]
    [InlineData("candidate", PaperPreEntryRiskStatus.PolicyUnavailable)]
    [InlineData("authority", PaperPreEntryRiskStatus.AuthorizationUnavailable)]
    [InlineData("wrong-purpose", PaperPreEntryRiskStatus.AuthorizationUnavailable)]
    [InlineData("loss", PaperPreEntryRiskStatus.EvidenceInvalid)]
    [InlineData("cost", PaperPreEntryRiskStatus.EvidenceInvalid)]
    [InlineData("cost-source", PaperPreEntryRiskStatus.EvidenceInvalid)]
    [InlineData("stale-basis", PaperPreEntryRiskStatus.EvidenceInvalid)]
    [InlineData("exposure", PaperPreEntryRiskStatus.RiskLimitExceeded)]
    [InlineData("budget", PaperPreEntryRiskStatus.RiskLimitExceeded)]
    [InlineData("cap", PaperPreEntryRiskStatus.RiskLimitExceeded)]
    [InlineData("expired", PaperPreEntryRiskStatus.PolicyInactive)]
    [InlineData("backdated", PaperPreEntryRiskStatus.AuthorizationUnavailable)]
    [InlineData("available-at-entry", PaperPreEntryRiskStatus.AuthorizationUnavailable)]
    [InlineData("available-after-entry", PaperPreEntryRiskStatus.AuthorizationUnavailable)]
    [InlineData("binding", PaperPreEntryRiskStatus.MissingBindingOrIntent)]
    public async Task RejectsUnsupportedOrLateEvidence(string change, PaperPreEntryRiskStatus expected)
    {
        using var scenario = await Scenario.Create(change);
        var result = await scenario.Evaluate();
        Assert.Equal(expected, result.Status);
        Assert.Null(result.AuthorizationId);
        Assert.Null(result.DecisionSha256);
        Assert.Equal(0, scenario.Store.Posts);
    }

    [Fact]
    public async Task MissingRiskAtTheDecisionCutCannotBeRetriedWithLaterAuthorization()
    {
        using var scenario = await Scenario.Create("risk-later");
        Assert.Equal(PaperPreEntryRiskStatus.AuthorizationUnavailable, (await scenario.Evaluate()).Status);
        scenario.Clock.UtcNow = At.AddMinutes(5);
        Assert.Equal(PaperPreEntryRiskStatus.DecisionConflict, (await scenario.Evaluate()).Status);
        Assert.Equal(PaperSessionStatus.RiskAuthorizationUnavailable, (await scenario.RecordEntry("missing")).Status);
    }

    [Fact]
    public async Task FutureRevocationDoesNotChangeEarlierDecisionButBlocksEntryWhenObservable()
    {
        using var scenario = await Scenario.Create();
        scenario.Evidence.Revoke(scenario.BindingPolicy.Sha256, At.AddMinutes(5), At.AddMinutes(5));
        var authorized = await scenario.Evaluate();
        Assert.Equal(PaperPreEntryRiskStatus.Authorized, authorized.Status);
        scenario.Clock.UtcNow = At.AddMinutes(5);
        Assert.Equal(PaperPreEntryRiskStatus.PolicyInactive, (await scenario.Evaluate()).Status);
        Assert.Equal(PaperSessionStatus.RiskAuthorizationUnavailable, (await scenario.RecordEntry(authorized.DecisionSha256)).Status);
    }

    [Fact]
    public async Task EntryAtTheEvaluationCutAndDurabilityAfterEntryBothFailClosed()
    {
        using var late = await Scenario.Create();
        late.Clock.UtcNow = Scenario.Entry;
        Assert.Equal(PaperPreEntryRiskStatus.TooLate, (await late.Evaluate()).Status);
        Assert.Single(late.Store.Rows);

        using var slow = await Scenario.Create();
        slow.Store.AfterAppend = key => { if (key == "pre-entry-risk:v1") slow.Clock.UtcNow = Scenario.Entry; };
        var result = await slow.Evaluate();
        Assert.Equal(PaperPreEntryRiskStatus.TooLate, result.Status);
        Assert.Null(result.DecisionSha256);
        Assert.Equal(2, slow.Store.Rows.Count);
    }

    [Fact]
    public async Task ConcurrentConflictingIntentsRecordOnlyOneRiskAllocation()
    {
        using var scenario = await Scenario.Create();
        var alternate = scenario.AddIntent(scenario.Intent with { CurrentExposure = 499m });
        var meeting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var participants = 0;
        scenario.Store.BeforeAppend = key =>
        {
            if (key != "pre-entry-risk:v1") return Task.CompletedTask;
            if (Interlocked.Increment(ref participants) == 2) meeting.SetResult();
            return meeting.Task.WaitAsync(TimeSpan.FromSeconds(5));
        };
        var results = await Task.WhenAll(scenario.Evaluate(), scenario.Evaluate(alternate));
        Assert.Single(results, row => row.Status == PaperPreEntryRiskStatus.Authorized);
        Assert.Single(results, row => row.Status == PaperPreEntryRiskStatus.DecisionConflict);
        Assert.Equal(3, scenario.Store.Rows.Count);
    }

    private sealed class Scenario : IDisposable
    {
        internal static readonly DateTimeOffset Entry = At.AddMinutes(6);
        internal readonly PaperSessionSyntheticFixture Evidence = new();
        internal readonly FixedClock Clock = new() { UtcNow = At.AddMinutes(4) };
        internal readonly Store Store = new();
        internal Guid SessionId { get; } = Guid.NewGuid();
        internal PaperPreEntryRiskIntent Intent { get; private set; } = null!;
        internal PaperProvenance BindingPolicy { get; private set; } = null!;
        private (string Reference, string Hash) binding;
        private (string Intent, string Risk, string RiskHash) initial;

        internal static async Task<Scenario> Create(string change = "")
        {
            var self = new Scenario();
            try
            {
                var policy = new PaperPreEntryRiskPolicy(self.SessionId, self.Store.Id, V2, "US100", Configuration, "synthetic.v1",
                    "USD", "SyntheticBalance", 100m, 1000m, TimeSpan.FromMinutes(5), PaperPlannedCostTreatment.IncludedWithEvidence,
                    self.Evidence.SignerSha256(PaperSessionEvidenceKind.Risk), At, At.AddMinutes(12));
                policy = change switch
                {
                    "account" => policy with { AccountId = Guid.NewGuid() },
                    "candidate" => policy with { Scope = V3 },
                    "authority" => policy with { RiskSignerSha256 = self.Evidence.SignerSha256(PaperSessionEvidenceKind.Binding) },
                    "expired" => policy with { ExpiresAtUtc = Entry },
                    _ => policy
                };
                var signed = self.Evidence.Add(PaperSessionEvidenceKind.RiskPolicy, policy, At, wrongSigner: change == "unapproved");
                self.BindingPolicy = new(PaperPreEntryRiskGate.PolicySource,
                    change == "policy" ? "missing" : signed.Reference, signed.Hash);
                self.binding = self.Evidence.Add(PaperSessionEvidenceKind.Binding,
                    new PaperSessionBinding(self.SessionId, self.Store.Id, V2, "US100", Configuration, self.BindingPolicy), At);
                if (change != "binding")
                    Assert.Equal(PaperSessionStatus.Recorded, (await self.Session().BindAsync(self.binding.Reference, At, default)).Status);
                var intent = new PaperPreEntryRiskIntent(self.binding.Hash, "position", Entry, PaperPlannedDirection.Buy,
                    100m, 95m, 110m, "USD", "SyntheticBalance", 10_000m, At.AddMinutes(2), 100m, 80m, 100m,
                    PaperPlannedCostTreatment.IncludedWithEvidence, 500m, 500m, Entry, Configuration, Configuration,
                    Configuration, Configuration, Configuration, Configuration);
                self.Intent = change switch
                {
                    "loss" => intent with { LossEvidence = null! },
                    "cost" => intent with { CostTreatment = PaperPlannedCostTreatment.Unknown },
                    "cost-source" => intent with { CostEvidence = null! },
                    "stale-basis" => intent with { AccountBasisAtUtc = At },
                    "exposure" => intent with { CurrentExposure = 500.01m },
                    "budget" => intent with { RequestedRiskBudget = 99m },
                    "cap" => intent with { AccountBasisAmount = 9999.99m },
                    _ => intent
                };
                self.initial = self.AddIntent(self.Intent, change);
                return self;
            }
            catch { self.Dispose(); throw; }
        }

        internal (string Intent, string Risk, string RiskHash) AddIntent(PaperPreEntryRiskIntent intent, string change = "")
        {
            var signed = Evidence.Add(PaperSessionEvidenceKind.RiskIntent, intent, At.AddMinutes(2));
            var available = change switch
            {
                "risk-later" => At.AddMinutes(5),
                "available-at-entry" => Entry,
                "available-after-entry" => Entry.AddTicks(1),
                _ => At.AddMinutes(3)
            };
            var established = change == "backdated" ? At.AddMinutes(1) : At.AddMinutes(3);
            var risk = Evidence.Add(change == "wrong-purpose" ? PaperSessionEvidenceKind.Entry : PaperSessionEvidenceKind.Risk,
                new PaperSessionRisk(binding.Hash, PaperPreEntryRiskGate.AuthorizationId(SessionId, intent.PositionId),
                    intent.PositionId, "USD", intent.InitialStopRisk, established, BindingPolicy)
                { PreEntryIntentSha256 = signed.Hash }, available);
            return (signed.Reference, risk.Reference, risk.Hash);
        }

        internal Task<PaperPreEntryRiskResult> Evaluate((string Intent, string Risk, string RiskHash)? alternate = null)
        {
            var evidence = alternate ?? initial;
            return new PaperPreEntryRiskGate(Store, Evidence, Evidence.Verifier(), Clock)
                .EvaluateAsync(binding.Reference, evidence.Intent, evidence.Risk, default);
        }

        internal Task<PaperSessionResult> RecordEntry(string? digest, decimal stop = 95m)
        {
            var terms = new PaperPublishedEntryTerms("Bullish", 100m, stop, 110m);
            var receipt = new PaperPublishedReceipt(1, Configuration.Sha256);
            var entry = Evidence.Add(PaperSessionEvidenceKind.Entry,
                new PaperSessionEntry(binding.Hash, "position", initial.RiskHash, Entry)
                { PublishedTerms = terms, PublicationReceipt = receipt, PreEntryDecisionSha256 = digest }, Entry.AddMinutes(1));
            return Session().ProcessPublishedTradeAsync(new(SessionId, V2, "US100", Configuration.Sha256, "position",
                Entry, Entry.AddMinutes(1), terms, receipt, null, null, null), binding.Reference, entry.Reference, initial.Risk, null, Cut, default);
        }

        private SupervisedPaperSession Session() => new(Store, Store, Evidence, Evidence.Verifier());
        public void Dispose() => Evidence.Dispose();
    }

    private sealed class FixedClock : TimeProvider
    {
        internal DateTimeOffset UtcNow { get; set; }
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    private sealed class Store : IPaperLedger, IPaperSessionJournal
    {
        internal Guid Id { get; } = Guid.NewGuid();
        internal int Posts { get; private set; }
        internal ConcurrentDictionary<(Guid, string), PaperSessionJournalEntry> Rows { get; } = new();
        internal Func<string, Task>? BeforeAppend { get; set; }
        internal Action<string>? AfterAppend { get; set; }

        public Task<PaperSessionJournalEntry?> ReadAsync(Guid id, string key, CancellationToken token) =>
            Task.FromResult(Rows.TryGetValue((id, key), out var row) ? row : null);

        public async Task<PaperSessionJournalWrite> AppendAsync(PaperSessionJournalEntry row, CancellationToken token)
        {
            if (BeforeAppend is not null) await BeforeAppend(row.Key);
            var key = (row.SessionId, row.Key);
            var result = Rows.TryAdd(key, row) ? PaperSessionJournalWrite.Recorded :
                Rows[key] == row ? PaperSessionJournalWrite.AlreadyRecorded : PaperSessionJournalWrite.Conflict;
            AfterAppend?.Invoke(row.Key);
            return result;
        }

        public Task<PaperLedgerSnapshot?> ReadAsync(Guid id, CancellationToken token) =>
            Task.FromResult<PaperLedgerSnapshot?>(id == Id ? new(Id, "USD", V2, 10_000m, 10_000m, []) : null);
        public Task<PaperOutcomeWriteStatus> PostOutcomeAsync(PaperAuthorizedOutcome request, CancellationToken token)
        {
            Posts++;
            return Task.FromResult(PaperOutcomeWriteStatus.Recorded);
        }
        public Task<PaperLedgerSnapshot> InitializeAsync(PaperAccountOpening request, CancellationToken token) => throw new NotSupportedException();
        public Task PostValuationAsync(Guid id, PaperValuation request, CancellationToken token) => throw new NotSupportedException();
        public Task ReverseValuationAsync(Guid id, Guid reversal, Guid original, PaperProvenance provenance, CancellationToken token) =>
            throw new NotSupportedException();
    }
}
