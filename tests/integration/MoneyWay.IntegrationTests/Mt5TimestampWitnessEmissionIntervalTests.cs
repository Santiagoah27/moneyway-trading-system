using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class Mt5TimestampWitnessTests
{
    private const string SyntheticPolicyOid = "1.2.3.4.5";

    [Fact]
    public async Task ExactBindingVerifiesBoundedEmissionWithoutAcquisitionLinkAndIgnoresFutureSuffix()
    {
        using var input = new ObservationBindingFixture();
        using var crls = new Mt5ReceiptSyntheticFixture();
        var profile = EmissionProfile(input.SyntheticTsa) with
        {
            ValidFromUtc = GenTime.AddTicks(1234567).AddSeconds(-1),
            ValidThroughUtc = GenTime.AddTicks(1234568).AddSeconds(1)
        };
        input.WriteWitness(accuracy: 25, policyOid: SyntheticPolicyOid, originalGenTime: "20261117120000.123456789Z");
        File.WriteAllBytes(input.RootFile, input.SyntheticRoot);
        var summary = input.BundleFile("verification.json");
        File.WriteAllText(summary, """{"witness_emission":{"status":"forged","applied_accuracy_microseconds":1},"canonical_ready":true}""");
        WriteEmissionCrls(input.SyntheticTsa, crls.DirectoryPath);

        Assert.Equal(0, await Run("bounded"));
        var report = input.Report("bounded");
        var emission = report["witness_emission"]!;
        var interval = emission["interval"]!;
        Assert.Equal("bounded_emission_interval_verified", (string?)emission["status"]);
        Assert.Equal("20261117120000.123456789Z", (string?)report["signed_time"]!["original_gen_time"]);
        Assert.Equal(25L, (long?)emission["signed_accuracy_microseconds"]);
        Assert.Equal(1_000_000L, (long?)emission["applied_accuracy_microseconds"]);
        Assert.Equal(profile.AccuracySource, (string?)emission["profile"]!["accuracy_source"]);
        Assert.Equal(profile.ValidFromUtc, interval["earliest_utc"]!.GetValue<DateTimeOffset>());
        Assert.Equal(profile.ValidThroughUtc, interval["latest_utc"]!.GetValue<DateTimeOffset>());
        Assert.True((bool?)interval["rounded_outward"]);
        Assert.Equal("verified_from_archived_crls_through_emission_interval", (string?)report["archived_revocation_status"]);
        AssertDiagnosticOnly(report, "bounded_for_emission");

        input.Source.Add(2, 1);
        input.Source.ChangeProbe(2, probe => probe["timeframes"]![0]!["bars"]![1]!["close"] = 102);
        File.WriteAllText(summary, """{"witness_emission":{"status":"different-forgery"}}""");
        Assert.Equal(0, await Run("repeated"));
        Assert.Equal(File.ReadAllBytes(input.ReportPath("bounded")), File.ReadAllBytes(input.ReportPath("repeated")));

        Task<int> Run(string output) => new Mt5TimestampWitnessCommand().ExecuteAsync(
            [.. input.Args(output), "--crl-directory", crls.DirectoryPath], TextWriter.Null, TextWriter.Null, profile);
    }

    [Theory]
    [InlineData("missing_accuracy", "signed_accuracy_missing")]
    [InlineData("zero_accuracy", "signed_accuracy_invalid")]
    [InlineData("over_limit", "signed_accuracy_exceeds_profile")]
    [InlineData("wrong_policy", "policy_mismatch")]
    [InlineData("wrong_signer", "pinned_signer_or_path_mismatch")]
    [InlineData("missing_revocation", "archived_revocation_evidence_not_supplied")]
    [InlineData("revoked", "archived_crl_verification_failed")]
    [InlineData("crl_starts_inside", "archived_crl_verification_failed")]
    [InlineData("early_policy_boundary", "emission_interval_outside_profile_validity")]
    [InlineData("late_policy_boundary", "emission_interval_outside_profile_validity")]
    [InlineData("overflow", "utc_interval_unrepresentable")]
    [InlineData("tampered_request", "signed_time_unverified")]
    [InlineData("tampered_response", "signed_time_unverified")]
    [InlineData("wrong_root", null)]
    public async Task InvalidOrUnqualifiedEvidenceWithholdsEmissionInterval(string scenario, string? expected)
    {
        using var input = new ObservationBindingFixture();
        using var crls = new Mt5ReceiptSyntheticFixture();
        var profile = EmissionProfile(input.SyntheticTsa);
        File.WriteAllBytes(input.RootFile, scenario == "wrong_root" ? ReviewedRootDer : input.SyntheticRoot);
        long? accuracy = scenario switch { "missing_accuracy" => null, "zero_accuracy" => 0, "over_limit" => 1_000_001, _ => 25 };
        input.WriteWitness(accuracy: accuracy, policyOid: SyntheticPolicyOid,
            fault: scenario switch { "wrong_policy" => "policy", "tampered_response" => "signature", _ => "" });
        if (scenario == "tampered_request")
            File.WriteAllBytes(input.BundleFile("request.tsq"),
                Rfc3161WitnessVerifier.CreateRequest(File.ReadAllBytes(input.BundleFile("manifest.json"))));
        profile = scenario switch
        {
            "wrong_signer" => profile with { SignerSha256 = new string('0', 64) },
            "early_policy_boundary" => profile with { ValidFromUtc = GenTime.AddSeconds(-1).AddTicks(1) },
            "late_policy_boundary" => profile with { ValidThroughUtc = GenTime.AddSeconds(1).AddTicks(-1) },
            "overflow" => profile with { MaximumAccuracyMicroseconds = long.MaxValue },
            _ => profile
        };
        var args = input.Args("rejected");
        if (scenario != "missing_revocation")
        {
            WriteEmissionCrls(input.SyntheticTsa, crls.DirectoryPath, scenario == "revoked", scenario == "crl_starts_inside");
            args = [.. args, "--crl-directory", crls.DirectoryPath];
        }
        Assert.Equal(expected is null ? 2 : 3,
            await new Mt5TimestampWitnessCommand().ExecuteAsync(args, TextWriter.Null, TextWriter.Null, profile));
        if (expected is null)
        {
            Assert.False(File.Exists(input.ReportPath("rejected")));
            return;
        }
        var report = input.Report("rejected");
        Assert.Equal(expected, (string?)report["witness_emission"]!["status"]);
        Assert.Null(report["witness_emission"]!["interval"]);
        if (scenario == "wrong_signer")
            Assert.Equal("archived_revocation_not_evaluated", (string?)report["archived_revocation_status"]);
        AssertDiagnosticOnly(report);
    }

    [Theory]
    [InlineData("20261117120000Z", 0, false)]
    [InlineData("20261117120000.1234567Z", 1234567, false)]
    [InlineData("20261117120000.123456789Z", 1234567, true)]
    [InlineData("20261117120000.000000001Z", 0, true)]
    public void IntervalArithmeticPreservesExactBoundariesAndRoundsOutward(string signed, long fraction, bool rounded)
    {
        var result = Rfc3161EmissionIntervalVerifier.Calculate(signed, 25);
        Assert.NotNull(result);
        Assert.Equal(GenTime.AddTicks(fraction - 250), result.EarliestUtc);
        Assert.Equal(GenTime.AddTicks(fraction + 250 + (rounded ? 1 : 0)), result.LatestUtc);
        Assert.Equal(rounded, result.RoundedOutward);
    }

    [Theory]
    [InlineData("00010101000000Z", 1)]
    [InlineData("99991231235959.9999999Z", 1)]
    [InlineData("20261117120000Z", -1)]
    [InlineData("20261117120000Z", 0)]
    [InlineData("20261117120000Z", long.MaxValue)]
    [InlineData("20261117120060Z", 1)]
    [InlineData("20261117120000+0000", 1)]
    public void UnsupportedOrOverflowingUtcHasNoInterval(string signed, long accuracy)
        => Assert.Null(Rfc3161EmissionIntervalVerifier.Calculate(signed, accuracy));

    private static Rfc3161EmissionProfile EmissionProfile(Tsa tsa) =>
        new("synthetic-test-profile", 1, SyntheticPolicyOid, Mt5TimestampManifest.Hash(tsa.Signer.RawData),
            Mt5TimestampManifest.Hash(tsa.Root.RawData), GenTime.AddDays(-1), GenTime.AddDays(1), 1_000_000,
            "synthetic explicit maximum for the time encoded in genTime");

    private static void WriteEmissionCrls(Tsa tsa, string directory, bool revoked = false, bool startsInside = false)
    {
        var builder = new CertificateRevocationListBuilder();
        if (revoked) builder.AddEntry(tsa.Signer, GenTime.AddHours(-1));
        var crl = builder.Build(tsa.Root, 1, GenTime.AddHours(1), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1,
            startsInside ? GenTime : GenTime.AddHours(-1));
        File.WriteAllBytes(Path.Combine(directory, "signer.crl"), crl);
        File.WriteAllBytes(Path.Combine(directory, "issuer.crl"), crl);
    }
}
