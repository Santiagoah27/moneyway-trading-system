using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Text.Json;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Worker.NasdaqControlledRetrospectiveManifest;

namespace MoneyWay.Worker;

internal sealed record ControlledExecutable(string WorkerSha256, string ApplicationSha256, string DomainSha256)
{
    internal static ControlledExecutable Current() => new(
        Digest(typeof(NasdaqControlledRetrospectiveCommand).Assembly),
        Digest(typeof(ResearchBlockPlan).Assembly),
        Digest(typeof(Candle).Assembly));

    private static string Digest(Assembly assembly)
    {
        using var file = File.OpenRead(assembly.Location);
        return Convert.ToHexStringLower(SHA256.HashData(file));
    }
}

internal sealed record ControlledTraceScope(DateOnly Date, int ClockOffset, string EventId);

internal sealed record ControlledOwnerApproval(string Schema, string ManifestSha256, ControlledExecutable Executable,
    string OperatorSid, Dictionary<string, string> Destinations, ControlledTraceScope? Trace = null);

internal sealed record ControlledApprovalEvidence(string RecordSha256, string OwnerKeySha256, string OperatorSid,
    ControlledExecutable Executable);

internal sealed record ControlledOwnerTrust(byte[] PublicKey, string OperatorSid)
{
    private static readonly JsonSerializerOptions ApprovalJson = new(Json) { AllowDuplicateProperties = false };

    internal static ControlledOwnerTrust FromWindows()
    {
        if (!OperatingSystem.IsWindows())
            throw new InvalidOperationException("Controlled research requires the Windows machine owner trust store.");

        using var identity = WindowsIdentity.GetCurrent();
        var sid = identity.User?.Value ?? throw new InvalidOperationException("Windows operator SID unavailable.");
        using var store = new X509Store("MoneyWayRetrospectiveOwner", StoreLocation.LocalMachine);
        store.Open(OpenFlags.ReadOnly | OpenFlags.OpenExistingOnly);
        var certificates = store.Certificates;
        try
        {
            if (certificates.Count != 1 || certificates[0].HasPrivateKey)
                throw new InvalidOperationException("Exactly one public-only owner certificate must be enrolled in the machine trust store.");
            using var key = certificates[0].GetRSAPublicKey()
                ?? throw new InvalidOperationException("The enrolled owner certificate must contain an RSA key.");
            return new(key.ExportSubjectPublicKeyInfo(), sid);
        }
        finally
        {
            foreach (var certificate in certificates) certificate.Dispose();
        }
    }

    internal ControlledApprovalEvidence Verify(byte[] record, byte[] signature, string manifestSha256,
        ControlledExecutable executable, string cohort, string output, ControlledTraceScope? trace = null)
    {
        using var key = RSA.Create();
        key.ImportSubjectPublicKeyInfo(PublicKey, out var read);
        if (read != PublicKey.Length || key.KeySize < 2048 ||
            !key.VerifyData(record, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
            throw new ArgumentException("Invalid owner approval signature.");

        var approval = JsonSerializer.Deserialize<ControlledOwnerApproval>(record, ApprovalJson)
            ?? throw new ArgumentException("Missing owner approval record.");
        if (approval.Schema != "moneyway.controlled-retrospective-owner-approval.v1" ||
            !NasdaqRetrospectiveScope.IsSha256(manifestSha256) || approval.ManifestSha256 != manifestSha256)
            throw new ArgumentException("Owner approval does not bind the requested manifest.");
        if (approval.Executable != executable)
            throw new ArgumentException("Owner approval does not bind the current executable.");
        if (approval.OperatorSid != OperatorSid)
            throw new ArgumentException("Owner approval does not bind the current Windows operator SID.");
        if (approval.Trace != trace)
            throw new ArgumentException("Requested diagnostic scope differs from the signed owner approval.");
        if (!approval.Destinations.TryGetValue(cohort, out var destination) ||
            !Path.IsPathFullyQualified(output) || !Path.IsPathFullyQualified(destination) ||
            !string.Equals(Normalize(destination), Normalize(output),
                OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal))
            throw new ArgumentException("Cohort or destination is outside the signed owner approval.");
        return new(NasdaqEvidenceSources.Hash(record), NasdaqEvidenceSources.Hash(PublicKey), OperatorSid, executable);
    }

    private static string Normalize(string path) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
}
