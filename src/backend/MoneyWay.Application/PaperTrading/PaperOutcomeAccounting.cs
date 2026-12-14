using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Domain.PaperTrading;

namespace MoneyWay.Application.PaperTrading;

public sealed record PaperOutcomePostingIntent(Guid MovementId, string Sha256, PaperGrossMonetaryValuation Valuation);

public sealed record PaperOutcomeApproval(string ValuationSha256, DateTimeOffset AvailableAtUtc, PaperProvenance Provenance);

/// <summary>Trust boundary supplied by the calling workflow. Implementations must verify the actual approval and source evidence.</summary>
public interface IPaperOutcomePostingAuthorizer
{
    Task<PaperOutcomeApproval?> VerifyAsync(PaperOutcomePostingIntent intent, DateTimeOffset asOfUtc, CancellationToken token);
}

public sealed class PaperAuthorizedOutcome
{
    internal PaperAuthorizedOutcome(PaperOutcomePostingIntent intent, string outcomeTrace)
    {
        Intent = intent;
        OutcomeTrace = outcomeTrace;
    }

    public PaperOutcomePostingIntent Intent { get; }
    public string OutcomeTrace { get; }
}

public enum PaperOutcomeAccountingStatus
{
    Recorded, AlreadyRecorded, AccountNotFound, AccountScopeMismatch, InvalidPositionIdentity, ValuationUnavailable,
    AmountOutsideLedgerPrecisionOrRange, TraceTooLarge, AuthorizationUnavailable, AccountingConflict
}

public sealed record PaperOutcomeAccountingResult(PaperOutcomeAccountingStatus Status,
    PaperMonetaryValuationResult? Valuation = null, Guid? MovementId = null, string? ValuationSha256 = null);

public sealed class PaperOutcomeAccounting(IPaperLedger ledger, IPaperOutcomePostingAuthorizer authorizer)
{
    private const int MaximumTraceLength = 16_384;
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    public async Task<PaperOutcomeAccountingResult> PostAsync(PaperSimulatedEntry entry,
        IEnumerable<PaperOutcomeEvidence> observations, DateTimeOffset asOfUtc, CancellationToken token)
    {
        var account = await ledger.ReadAsync(entry.Account.Id, token);
        if (account is null) return new(PaperOutcomeAccountingStatus.AccountNotFound);
        if (account.Currency != entry.Account.Currency || account.Scope != entry.Account.Scope)
            return new(PaperOutcomeAccountingStatus.AccountScopeMismatch);

        if (string.IsNullOrWhiteSpace(entry.PositionId) || entry.PositionId.Length > 256 ||
            entry.PositionId != entry.PositionId.Trim() || entry.PositionId.Any(char.IsControl))
            return new(PaperOutcomeAccountingStatus.InvalidPositionIdentity);

        Guid movementId;
        try
        {
            // The existing composite ledger key scopes this stable ID to the account.
            var identity = SHA256.HashData(StrictUtf8.GetBytes("moneyway.paper-outcome.v1:" + entry.PositionId));
            movementId = new Guid(identity.AsSpan(0, 16), bigEndian: true);
        }
        catch (EncoderFallbackException)
        {
            return new(PaperOutcomeAccountingStatus.InvalidPositionIdentity);
        }

        var result = PaperMonetaryValuation.Evaluate(entry, observations, asOfUtc);
        if (result.Valuation is not { } valuation)
            return new(PaperOutcomeAccountingStatus.ValuationUnavailable, result);
        if (!PaperMovement.CanStoreAmount(valuation.GrossHypotheticalPnl))
            return new(PaperOutcomeAccountingStatus.AmountOutsideLedgerPrecisionOrRange, result);

        var json = JsonSerializer.Serialize(new
        {
            schema = "moneyway.paper-outcome.v1",
            movementId,
            entry.PositionId,
            account.AccountId,
            account.Scope,
            account.Currency,
            entry.EnteredAtUtc,
            EntryAvailableAtUtc = entry.AvailableAtUtc,
            entry.InitialRisk,
            valuation.Evidence,
            valuation.GrossHypotheticalPnl,
            valuation.CostAvailability
        });
        if (json.Length > MaximumTraceLength) return new(PaperOutcomeAccountingStatus.TraceTooLarge, result);
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(json)));
        var intent = new PaperOutcomePostingIntent(movementId, digest, valuation);
        var approval = await authorizer.VerifyAsync(intent, asOfUtc, token);
        if (!ValidApproval(approval, intent, asOfUtc))
            return new(PaperOutcomeAccountingStatus.AuthorizationUnavailable, result, movementId, digest);
        // Embed the already serialized value so the persisted JSON keeps the exact approved bytes.
        var trace = "{\"valuation\":" + json + ",\"approval\":" + JsonSerializer.Serialize(approval) + "}";
        if (trace.Length > MaximumTraceLength) return new(PaperOutcomeAccountingStatus.TraceTooLarge, result, movementId, digest);

        try
        {
            var write = await ledger.PostOutcomeAsync(new(intent, trace), token);
            return new(write == PaperOutcomeWriteStatus.Recorded
                ? PaperOutcomeAccountingStatus.Recorded
                : PaperOutcomeAccountingStatus.AlreadyRecorded, result, movementId, digest);
        }
        catch (PaperLedgerConflictException)
        {
            return new(PaperOutcomeAccountingStatus.AccountingConflict, result, movementId, digest);
        }
    }

    private static bool ValidApproval(PaperOutcomeApproval? approval, PaperOutcomePostingIntent intent, DateTimeOffset asOfUtc)
    {
        if (approval is null || approval.ValuationSha256 != intent.Sha256 || approval.AvailableAtUtc.Offset != TimeSpan.Zero ||
            approval.AvailableAtUtc < intent.Valuation.Evidence.AvailableAtUtc || approval.AvailableAtUtc > asOfUtc ||
            approval.Provenance is null)
            return false;
        try { approval.Provenance.Validate(); return true; }
        catch (ArgumentException) { return false; }
    }
}
