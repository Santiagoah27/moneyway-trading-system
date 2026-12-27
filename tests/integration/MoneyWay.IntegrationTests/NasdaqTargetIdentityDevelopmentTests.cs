using System.Security.Cryptography;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;
using Runner = MoneyWay.Worker.NasdaqTargetIdentityCommand;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{

    [Theory]
    [InlineData("Validation")]
    [InlineData("HeldOut")]
    [InlineData("Development")]
    [InlineData("Independent")]
    public void TargetIdentityCannotBeRedirected(string population)
    {
        using var error = new StringWriter();
        Assert.Equal(2, Runner.Execute(["nasdaq-target-identity", population], TextWriter.Null, error));
        Assert.Contains("overrides", error.ToString());
    }

    [Fact]
    public void TargetIdentityBindsAllDestinationsAndRejectsLegacyAuthority()
    {
        using var fixture = RSA.Create(2048);
        var trust = new ControlledOwnerTrust(fixture.ExportSubjectPublicKeyInfo(), "test-sid");
        var destinations = new[] { "2022", "2023", "2024", "jan-sep-2025", "oct-dec-2025", "summary" }
            .ToDictionary(k => k, Runner.Destination);
        var record = new ControlledOwnerApproval("moneyway.controlled-retrospective-owner-approval.v1",
            Runner.Scope, ControlledExecutable.Current(), trust.OperatorSid, destinations);
        void Check(ControlledOwnerApproval value, bool tamper = false)
        {
            var data = JsonSerializer.SerializeToUtf8Bytes(value, Json);
            var signature = fixture.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            if (tamper) signature[0] ^= 1;
            Assert.Equal(NasdaqEvidenceSources.Hash(data), Runner.Authorize(trust, data, signature).RecordSha256);
        }
        Check(record);
        Assert.Throws<ArgumentException>(() => Check(record with { ManifestSha256 = NasdaqEntryRiskCommand.Scope }));
        Assert.Throws<ArgumentException>(() => Check(record, true));
        Assert.Throws<ArgumentException>(() => Check(record with { ManifestSha256 = NasdaqV5EconomicRunner.ProtocolSha256 }));
        Assert.Throws<ArgumentException>(() => Check(record with { OperatorSid = "other" }));
        Assert.Throws<ArgumentException>(() => Check(record with { Executable = record.Executable with { WorkerSha256 = "" } }));
        foreach (var id in destinations.Keys)
            Assert.Throws<ArgumentException>(() => Check(record with { Destinations = new(destinations) { [id] = "other" } }));
    }

    [Fact]
    public void TargetIdentityScopeIsImmutable()
    {
        var scope = Read(Document("nasdaq-target-identity-persistence-v1/manifest.json"), Runner.Scope);
        var plan = JsonSerializer.Deserialize<JsonElement>(scope);
        var pins = plan.GetProperty("sessions").Deserialize<Runner.Pin[]>(Json)!;
        Assert.Equal(583, pins.Length);
        Assert.Equal(pins.Select(p => p.Day).Distinct().Order(), pins.Select(p => p.Day));
        Assert.All(pins, p => Assert.False(NasdaqRetrospectiveScope.IsProtected(p.Day)));
        Read(Document("nasdaq-target-identity-persistence-v1/protocol.md"), plan.GetProperty("protocol").GetString()!);
        Read(Document("nasdaq-historical-clock-resolution-v1/membership.tsv"), plan.GetProperty("membership").GetString()!);
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void TargetIdentityDevelopment()
    {
        var results = new List<Runner.Session>();
        var oldRuns = new List<NasdaqEntryRiskCommand.Session>();
        var openings = 0;
        foreach (var (scope, data) in Population())
        {
            var frames = data.Frames.ToDictionary(f => f.Timeframe,
                f => NasdaqRetrospectiveDevelopmentCommand.Project(f, 3, scope));
            var packet = scope.PacketSha256 ?? "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b";
            foreach (var day in scope.Sessions)
            {
                var market = NasdaqExposedBenchmarkCommand.MarketFor(scope.DatasetId, packet, day, frames);
                var result = Runner.ReplayDay(market, frames["M5"], scope.RawStart.AddHours(-3),
                    "Development", null, null, null, null, out var control);
                oldRuns.Add(control);
                var view = JsonSerializer.SerializeToElement(result, NasdaqControlledRetrospectiveManifest.Json);
                Assert.Equal(2, view.GetProperty("windows").GetArrayLength());
                foreach (var trace in view.GetProperty("windows").EnumerateArray())
                {
                    Assert.False(trace.GetProperty("entryAuthorized").GetBoolean());
                    Assert.False(trace.GetProperty("brokerExecution").GetBoolean());
                    Assert.False(trace.GetProperty("canonicalAdmissionPermitted").GetBoolean());
                    Assert.Equal(JsonValueKind.Null, trace.GetProperty("netR").ValueKind);
                    var clocks = trace.GetProperty("clocks").EnumerateArray().ToArray();
                    Assert.Equal(new[] { "Off", "P0T0", "P1T0", "P1T1" },
                        clocks.Select(c => c.GetProperty("policy").GetString()));
                    foreach (var clock in clocks)
                    {
                        var slot = clock.GetProperty("b");
                        var trade = slot.GetProperty("outcome");
                        if (trade.ValueKind == JsonValueKind.Null ||
                            trade.GetProperty("entryUtc").ValueKind == JsonValueKind.Null) continue;
                        openings++;
                        var reserved = slot.GetProperty("reserved").GetDateTimeOffset();
                        Assert.Equal(reserved.AddMinutes(1), trade.GetProperty("entryUtc").GetDateTimeOffset());
                        var signals = clock.GetProperty("decisions").EnumerateArray().ToArray();
                        foreach (var key in slot.GetProperty("keys").EnumerateArray())
                        {
                            var source = signals.Single(s => s.GetProperty("source").GetProperty("key").GetString() ==
                                key.GetString()).GetProperty("source");
                            Assert.Equal(reserved, source.GetProperty("signal").GetDateTimeOffset());
                            Assert.Equal(trade.GetProperty("stop").GetDecimal(), source.GetProperty("stop").GetDecimal());
                            if (clock.GetProperty("policy").GetString() == "Off")
                                Assert.False(source.GetProperty("persistent").GetBoolean());
                        }
                        var exits = clock.GetProperty("management");
                        if (exits.ValueKind == JsonValueKind.Null) continue;
                        foreach (var exit in exits.EnumerateArray())
                            Assert.Equal(1, exit.GetProperty("legs").EnumerateArray()
                                .Sum(l => l.GetProperty("volume").GetDecimal()));
                    }
                }
                results.Add(result);
            }
        }
        Assert.Equal(75, results.Select(x => x.Day).Distinct().Count());
        Assert.True(openings > 0);
        Assert.Equal("2fe346c8fa0ca5a8ff24b23819a5aba687ffeb00f73871400f172dcaf6b2a15e",
            NasdaqExposedBenchmarkCommand.Digest(oldRuns.OrderBy(x => x.Day).ToArray()));
        if (Environment.GetEnvironmentVariable("MONEYWAY_IJ_DEV_EXPORT") is ("1" or "2") and var pass)
        {
            var path = Path.Combine(Runner.Base, $"development-{pass}.json");
            NasdaqSessionLiquidityResearchCommand.Guard(path);
            var bytes = JsonSerializer.SerializeToUtf8Bytes(results.OrderBy(x => x.Day), NasdaqControlledRetrospectiveManifest.Json);
            if (File.Exists(path)) Assert.True(bytes.AsSpan().SequenceEqual(File.ReadAllBytes(path)));
            else
            {
                using var stream = File.Open(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                stream.Write(bytes);
            }
        }
    }
}
