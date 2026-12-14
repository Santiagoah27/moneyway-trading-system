using System.Numerics;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.PaperTrading;

namespace MoneyWay.Application.PaperTrading;

public sealed record PaperEntryRiskAllocation(Guid Id, string PositionId, Guid AccountId, PaperAccountScope Scope,
    string Currency, decimal InitialMonetaryRisk, DateTimeOffset EstablishedAtUtc, DateTimeOffset AvailableAtUtc,
    PaperProvenance PolicyEvidence);

public sealed class PaperSimulatedEntry(string positionId, PaperAccount account, DateTimeOffset enteredAtUtc,
    DateTimeOffset availableAtUtc, PaperEntryRiskAllocation? initialRisk)
{
    public string PositionId { get; } = positionId;
    public PaperAccount Account { get; } = account;
    public DateTimeOffset EnteredAtUtc { get; } = enteredAtUtc;
    public DateTimeOffset AvailableAtUtc { get; } = availableAtUtc;
    public PaperEntryRiskAllocation? InitialRisk { get; } = initialRisk;
}

public sealed record PaperOutcomeEvidence(Guid OutcomeId, Guid AccountId, PaperAccountScope Scope,
    ResearchOutcome Outcome, DateTimeOffset AvailableAtUtc, PaperProvenance Provenance);

public enum PaperValuationStatus
{
    Valued, EntryUnavailable, RiskAllocationUnavailable, RiskAllocationInvalid, OutcomeUnavailable,
    OutcomeNotResolved, OutcomeEvidenceInvalid, OutcomeConflict, AmountNotExactlyRepresentable
}

public enum PaperCostAvailability { Unknown, ReferencedBySource }

public sealed record PaperGrossMonetaryValuation(PaperSimulatedEntry Entry, PaperOutcomeEvidence Evidence,
    decimal GrossHypotheticalPnl, PaperCostAvailability CostAvailability)
{
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

public sealed record PaperMonetaryValuationResult(PaperValuationStatus Status,
    PaperGrossMonetaryValuation? Valuation = null);

public static class PaperMonetaryValuation
{
    public static PaperMonetaryValuationResult Evaluate(PaperSimulatedEntry entry,
        IEnumerable<PaperOutcomeEvidence> observations, DateTimeOffset asOfUtc)
    {
        if (!Utc(asOfUtc) || !Utc(entry.EnteredAtUtc) || !Utc(entry.AvailableAtUtc) ||
            entry.EnteredAtUtc > entry.AvailableAtUtc || entry.AvailableAtUtc > asOfUtc ||
            string.IsNullOrWhiteSpace(entry.PositionId))
            return new(PaperValuationStatus.EntryUnavailable);

        if (entry.InitialRisk is not { } risk)
            return new(PaperValuationStatus.RiskAllocationUnavailable);
        var account = entry.Account;
        if (risk.Id == Guid.Empty || risk.InitialMonetaryRisk <= 0 || risk.PositionId != entry.PositionId ||
            risk.AccountId != account.Id || risk.Scope != account.Scope || risk.Currency != account.Currency ||
            !Utc(risk.EstablishedAtUtc) || !Utc(risk.AvailableAtUtc) || risk.EstablishedAtUtc > risk.AvailableAtUtc ||
            risk.AvailableAtUtc >= entry.EnteredAtUtc || !ValidProvenance(risk.PolicyEvidence))
            return new(PaperValuationStatus.RiskAllocationInvalid);

        // Evidence consumers supply the history for this position and only the visible prefix is evaluated.
        var visible = observations.Where(row => row.AvailableAtUtc <= asOfUtc).ToArray();
        if (visible.Length == 0) return new(PaperValuationStatus.OutcomeUnavailable);
        if (visible.Any(row => !ValidOutcome(row, entry)))
            return new(PaperValuationStatus.OutcomeEvidenceInvalid);

        var latest = visible.Max(row => row.AvailableAtUtc);
        var current = visible.Where(row => row.AvailableAtUtc == latest).Distinct().ToArray();
        if (current.Length != 1) return new(PaperValuationStatus.OutcomeConflict);
        var selected = current[0];
        if (selected.Outcome.State != ResearchOutcomeState.Resolved)
            return new(PaperValuationStatus.OutcomeNotResolved);
        if (visible.Any(row => row.Outcome.State == ResearchOutcomeState.Resolved &&
            (row.OutcomeId != selected.OutcomeId || row.Outcome != selected.Outcome)))
            return new(PaperValuationStatus.OutcomeConflict);

        if (!TryMultiplyExactly(risk.InitialMonetaryRisk, selected.Outcome.GrossR!.Value, out var amount))
            return new(PaperValuationStatus.AmountNotExactlyRepresentable);
        var costs = selected.Outcome.CostEvidenceId is null ? PaperCostAvailability.Unknown : PaperCostAvailability.ReferencedBySource;
        return new(PaperValuationStatus.Valued, new(entry, selected, amount, costs));
    }

    private static bool ValidOutcome(PaperOutcomeEvidence evidence, PaperSimulatedEntry entry)
    {
        var outcome = evidence.Outcome;
        if (evidence.OutcomeId == Guid.Empty || evidence.AccountId != entry.Account.Id ||
            evidence.Scope != entry.Account.Scope || outcome.MarketEventId != entry.PositionId ||
            !Enum.IsDefined(outcome.State) || !Utc(evidence.AvailableAtUtc) ||
            evidence.AvailableAtUtc < entry.AvailableAtUtc || !ValidProvenance(evidence.Provenance))
            return false;
        if (outcome.State != ResearchOutcomeState.Resolved)
            return outcome.ExitUtc is null && outcome.GrossR is null && outcome.NetR is null && outcome.CostEvidenceId is null;
        return outcome.GrossR.HasValue && outcome.ExitUtc is { } exit && Utc(exit) &&
            exit > entry.EnteredAtUtc && exit <= evidence.AvailableAtUtc &&
            (outcome.NetR.HasValue ? !string.IsNullOrWhiteSpace(outcome.CostEvidenceId) : outcome.CostEvidenceId is null);
    }

    private static bool ValidProvenance(PaperProvenance? provenance)
    {
        if (provenance is null) return false;
        try { provenance.Validate(); return true; }
        catch (ArgumentException) { return false; }
    }

    private static bool Utc(DateTimeOffset time) => time != default && time.Offset == TimeSpan.Zero;

    private static bool TryMultiplyExactly(decimal risk, decimal grossR, out decimal amount)
    {
        amount = 0;
        try { amount = risk * grossR; }
        catch (OverflowException) { return false; }

        // Decimal multiplication can round or underflow. Check the exact base-10 coefficients.
        static (BigInteger Coefficient, int Scale) Parts(decimal value)
        {
            var bits = decimal.GetBits(value);
            var coefficient = (BigInteger)(uint)bits[0] | ((BigInteger)(uint)bits[1] << 32) | ((BigInteger)(uint)bits[2] << 64);
            return (bits[3] < 0 ? -coefficient : coefficient, (bits[3] >> 16) & 0xff);
        }
        var a = Parts(risk);
        var b = Parts(grossR);
        var p = Parts(amount);
        return a.Coefficient * b.Coefficient * BigInteger.Pow(10, p.Scale) ==
            p.Coefficient * BigInteger.Pow(10, a.Scale + b.Scale);
    }
}
