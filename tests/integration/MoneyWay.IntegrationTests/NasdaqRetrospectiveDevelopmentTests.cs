using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqRetrospectiveDevelopmentTests
{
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

        public (int Status, string Output, string Error) Invoke(JsonObject packet, string name, string? overrideDigest = null)
        {
            var input = Path.Combine(root, "packet.json");
            File.WriteAllText(input, packet.ToJsonString());
            var digest = overrideDigest ?? Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(input)));
            using var output = new StringWriter();
            using var error = new StringWriter();
            var status = new NasdaqRetrospectiveDevelopmentCommand().Execute(["nasdaq-retrospective-development",
                "--packet", input, "--sha256", digest, "--output", Path.Combine(root, name)], output, error);
            return (status, output.ToString().Trim(), error.ToString());
        }

        public JsonDocument Run(JsonObject packet, string name)
        {
            var result = Invoke(packet, name);
            Assert.True(result.Status == 0, result.Error);
            return JsonDocument.Parse(File.ReadAllBytes(result.Output));
        }

        public void Dispose() => Directory.Delete(root, recursive: true);
    }
}
