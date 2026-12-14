using System.Security.Cryptography;
using System.Text.Json;
using MoneyWay.Application.PaperTrading;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.PaperTrading;

namespace MoneyWay.TestFixtures;

internal sealed class PaperSessionSyntheticFixture : IPaperPreEntryRiskEvidenceSource, IDisposable
{
    private readonly RSA owner = RSA.Create(2048);
    private readonly RSA simulation = RSA.Create(2048);
    private readonly RSA riskSigner = RSA.Create(2048);
    private readonly RSA untrusted = RSA.Create(2048);
    private readonly Dictionary<string, PaperSessionArtifact> artifacts = [];
    private readonly Dictionary<(Guid Session, string Position), List<string>> outcomes = [];
    private readonly Dictionary<string, List<string>> revocations = [];

    internal static readonly DateTimeOffset At = new(2026, 12, 13, 14, 0, 0, TimeSpan.Zero);
    internal static readonly DateTimeOffset Cut = At.AddMinutes(20);
    internal static readonly PaperProvenance Configuration = new("synthetic", "config", new string('a', 64));
    internal static readonly PaperProvenance Policy = new("synthetic", "risk-policy", new string('b', 64));
    internal static readonly PaperAccountScope V2 = new("SyntheticLifecycleV2", "2.0.0", PaperEvidenceClass.ConditionalOhlc);
    internal static readonly PaperAccountScope V3 = V2 with { Candidate = "SyntheticLifecycleV3" };

    internal PaperSessionEvidenceVerifier Verifier() => new(Enum.GetValues<PaperSessionEvidenceKind>()
        .ToDictionary(kind => kind, kind => Key(kind).ExportSubjectPublicKeyInfo()));

    internal string SignerSha256(PaperSessionEvidenceKind kind) =>
        Convert.ToHexStringLower(SHA256.HashData(Key(kind).ExportSubjectPublicKeyInfo()));

    internal void Revoke(string policy, DateTimeOffset effective, DateTimeOffset available)
    {
        if (!revocations.TryGetValue(policy, out var references))
            revocations.Add(policy, references = []);
        references.Add(Add(PaperSessionEvidenceKind.RiskRevocation, new PaperRiskPolicyRevocation(policy, effective), available).Reference);
    }

    internal (string Reference, string Hash) Add<T>(PaperSessionEvidenceKind kind, T value, DateTimeOffset available,
        bool wrongSigner = false)
    {
        var reference = Guid.NewGuid().ToString("D");
        var body = JsonSerializer.SerializeToUtf8Bytes(new SignedPaperSessionEvidence<T>(kind, reference, value));
        var signature = (wrongSigner ? untrusted : Key(kind)).SignData(body, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        artifacts.Add(reference, new(reference, body, signature, available));
        return (reference, Convert.ToHexStringLower(SHA256.HashData(body)));
    }

    internal (string Reference, string Hash) AddEntry(string bindingHash, string position,
        out (string Reference, string Hash) risk, DateTimeOffset? riskAvailable = null, decimal amount = 1m)
    {
        risk = Add(PaperSessionEvidenceKind.Risk,
            new PaperSessionRisk(bindingHash, Guid.NewGuid(), position, "USD", amount, At.AddMinutes(1), Policy),
            riskAvailable ?? At.AddMinutes(2));
        return Add(PaperSessionEvidenceKind.Entry, new PaperSessionEntry(bindingHash, position, risk.Hash, At.AddMinutes(5)),
            At.AddMinutes(6));
    }

    internal (string Reference, string Hash) AddOutcome(Guid session, string position, string entryHash, decimal? grossR,
        ResearchOutcomeState state = ResearchOutcomeState.Resolved, DateTimeOffset? available = null,
        PaperPublishedReceipt? receipt = null)
    {
        var record = Add(PaperSessionEvidenceKind.Outcome,
            new PaperSessionOutcome(entryHash, Guid.NewGuid(),
                new(position, state, state == ResearchOutcomeState.Resolved ? At.AddMinutes(10) : null, grossR))
            { PublicationReceipt = receipt },
            available ?? At.AddMinutes(11));
        if (!outcomes.TryGetValue((session, position), out var references))
            outcomes.Add((session, position), references = []);
        references.Add(record.Reference);
        return record;
    }

    internal void Tamper(string reference)
    {
        var old = artifacts[reference];
        var signature = old.Signature.ToArray();
        signature[0] ^= 1;
        artifacts[reference] = old with { Signature = signature };
    }

    public Task<PaperSessionArtifact?> ReadAsync(string reference, CancellationToken token) =>
        Task.FromResult(artifacts.GetValueOrDefault(reference));

    public Task<IReadOnlyList<PaperSessionArtifact>> ReadOutcomePrefixAsync(Guid sessionId, string positionId,
        DateTimeOffset asOfUtc, CancellationToken token) => Task.FromResult<IReadOnlyList<PaperSessionArtifact>>(
            outcomes.TryGetValue((sessionId, positionId), out var references) ? references.Select(id => artifacts[id]).ToArray() : []);

    public Task<IReadOnlyList<PaperSessionArtifact>?> ReadRevocationPrefixAsync(string policySha256, DateTimeOffset asOfUtc,
        CancellationToken token) => Task.FromResult<IReadOnlyList<PaperSessionArtifact>?>(
            revocations.TryGetValue(policySha256, out var references) ? references.Select(id => artifacts[id]).ToArray() : []);

    private RSA Key(PaperSessionEvidenceKind kind) => kind switch
    {
        PaperSessionEvidenceKind.Entry or PaperSessionEvidenceKind.Outcome or PaperSessionEvidenceKind.RiskIntent => simulation,
        PaperSessionEvidenceKind.Risk => riskSigner,
        _ => owner
    };

    public void Dispose()
    {
        owner.Dispose();
        simulation.Dispose();
        riskSigner.Dispose();
        untrusted.Dispose();
    }
}
