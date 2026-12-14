using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Strategies.Nasdaq.ReplayInputs;
using MoneyWay.Domain.PaperTrading;
using static MoneyWay.Application.PaperTrading.PaperSessionEvidenceVerifier;

namespace MoneyWay.Application.PaperTrading;

public enum PaperPlannedCostTreatment { Unknown, IncludedWithEvidence }
public enum PaperPlannedDirection { Buy, Sell }

public sealed record PaperPreEntryRiskPolicy(Guid SessionId, Guid AccountId, PaperAccountScope Scope, string Instrument,
    PaperProvenance Configuration, string Version, string Currency, string AccountBasis, decimal MaximumPlannedLoss,
    decimal MaximumExposure, TimeSpan MaximumAccountBasisAge, PaperPlannedCostTreatment CostTreatment, string RiskSignerSha256,
    DateTimeOffset ValidFromUtc, DateTimeOffset ExpiresAtUtc);

/// <summary>The intent signer attests the complete input package was reviewed and observable when received.</summary>
public sealed record PaperPreEntryRiskIntent(string BindingSha256, string PositionId, DateTimeOffset ProposedEntryUtc,
    PaperPlannedDirection Direction, decimal PlannedEntry, decimal ProtectiveStop, decimal Target, string Currency,
    string AccountBasis, decimal AccountBasisAmount, DateTimeOffset AccountBasisAtUtc, decimal RequestedRiskBudget,
    decimal InitialStopRisk, decimal PlannedMaximumLoss, PaperPlannedCostTreatment CostTreatment,
    decimal CurrentExposure, decimal ProposedExposure, DateTimeOffset TermsValidThroughUtc,
    PaperProvenance AccountEvidence, PaperProvenance EntryEvidence,
    PaperProvenance StopEvidence, PaperProvenance LossEvidence, PaperProvenance CostEvidence, PaperProvenance ExposureEvidence);

public sealed record PaperRiskPolicyRevocation(string PolicySha256, DateTimeOffset EffectiveAtUtc);

public interface IPaperPreEntryRiskEvidenceSource : IPaperSessionEvidenceSource
{
    /// <summary>Returns the complete verified availability prefix, or null when completeness cannot be established.</summary>
    Task<IReadOnlyList<PaperSessionArtifact>?> ReadRevocationPrefixAsync(string policySha256, DateTimeOffset asOfUtc,
        CancellationToken token);
}

public enum PaperPreEntryRiskStatus
{
    Authorized, MissingBindingOrIntent, PolicyUnavailable, PolicyInactive, EvidenceInvalid, RiskLimitExceeded,
    AuthorizationUnavailable, TooLate, DecisionConflict
}

public sealed record PaperPreEntryRiskResult(PaperPreEntryRiskStatus Status, Guid? AuthorizationId = null,
    string? DecisionSha256 = null, DateTimeOffset? ObservedAtUtc = null);

internal sealed record PaperProspectiveEntryCheck(Guid SessionId, Guid AccountId, PaperAccountScope Scope, string Instrument,
    string ConfigurationSha256, string PositionId, DateTimeOffset EntryUtc, PaperPublishedEntryTerms Terms,
    string TermsQuoteSha256, DateTimeOffset TermsCutUtc, string EntryQuoteSha256, string StopPivotId, DateTimeOffset EntryQuoteAvailableAtUtc,
    string DecisionSha256, string FillRiskReviewReference);

internal sealed record PaperProspectiveEntryRiskProof(Guid AuthorizationId, DateTimeOffset AuthorizedAtUtc, string ReviewSha256);

/// <summary>Research-only verifier. The caller supplies trusted time, public anchors and independently observed originals.</summary>
public sealed class PaperPreEntryRiskGate(IPaperSessionJournal journal, IPaperPreEntryRiskEvidenceSource source,
    PaperSessionEvidenceVerifier verifier, TimeProvider clock)
{
    public const string PolicySource = "moneyway.paper-pre-entry-risk.v1";
    private const string DecisionKey = "pre-entry-risk:v1";
    private const string ObservationKey = "pre-entry-risk-observation:v1";

    private sealed record Decision(string PositionId, DateTimeOffset ProposedEntryUtc, PaperPreEntryRiskStatus Status,
        PaperSessionPin Binding, PaperSessionPin Intent, PaperSessionPin? Policy, PaperSessionPin? Risk,
        Guid? AuthorizationId, PaperPublishedEntryTerms Terms);

    private sealed record Observation(string DecisionSha256, DateTimeOffset ObservedAtUtc);

    public static Guid AuthorizationId(Guid sessionId, string positionId) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes($"{PolicySource}:{sessionId:D}:{positionId}")).AsSpan(0, 16), bigEndian: true);

    public async Task<PaperPreEntryRiskResult> EvaluateAsync(string bindingReference, string intentReference,
        string? riskReference, CancellationToken token)
    {
        var cut = clock.GetUtcNow();
        var binding = await Read<PaperSessionBinding>(source, verifier, bindingReference, PaperSessionEvidenceKind.Binding, cut, token);
        var intent = await Read<PaperPreEntryRiskIntent>(source, verifier, intentReference, PaperSessionEvidenceKind.RiskIntent, cut, token);
        if (binding is null || intent is null || binding.Value.SessionId == Guid.Empty || binding.Value.AccountId == Guid.Empty ||
            intent.Value.BindingSha256 != binding.Pin.Sha256 || !Identifier(intent.Value.PositionId) ||
            !Utc(intent.Value.ProposedEntryUtc) ||
            await journal.ReadAsync(binding.Value.SessionId, SupervisedPaperSession.BindingKey, token) is not { } saved ||
            saved.AccountId != binding.Value.AccountId || saved.PinJson != JsonSerializer.Serialize(binding.Pin))
            return new(PaperPreEntryRiskStatus.MissingBindingOrIntent);

        var entry = intent.Value.ProposedEntryUtc;
        if (cut >= entry) return new(PaperPreEntryRiskStatus.TooLate);
        var policyReference = binding.Value.RiskPolicy;
        var policy = await Read<PaperPreEntryRiskPolicy>(source, verifier, policyReference?.Reference, PaperSessionEvidenceKind.RiskPolicy,
            cut, token);
        var risk = await Read<PaperSessionRisk>(source, verifier, riskReference, PaperSessionEvidenceKind.Risk, cut, token);
        var status = await Assess(binding, intent, policy, risk, cut, token);
        if (clock.GetUtcNow() >= entry) return new(PaperPreEntryRiskStatus.TooLate);

        var terms = new PaperPublishedEntryTerms(intent.Value.Direction == PaperPlannedDirection.Buy ? "Bullish" : "Bearish", intent.Value.PlannedEntry,
            intent.Value.ProtectiveStop, intent.Value.Target);
        var authorized = status == PaperPreEntryRiskStatus.Authorized;
        var decision = new Decision(intent.Value.PositionId, entry, status, binding.Pin, intent.Pin,
            policy?.Pin, risk?.Pin, authorized ? risk!.Value.AuthorizationId : null, terms);
        var row = new PaperSessionJournalEntry(binding.Value.SessionId, DecisionKey, binding.Value.AccountId,
            JsonSerializer.Serialize(decision));
        if (await journal.AppendAsync(row, token) == PaperSessionJournalWrite.Conflict)
            return new(status == PaperPreEntryRiskStatus.PolicyInactive ? status : PaperPreEntryRiskStatus.DecisionConflict);
        if (!authorized) return new(status);

        // This timestamp witnesses an already durable decision. A signature's embedded timestamp cannot supply it.
        var observedAt = clock.GetUtcNow();
        if (observedAt < cut || observedAt >= entry) return new(PaperPreEntryRiskStatus.TooLate);
        var observation = new Observation(Digest(row.PinJson), observedAt);
        var witness = new PaperSessionJournalEntry(row.SessionId, ObservationKey, row.AccountId, JsonSerializer.Serialize(observation));
        await journal.AppendAsync(witness, token);
        var original = await ReadObservation(journal, row, token);
        var latestCut = clock.GetUtcNow();
        if (original is null || original.ObservedAtUtc > latestCut) return new(PaperPreEntryRiskStatus.DecisionConflict);
        if (latestCut >= entry) return new(PaperPreEntryRiskStatus.TooLate);
        return new(status, decision.AuthorizationId, ObservationDigest(original), original.ObservedAtUtc);
    }

    internal async Task<PaperProspectiveEntryRiskProof?> VerifyProspectiveEntryAsync(PaperProspectiveEntryCheck check,
        CancellationToken token)
    {
        var at = check.EntryUtc;
        if (!Utc(at) || await journal.ReadAsync(check.SessionId, DecisionKey, token) is not { } row ||
            row.AccountId != check.AccountId ||
            JsonSerializer.Deserialize<Decision>(row.PinJson) is not
                { Status: PaperPreEntryRiskStatus.Authorized, AuthorizationId: { } authorization, Policy: { } policyPin,
                    Risk: { } riskPin } decision ||
            decision.ProposedEntryUtc != at || decision.PositionId != check.PositionId || decision.Terms != check.Terms ||
            await ReadObservation(journal, row, token) is not { } observed || observed.ObservedAtUtc < riskPin.AvailableAtUtc ||
            observed.ObservedAtUtc >= at || ObservationDigest(observed) != check.DecisionSha256)
            return null;

        var binding = await Read<PaperSessionBinding>(source, verifier, decision.Binding.Reference, PaperSessionEvidenceKind.Binding, at, token);
        var intent = await Read<PaperPreEntryRiskIntent>(source, verifier, decision.Intent.Reference, PaperSessionEvidenceKind.RiskIntent, at, token);
        var policy = await Read<PaperPreEntryRiskPolicy>(source, verifier, policyPin.Reference, PaperSessionEvidenceKind.RiskPolicy, at, token);
        var risk = await Read<PaperSessionRisk>(source, verifier, riskPin.Reference, PaperSessionEvidenceKind.Risk, at, token);
        var review = await Read<PaperPreEntryRiskIntent>(source, verifier, check.FillRiskReviewReference, PaperSessionEvidenceKind.FillRiskReview,
            at, token);
        if (binding?.Pin != decision.Binding || binding.Value.SessionId != check.SessionId || binding.Value.AccountId != check.AccountId ||
            binding.Value.Scope != check.Scope || binding.Value.Instrument != check.Instrument ||
            binding.Value.Configuration.Sha256 != check.ConfigurationSha256 || intent?.Pin != decision.Intent ||
            policy?.Pin != policyPin || risk?.Pin != riskPin || review is null ||
            intent.Value.EntryEvidence.Sha256 != check.TermsQuoteSha256 || intent.Value.StopEvidence.Reference != check.StopPivotId ||
            intent.Pin.AvailableAtUtc < check.TermsCutUtc || observed.ObservedAtUtc < intent.Pin.AvailableAtUtc ||
            review.Pin.AvailableAtUtc < check.EntryQuoteAvailableAtUtc || review.Pin.AvailableAtUtc <= observed.ObservedAtUtc)
            return null;
        var original = intent.Value;
        var current = review.Value;
        if (current.BindingSha256 != original.BindingSha256 || current.PositionId != original.PositionId ||
            current.ProposedEntryUtc != at || current.Direction != original.Direction ||
            current.PlannedEntry != original.PlannedEntry || current.ProtectiveStop != original.ProtectiveStop ||
            current.Target != original.Target || current.EntryEvidence?.Sha256 != check.EntryQuoteSha256 ||
            current.StopEvidence != original.StopEvidence || current.InitialStopRisk != original.InitialStopRisk ||
            current.RequestedRiskBudget != original.RequestedRiskBudget || current.PlannedMaximumLoss > original.PlannedMaximumLoss ||
            current.ProposedExposure != original.ProposedExposure || current.AccountBasisAtUtc < original.AccountBasisAtUtc ||
            CheckInputs(review, policy.Value) != PaperPreEntryRiskStatus.Authorized ||
            !await PolicyActive(source, verifier, policyPin.Sha256, at, at, token))
            return null;
        return new(authorization, observed.ObservedAtUtc, review.Pin.Sha256);
    }

    private async Task<PaperPreEntryRiskStatus> Assess(VerifiedPaperSessionEvidence<PaperSessionBinding> binding,
        VerifiedPaperSessionEvidence<PaperPreEntryRiskIntent> intent, VerifiedPaperSessionEvidence<PaperPreEntryRiskPolicy>? policy,
        VerifiedPaperSessionEvidence<PaperSessionRisk>? risk, DateTimeOffset cut, CancellationToken token)
    {
        var b = binding.Value;
        var i = intent.Value;
        if (policy is null || b.RiskPolicy is not { Source: PolicySource } reference || reference.Sha256 != policy.Pin.Sha256 ||
            policy.Value is not { } p || p.SessionId != b.SessionId || p.AccountId != b.AccountId ||
            p.Scope != b.Scope || p.Scope?.EvidenceClass != PaperEvidenceClass.ConditionalOhlc || p.Instrument != b.Instrument ||
            p.Configuration != b.Configuration || !ValidProvenance(p.Configuration) || !Identifier(p.Version) ||
            p.Currency != PaperAccount.Usd || !Identifier(p.AccountBasis) || !IsDigest(p.RiskSignerSha256) ||
            !Utc(p.ValidFromUtc) || !Utc(p.ExpiresAtUtc) || p.ValidFromUtc >= p.ExpiresAtUtc ||
            p.MaximumPlannedLoss <= 0 || p.MaximumExposure <= 0 || p.MaximumAccountBasisAge <= TimeSpan.Zero)
            return PaperPreEntryRiskStatus.PolicyUnavailable;

        if (cut < p.ValidFromUtc || i.ProposedEntryUtc >= p.ExpiresAtUtc ||
            !await PolicyActive(source, verifier, policy.Pin.Sha256, cut, i.ProposedEntryUtc, token))
            return PaperPreEntryRiskStatus.PolicyInactive;

        var status = CheckInputs(intent, p);
        if (status != PaperPreEntryRiskStatus.Authorized) return status;

        if (risk is null || risk.Pin.SignerSha256 != p.RiskSignerSha256 || risk.Value.BindingSha256 != binding.Pin.Sha256 ||
            risk.Value.PreEntryIntentSha256 != intent.Pin.Sha256 || risk.Value.Policy != reference ||
            risk.Value.PositionId != i.PositionId || risk.Value.Currency != i.Currency ||
            risk.Value.InitialMonetaryRisk != i.InitialStopRisk || risk.Value.AuthorizationId != AuthorizationId(b.SessionId, i.PositionId) ||
            !Utc(risk.Value.EstablishedAtUtc) || risk.Value.EstablishedAtUtc < p.ValidFromUtc ||
            risk.Value.EstablishedAtUtc < policy.Pin.AvailableAtUtc || risk.Value.EstablishedAtUtc < binding.Pin.AvailableAtUtc ||
            risk.Value.EstablishedAtUtc < intent.Pin.AvailableAtUtc || risk.Value.EstablishedAtUtc > risk.Pin.AvailableAtUtc ||
            risk.Pin.AvailableAtUtc >= i.ProposedEntryUtc)
            return PaperPreEntryRiskStatus.AuthorizationUnavailable;
        return PaperPreEntryRiskStatus.Authorized;
    }

    private static PaperPreEntryRiskStatus CheckInputs(VerifiedPaperSessionEvidence<PaperPreEntryRiskIntent> evidence, PaperPreEntryRiskPolicy p)
    {
        var i = evidence.Value;
        if (i.Currency != p.Currency || i.AccountBasis != p.AccountBasis || i.AccountBasisAmount <= 0 ||
            !Utc(i.AccountBasisAtUtc) || i.AccountBasisAtUtc < p.ValidFromUtc || i.AccountBasisAtUtc > evidence.Pin.AvailableAtUtc ||
            i.ProposedEntryUtc - i.AccountBasisAtUtc > p.MaximumAccountBasisAge ||
            !Utc(i.TermsValidThroughUtc) || i.ProposedEntryUtc > i.TermsValidThroughUtc ||
            i.InitialStopRisk <= 0 || i.PlannedMaximumLoss < i.InitialStopRisk || i.RequestedRiskBudget <= 0 ||
            i.CurrentExposure < 0 || i.ProposedExposure <= 0 || !ValidBracket(i) ||
            i.CostTreatment != PaperPlannedCostTreatment.IncludedWithEvidence || i.CostTreatment != p.CostTreatment ||
            !ValidProvenance(i.AccountEvidence) || !ValidProvenance(i.EntryEvidence) || !ValidProvenance(i.StopEvidence) ||
            !ValidProvenance(i.LossEvidence) || !ValidProvenance(i.CostEvidence) || !ValidProvenance(i.ExposureEvidence))
            return PaperPreEntryRiskStatus.EvidenceInvalid;
        if (i.RequestedRiskBudget > p.MaximumPlannedLoss || i.PlannedMaximumLoss > i.RequestedRiskBudget ||
            i.CurrentExposure > p.MaximumExposure || i.ProposedExposure > p.MaximumExposure - i.CurrentExposure ||
            !NasdaqRiskExposureRuleFact.WithinMaximum(i.PlannedMaximumLoss, i.AccountBasisAmount))
            return PaperPreEntryRiskStatus.RiskLimitExceeded;
        return PaperPreEntryRiskStatus.Authorized;
    }

    internal static async Task<bool> MatchesEntryAsync(IPaperSessionJournal journal, IPaperSessionEvidenceSource source,
        PaperSessionEvidenceVerifier verifier, VerifiedPaperSessionEvidence<PaperSessionBinding> binding,
        VerifiedPaperSessionEvidence<PaperSessionEntry> entry, VerifiedPaperSessionEvidence<PaperSessionRisk> risk,
        CancellationToken token)
    {
        if (binding.Value.RiskPolicy?.Source != PolicySource)
            return risk.Value.PreEntryIntentSha256 is null && entry.Value.PreEntryDecisionSha256 is null;
        if (source is not IPaperPreEntryRiskEvidenceSource riskSource ||
            await journal.ReadAsync(binding.Value.SessionId, DecisionKey, token) is not { } row || row.AccountId != binding.Value.AccountId ||
            JsonSerializer.Deserialize<Decision>(row.PinJson) is not { Status: PaperPreEntryRiskStatus.Authorized } decision ||
            decision.Policy is not { } policy || decision.Binding != binding.Pin || decision.Risk != risk.Pin ||
            decision.Intent.Sha256 != risk.Value.PreEntryIntentSha256 ||
            decision.PositionId != entry.Value.PositionId || decision.ProposedEntryUtc != entry.Value.EnteredAtUtc ||
            decision.Terms != entry.Value.PublishedTerms ||
            await ReadObservation(journal, row, token) is not { } observed ||
            ObservationDigest(observed) != entry.Value.PreEntryDecisionSha256 || observed.ObservedAtUtc < risk.Pin.AvailableAtUtc ||
            observed.ObservedAtUtc >= entry.Value.EnteredAtUtc)
            return false;
        return await PolicyActive(riskSource, verifier, policy.Sha256, entry.Value.EnteredAtUtc, entry.Value.EnteredAtUtc, token);
    }

    private static async Task<Observation?> ReadObservation(IPaperSessionJournal journal, PaperSessionJournalEntry decision,
        CancellationToken token) =>
        await journal.ReadAsync(decision.SessionId, ObservationKey, token) is { } row && row.AccountId == decision.AccountId &&
        JsonSerializer.Deserialize<Observation>(row.PinJson) is { } observed && Utc(observed.ObservedAtUtc) &&
        observed.DecisionSha256 == Digest(decision.PinJson) ? observed : null;

    private static async Task<bool> PolicyActive(IPaperPreEntryRiskEvidenceSource source, PaperSessionEvidenceVerifier verifier,
        string policySha256, DateTimeOffset cut, DateTimeOffset entry, CancellationToken token)
    {
        var prefix = await source.ReadRevocationPrefixAsync(policySha256, cut, token);
        if (prefix is null) return false;
        foreach (var artifact in prefix.Where(item => item.AvailableAtUtc <= cut))
        {
            var revocation = verifier.Verify<PaperRiskPolicyRevocation>(artifact, artifact.Reference, PaperSessionEvidenceKind.RiskRevocation, cut);
            if (revocation is null || revocation.Value.PolicySha256 != policySha256 || !Utc(revocation.Value.EffectiveAtUtc) ||
                revocation.Value.EffectiveAtUtc <= entry)
                return false;
        }
        return true;
    }

    private static async Task<VerifiedPaperSessionEvidence<T>?> Read<T>(IPaperSessionEvidenceSource source,
        PaperSessionEvidenceVerifier verifier, string? reference, PaperSessionEvidenceKind kind, DateTimeOffset cut,
        CancellationToken token) where T : class =>
        Identifier(reference) ? verifier.Verify<T>(await source.ReadAsync(reference!, token), reference!, kind, cut) : null;

    private static bool ValidBracket(PaperPreEntryRiskIntent i) =>
        i.PlannedEntry > 0 && i.ProtectiveStop > 0 && i.Target > 0 && i.Direction switch
        {
            PaperPlannedDirection.Buy => i.ProtectiveStop < i.PlannedEntry && i.PlannedEntry < i.Target,
            PaperPlannedDirection.Sell => i.Target < i.PlannedEntry && i.PlannedEntry < i.ProtectiveStop,
            _ => false
        };

    private static bool ValidProvenance(PaperProvenance? evidence)
    {
        if (evidence is null) return false;
        try { evidence.Validate(); return true; }
        catch (ArgumentException) { return false; }
    }

    private static bool IsDigest(string? value) =>
        value is { Length: 64 } && value.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');

    private static string Digest(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static string ObservationDigest(Observation observation) => Digest(JsonSerializer.Serialize(observation));
}
