using MoneyWay.Application.PaperTrading;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.PaperTrading;
using MoneyWay.TestFixtures;
using static MoneyWay.TestFixtures.PaperSessionSyntheticFixture;

namespace MoneyWay.Application.UnitTests;

public sealed class SupervisedPaperSessionTests
{
    private static readonly CancellationToken Token = CancellationToken.None;

    [Fact]
    public async Task RequiresTrustedCompatibleAndImmutableBindingAndRiskBeforeEntry()
    {
        using var evidence = new PaperSessionSyntheticFixture();
        var ledger = new Ledger();
        var session = new SupervisedPaperSession(ledger, new Journal(), evidence, evidence.Verifier());
        var binding = new PaperSessionBinding(Guid.NewGuid(), ledger.Id, V2, "US100", Configuration, Policy);
        Assert.Equal(PaperSessionStatus.BindingMissing, (await session.RecordEntryAsync(binding.SessionId, "e", "r", Cut, Token)).Status);
        foreach (var mismatch in new[] { binding with { AccountId = Guid.NewGuid() }, binding with { Scope = V3 },
            binding with { Scope = V2 with { Version = "3.0.0" } },
            binding with { Scope = V2 with { EvidenceClass = PaperEvidenceClass.QualifiedSimulation } } })
        {
            var wrong = evidence.Add(PaperSessionEvidenceKind.Binding, mismatch, At);
            Assert.Equal(PaperSessionStatus.AccountScopeMismatch, (await session.BindAsync(wrong.Reference, Cut, Token)).Status);
        }
        var forged = evidence.Add(PaperSessionEvidenceKind.Binding, binding, At, wrongSigner: true);
        Assert.Equal(PaperSessionStatus.EvidenceUnavailable, (await session.BindAsync(forged.Reference, Cut, Token)).Status);
        var source = evidence.Add(PaperSessionEvidenceKind.Binding, binding, At);
        Assert.Equal(PaperSessionStatus.Recorded, (await session.BindAsync(source.Reference, Cut, Token)).Status);
        Assert.Equal(PaperSessionStatus.AlreadyRecorded, (await session.BindAsync(source.Reference, Cut, Token)).Status);
        var conflict = evidence.Add(PaperSessionEvidenceKind.Binding, binding with { Instrument = "other" }, At);
        Assert.Equal(PaperSessionStatus.BindingConflict, (await session.BindAsync(conflict.Reference, Cut, Token)).Status);

        var entry = evidence.AddEntry(source.Hash, "position", out var risk);
        Assert.Equal(PaperSessionStatus.RiskAuthorizationUnavailable,
            (await session.RecordEntryAsync(binding.SessionId, entry.Reference, "missing", Cut, Token)).Status);
        var late = evidence.AddEntry(source.Hash, "late", out var lateRisk, At.AddMinutes(5));
        Assert.Equal(PaperSessionStatus.RiskAuthorizationUnavailable,
            (await session.RecordEntryAsync(binding.SessionId, late.Reference, lateRisk.Reference, Cut, Token)).Status);
        Assert.Equal(PaperSessionStatus.Recorded, (await session.RecordEntryAsync(binding.SessionId, entry.Reference, risk.Reference, Cut, Token)).Status);
        var different = evidence.AddEntry(source.Hash, "position", out var differentRisk, amount: 2m);
        Assert.Equal(PaperSessionStatus.EntryConflict,
            (await session.RecordEntryAsync(binding.SessionId, different.Reference, differentRisk.Reference, Cut, Token)).Status);
        var noPolicy = binding with { SessionId = Guid.NewGuid(), RiskPolicy = null };
        var noPolicyEvidence = evidence.Add(PaperSessionEvidenceKind.Binding, noPolicy, At);
        Assert.Equal(PaperSessionStatus.Recorded, (await session.BindAsync(noPolicyEvidence.Reference, Cut, Token)).Status);
        var noPolicyEntry = evidence.AddEntry(noPolicyEvidence.Hash, "no-policy", out var noPolicyRisk);
        Assert.Equal(PaperSessionStatus.RiskAuthorizationUnavailable,
            (await session.RecordEntryAsync(noPolicy.SessionId, noPolicyEntry.Reference, noPolicyRisk.Reference, Cut, Token)).Status);
        Assert.Equal(0, ledger.Posts);
    }

    [Fact]
    public async Task RequiresAuthenticApprovalForExactValuationAndOriginalOutcome()
    {
        using var evidence = new PaperSessionSyntheticFixture();
        var (session, ledger, id, entryHash) = await Open(evidence, "position");
        var outcome = evidence.AddOutcome(id, "position", entryHash, 1.2345m);
        var preview = await session.AccountAsync(id, "position", null, Cut, Token);
        Assert.Equal(PaperOutcomeAccountingStatus.AuthorizationUnavailable, preview.Accounting!.Status);
        var approval = new PaperSessionApproval(entryHash, outcome.Hash, preview.Accounting.ValuationSha256!);
        var attempts = new[]
        {
            evidence.Add(PaperSessionEvidenceKind.Approval, approval, Cut, wrongSigner: true),
            evidence.Add(PaperSessionEvidenceKind.Outcome, approval, Cut),
            evidence.Add(PaperSessionEvidenceKind.Approval, approval with { ValuationSha256 = new string('1', 64) }, Cut),
            evidence.Add(PaperSessionEvidenceKind.Approval, approval with { OutcomeSha256 = entryHash }, Cut),
            evidence.Add(PaperSessionEvidenceKind.Approval, approval, Cut.AddTicks(1))
        };
        foreach (var attempt in attempts)
            Assert.Equal(PaperOutcomeAccountingStatus.AuthorizationUnavailable,
                (await session.AccountAsync(id, "position", attempt.Reference, Cut, Token)).Accounting!.Status);
        Assert.Equal(0, ledger.Posts);
        var authorized = evidence.Add(PaperSessionEvidenceKind.Approval, approval, Cut);
        evidence.AddOutcome(id, "position", entryHash, -1, available: Cut.AddTicks(1));
        Assert.Equal(PaperOutcomeAccountingStatus.Recorded,
            (await session.AccountAsync(id, "position", authorized.Reference, Cut, Token)).Accounting!.Status);
        Assert.Equal(PaperValuationStatus.OutcomeConflict,
            (await session.AccountAsync(id, "position", authorized.Reference, Cut.AddTicks(1), Token)).Accounting!.Valuation!.Status);
        evidence.Tamper(outcome.Reference);
        Assert.Equal(PaperSessionStatus.EvidenceUnavailable,
            (await session.AccountAsync(id, "position", authorized.Reference, Cut, Token)).Status);
        Assert.Equal(1, ledger.Posts);
    }

    [Theory]
    [InlineData(ResearchOutcomeState.Incomplete)]
    [InlineData(ResearchOutcomeState.Ambiguous)]
    public async Task UnresolvedPositionCannotPost(ResearchOutcomeState state)
    {
        using var evidence = new PaperSessionSyntheticFixture();
        var (session, ledger, id, entryHash) = await Open(evidence, "position");
        evidence.AddOutcome(id, "position", entryHash, null, state);
        Assert.Equal(PaperValuationStatus.OutcomeNotResolved,
            (await session.AccountAsync(id, "position", null, Cut, Token)).Accounting!.Valuation!.Status);
        Assert.Equal(0, ledger.Posts);
    }

    private static async Task<(SupervisedPaperSession, Ledger, Guid, string)> Open(PaperSessionSyntheticFixture evidence, string position)
    {
        var ledger = new Ledger();
        var supervisor = new SupervisedPaperSession(ledger, new Journal(), evidence, evidence.Verifier());
        var id = Guid.NewGuid();
        var binding = evidence.Add(PaperSessionEvidenceKind.Binding, new PaperSessionBinding(id, ledger.Id, V2, "US100", Configuration, Policy), At);
        Assert.Equal(PaperSessionStatus.Recorded, (await supervisor.BindAsync(binding.Reference, Cut, Token)).Status);
        var entry = evidence.AddEntry(binding.Hash, position, out var risk);
        Assert.Equal(PaperSessionStatus.Recorded, (await supervisor.RecordEntryAsync(id, entry.Reference, risk.Reference, Cut, Token)).Status);
        return (supervisor, ledger, id, entry.Hash);
    }

    private sealed class Ledger : IPaperLedger
    {
        public Guid Id { get; } = Guid.NewGuid();
        public int Posts { get; private set; }
        public Task<PaperLedgerSnapshot?> ReadAsync(Guid id, CancellationToken token) =>
            Task.FromResult<PaperLedgerSnapshot?>(id == Id ? new(Id, "USD", V2, 10_000m, 10_000m, []) : null);
        public Task<PaperOutcomeWriteStatus> PostOutcomeAsync(PaperAuthorizedOutcome request, CancellationToken token)
        {
            Posts++;
            return Task.FromResult(PaperOutcomeWriteStatus.Recorded);
        }
        public Task<PaperLedgerSnapshot> InitializeAsync(PaperAccountOpening request, CancellationToken token) => throw new NotSupportedException();
        public Task PostValuationAsync(Guid id, PaperValuation request, CancellationToken token) => throw new NotSupportedException();
        public Task ReverseValuationAsync(Guid id, Guid reversal, Guid original, PaperProvenance provenance,
            CancellationToken token) => throw new NotSupportedException();
    }

    private sealed class Journal : IPaperSessionJournal
    {
        private readonly Dictionary<(Guid Session, string Key), PaperSessionJournalEntry> rows = [];
        public Task<PaperSessionJournalEntry?> ReadAsync(Guid sessionId, string key, CancellationToken token) =>
            Task.FromResult(rows.GetValueOrDefault((sessionId, key)));

        public Task<PaperSessionJournalWrite> AppendAsync(PaperSessionJournalEntry entry, CancellationToken token) =>
            Task.FromResult(rows.TryAdd((entry.SessionId, entry.Key), entry) ? PaperSessionJournalWrite.Recorded :
                rows[(entry.SessionId, entry.Key)] == entry ? PaperSessionJournalWrite.AlreadyRecorded : PaperSessionJournalWrite.Conflict);
    }
}
