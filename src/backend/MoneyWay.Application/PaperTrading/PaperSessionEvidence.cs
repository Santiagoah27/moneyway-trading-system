using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.PaperTrading;

namespace MoneyWay.Application.PaperTrading;

public enum PaperSessionEvidenceKind { Binding, Risk, Entry, Outcome, Approval, RiskPolicy, RiskIntent, RiskRevocation, FillRiskReview }

public sealed record PaperSessionBinding(Guid SessionId, Guid AccountId, PaperAccountScope Scope, string Instrument,
    PaperProvenance Configuration, PaperProvenance? RiskPolicy);

public sealed record PaperSessionRisk(string BindingSha256, Guid AuthorizationId, string PositionId,
    string Currency, decimal InitialMonetaryRisk, DateTimeOffset EstablishedAtUtc, PaperProvenance Policy)
{
    public string? PreEntryIntentSha256 { get; init; }
}

public sealed record PaperPublishedEntryTerms(string Direction, decimal EntryPrice, decimal Stop, decimal Target);
public sealed record PaperPublishedReceipt(long Sequence, string Sha256);

public sealed record PaperSessionEntry(string BindingSha256, string PositionId, string RiskSha256, DateTimeOffset EnteredAtUtc)
{
    public PaperPublishedEntryTerms? PublishedTerms { get; init; }
    public PaperPublishedReceipt? PublicationReceipt { get; init; }
    public string? PreEntryDecisionSha256 { get; init; }
}

public sealed record PaperSessionOutcome(string EntrySha256, Guid OutcomeId, ResearchOutcome Result)
{
    public PaperPublishedReceipt? PublicationReceipt { get; init; }
}

public sealed record PaperSessionApproval(string EntrySha256, string OutcomeSha256, string ValuationSha256);

public sealed record SignedPaperSessionEvidence<T>(PaperSessionEvidenceKind Kind, string Reference, T Value);

public sealed record PaperSessionArtifact(string Reference, ReadOnlyMemory<byte> Body, ReadOnlyMemory<byte> Signature,
    DateTimeOffset AvailableAtUtc);

/// <summary>Trusted evidence reader. Availability must be backed by the original verified observation.
/// The outcome query must return the complete observable prefix, including conflicts, for this position.</summary>
public interface IPaperSessionEvidenceSource
{
    Task<PaperSessionArtifact?> ReadAsync(string reference, CancellationToken token);
    Task<IReadOnlyList<PaperSessionArtifact>> ReadOutcomePrefixAsync(Guid sessionId, string positionId, DateTimeOffset asOfUtc,
        CancellationToken token);
}

internal sealed record PaperSessionPin(string Reference, string Sha256, string SignerSha256, DateTimeOffset AvailableAtUtc)
{
    internal PaperProvenance Provenance(PaperSessionEvidenceKind kind) =>
        new($"moneyway.paper-session.v1.{kind}.{SignerSha256}", Reference, Sha256);
}

internal sealed record VerifiedPaperSessionEvidence<T>(T Value, PaperSessionPin Pin);

/// <summary>Verifies purpose-bound signed bytes with public anchors explicitly supplied by the trusted composition.</summary>
public sealed class PaperSessionEvidenceVerifier
{
    private static readonly JsonSerializerOptions Json = new()
    {
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        MaxDepth = 16
    };

    private readonly Dictionary<PaperSessionEvidenceKind, byte[]> keys;

    public PaperSessionEvidenceVerifier(IReadOnlyDictionary<PaperSessionEvidenceKind, byte[]> publicKeys)
    {
        keys = publicKeys.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
    }

    internal VerifiedPaperSessionEvidence<T>? Verify<T>(PaperSessionArtifact? artifact, string reference,
        PaperSessionEvidenceKind purpose, DateTimeOffset cut) where T : class
    {
        if (artifact is null || !Identifier(reference) || artifact.Reference != reference ||
            !Utc(cut) || !Utc(artifact.AvailableAtUtc) || artifact.AvailableAtUtc > cut ||
            artifact.Body.Length is <= 0 or > 16_384 || artifact.Signature.Length is < 256 or > 1024 ||
            !keys.TryGetValue(purpose, out var publicKey))
            return null;

        var body = artifact.Body.ToArray();
        try
        {
            using var key = RSA.Create();
            key.ImportSubjectPublicKeyInfo(publicKey, out var read);
            if (read != publicKey.Length || key.KeySize < 2048 ||
                !key.VerifyData(body, artifact.Signature.Span, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                return null;
            var signed = JsonSerializer.Deserialize<SignedPaperSessionEvidence<T>>(body, Json);
            if (signed is null || signed.Kind != purpose || signed.Reference != reference || signed.Value is null)
                return null;
            return new(signed.Value, new(reference, Digest(body), Digest(publicKey), artifact.AvailableAtUtc));
        }
        catch (CryptographicException) { return null; }
        catch (JsonException) { return null; }
    }

    internal static bool Utc(DateTimeOffset time) => time != default && time.Offset == TimeSpan.Zero;
    internal static bool Identifier(string? value) => !string.IsNullOrWhiteSpace(value) && value.Length <= 256 &&
        value == value.Trim() && !value.Any(char.IsControl);

    private static string Digest(byte[] value) => Convert.ToHexStringLower(SHA256.HashData(value));
}
