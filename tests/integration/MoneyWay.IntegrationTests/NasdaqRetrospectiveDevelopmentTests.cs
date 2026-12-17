using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqRetrospectiveDevelopmentTests
{
    [Fact]
    public void ConsolidatedManifestBindsTheIndependentComponentMatrixAndAbstainsOnArbitration()
    {
        var variants = NasdaqConsolidatedResearch.Variants;
        Assert.Equal(16, variants.Select(row => row.Id).Distinct().Count());
        Assert.Equal(8, variants.Count(row => row.RequireFvg));
        Assert.Equal(8, variants.Count(row => row.NextOpen));
        Assert.All(variants.Where(row => row.StructuralTarget), row => Assert.True(row.ActiveStop));
        Assert.All(variants.Where(row => row.Untouched), row => Assert.True(row.StructuralTarget));
        var manifest = JsonSerializer.Serialize(NasdaqConsolidatedResearch.Manifest());
        Assert.Equal(manifest, JsonSerializer.Serialize(NasdaqConsolidatedResearch.Manifest()));
        Assert.Contains("Abstain_UnresolvedScenarioArbitration", manifest);
    }

    [Theory]
    [InlineData("--conditional-h1-decision")]
    [InlineData("--simulate-conditional-h1-trades")]
    [InlineData("--simulate-conditional-h1-trades-v2")]
    public void ConditionalH1RejectsOtherPacketsBeforeReadingSources(string option)
    {
        using var error = new StringWriter();
        var status = new NasdaqRetrospectiveDevelopmentCommand().Execute(
            ["nasdaq-retrospective-development", "--packet", "nonexistent-protected-fixture.json",
             "--sha256", new string('a', 64), "--output", "unused", option],
            TextWriter.Null, error);
        Assert.Equal(2, status);
        Assert.Contains("frozen October Development packet", error.ToString());
    }

    [Theory]
    [InlineData("--simulate-conditional-h1-trades")]
    [InlineData("--simulate-conditional-h1-trades-v2")]
    public void ConditionalH1SimulationRejectsOutputInsideTheSealedPacketDirectory(string option)
    {
        var sealedDirectory = Path.Combine(Path.GetTempPath(), "sealed-packet-fixture");
        using var error = new StringWriter();
        var status = new NasdaqRetrospectiveDevelopmentCommand().Execute(
            ["nasdaq-retrospective-development", "--packet", Path.Combine(sealedDirectory, "packet.json"),
             "--sha256", NasdaqConditionalH1Decision.OctoberPacket, "--output", Path.Combine(sealedDirectory, "simulation"),
             option], TextWriter.Null, error);
        Assert.Equal(2, status);
        Assert.Contains("outside the sealed packet directory", error.ToString());
    }

    [Theory]
    [InlineData("--consolidated-research")]
    [InlineData("--compare-observable-liquidity-crossings")]
    [InlineData("--compare-causal-liquidity-m5")]
    public void PinnedDevelopmentCommandsRejectAnUnapprovedDigestBeforeReadingTheInput(string option)
    {
        using var error = new StringWriter();
        var status = new NasdaqRetrospectiveDevelopmentCommand().Execute(
            ["nasdaq-retrospective-development", "--packet", "nonexistent-protected-fixture.json",
             "--sha256", new string('a', 64), "--output", "unused", option],
            TextWriter.Null, error);
        Assert.Equal(2, status);
        Assert.Contains("three pinned Development packets", error.ToString());
    }

    [Theory]
    [InlineData(-1, "CrossingBeforeConfirmation")]
    [InlineData(2, "SameM5CrossingBeforeConfirmation")]
    [InlineData(4, "UnresolvedOrder")]
    [InlineData(5, "UnresolvedOrder")]
    [InlineData(6, "ConfirmationBeforeCrossing")]
    public void CausalLiquidityStudyDoesNotInferOrderingAtSharedBounds(int minute, string expected)
    {
        var open = new DateTimeOffset(2026, 7, 3, 13, 30, 0, TimeSpan.Zero);
        MoneyWay.Domain.MarketData.Candle CandleAt(int start, int duration) => new(
            new("demo"), new("US100"), new(duration, MoneyWay.Domain.MarketData.TimeframeUnit.Minute),
            open.AddMinutes(start), open.AddMinutes(start + duration), 100, 101, 99, 100, null);
        Assert.Equal(expected, NasdaqCausalLiquidityM5Study.CompareCrossing(true, CandleAt(minute, 1), CandleAt(0, 5), false));
    }

    [Fact]
    public void ReplaysIndependentOffsetsAndKeepsClosedPrefixInvariant()
    {
        using var work = new Scratch();
        var packet = Packet();
        packet["frames"]![1]!["bars"]!.AsArray().Add(Row(At(18), 120));
        packet["frames"]![1]!["bars"]!.AsArray().Add(Row(At(19), 121));
        using var baseline = work.Run(packet, "baseline");
        using var repeated = work.Run(packet, "baseline");
        Assert.Equal(baseline.RootElement.GetRawText(), repeated.RootElement.GetRawText());
        var report = baseline.RootElement;
        Assert.False(report.GetProperty("canonicalAdmissionPermitted").GetBoolean());
        Assert.False(report.GetProperty("operationalSignal").GetBoolean());
        Assert.False(report.GetProperty("authenticatedTemporalAvailability").GetBoolean());
        var hypotheses = report.GetProperty("hypotheses");
        Assert.Equal(new[] { 0, 3, 2 }, hypotheses.EnumerateArray().Select(h => h.GetProperty("assumedOffsetHours").GetInt32()));
        foreach (var hypothesis in hypotheses.EnumerateArray())
        {
            var offset = hypothesis.GetProperty("assumedOffsetHours").GetInt32();
            var result = hypothesis.GetProperty("cuts")[0].GetProperty("result");
            var sources = result.GetProperty("replayCutoff").GetProperty("sources");
            var h1 = sources.EnumerateArray().Single(frame => frame.GetProperty("timeframe").GetString() == "1h");
            Assert.Equal(offset == 3 ? At(16) : At(13 - offset), h1.GetProperty("lastNominalCloseUtc").GetDateTimeOffset());
            Assert.Contains("Asia:IncompleteCoverage", result.GetProperty("unavailableLiquidityReferences")
                .EnumerateArray().Select(item => item.GetString()));
            var profiles = result.GetProperty("arms").EnumerateArray().Skip(1).ToArray();
            Assert.Equal(3, profiles.Length);
            Assert.All(profiles, arm =>
            {
                Assert.Equal("H4PreparationSourceUnavailable", arm.GetProperty("h4").GetProperty("status").GetString());
                Assert.Equal(0, arm.GetProperty("references").GetInt32());
            });
        }

        foreach (var frame in packet["frames"]!.AsArray())
            frame!["bars"]!.AsArray().Add(Row(At(12).AddDays(1), 900));
        using var extended = work.Run(packet, "extended");
        Assert.Equal(hypotheses.GetRawText(), extended.RootElement.GetProperty("hypotheses").GetRawText());
    }

    [Theory]
    [InlineData("exposure", "Validation")]
    [InlineData("exposure", "HeldOut")]
    [InlineData("clockRepresentation", "AlreadyMappedUtc")]
    [InlineData("server", "Other")]
    public void RejectsIneligiblePackets(string property, string value)
    {
        using var work = new Scratch();
        var packet = Packet();
        packet[property] = value;
        Assert.Equal(2, work.Invoke(packet, "rejected").Status);
    }

    [Fact]
    public void RejectsProtectedDatesAndWrongHash()
    {
        using var work = new Scratch();
        var packet = Packet();
        Assert.Equal(2, work.Invoke(packet, "wrong-hash", new string('0', 64)).Status);
        packet["sessions"] = new JsonArray("2026-11-23", "2026-11-24");
        Assert.Equal(2, work.Invoke(packet, "reserved").Status);
    }

    [Fact]
    public void ReviewedScopesBindExactDatesPacketAndProtectedWarmup()
    {
        var registry = NasdaqRetrospectiveAuthorization.Load();
        Assert.Equal(new[] { 0, 3, 2 }, registry.ClockOffsetsHours);
        foreach (var scope in registry.Datasets)
        {
            Assert.Equal(scope, registry.Resolve(scope.PacketSha256!, scope.Sessions));
            Assert.Throws<ArgumentException>(() => registry.Resolve(scope.PacketSha256!, scope.Sessions.Skip(1).ToArray()));
            Assert.Throws<ArgumentException>(() => registry.Resolve(new string('c', 64), scope.Sessions));
            Assert.Throws<ArgumentException>(() => (scope with { Sources = null }).Validate(registry.ClockOffsetsHours, false));
        }
        var july = registry.Datasets.Single(scope => scope.DatasetId == "development-2026-07");
        Assert.Throws<ArgumentException>(() => (july with { RawStart = july.RawStart.AddHours(-1) })
            .Validate(registry.ClockOffsetsHours, false));
        Assert.Throws<ArgumentException>(() => (july with { Sessions = [new DateOnly(2026, 6, 30)] })
            .Validate(registry.ClockOffsetsHours, false));
        Assert.Throws<ArgumentException>(() => (july with { RawStart = july.RawStart.AddDays(2) })
            .Validate(registry.ClockOffsetsHours, false));
    }

    [Fact]
    public void RecomputingAnUnreviewedJulyPacketDigestCannotAuthorizeReplay()
    {
        using var work = new Scratch();
        var packet = Packet();
        packet["sessions"] = new JsonArray("2026-07-03");
        var result = work.Invoke(packet, "unregistered");
        Assert.Equal(2, result.Status);
        Assert.Contains("packet digest was not approved", result.Error);
    }

    [Fact]
    public void SimulationKeepsEachClockAndH4ArmSeparateAndFailsClosedOnProtectedData()
    {
        using var work = new Scratch();
        var packet = Packet();
        const string mode = "--simulate-trade-outcomes";
        using var result = work.Run(packet, "simulation", mode: mode);
        var report = result.RootElement;
        Assert.Equal("moneyway.nasdaq-research-trade-simulation.v1", report.GetProperty("schema").GetString());
        Assert.False(report.GetProperty("canonicalAdmissionPermitted").GetBoolean());
        Assert.False(report.GetProperty("operationalSignal").GetBoolean());
        var clocks = report.GetProperty("hypotheses");
        Assert.Equal(new[] { 0, 3, 2 }, clocks.EnumerateArray().Select(item => item.GetProperty("assumedOffsetHours").GetInt32()));
        foreach (var clock in clocks.EnumerateArray())
        {
            var arms = clock.GetProperty("arms").EnumerateArray().ToArray();
            Assert.Equal(7, arms.Length);
            Assert.Single(arms, arm => arm.GetProperty("arm").GetString() == "CompleteH1Inventory");
            Assert.All(arms, arm =>
            {
                Assert.Equal(0, arm.GetProperty("completeReferenceSetups").GetInt32());
                Assert.Equal(6, arm.GetProperty("lanes").GetArrayLength());
            });
        }
        const string diagnosticMode = "--diagnose-trade-outcomes";
        using var diagnostic = work.Run(packet, "diagnostics", mode: diagnosticMode);
        Assert.Equal("moneyway.nasdaq-research-trade-diagnostics.v1", diagnostic.RootElement.GetProperty("schema").GetString());
        var diagnosed = diagnostic.RootElement.GetProperty("hypotheses");
        foreach (var (simulated, explained) in clocks.EnumerateArray().Zip(diagnosed.EnumerateArray()))
        {
            Assert.True(JsonElement.DeepEquals(simulated.GetProperty("arms"), explained.GetProperty("arms")));
            Assert.Equal(7, explained.GetProperty("distributions").GetArrayLength());
        }
        packet["exposure"] = "HeldOut";
        Assert.Equal(2, work.Invoke(packet, "protected", mode: mode).Status);
        Assert.Equal(2, work.Invoke(packet, "protected-diagnostics", mode: diagnosticMode).Status);
    }

    [Fact]
    public void FakeoutComparisonPreservesFrozenScenarioAndRejectsProtectedData()
    {
        using var work = new Scratch();
        var packet = Packet();
        using var baseline = work.Run(packet, "scenario", mode: "--compare-h4-scenarios");
        const string mode = "--compare-h4-fakeout";
        using var result = work.Run(packet, "fakeout", mode: mode);
        var report = result.RootElement;
        Assert.Equal("moneyway.nasdaq-h4-fakeout-comparison.v1", report.GetProperty("schema").GetString());
        Assert.False(report.GetProperty("canonicalAdmissionPermitted").GetBoolean());
        Assert.False(report.GetProperty("operationalSignal").GetBoolean());
        foreach (var (oldClock, newClock) in baseline.RootElement.GetProperty("hypotheses").EnumerateArray()
                     .Zip(report.GetProperty("hypotheses").EnumerateArray()))
        {
            Assert.Equal(oldClock.GetProperty("id").GetString(), newClock.GetProperty("id").GetString());
            Assert.Equal("Optional", newClock.GetProperty("continuationFvg").GetString());
            var cut = newClock.GetProperty("cuts")[0];
            Assert.True(JsonElement.DeepEquals(oldClock.GetProperty("cuts")[0].GetProperty("profiles"),
                cut.GetProperty("scenarioContextV1")));
            Assert.Equal(3, cut.GetProperty("fakeoutReturnV1").GetArrayLength());
            Assert.All(cut.GetProperty("fakeoutBoundary").EnumerateArray(),
                arm => Assert.Equal(6, arm.GetProperty("lanes").GetArrayLength()));
        }
        packet["exposure"] = "HeldOut";
        Assert.Equal(2, work.Invoke(packet, "protected-fakeout", mode: mode).Status);
    }

    [Fact]
    public void WickfillKeepsAllFrozenArmsAndRejectsProtectedData()
    {
        using var work = new Scratch();
        var packet = Packet();
        using var baseline = work.Run(packet, "fakeout", mode: "--compare-h4-fakeout");
        const string mode = "--compare-h4-wickfill";
        using var result = work.Run(packet, "wickfill", mode: mode);
        var report = result.RootElement;
        Assert.Equal("moneyway.nasdaq-h4-wickfill-comparison.v1", report.GetProperty("schema").GetString());
        Assert.False(report.GetProperty("canonicalAdmissionPermitted").GetBoolean());
        Assert.False(report.GetProperty("operationalSignal").GetBoolean());
        foreach (var (oldClock, newClock) in baseline.RootElement.GetProperty("hypotheses").EnumerateArray()
                     .Zip(report.GetProperty("hypotheses").EnumerateArray()))
        {
            Assert.Equal(oldClock.GetProperty("id").GetString(), newClock.GetProperty("id").GetString());
            Assert.Equal("Optional", newClock.GetProperty("continuationFvg").GetString());
            var cut = newClock.GetProperty("cuts")[0];
            Assert.True(JsonElement.DeepEquals(oldClock.GetProperty("cuts")[0], cut.GetProperty("frozen")));
            Assert.Equal(3, cut.GetProperty("wickfillRenewalV1").GetArrayLength());
            Assert.All(cut.GetProperty("wickfillBoundary").EnumerateArray(),
                arm => Assert.Equal(6, arm.GetProperty("lanes").GetArrayLength()));
        }
        packet["exposure"] = "Validation";
        Assert.Equal(2, work.Invoke(packet, "protected-wickfill", mode: mode).Status);
    }

    [Fact]
    public void LatestClosedPreparationUsesWholeSlotsAndKeepsBaselineAndFutureSuffixInvariant()
    {
        using var work = new Scratch();
        var packet = Packet();
        var first = At(0).AddDays(-1);
        var prices = new[] { 18, 26, 17, 27, 19, 30, 20, 32, 22 };
        var h4 = new JsonArray(prices.Select((price, index) => Row(first.AddHours(4 * index), price)).ToArray<JsonNode>());
        packet["frames"]![0]!["bars"] = h4;
        using var baseline = work.Run(packet, "frozen");
        using var compared = work.Run(packet, "comparison", mode: "--compare-h4-preparation");
        var original = compared.RootElement.GetProperty("hypotheses")[0].GetProperty("cuts")[0];
        var profile = original.GetProperty("profiles")[0];
        Assert.True(JsonElement.DeepEquals(baseline.RootElement.GetProperty("hypotheses")[0].GetProperty("cuts")[0],
            original.GetProperty("baseline")));
        Assert.Equal(At(13), profile.GetProperty("preparationUtc").GetDateTimeOffset());
        Assert.Equal(At(12), profile.GetProperty("latestNominalCloseUtc").GetDateTimeOffset());
        Assert.Equal("ExactPreparationCloseUnavailable", profile.GetProperty("baseline").GetProperty("firstH4Block").GetString());
        Assert.Equal("Buy", profile.GetProperty("latestClosed").GetProperty("direction").GetString());
        Assert.Empty(profile.GetProperty("unclassifiedGaps").EnumerateArray());
        var pivots = profile.GetProperty("latestClosedEvidence").GetProperty("structure").GetProperty("confirmedPivots");
        Assert.NotEmpty(pivots.EnumerateArray());
        Assert.All(pivots.EnumerateArray(), pivot => Assert.True(pivot.GetProperty("confirmedAtUtc").GetDateTimeOffset() <= At(12)));
        var trailing = compared.RootElement.GetProperty("hypotheses")[1].GetProperty("cuts")[0].GetProperty("profiles")[0];
        Assert.Equal("UnclassifiedH4Gap", trailing.GetProperty("latestClosed").GetProperty("firstH4Block").GetString());
        Assert.Equal(At(13), Assert.Single(trailing.GetProperty("unclassifiedGaps").EnumerateArray()).GetProperty("endUtc").GetDateTimeOffset());

        h4.Add(Row(At(12), 200));
        using var afterPreparation = work.Run(packet, "later-preparation", mode: "--compare-h4-preparation");
        Assert.Equal(original.GetRawText(), afterPreparation.RootElement.GetProperty("hypotheses")[0].GetProperty("cuts")[0].GetRawText());

        h4.RemoveAt(0);
        using var missing = work.Run(packet, "missing-leading-slot", mode: "--compare-h4-preparation");
        var missingProfile = missing.RootElement.GetProperty("hypotheses")[0].GetProperty("cuts")[0].GetProperty("profiles")[0];
        Assert.Equal("UnclassifiedH4Gap", missingProfile.GetProperty("latestClosed").GetProperty("firstH4Block").GetString());
        var gap = Assert.Single(missingProfile.GetProperty("unclassifiedGaps").EnumerateArray());
        Assert.Equal(first, gap.GetProperty("startUtc").GetDateTimeOffset());
        Assert.Equal(first.AddHours(4), gap.GetProperty("endUtc").GetDateTimeOffset());
    }

    private static DateTimeOffset At(int hour) => new(2026, 10, 1, hour, 0, 0, TimeSpan.Zero);

    private static JsonObject Row(DateTimeOffset time, int price) => new()
    {
        ["originalTime"] = time.ToUnixTimeSeconds(), ["open"] = price, ["high"] = price + 1,
        ["low"] = price - 1, ["close"] = price, ["tickVolume"] = 1
    };

    private static JsonObject Packet() => new()
    {
        ["schema"] = NasdaqRetrospectiveDevelopmentCommand.SourceSchema,
        ["provider"] = "OANDA Global Markets Limited", ["server"] = "OANDA_Global-Demo-1",
        ["symbol"] = "US100", ["demo"] = true, ["clockRepresentation"] = "UnshiftedCopyRatesRangeIntegers",
        ["exposure"] = "Development", ["sessions"] = new JsonArray("2026-10-01"),
        ["frames"] = new JsonArray(new[] { "H4", "H1", "M5", "M1" }.Select(frame => new JsonObject
        {
            ["timeframe"] = frame, ["originalSha256"] = new string('a', 64), ["metadataSha256"] = new string('b', 64),
            ["bars"] = new JsonArray(Row(At(12), 100))
        }).ToArray<JsonNode>())
    };

    private sealed class Scratch : IDisposable
    {
        private readonly string root = Directory.CreateTempSubdirectory("moneyway-retrospective-test-").FullName;

        public (int Status, string Output, string Error) Invoke(JsonObject packet, string name, string? overrideDigest = null,
            string? mode = null)
        {
            var input = Path.Combine(root, "packet.json");
            File.WriteAllText(input, packet.ToJsonString());
            var digest = overrideDigest ?? Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(input)));
            using var output = new StringWriter();
            using var error = new StringWriter();
            string[] args = ["nasdaq-retrospective-development", "--packet", input, "--sha256", digest, "--output", Path.Combine(root, name)];
            if (mode is not null)
                args = [.. args, mode];
            var status = new NasdaqRetrospectiveDevelopmentCommand().Execute(args, output, error);
            return (status, output.ToString().Trim(), error.ToString());
        }

        public JsonDocument Run(JsonObject packet, string name, string? mode = null)
        {
            var result = Invoke(packet, name, mode: mode);
            Assert.True(result.Status == 0, result.Error);
            return JsonDocument.Parse(File.ReadAllBytes(result.Output));
        }

        public void Dispose() => Directory.Delete(root, recursive: true);
    }
}
