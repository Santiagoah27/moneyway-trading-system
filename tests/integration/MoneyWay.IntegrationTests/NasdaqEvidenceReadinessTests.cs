using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqEvidenceReadinessTests
{
    private static readonly DateTimeOffset Prep = new(2026, 11, 23, 13, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Cutoff = Prep.AddHours(3.5);
    private static readonly DateTimeOffset Import = Cutoff.AddHours(1);

    [Fact]
    public void DevelopmentBatchReusesFrozenProfilesAcrossDatesAndSkipsReservedCuts()
    {
        using var fixture = new Fixture();
        var request = fixture.NewRequest("HeldOut");
        var sessions = request["sessions"]!.AsArray();
        var sources = request["sources"]!.AsArray();
        sources.Clear();
        AddDay(Prep.AddDays(-3), structured: false);
        AddDay(Prep.AddDays(-1), structured: true);
        var registration = fixture.Register(request, "multi-development");
        using var report = RunDevelopment(registration, Path.Combine(fixture.Root, "comparison"));
        var result = report.RootElement;
        Assert.Equal(2, result.GetProperty("developmentSessions").GetInt32());
        Assert.Equal(1, result.GetProperty("excludedNonDevelopmentCuts").GetInt32());
        Assert.Equal(2, result.GetProperty("evaluatedChainCuts").GetInt32());
        Assert.False(result.GetProperty("canonicalAdmissionPermitted").GetBoolean());
        Assert.False(result.GetProperty("operationalSignal").GetBoolean());
        var cuts = result.GetProperty("cuts").EnumerateArray().ToArray();
        Assert.All(cuts[0].GetProperty("profiles").EnumerateArray(),
            profile => Assert.Equal("InsufficientConfirmedPivots", profile.GetProperty("firstH4Block").GetString()));
        var confirmed = cuts[1].GetProperty("profiles").EnumerateArray().First();
        Assert.Equal("Buy", confirmed.GetProperty("persistence").GetProperty("direction").GetString());
        Assert.NotNull(confirmed.GetProperty("observedPersistence").GetString());
        Assert.Equal(2, cuts[1].GetProperty("chains").EnumerateArray().Skip(1).First().GetProperty("references").GetInt32());
        using var repeated = RunDevelopment(registration, Path.Combine(fixture.Root, "comparison"));
        Assert.Equal(result.GetRawText(), repeated.RootElement.GetRawText());

        // A newly registered future candle changes the source inventory, never the earlier cut output.
        sources.Add(fixture.Source("H4", 240, 1, Prep.AddDays(-1), 900));
        using var extended = RunDevelopment(fixture.Register(request, "extended"),
            Path.Combine(fixture.Root, "extended-report"));
        Assert.Equal(result.GetProperty("cuts").GetRawText(), extended.RootElement.GetProperty("cuts").GetRawText());

        void AddDay(DateTimeOffset prep, bool structured)
        {
            sources.Add(fixture.Source("H4", 240, 10, prep.AddHours(-40),
                prices: structured ? [18, 26, 17, 27, 19, 30, 20, 32, 22, 33] : null));
            sources.Add(fixture.Source("H1", 60, 18, prep.AddHours(-15)));
            sources.Add(fixture.Source("M5", 5, 114, prep.AddHours(-6)));
            sources.Add(fixture.Source("M1", 1, 570, prep.AddHours(-6)));
            sessions.Add(JsonSerializer.SerializeToNode(new
            {
                operatingDate = DateOnly.FromDateTime(prep.Date), cutoffUtc = prep.AddHours(3.5), exposure = "Development",
                requestedStartsUtc = new Dictionary<string, DateTimeOffset>
                    { ["H4"] = prep.AddHours(-40), ["H1"] = prep.AddHours(-15), ["M5"] = prep.AddHours(-6), ["M1"] = prep.AddHours(-6) }
            }));
        }
    }

    [Fact]
    public void DevelopmentBatchRejectsReservedRelabelAndUnpinnedRegistration()
    {
        using var fixture = new Fixture();
        var misleading = fixture.Register(fixture.NewRequest("Development"), "reserved");
        var output = Path.Combine(fixture.Root, "blocked");
        var path = Path.Combine(misleading, "registration.json");
        using var error = new StringWriter();
        var command = new NasdaqH4DevelopmentCommand();
        Assert.Equal(2, command.Execute(["nasdaq-h4-development", "--registration", path, "--sha256",
            new string('0', 64), "--output", output], TextWriter.Null, error));
        Assert.Contains("SHA256", error.ToString());
        error.GetStringBuilder().Clear();
        Assert.Equal(2, command.Execute(["nasdaq-h4-development", "--registration", path, "--sha256",
            Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path))), "--output", output], TextWriter.Null, error));
        Assert.Contains("Validation and HeldOut", error.ToString());
        Assert.False(Directory.Exists(output));
    }

    private static JsonDocument RunDevelopment(string registration, string output)
    {
        var path = Path.Combine(registration, "registration.json");
        var sha = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        using var error = new StringWriter();
        var code = new NasdaqH4DevelopmentCommand().Execute(["nasdaq-h4-development", "--registration", path,
            "--sha256", sha, "--output", output], TextWriter.Null, error);
        Assert.True(code == 0, error.ToString());
        return JsonDocument.Parse(File.ReadAllBytes(Path.Combine(output, "nasdaq-h4-development-coverage.json")));
    }

    [Fact]
    public void ProspectiveRegistrationIsIdempotentAndFeedsOnlyTheExistingResearchReplay()
    {
        using var fixture = new Fixture();
        var request = fixture.NewRequest("Prospective");
        var original = fixture.SourceBytes("H4");
        var registration = fixture.Register(request, "reg");
        var readback = File.ReadAllBytes(Path.Combine(registration, "readiness.json"));
        Assert.Equal(registration, fixture.Register(request, "reg"));
        Assert.Equal(readback, File.ReadAllBytes(Path.Combine(registration, "readiness.json")));
        Assert.Equal(original, fixture.SourceBytes("H4"));

        using var report = JsonDocument.Parse(readback);
        var root = report.RootElement;
        Assert.False(root.GetProperty("independentlyAuthenticatedAvailability").GetBoolean());
        Assert.False(root.GetProperty("canonicalAdmissionPermitted").GetBoolean());
        Assert.False(root.GetProperty("operationalSignal").GetBoolean());
        Assert.Equal(Cutoff, root.GetProperty("localAcquisition").GetProperty("acquiredAtUtc").GetDateTimeOffset());
        Assert.All(root.GetProperty("sources").EnumerateArray(), source =>
        {
            Assert.Equal(Import, source.GetProperty("localImportedAtUtc").GetDateTimeOffset());
            Assert.Equal("HashBoundDocumentaryAudited", source.GetProperty("timestampEvidence").GetString());
        });
        var session = Assert.Single(root.GetProperty("sessions").EnumerateArray());
        Assert.True(session.GetProperty("researchReplayPermitted").GetBoolean());
        Assert.True(session.GetProperty("synchronizedInputReady").GetBoolean());
        Assert.All(session.GetProperty("frames").EnumerateArray(), f => Assert.True(f.GetProperty("coverageSufficient").GetBoolean()));
        Assert.All(session.GetProperty("h4Profiles").EnumerateArray(), h4 =>
        {
            Assert.True(h4.GetProperty("enoughObservableCandles").GetBoolean());
            Assert.False(h4.GetProperty("sufficientConfirmedPivots").GetBoolean());
            Assert.False(h4.GetProperty("independentlyValidated").GetBoolean());
        });
        using var replay = fixture.Replay(registration, "replay", Cutoff);
        Assert.Equal("H4ContextUnavailable", replay.RootElement.GetProperty("research").GetProperty("outcome").GetString());
        fixture.Replay(registration, "unregistered", Cutoff.AddTicks(1), expectSuccess: false).Dispose();
    }

    [Theory]
    [InlineData("Unknown")]
    [InlineData("Validation")]
    [InlineData("HeldOut")]
    [InlineData("ChronologicalReview")]
    [InlineData("MentorExposed")]
    public void ProtectedAndUnknownExposureCanBeInspectedWithoutRunningContext(string exposure)
    {
        using var fixture = new Fixture();
        var registration = fixture.Register(fixture.NewRequest(exposure), "register");
        using var report = Fixture.Report(registration);
        var session = Assert.Single(report.RootElement.GetProperty("sessions").EnumerateArray());
        Assert.False(session.GetProperty("researchReplayPermitted").GetBoolean());
        Assert.All(session.GetProperty("h4Profiles").EnumerateArray(), h4 =>
            Assert.False(h4.GetProperty("contextEvaluationCompleted").GetBoolean()));
        fixture.Replay(registration, "denied", Cutoff, expectSuccess: false).Dispose();
    }

    [Fact]
    public void DocumentedClosureIsSeparateFromUnexplainedGapAndMissingTimeframe()
    {
        using var fixture = new Fixture(h4Gap: true);
        var ordinary = fixture.Register(fixture.NewRequest("Development"), "gap");
        using var report = Fixture.Report(ordinary);
        var missing = H4Of(report);
        Assert.False(missing.GetProperty("coverageSufficient").GetBoolean());
        Assert.Equal(JsonValueKind.Null, Assert.Single(missing.GetProperty("missingRanges").EnumerateArray())
            .GetProperty("closureEvidenceSha256").ValueKind);

        var withClosure = fixture.NewRequest("Development");
        withClosure["documentedClosures"] = JsonSerializer.SerializeToNode(new[]
        {
            new { timeframe = "H4", startUtc = Prep.AddHours(-24), endUtc = Prep.AddHours(-20),
                evidence = new { fixture.Evidence.path, fixture.Evidence.sha256 } }
        });
        using var closure = Fixture.Report(fixture.Register(withClosure, "closure"));
        Assert.True(H4Of(closure).GetProperty("coverageSufficient").GetBoolean());
        Assert.Equal(fixture.Evidence.sha256, Assert.Single(H4Of(closure).GetProperty("missingRanges").EnumerateArray())
            .GetProperty("closureEvidenceSha256").GetString());

        withClosure["sources"]!.AsArray().RemoveAt(3);
        using var noM1 = Fixture.Report(fixture.Register(withClosure, "no-m1"));
        var session = Assert.Single(noM1.RootElement.GetProperty("sessions").EnumerateArray());
        Assert.False(session.GetProperty("synchronizedInputReady").GetBoolean());
        Assert.Contains(session.GetProperty("blockers").EnumerateArray(), b => b.GetString() == "M1:IncompleteRequestedCoverage");
    }

    [Fact]
    public void FrozenRegistrationRejectsSourceConflictsAndInvalidEvidence()
    {
        using var fixture = new Fixture();
        var valid = fixture.NewRequest("Development");
        var repeated = valid["sources"]!.AsArray();
        repeated.Add(repeated[0]!.DeepClone());
        using var duplicates = Fixture.Report(fixture.Register(valid, "repeat"));
        Assert.Equal(10, duplicates.RootElement.GetProperty("identicalDuplicateCounts").GetProperty("H4").GetInt32());
        repeated.Add(fixture.Source("H4", 240, 10, Prep.AddHours(-40), price: 101));
        Assert.Contains("Conflicting H4", fixture.RegisterError(valid, "conflict"));

        foreach (var (field, replacement) in new[] { ("providerId", "other"), ("symbol", "OTHER") })
        {
            var other = fixture.NewRequest("Development");
            other[field] = replacement;
            Assert.Contains("identity", fixture.RegisterError(other, "identity-" + field));
        }
        var unknown = fixture.NewRequest("Development");
        unknown["sessions"]![0]!.AsObject().Remove("exposure");
        Assert.Contains("exposure", fixture.RegisterError(unknown, "undeclared"));
        var noOffset = fixture.NewRequest("Development");
        noOffset["sessions"]![0]!["cutoffUtc"] = "2026-11-23T16:30:00";
        Assert.Contains("explicit UTC", fixture.RegisterError(noOffset, "undated"));
        var actual = fixture.NewRequest("Development");
        var saved = fixture.Register(actual, "frozen");
        File.AppendAllText(fixture.RawPath("H4"), "changed");
        Assert.Contains("SHA256", fixture.RegisterError(actual, "frozen"));
        fixture.Replay(saved, "changed", Cutoff, expectSuccess: false).Dispose();
    }

    [Fact]
    public void ClosedPrefixReadinessIsInvariantToAppendingOrChangingFutureCandles()
    {
        using var fixture = new Fixture();
        var baseline = fixture.NewRequest("Development");
        using var original = Fixture.Report(fixture.Register(baseline, "base"));
        foreach (var closePrice in new[] { 100, 101 })
        {
            var future = fixture.NewRequest("Development");
            future["sources"]!.AsArray().Add(fixture.Source("M1", 1, 1, Cutoff, closePrice));
            using var result = Fixture.Report(fixture.Register(future, "future-" + closePrice));
            Assert.True(JsonElement.DeepEquals(original.RootElement.GetProperty("sessions"), result.RootElement.GetProperty("sessions")));
        }
    }

    private static JsonElement H4Of(JsonDocument report) => report.RootElement.GetProperty("sessions")[0]
        .GetProperty("frames")[0];

    private sealed class Fixture : IDisposable
    {
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("moneyway-readiness-");
        private readonly List<JsonObject> sources = [];
        private int index;
        public (string path, string sha256) Evidence { get; }

        public string Root => directory.FullName;

        public Fixture(bool h4Gap = false, bool structuredH4 = false)
        {
            var proof = Path.Combine(directory.FullName, "evidence.txt");
            File.WriteAllText(proof, "Synthetic fixture mapping and acquisition evidence.");
            Evidence = (proof, Hash(proof));
            sources.Add(Source("H4", 240, 10, Prep.AddHours(-40), skip: h4Gap ? 4 : -1,
                prices: structuredH4 ? [18, 26, 17, 27, 19, 30, 20, 32, 22, 33] : null));
            sources.Add(Source("H1", 60, 18, Prep.AddHours(-15)));
            sources.Add(Source("M5", 5, 114, Prep.AddHours(-6)));
            sources.Add(Source("M1", 1, 570, Prep.AddHours(-6)));
        }

        public JsonObject NewRequest(string exposure) => JsonSerializer.SerializeToNode(new
        {
            datasetId = "synthetic-readiness",
            providerId = "oanda-global-markets-mt5-demo",
            symbol = "US100",
            registeredAtUtc = Import,
            provenance = "fixture",
            sources,
            localAcquisition = exposure == "Prospective" ? new { acquiredAtUtc = Cutoff, evidence = new { Evidence.path, Evidence.sha256 } } : null,
            sessions = new[] { new { operatingDate = "2026-11-23", cutoffUtc = Cutoff, exposure,
                requestedStartsUtc = new Dictionary<string, DateTimeOffset>
                    { ["H4"] = Prep.AddHours(-40), ["H1"] = Prep.AddHours(-15), ["M5"] = Prep.AddHours(-6), ["M1"] = Prep.AddHours(-6) } } }
        })!.AsObject();

        public JsonObject Source(string tf, int minutes, int count, DateTimeOffset start, int price = 100, int skip = -1,
            IReadOnlyList<int>? prices = null)
        {
            var folder = Directory.CreateDirectory(Path.Combine(directory.FullName, "source-" + index++)).FullName;
            var raw = Path.Combine(folder, "original.tsv");
            var canonical = Path.Combine(folder, "normalized.csv");
            var mapPath = Path.Combine(folder, "timestamp-map.json");
            var observations = Enumerable.Range(0, count).Where(i => i != skip).Select(i => start.AddMinutes(i * minutes)).ToArray();
            int Price(DateTimeOffset open) => prices?[(int)(open - start).TotalMinutes / minutes] ?? price;
            File.WriteAllLines(raw, new[] { "<DATE>\t<TIME>\t<OPEN>\t<HIGH>\t<LOW>\t<CLOSE>\t<TICKVOL>" }.Concat(observations.Select(o =>
                FormattableString.Invariant($"{o.AddHours(3):yyyy.MM.dd}\t{o.AddHours(3):HH:mm:ss}\t{Price(o)}\t{Price(o) + 1}\t{Price(o) - 1}\t{Price(o)}\t1"))));
            var period = tf.StartsWith('H') ? "Hour" : "Minute";
            File.WriteAllLines(canonical, new[] { "provider_id,symbol,timeframe_amount,timeframe_unit,open_time_utc,close_time_utc,open,high,low,close,volume" }
                .Concat(observations.Select(o => FormattableString.Invariant($"oanda-global-markets-mt5-demo,US100,{tf[1..]},{period},{o:O},{o.AddMinutes(minutes):O},{Price(o)},{Price(o) + 1},{Price(o) - 1},{Price(o)},1"))));
            Write(mapPath, new
            {
                schemaVersion = 1,
                providerId = "oanda-global-markets-mt5-demo",
                symbol = "US100",
                timeframe = tf,
                sourceSha256 = Hash(raw),
                mappingStatus = "DocumentaryAudited",
                evidenceSha256 = Evidence.sha256,
                rows = observations.Select(o => new
                {
                    nativeOpenTime = o.AddHours(3).ToString("yyyy.MM.dd HH:mm:ss", CultureInfo.InvariantCulture),
                    openUtc = o
                })
            });
            var manifestPath = Path.Combine(folder, "manifest.json");
            File.Copy(Evidence.path, Path.Combine(folder, "mapping-evidence"));
            Write(manifestPath, new
            {
                schemaVersion = 1,
                sourceKind = $"OriginalMt5{tf}Documentary",
                originalTimeframe = tf,
                derived = false,
                providerId = "oanda-global-markets-mt5-demo",
                symbol = "US100",
                authenticatedHistoricalAvailability = false,
                importedAtUtc = Import,
                sourceFile = "original.tsv",
                sourceSha256 = Hash(raw),
                normalizedFile = "normalized.csv",
                normalizedSha256 = Hash(canonical),
                mappingFile = "timestamp-map.json",
                mappingSha256 = Hash(mapPath),
                mappingEvidenceFile = "mapping-evidence",
                mappingEvidenceSha256 = Evidence.sha256
            });
            return JsonSerializer.SerializeToNode(new { format = "OriginalImport", manifestPath, manifestSha256 = Hash(manifestPath) })!.AsObject();
        }

        public string RawPath(string timeframe) => Path.Combine(Path.GetDirectoryName(sources.Single(s =>
            File.ReadAllText(s["manifestPath"]!.GetValue<string>()).Contains($"OriginalMt5{timeframe}Documentary", StringComparison.Ordinal))
            ["manifestPath"]!.GetValue<string>())!, "original.tsv");
        public byte[] SourceBytes(string timeframe) => File.ReadAllBytes(RawPath(timeframe));
        public string Register(JsonObject request, string name) => RegisterResult(request, name, 0);
        public string RegisterError(JsonObject request, string name) => RegisterResult(request, name, 2);
        private string RegisterResult(JsonObject request, string name, int expected)
        {
            var path = Path.Combine(directory.FullName, name + ".json");
            var output = Path.Combine(directory.FullName, name);
            File.WriteAllText(path, request.ToJsonString());
            using var error = new StringWriter();
            var code = new NasdaqEvidenceReadinessCommand().Execute(
                ["nasdaq-evidence-readiness", "--request", path, "--output", output], TextWriter.Null, error);
            Assert.True(code == expected, error.ToString());
            return code == 0 ? output : error.ToString();
        }
        public JsonDocument Replay(string registration, string name, DateTimeOffset cutoff, bool expectSuccess = true)
        {
            var output = Path.Combine(directory.FullName, name);
            using var error = new StringWriter();
            var code = new NasdaqSessionLiquidityResearchCommand().Execute(
                ["nasdaq-session-liquidity", "--input", Path.Combine(registration, "registration.json"), "--output", output,
                    "--compare-end-to-end", "--cutoff-utc", cutoff.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)],
                TextWriter.Null, error);
            Assert.True(code == (expectSuccess ? 0 : 2), error.ToString());
            if (!expectSuccess) Assert.False(Directory.Exists(output));
            return expectSuccess ? JsonDocument.Parse(File.ReadAllBytes(Path.Combine(output, "nasdaq-end-to-end-research.json")))
                : JsonDocument.Parse("{}");
        }
        public static JsonDocument Report(string folder) => JsonDocument.Parse(File.ReadAllBytes(Path.Combine(folder, "readiness.json")));
        private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
        private static void Write(string path, object value) => File.WriteAllBytes(path, JsonSerializer.SerializeToUtf8Bytes(value));
        public void Dispose() => directory.Delete(recursive: true);
    }
}
