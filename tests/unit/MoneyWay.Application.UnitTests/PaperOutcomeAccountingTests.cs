using MoneyWay.Application.PaperTrading;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.PaperTrading;

namespace MoneyWay.Application.UnitTests;

public sealed class PaperOutcomeAccountingTests
{
    private static readonly DateTimeOffset EntryAt = new(2026, 12, 13, 14, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Cut = EntryAt.AddMinutes(2);
    private static readonly PaperAccountScope Scope = new("Synthetic", "2", PaperEvidenceClass.ConditionalOhlc);
    private static readonly PaperAccount Account = PaperAccount.Create(Guid.NewGuid(), "USD", Scope);
    private static readonly PaperProvenance Evidence = new("synthetic", "fixture", new string('a', 64));
    private static readonly PaperEntryRiskAllocation Risk = new(Guid.NewGuid(), "position", Account.Id, Scope, "USD",
        1m, EntryAt.AddMinutes(-2), EntryAt.AddMinutes(-1), Evidence);
    private static readonly PaperOutcomeEvidence Outcome = new(Guid.NewGuid(), Account.Id, Scope,
        new("position", ResearchOutcomeState.Resolved, EntryAt.AddMinutes(1), 1.2345m), Cut, Evidence);

    [Fact]
    public async Task RequiresAnApprovalBoundToTheExactValuationAndVisibleAtTheCut()
    {
        var ledger = new Ledger();
        Func<PaperOutcomePostingIntent, PaperOutcomeApproval?>[] denials =
        [
            _ => null,
            _ => new(new string('b', 64), Cut, Evidence),
            intent => new(intent.Sha256, Cut.AddTicks(1), Evidence),
            intent => new(intent.Sha256, Cut.AddTicks(-1), Evidence),
            intent => new(intent.Sha256, Cut, Evidence with { Sha256 = "invalid" })
        ];
        foreach (var denial in denials)
            Assert.Equal(PaperOutcomeAccountingStatus.AuthorizationUnavailable, (await Post(ledger, denial)).Status);
        Assert.Null(ledger.Posted);
        var first = await Post(ledger, Approve);
        Assert.Equal(PaperOutcomeAccountingStatus.Recorded, first.Status);
        Assert.Equal(first.ValuationSha256, ledger.Posted!.Intent.Sha256);
        Assert.Equal(1.2345m, ledger.Posted.Intent.Valuation.GrossHypotheticalPnl);
        Assert.Equal(PaperCostAvailability.Unknown, ledger.Posted.Intent.Valuation.CostAvailability);
        Assert.False(ledger.Posted.Intent.Valuation.CanonicalAdmissionPermitted);
        Assert.Equal(first.MovementId, (await Post(ledger, Approve, Outcome with { OutcomeId = Guid.NewGuid() })).MovementId);
    }

    [Fact]
    public async Task RejectsIncompatibleAccountsBeforeAskingForAuthorization()
    {
        var noAccount = new Ledger { Snapshot = null };
        Assert.Equal(PaperOutcomeAccountingStatus.AccountNotFound, (await Post(noAccount, UnexpectedApproval)).Status);
        foreach (var incompatible in new[] { Scope with { Candidate = "other" }, Scope with { Version = "3" },
            Scope with { EvidenceClass = PaperEvidenceClass.QualifiedSimulation } })
        {
            var ledger = new Ledger { Snapshot = new(Account.Id, "USD", incompatible, 10_000m, 10_000m, []) };
            Assert.Equal(PaperOutcomeAccountingStatus.AccountScopeMismatch, (await Post(ledger, UnexpectedApproval)).Status);
            Assert.Null(ledger.Posted);
        }
    }

    [Fact]
    public async Task PreservesFinePrecisionInDiagnosticsAndNeverPostsRoundedAmounts()
    {
        var ledger = new Ledger();
        var fine = Outcome with { Outcome = Outcome.Outcome with { GrossR = -1.23456m } };
        var result = await Post(ledger, UnexpectedApproval, fine);
        Assert.Equal(PaperOutcomeAccountingStatus.AmountOutsideLedgerPrecisionOrRange, result.Status);
        Assert.Equal(-1.23456m, result.Valuation!.Valuation!.GrossHypotheticalPnl);
        Assert.Null(ledger.Posted);
    }

    [Fact]
    public async Task PreservesValuationAbstentionsWithoutPostingOrReassigningRisk()
    {
        var ledger = new Ledger();
        var adapter = new PaperOutcomeAccounting(ledger, new Authorizer(UnexpectedApproval));
        foreach (var allocation in new[] { null, Risk with { AvailableAtUtc = EntryAt } })
        {
            var entry = new PaperSimulatedEntry("position", Account, EntryAt, EntryAt, allocation);
            var result = await adapter.PostAsync(entry, [Outcome], Cut, CancellationToken.None);
            Assert.Equal(PaperOutcomeAccountingStatus.ValuationUnavailable, result.Status);
            Assert.Equal(allocation is null ? PaperValuationStatus.RiskAllocationUnavailable : PaperValuationStatus.RiskAllocationInvalid,
                result.Valuation!.Status);
        }
        foreach (var state in new[] { ResearchOutcomeState.Ambiguous, ResearchOutcomeState.Incomplete })
            Assert.Equal(PaperValuationStatus.OutcomeNotResolved,
                (await Post(ledger, UnexpectedApproval, Outcome with { Outcome = new("position", state) })).Valuation!.Status);
        Assert.Equal(PaperValuationStatus.OutcomeEvidenceInvalid, (await Post(ledger, UnexpectedApproval,
            Outcome with { Scope = Scope with { EvidenceClass = PaperEvidenceClass.QualifiedSimulation } })).Valuation!.Status);
        Assert.Equal(PaperValuationStatus.OutcomeEvidenceInvalid, (await Post(ledger, UnexpectedApproval,
            Outcome with { AccountId = Guid.NewGuid() })).Valuation!.Status);
        Assert.Null(ledger.Posted);
    }

    private static PaperOutcomeApproval Approve(PaperOutcomePostingIntent intent) => new(intent.Sha256, Cut, Evidence);

    private static PaperOutcomeApproval UnexpectedApproval(PaperOutcomePostingIntent _) =>
        throw new InvalidOperationException("Ineligible outcome must never reach the authorizer.");

    private static Task<PaperOutcomeAccountingResult> Post(Ledger ledger, Func<PaperOutcomePostingIntent, PaperOutcomeApproval?> verify,
        PaperOutcomeEvidence? outcome = null) =>
        new PaperOutcomeAccounting(ledger, new Authorizer(verify)).PostAsync(
            new("position", Account, EntryAt, EntryAt, Risk), [outcome ?? Outcome], Cut, CancellationToken.None);

    private sealed class Authorizer(Func<PaperOutcomePostingIntent, PaperOutcomeApproval?> verify) : IPaperOutcomePostingAuthorizer
    {
        public Task<PaperOutcomeApproval?> VerifyAsync(PaperOutcomePostingIntent intent, DateTimeOffset asOfUtc, CancellationToken token) =>
            Task.FromResult(verify(intent));
    }

    private sealed class Ledger : IPaperLedger
    {
        public PaperLedgerSnapshot? Snapshot { get; init; } = new(Account.Id, "USD", Scope, 10_000m, 10_000m, []);
        public PaperAuthorizedOutcome? Posted { get; private set; }
        public Task<PaperLedgerSnapshot?> ReadAsync(Guid accountId, CancellationToken token) => Task.FromResult(Snapshot);
        public Task<PaperOutcomeWriteStatus> PostOutcomeAsync(PaperAuthorizedOutcome request, CancellationToken token)
        {
            Posted = request;
            return Task.FromResult(PaperOutcomeWriteStatus.Recorded);
        }
        public Task<PaperLedgerSnapshot> InitializeAsync(PaperAccountOpening request, CancellationToken token) => throw new NotSupportedException();
        public Task PostValuationAsync(Guid accountId, PaperValuation request, CancellationToken token) => throw new NotSupportedException();
        public Task ReverseValuationAsync(Guid accountId, Guid reversalId, Guid originalId, PaperProvenance provenance,
            CancellationToken token) => throw new NotSupportedException();
    }
}
