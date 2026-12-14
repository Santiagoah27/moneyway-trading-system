using MoneyWay.Domain.PaperTrading;

namespace MoneyWay.Application.PaperTrading;

public sealed record PaperAccountOpening(Guid Id, Guid OpeningId, string Currency, PaperAccountScope Scope,
    decimal InitialCapital, PaperProvenance Provenance);

public sealed record PaperValuation(Guid Id, string Currency, PaperAccountScope Scope, decimal? Amount,
    PaperProvenance Provenance);

public sealed record PaperLedgerSnapshot(Guid AccountId, string Currency, PaperAccountScope Scope,
    decimal InitialBalance, decimal CurrentBalance, IReadOnlyList<PaperMovement> Movements)
{
    public string BalanceAvailability => "ReconciledFromExplicitPaperMovements";
    public string EvidenceAvailability => "RecordedProvenance";
    public string BalanceBasis => Movements.Any(row => row.Kind == PaperMovementKind.GrossHypotheticalOutcome)
        ? Movements.Any(row => row.Kind == PaperMovementKind.ExplicitValuation)
            ? "ExplicitAndGrossHypotheticalResearchMovements"
            : "GrossHypotheticalResearch"
        : "ExplicitPaperMovements";
    public bool AutomaticMonetaryPnlAvailable => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool BrokerExecutionEnabled => false;
}

public interface IPaperLedger
{
    Task<PaperLedgerSnapshot> InitializeAsync(PaperAccountOpening request, CancellationToken cancellationToken);
    Task<PaperLedgerSnapshot?> ReadAsync(Guid accountId, CancellationToken cancellationToken);
    Task PostValuationAsync(Guid accountId, PaperValuation request, CancellationToken cancellationToken);
    Task<PaperOutcomeWriteStatus> PostOutcomeAsync(PaperAuthorizedOutcome request, CancellationToken cancellationToken);
    Task ReverseValuationAsync(Guid accountId, Guid reversalId, Guid originalId, PaperProvenance provenance,
        CancellationToken cancellationToken);
}

public sealed class PaperLedgerConflictException(string message) : InvalidOperationException(message);

public enum PaperOutcomeWriteStatus { Recorded, AlreadyRecorded }
