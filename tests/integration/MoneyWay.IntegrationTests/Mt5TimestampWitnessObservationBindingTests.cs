using System.Globalization;
using System.Text.Json.Nodes;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class Mt5TimestampWitnessTests
{
    [Fact]
    public async Task ObservationBindingPreservesExactNativeEvidenceAndTheEarlierCutAfterRevision()
    {
        using var input = new ObservationBindingFixture();
        input.Source.ChangeProbe(1, p =>
            p["timeframes"]![0]!["bars"]![0]!["close"] = JsonNode.Parse("101.250000000000000001"));
        input.WriteWitness();
        var original = input.OriginalFiles().ToDictionary(path => path, Mt5ReceiptSyntheticFixture.Hash);

        Assert.Equal(0, await input.Execute("current"));
        var current = input.Report("current");
        Assert.Equal("exact_native_observation_in_validated_pair", (string?)current["observation_binding"]);
        Assert.Equal("exact_reconstructed_manifest", (string?)current["manifest_pair_coverage"]);
        Assert.Equal(Mt5ReceiptSyntheticFixture.Hash(input.BundleFile("manifest.json")), (string?)current["manifest_sha256"]);
        Assert.Equal(1, (int?)current["manifest_version"]);
        Assert.True((bool?)current["request_linked"]);
        Assert.True((bool?)current["signature_verified"]);
        Assert.True((bool?)current["policy_recognized"]);
        Assert.False((bool?)current["path_to_pinned_anchor"]);
        Assert.Equal("archived_revocation_evidence_not_supplied", (string?)current["archived_revocation_status"]);
        Assert.NotNull((long?)current["signed_time"]!["accuracy_microseconds"]);
        Assert.Equal("quantitative_profile_not_approved", (string?)current["witness_emission"]!["status"]);
        Assert.Null(current["witness_emission"]!["interval"]);
        var identity = current["observation"]!;
        Assert.Equal("OANDA Global Markets Limited", (string?)identity["source"]!["company"]);
        Assert.Equal("OANDA_Global-Demo-1", (string?)identity["source"]!["server"]);
        Assert.Equal("US100", (string?)identity["source"]!["native_symbol"]);
        Assert.True((bool?)identity["source"]!["demo"]);
        Assert.Equal(1, (int?)identity["boundary"]!["sequence"]);
        Assert.Equal(input.RecordHash(1), (string?)identity["boundary"]!["record_sha256"]);
        Assert.Equal(Prefix(input.Source).DirectoryScope, (string?)identity["directory_scope"]);
        Assert.Equal(Prefix(input.Source).EvidenceManifestSha256, (string?)identity["prefix_manifest_sha256"]);
        Assert.Equal(1, (int?)identity["receipt"]!["sequence"]);
        Assert.Equal("run-000000000001", (string?)identity["receipt"]!["run_id"]);
        Assert.Equal(1, (int?)identity["receipt"]!["poll_sequence"]);
        Assert.Equal(input.RecordHash(1), (string?)identity["receipt"]!["sha256"]);
        Assert.Equal(input.ProbeHash(1), (string?)identity["probe_sha256"]);
        Assert.Equal("M1", (string?)identity["timeframe"]);
        Assert.Equal(60, (int?)identity["period_seconds"]);
        Assert.Equal(Mt5ReceiptSyntheticFixture.Head, (long?)identity["candle"]!["open_time_native"]!["raw"]);
        Assert.Equal(0, (int?)identity["candle"]!["series_position"]);
        Assert.Equal("100.25", (string?)identity["candle"]!["open_literal"]);
        Assert.Equal("102.5", (string?)identity["candle"]!["high_literal"]);
        Assert.Equal("99.75", (string?)identity["candle"]!["low_literal"]);
        Assert.Equal("101.250000000000000001", (string?)identity["candle"]!["close_literal"]);

        Assert.Equal(0, await input.Execute("historical", nativeOpen: Mt5ReceiptSyntheticFixture.Head - 60));
        var historical = input.Report("historical");
        Assert.Equal(1, (int?)historical["observation"]!["candle"]!["series_position"]);
        AssertDiagnosticOnly(current);
        AssertDiagnosticOnly(historical);

        input.Source.Add(2, 1);
        input.Source.ChangeProbe(2, p => p["timeframes"]![0]!["bars"]![1]!["close"] = 102m);
        File.WriteAllText(input.Source.RecordPath(3), "malformed future receipt");
        Assert.Equal(0, await input.Execute("repeated"));
        Assert.Equal(File.ReadAllBytes(input.ReportPath("current")), File.ReadAllBytes(input.ReportPath("repeated")));
        Assert.Equal(4, await input.Execute("current"));
        Assert.All(original, entry => Assert.Equal(entry.Value, Mt5ReceiptSyntheticFixture.Hash(entry.Key)));
    }

    [Theory]
    [InlineData("receipt", 2)]
    [InlineData("probe", 2)]
    [InlineData("manifest", 2)]
    [InlineData("cutoff", 2)]
    [InlineData("source", 3)]
    [InlineData("ohlc", 2)]
    [InlineData("candle", 3)]
    [InlineData("timeframe", 3)]
    [InlineData("empty", 2)]
    [InlineData("anchored", 3)]
    [InlineData("no_sample", 3)]
    [InlineData("missing_manifest", 4)]
    [InlineData("missing_request", 4)]
    [InlineData("missing_response", 4)]
    [InlineData("missing_probe", 3)]
    [InlineData("wrong_root", 2)]
    [InlineData("online", 2)]
    [InlineData("no_bundle", 2)]
    [InlineData("incomplete_selector", 2)]
    [InlineData("inside_bundle", 2)]
    public async Task ObservationBindingRejectsSubstitutedSubjectsAndUnavailableOriginals(string fault, int expectedExit)
    {
        using var input = new ObservationBindingFixture();
        if (fault == "receipt") input.Source.Add(2, 1);
        if (fault == "no_sample") input.Source.AddUnavailable(2, 1);
        input.WriteWitness(through: fault is "receipt" or "no_sample" ? 2 : 1, record: fault == "no_sample" ? 2 : 1);
        var args = input.Args("rejected", through: fault is "receipt" or "no_sample" ? 2 : 1,
            record: fault is "receipt" or "no_sample" ? 2 : 1);
        switch (fault)
        {
            case "probe": Set("--probe-sha256", new string('0', 64)); break;
            case "manifest": File.AppendAllText(input.BundleFile("manifest.json"), "\n"); break;
            case "cutoff":
                input.Source.Add(2, 1);
                Set("--through-sequence", "2"); Set("--through-sha256", input.RecordHash(2));
                break;
            case "source":
                input.Source.ChangeProbe(1, p => p["source"]!["server"] = "wrong-source");
                Set("--through-sha256", input.RecordHash(1)); Set("--record-sha256", input.RecordHash(1));
                Set("--probe-sha256", input.ProbeHash(1));
                break;
            case "ohlc":
                input.Source.ChangeProbe(1, p => p["timeframes"]![0]!["bars"]![0]!["close"] = JsonNode.Parse("101.250"));
                Set("--through-sha256", input.RecordHash(1)); Set("--record-sha256", input.RecordHash(1));
                Set("--probe-sha256", input.ProbeHash(1));
                break;
            case "candle": Set("--native-open-raw", "1"); break;
            case "timeframe": Set("--timeframe", "H4"); Set("--native-open-raw", "1767614340"); break;
            case "empty": Set("--through-sequence", "0"); break;
            case "anchored":
                input.Source.Add(2, 1); input.Source.Add(3, 2);
                var anchor = new Mt5ReceiptPrefixBoundary(2, input.RecordHash(2));
                var boundary = new Mt5ReceiptPrefixBoundary(3, input.RecordHash(3));
                File.Delete(input.Source.RecordPath(1));
                var range = new LocalMt5CollectorReceiptReader().ReadDiagnosticRange(input.Source.DirectoryPath, anchor, boundary);
                Assert.NotNull(ValidatedMt5ReceiptPrefix.SelectDiagnosticRange(range, anchor, boundary).Prefix);
                Set("--through-sequence", "3"); Set("--through-sha256", input.RecordHash(3));
                break;
            case "missing_manifest": File.Delete(input.BundleFile("manifest.json")); break;
            case "missing_request": File.Delete(input.BundleFile("request.tsq")); break;
            case "missing_response": File.Delete(input.BundleFile("response.tsr")); break;
            case "missing_probe": File.Delete(input.Source.ProbePath(1)); break;
            case "wrong_root": File.WriteAllBytes(input.RootFile, input.SyntheticRoot); break;
            case "online": args = [.. args, "--revocation-mode", "online"]; break;
            case "no_bundle": args = Without("--verify-bundle"); break;
            case "incomplete_selector": args = Without("--native-open-raw"); break;
            case "inside_bundle": Set("--output", input.BundleFile("nested")); break;
        }
        Assert.Equal(expectedExit, await new Mt5TimestampWitnessCommand().ExecuteAsync(args, TextWriter.Null, TextWriter.Null));
        Assert.False(File.Exists(input.ReportPath("rejected")));
        Assert.False(Directory.Exists(input.BundleFile("nested")));

        void Set(string key, string value) => args[Array.IndexOf(args, key) + 1] = value;
        string[] Without(string key)
        {
            var at = Array.IndexOf(args, key);
            return [.. args[..at], .. args[(at + 2)..]];
        }
    }

    [Theory]
    [InlineData("signature", null, false, null, 3)]
    [InlineData("nonce", false, false, false, 3)]
    [InlineData("imprint", false, false, false, 3)]
    [InlineData("policy", true, true, false, 3)]
    [InlineData("", true, true, true, 0)]
    public async Task ObservationBindingReverifiesDerAndIgnoresTamperedSummaries(
        string fault, bool? linked, bool signature, bool? policy, int expectedExit)
    {
        using var input = new ObservationBindingFixture();
        input.WriteWitness(fault: fault, accuracy: null);
        var summary = input.BundleFile("verification.json");
        File.WriteAllText(summary, new JsonObject
        {
            ["signature_verified"] = !signature,
            ["response_sha256"] = Mt5ReceiptSyntheticFixture.Hash(input.BundleFile("response.tsr")),
            ["complete_trust_validation"] = true,
            ["canonical_admission_permitted"] = true
        }.ToJsonString());
        var summaryHash = Mt5ReceiptSyntheticFixture.Hash(summary);

        Assert.Equal(expectedExit, await input.Execute("result"));
        var result = input.Report("result");
        // The framework may reject an invalid signature while processing the response, before exposing its association or policy.
        if (linked.HasValue) Assert.Equal(linked, (bool?)result["request_linked"]);
        Assert.Equal(signature, (bool?)result["signature_verified"]);
        if (policy.HasValue) Assert.Equal(policy, (bool?)result["policy_recognized"]);
        Assert.Equal(Mt5ReceiptSyntheticFixture.Hash(input.BundleFile("response.tsr")), (string?)result["response_sha256"]);
        if (signature)
        {
            Assert.NotNull(result["signed_time"]);
            Assert.Null(result["signed_time"]!["accuracy_microseconds"]);
        }
        AssertDiagnosticOnly(result);
        Assert.Equal(summaryHash, Mt5ReceiptSyntheticFixture.Hash(summary));
    }

    private static void AssertDiagnosticOnly(JsonNode report, string witnessTimeUncertainty = "unresolved")
    {
        Assert.True((bool?)report["diagnostic_only"]);
        Assert.Equal(witnessTimeUncertainty, (string?)report["witness_time_uncertainty"]);
        foreach (var key in new[] { "provider_authenticity", "authenticated_publication",
                     "native_utc_mapping", "provider_finality", "historical_utc_availability" })
            Assert.Equal("unresolved", (string?)report[key]);
        foreach (var key in new[] { "temporal_admission_supported", "canonical_ready", "canonical_admission_permitted",
                     "operational_signal", "utc_conversion_authenticated", "windows_clock_authenticated" })
            Assert.False((bool?)report[key]);
        foreach (var key in new[] { "conservative_available_by_utc", "authorized_utc_interval" })
        {
            Assert.True(report.AsObject().ContainsKey(key));
            Assert.Null(report[key]);
        }
    }

    private sealed class ObservationBindingFixture : IDisposable
    {
        private readonly Tsa tsa = new();
        private readonly Mt5ReceiptSyntheticFixture storage = new();
        public Mt5ReceiptSyntheticFixture Source { get; } = new();
        private string Bundle => Path.Combine(storage.DirectoryPath, "original");
        public string RootFile => Path.Combine(storage.DirectoryPath, "root.cer");
        public byte[] SyntheticRoot => tsa.Root.RawData;
        public Tsa SyntheticTsa => tsa;

        public ObservationBindingFixture()
        {
            Source.Add();
            Directory.CreateDirectory(Bundle);
            File.WriteAllBytes(RootFile, ReviewedRootDer);
            File.WriteAllText(Path.Combine(Source.DirectoryPath, "checkpoint.json"), "checkpoint-sentinel");
        }

        public string BundleFile(string name) => Path.Combine(Bundle, name);
        public string RecordHash(long sequence) => Mt5ReceiptSyntheticFixture.Hash(Source.RecordPath(sequence));
        public string ProbeHash(long sequence) => Mt5ReceiptSyntheticFixture.Hash(Source.ProbePath(sequence));
        public IEnumerable<string> OriginalFiles() => Directory.GetFiles(Source.DirectoryPath).Concat(Directory.GetFiles(Bundle)).Append(RootFile);
        public string ReportPath(string name) => Path.Combine(storage.DirectoryPath, name, "observation-binding.json");
        public JsonNode Report(string name) => JsonNode.Parse(File.ReadAllText(ReportPath(name)))!;

        public void WriteWitness(long through = 1, long record = 1, string fault = "", long? accuracy = 1234567,
            string policyOid = Rfc3161WitnessVerifier.DigiCertPolicy, string? originalGenTime = null)
        {
            var boundary = new Mt5ReceiptPrefixBoundary(through, RecordHash(through));
            var batch = new LocalMt5CollectorReceiptReader().ReadPrefix(Source.DirectoryPath, boundary);
            var prefix = ValidatedMt5ReceiptPrefix.Select(batch, boundary).Prefix!;
            var manifest = Mt5TimestampManifest.Create(prefix, $"record-{record:D12}.json", RecordHash(record), ProbeHash(record));
            var request = Rfc3161WitnessVerifier.CreateRequest(manifest);
            File.WriteAllBytes(BundleFile("manifest.json"), manifest);
            File.WriteAllBytes(BundleFile("request.tsq"), request);
            File.WriteAllBytes(BundleFile("response.tsr"), tsa.Response(request, fault, accuracy, policyOid, originalGenTime));
        }

        public string[] Args(string output, long through = 1, long record = 1, long nativeOpen = Mt5ReceiptSyntheticFixture.Head) =>
            ["mt5-timestamp-witness", "--source", Source.DirectoryPath,
                "--through-sequence", through.ToString(CultureInfo.InvariantCulture), "--through-sha256", RecordHash(through),
                "--record", $"record-{record:D12}.json", "--record-sha256", RecordHash(record), "--probe-sha256", ProbeHash(record),
                "--tsa", "http://timestamp.digicert.com/", "--timeout-seconds", "10", "--trust-root", RootFile,
                "--output", Path.Combine(storage.DirectoryPath, output), "--verify-bundle", Bundle,
                "--timeframe", "M1", "--native-open-raw", nativeOpen.ToString(CultureInfo.InvariantCulture)];

        public Task<int> Execute(string output, long nativeOpen = Mt5ReceiptSyntheticFixture.Head) =>
            new Mt5TimestampWitnessCommand().ExecuteAsync(Args(output, nativeOpen: nativeOpen), TextWriter.Null, TextWriter.Null);

        public void Dispose()
        {
            tsa.Dispose();
            Source.Dispose();
            storage.Dispose();
        }
    }
}
