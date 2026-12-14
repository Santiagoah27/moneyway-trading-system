using System.Text.Json;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.PaperTrading;
using static MoneyWay.Application.PaperTrading.PaperSessionEvidenceVerifier;

namespace MoneyWay.Application.PaperTrading;

public sealed record PaperSessionJournalEntry(Guid SessionId, string Key, Guid AccountId, string PinJson);

public enum PaperSessionJournalWrite { Recorded, AlreadyRecorded, Conflict }

public interface IPaperSessionJournal
{
    Task<PaperSessionJournalEntry?> ReadAsync(Guid sessionId, string key, CancellationToken token);
    Task<PaperSessionJournalWrite> AppendAsync(PaperSessionJournalEntry entry, CancellationToken token);
}

public enum PaperSessionStatus
{
    Recorded, AlreadyRecorded, BindingMissing, BindingConflict, AccountScopeMismatch, EvidenceUnavailable,
    RiskAuthorizationUnavailable, EntryMissing, EntryConflict, AccountingEvaluated, PublicationMismatch,
    PublishedPositionOpen
}

public sealed record PaperSessionResult(PaperSessionStatus Status, PaperOutcomeAccountingResult? Accounting = null,
    PaperLedgerSnapshot? Balance = null);

public sealed record PaperPublishedTrade(Guid SessionId, PaperAccountScope Scope, string Instrument, string ManifestSha256,
    string PositionId, DateTimeOffset EnteredAtUtc, DateTimeOffset EntryObservedAtUtc, PaperPublishedEntryTerms Terms,
    PaperPublishedReceipt EntryReceipt, ResearchOutcome? Outcome, DateTimeOffset? OutcomeObservedAtUtc,
    PaperPublishedReceipt? OutcomeReceipt);

public sealed class SupervisedPaperSession(IPaperLedger ledger, IPaperSessionJournal journal,
    IPaperSessionEvidenceSource source, PaperSessionEvidenceVerifier verifier)
{
    internal const string BindingKey = "binding";
    private sealed record EntryPins(PaperSessionPin Entry, PaperSessionPin Risk);

    public async Task<PaperSessionResult> BindAsync(string bindingReference, DateTimeOffset asOfUtc, CancellationToken token)
        => await BindAsync(bindingReference, asOfUtc, token, null);

    private async Task<PaperSessionResult> BindAsync(string bindingReference, DateTimeOffset asOfUtc,
        CancellationToken token, PaperPublishedTrade? trade)
    {
        var binding = await ReadVerified<PaperSessionBinding>(bindingReference, PaperSessionEvidenceKind.Binding, asOfUtc, token);
        if (binding is null || !ValidBinding(binding.Value)) return new(PaperSessionStatus.EvidenceUnavailable);
        if (trade is not null && (binding.Value.SessionId != trade.SessionId || binding.Value.Scope != trade.Scope ||
            binding.Value.Instrument != trade.Instrument || binding.Value.Configuration.Sha256 != trade.ManifestSha256))
            return new(PaperSessionStatus.PublicationMismatch);
        if (await ReadAccount(binding.Value, token) is null) return new(PaperSessionStatus.AccountScopeMismatch);
        return new(await Append(binding.Value, BindingKey, binding.Pin, PaperSessionStatus.BindingConflict, token));
    }

    public async Task<PaperSessionResult> RecordEntryAsync(Guid sessionId, string entryReference, string riskReference,
        DateTimeOffset asOfUtc, CancellationToken token)
        => await RecordEntryAsync(sessionId, entryReference, riskReference, asOfUtc, token, null);

    private async Task<PaperSessionResult> RecordEntryAsync(Guid sessionId, string entryReference, string riskReference,
        DateTimeOffset asOfUtc, CancellationToken token, PaperPublishedTrade? trade)
    {
        var binding = await LoadBinding(sessionId, asOfUtc, token);
        if (binding is null) return new(PaperSessionStatus.BindingMissing);
        var account = await ReadAccount(binding.Value, token);
        if (account is null) return new(PaperSessionStatus.AccountScopeMismatch);

        var entry = await ReadVerified<PaperSessionEntry>(entryReference, PaperSessionEvidenceKind.Entry, asOfUtc, token);
        if (entry is null || !ValidEntry(entry, binding)) return new(PaperSessionStatus.EvidenceUnavailable);
        if (trade is null && (entry.Value.PublishedTerms is not null || entry.Value.PublicationReceipt is not null))
            return new(PaperSessionStatus.EvidenceUnavailable);
        if (trade is not null && (entry.Value.PositionId != trade.PositionId || entry.Value.EnteredAtUtc != trade.EnteredAtUtc ||
            entry.Value.PublishedTerms != trade.Terms || entry.Value.PublicationReceipt != trade.EntryReceipt ||
            entry.Pin.AvailableAtUtc < trade.EntryObservedAtUtc))
            return new(PaperSessionStatus.PublicationMismatch);
        var risk = await ReadVerified<PaperSessionRisk>(riskReference, PaperSessionEvidenceKind.Risk, asOfUtc, token);
        if (risk is null || Allocation(binding, account, entry, risk) is null ||
            !await PaperPreEntryRiskGate.MatchesEntryAsync(journal, source, verifier, binding, entry, risk, token))
            return new(PaperSessionStatus.RiskAuthorizationUnavailable);

        return new(await Append(binding.Value, EntryKey(entry.Value.PositionId), new EntryPins(entry.Pin, risk.Pin),
            PaperSessionStatus.EntryConflict, token));
    }

    public async Task<PaperSessionResult> AccountAsync(Guid sessionId, string positionId, string? approvalReference,
        DateTimeOffset asOfUtc, CancellationToken token)
        => await AccountAsync(sessionId, positionId, approvalReference, asOfUtc, token, null);

    private async Task<PaperSessionResult> AccountAsync(Guid sessionId, string positionId, string? approvalReference,
        DateTimeOffset asOfUtc, CancellationToken token, PaperPublishedTrade? trade)
    {
        var binding = await LoadBinding(sessionId, asOfUtc, token);
        if (binding is null) return new(PaperSessionStatus.BindingMissing);
        var account = await ReadAccount(binding.Value, token);
        if (account is null) return new(PaperSessionStatus.AccountScopeMismatch);
        if (!Identifier(positionId) || await journal.ReadAsync(sessionId, EntryKey(positionId), token) is not { } saved)
            return new(PaperSessionStatus.EntryMissing);
        if (saved.AccountId != account.Id || JsonSerializer.Deserialize<EntryPins>(saved.PinJson) is not { } pins)
            return new(PaperSessionStatus.EvidenceUnavailable);

        var entry = await Reload<PaperSessionEntry>(pins.Entry, PaperSessionEvidenceKind.Entry, asOfUtc, token);
        if (entry is null || !ValidEntry(entry, binding) || entry.Value.PositionId != positionId)
            return new(PaperSessionStatus.EvidenceUnavailable);
        if (trade is null && (entry.Value.PublishedTerms is not null || entry.Value.PublicationReceipt is not null))
            return new(PaperSessionStatus.EvidenceUnavailable);
        var risk = await Reload<PaperSessionRisk>(pins.Risk, PaperSessionEvidenceKind.Risk, asOfUtc, token);
        if (risk is null || Allocation(binding, account, entry, risk) is not { } allocation ||
            !await PaperPreEntryRiskGate.MatchesEntryAsync(journal, source, verifier, binding, entry, risk, token))
            return new(PaperSessionStatus.RiskAuthorizationUnavailable);

        var prefix = await source.ReadOutcomePrefixAsync(sessionId, positionId, asOfUtc, token);
        var outcomes = new List<PaperOutcomeEvidence>();
        foreach (var artifact in prefix.Where(row => row.AvailableAtUtc <= asOfUtc))
        {
            var outcome = verifier.Verify<PaperSessionOutcome>(artifact, artifact.Reference, PaperSessionEvidenceKind.Outcome, asOfUtc);
            if (outcome is null || outcome.Value.EntrySha256 != entry.Pin.Sha256 ||
                outcome.Value.Result is not { } result || result.MarketEventId != positionId)
                return new(PaperSessionStatus.EvidenceUnavailable);
            if (trade is not null && result.State == ResearchOutcomeState.Resolved &&
                (result != trade.Outcome || outcome.Value.PublicationReceipt != trade.OutcomeReceipt ||
                    outcome.Pin.AvailableAtUtc < trade.OutcomeObservedAtUtc))
                return new(PaperSessionStatus.PublicationMismatch);
            outcomes.Add(new(outcome.Value.OutcomeId, account.Id, account.Scope, result, outcome.Pin.AvailableAtUtc,
                outcome.Pin.Provenance(PaperSessionEvidenceKind.Outcome)));
        }

        var approval = await ReadVerified<PaperSessionApproval>(approvalReference, PaperSessionEvidenceKind.Approval, asOfUtc, token);
        var simulated = new PaperSimulatedEntry(positionId, account, entry.Value.EnteredAtUtc, entry.Pin.AvailableAtUtc, allocation);
        var accounting = await new PaperOutcomeAccounting(ledger, new SessionAuthorizer(entry.Pin, approval))
            .PostAsync(simulated, outcomes, asOfUtc, token);
        var balance = accounting.Status is PaperOutcomeAccountingStatus.Recorded or PaperOutcomeAccountingStatus.AlreadyRecorded
            ? await ledger.ReadAsync(account.Id, token) : null;
        return new(PaperSessionStatus.AccountingEvaluated, accounting, balance);
    }

    /// <summary>Consumes facts from a trusted, verified publication reader. Monetary authority remains in the signed evidence.</summary>
    public async Task<PaperSessionResult> ProcessPublishedTradeAsync(PaperPublishedTrade trade, string bindingReference,
        string entryReference, string riskReference, string? approvalReference, DateTimeOffset asOfUtc, CancellationToken token)
    {
        if (!Utc(asOfUtc) || !Utc(trade.EnteredAtUtc) || !Utc(trade.EntryObservedAtUtc) ||
            trade.EnteredAtUtc > trade.EntryObservedAtUtc || trade.EntryObservedAtUtc > asOfUtc ||
            !ValidReceipt(trade.EntryReceipt) ||
            (trade.Outcome is null) != (trade.OutcomeObservedAtUtc is null) ||
            (trade.Outcome is null) != (trade.OutcomeReceipt is null) ||
            (trade.Outcome is not null && (trade.Outcome is not
                { State: ResearchOutcomeState.Resolved, ExitUtc: { } exit, GrossR: not null, NetR: null, CostEvidenceId: null } ||
                trade.Outcome.MarketEventId != trade.PositionId || trade.OutcomeObservedAtUtc is not { } observed ||
                !Utc(exit) || !Utc(observed) || exit <= trade.EnteredAtUtc || exit > observed ||
                observed < trade.EntryObservedAtUtc || observed > asOfUtc ||
                !ValidReceipt(trade.OutcomeReceipt) || trade.OutcomeReceipt!.Sequence < trade.EntryReceipt.Sequence)))
            return new(PaperSessionStatus.PublicationMismatch);

        var bound = await BindAsync(bindingReference, asOfUtc, token, trade);
        if (bound.Status is not (PaperSessionStatus.Recorded or PaperSessionStatus.AlreadyRecorded)) return bound;
        var entry = await RecordEntryAsync(trade.SessionId, entryReference, riskReference, asOfUtc, token, trade);
        if (entry.Status is not (PaperSessionStatus.Recorded or PaperSessionStatus.AlreadyRecorded)) return entry;
        if (trade.Outcome is null) return new(PaperSessionStatus.PublishedPositionOpen);
        return await AccountAsync(trade.SessionId, trade.PositionId, approvalReference, asOfUtc, token, trade);

        static bool ValidReceipt(PaperPublishedReceipt? receipt) =>
            receipt is { Sequence: > 0, Sha256.Length: 64 } && receipt.Sha256.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
    }

    private async Task<VerifiedPaperSessionEvidence<PaperSessionBinding>?> LoadBinding(Guid id, DateTimeOffset cut,
        CancellationToken token)
    {
        if (!Utc(cut) || id == Guid.Empty || await journal.ReadAsync(id, BindingKey, token) is not { } saved ||
            JsonSerializer.Deserialize<PaperSessionPin>(saved.PinJson) is not { } pin)
            return null;
        var found = await Reload<PaperSessionBinding>(pin, PaperSessionEvidenceKind.Binding, cut, token);
        return found is not null && found.Value.SessionId == id && found.Value.AccountId == saved.AccountId && ValidBinding(found.Value)
            ? found : null;
    }

    private async Task<PaperAccount?> ReadAccount(PaperSessionBinding binding, CancellationToken token)
    {
        var stored = await ledger.ReadAsync(binding.AccountId, token);
        return stored is not null && stored.Scope == binding.Scope && stored.Currency == PaperAccount.Usd
            ? PaperAccount.Create(stored.AccountId, stored.Currency, stored.Scope) : null;
    }

    private async Task<PaperSessionStatus> Append<T>(PaperSessionBinding binding, string key, T value, PaperSessionStatus conflict,
        CancellationToken token) =>
        await journal.AppendAsync(new(binding.SessionId, key, binding.AccountId, JsonSerializer.Serialize(value)), token) switch
        {
            PaperSessionJournalWrite.Recorded => PaperSessionStatus.Recorded,
            PaperSessionJournalWrite.AlreadyRecorded => PaperSessionStatus.AlreadyRecorded,
            _ => conflict
        };

    private async Task<VerifiedPaperSessionEvidence<T>?> Reload<T>(PaperSessionPin pin, PaperSessionEvidenceKind kind,
        DateTimeOffset cut, CancellationToken token) where T : class
    {
        var evidence = await ReadVerified<T>(pin.Reference, kind, cut, token);
        return evidence?.Pin == pin ? evidence : null;
    }

    private async Task<VerifiedPaperSessionEvidence<T>?> ReadVerified<T>(string? reference, PaperSessionEvidenceKind kind,
        DateTimeOffset cut, CancellationToken token) where T : class =>
        Identifier(reference) && Utc(cut) ? verifier.Verify<T>(await source.ReadAsync(reference!, token), reference!, kind, cut) : null;

    private static bool ValidBinding(PaperSessionBinding binding) =>
        binding.SessionId != Guid.Empty && binding.AccountId != Guid.Empty && binding.Scope is not null &&
        Identifier(binding.Instrument) && ValidProvenance(binding.Configuration) &&
        (binding.RiskPolicy is null || ValidProvenance(binding.RiskPolicy));

    private static bool ValidEntry(VerifiedPaperSessionEvidence<PaperSessionEntry> entry, VerifiedPaperSessionEvidence<PaperSessionBinding> binding) =>
        Identifier(entry.Value.PositionId) && entry.Value.BindingSha256 == binding.Pin.Sha256 &&
        Utc(entry.Value.EnteredAtUtc) && binding.Pin.AvailableAtUtc < entry.Value.EnteredAtUtc &&
        entry.Value.EnteredAtUtc <= entry.Pin.AvailableAtUtc;

    private static PaperEntryRiskAllocation? Allocation(VerifiedPaperSessionEvidence<PaperSessionBinding> binding, PaperAccount account,
        VerifiedPaperSessionEvidence<PaperSessionEntry> entry, VerifiedPaperSessionEvidence<PaperSessionRisk> risk)
    {
        var row = risk.Value;
        if (entry.Value.RiskSha256 != risk.Pin.Sha256 || row.BindingSha256 != binding.Pin.Sha256 ||
            row.PositionId != entry.Value.PositionId || row.AuthorizationId == Guid.Empty || row.InitialMonetaryRisk <= 0 ||
            row.Currency != account.Currency || binding.Value.RiskPolicy is not { } policy || row.Policy != policy ||
            !Utc(row.EstablishedAtUtc) || row.EstablishedAtUtc < binding.Pin.AvailableAtUtc ||
            row.EstablishedAtUtc > risk.Pin.AvailableAtUtc || risk.Pin.AvailableAtUtc >= entry.Value.EnteredAtUtc)
            return null;
        return new(row.AuthorizationId, row.PositionId, account.Id, account.Scope, row.Currency, row.InitialMonetaryRisk,
            row.EstablishedAtUtc, risk.Pin.AvailableAtUtc, risk.Pin.Provenance(PaperSessionEvidenceKind.Risk));
    }

    private static bool ValidProvenance(PaperProvenance? evidence)
    {
        if (evidence is null) return false;
        try { evidence.Validate(); return true; }
        catch (ArgumentException) { return false; }
    }

    private static string EntryKey(string positionId) => "entry:" + positionId;

    private sealed class SessionAuthorizer(PaperSessionPin entry, VerifiedPaperSessionEvidence<PaperSessionApproval>? approval)
        : IPaperOutcomePostingAuthorizer
    {
        public Task<PaperOutcomeApproval?> VerifyAsync(PaperOutcomePostingIntent intent, DateTimeOffset asOfUtc, CancellationToken token)
        {
            var outcome = intent.Valuation.Evidence;
            var matching = approval is not null && approval.Value.EntrySha256 == entry.Sha256 &&
                approval.Value.OutcomeSha256 == outcome.Provenance.Sha256 && approval.Value.ValuationSha256 == intent.Sha256;
            return Task.FromResult<PaperOutcomeApproval?>(matching
                ? new(intent.Sha256, approval!.Pin.AvailableAtUtc, approval.Pin.Provenance(PaperSessionEvidenceKind.Approval))
                : null);
        }
    }
}
