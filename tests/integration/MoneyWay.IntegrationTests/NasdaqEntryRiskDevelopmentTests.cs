using System.Security.Cryptography;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;
using Runner = MoneyWay.Worker.NasdaqEntryRiskCommand;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{

    [Theory]
    [InlineData("Validation")]
    [InlineData("HeldOut")]
    [InlineData("Development")]
    [InlineData("Independent")]
    public void EntryRiskCannotBeRedirected(string population)
    {
        using var error = new StringWriter();
        Assert.Equal(2, Runner.Execute(["nasdaq-entry-risk", population], TextWriter.Null, error));
        Assert.Contains("overrides", error.ToString());
    }

    [Fact]
    public void EntryRiskBindsAllDestinationsAndRejectsLegacyAuthority()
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
        Assert.Throws<ArgumentException>(() => Check(record with { ManifestSha256 = NasdaqProfitProtectionCommand.Scope }));
        Assert.Throws<ArgumentException>(() => Check(record, true));
        Assert.Throws<ArgumentException>(() => Check(record with { ManifestSha256 = NasdaqV5EconomicRunner.ProtocolSha256 }));
        Assert.Throws<ArgumentException>(() => Check(record with { OperatorSid = "other" }));
        Assert.Throws<ArgumentException>(() => Check(record with { Executable = record.Executable with { WorkerSha256 = "" } }));
        foreach (var id in destinations.Keys)
            Assert.Throws<ArgumentException>(() => Check(record with { Destinations = new(destinations) { [id] = "other" } }));
    }

    [Fact]
    public void EntryRiskScopeIsImmutable()
    {
        var scope = Read(Document("nasdaq-entry-risk-invalidation-v1/manifest.json"), Runner.Scope);
        var plan = JsonSerializer.Deserialize<JsonElement>(scope);
        var pins = plan.GetProperty("sessions").Deserialize<Runner.Pin[]>(Json)!;
        Assert.Equal(583, pins.Length);
        Assert.Equal(pins.Select(p => p.Day).Distinct().Order(), pins.Select(p => p.Day));
        Assert.All(pins, p => Assert.False(NasdaqRetrospectiveScope.IsProtected(p.Day)));
        Read(Document("nasdaq-entry-risk-invalidation-v1/protocol.md"), plan.GetProperty("protocol").GetString()!);
        Read(Document("nasdaq-historical-clock-resolution-v1/membership.tsv"), plan.GetProperty("membership").GetString()!);
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void EntryRiskDevelopment()
    {
        var prior = Days(V5Name, "dd9f3acad5060aa3bb4de15481de8fa143db01df6bde56e20c279af62abbc595");
        var results = new List<Runner.Session>();
        var oldRuns = new List<NasdaqProfitProtectionCommand.Session>();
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
                    "Development", null, null, null, out var control);
                oldRuns.Add(control);
                var view = JsonSerializer.SerializeToElement(result, NasdaqControlledRetrospectiveManifest.Json);
                var rows = JsonSerializer.SerializeToElement(control, NasdaqControlledRetrospectiveManifest.Json)
                    .GetProperty("controls").EnumerateArray().ToArray();
                foreach (var row in rows)
                {
                    var source = row.GetProperty("source");
                    var label = row.GetProperty("label").GetString();
                    var window = prior[day].GetProperty("windows").EnumerateArray()
                        .Single(x => x.GetProperty("window").GetString() == source.GetProperty("window").GetString());
                    var old = window.GetProperty("series").EnumerateArray()
                        .Single(x => x.GetProperty("label").GetString() == label).GetProperty("arm");
                    Assert.True(JsonElement.DeepEquals(old.GetProperty("slot"), source.GetProperty("slot")), $"{day}/{label}");
                    Assert.Equal(old.GetProperty("key").GetString(), row.GetProperty("key").GetString());
                }
                foreach (var trace in view.GetProperty("windows").EnumerateArray())
                {
                    var source = rows.Select(x => x.GetProperty("source"))
                        .Last(x => x.GetProperty("window").GetString() == trace.GetProperty("window").GetString());
                    var audit = trace.GetProperty("position");
                    Assert.Equal(source.GetProperty("opened").GetBoolean(), audit.ValueKind == JsonValueKind.Object);
                    if (audit.ValueKind == JsonValueKind.Null) continue;
                    openings++;
                    var slot = source.GetProperty("slot");
                    Assert.True(JsonElement.DeepEquals(slot.GetProperty("keys"), audit.GetProperty("keys")));
                    Assert.Equal(slot.GetProperty("reserved").GetDateTimeOffset(), audit.GetProperty("reservation").GetDateTimeOffset());
                    Assert.Equal(source.GetProperty("priceRisk").GetDecimal(), audit.GetProperty("risk").GetDecimal());
                    Assert.Equal(slot.GetProperty("outcome").GetProperty("stopPivotId").GetString(), audit.GetProperty("stopId").GetString());
                    Assert.False(trace.GetProperty("brokerExecution").GetBoolean());
                    Assert.False(trace.GetProperty("canonicalAdmissionPermitted").GetBoolean());
                    Assert.Equal(JsonValueKind.Null, trace.GetProperty("netR").ValueKind);
                    var exits = trace.GetProperty("exits").EnumerateArray().ToArray();
                    Assert.Equal(exits.Length, exits.Select(x => x.GetProperty("arm").GetString()).Distinct().Count());
                    foreach (var x in exits.Where(x => x.GetProperty("arm").GetString() != "V4"))
                    {
                        Assert.Equal(audit.GetProperty("entry").GetDateTimeOffset(), x.GetProperty("entry").GetDateTimeOffset());
                        Assert.Equal(audit.GetProperty("price").GetDecimal(), x.GetProperty("price").GetDecimal());
                        var risk = x.GetProperty("risk").GetDecimal();
                        Assert.True(risk > 0);
                        Assert.Equal(audit.GetProperty("risk").GetDecimal(), x.GetProperty("volumeRatio").GetDecimal() * risk, 10);
                        if (x.GetProperty("action").ValueKind == JsonValueKind.String)
                        {
                            var action = x.GetProperty("action").GetDateTimeOffset();
                            Assert.Equal(x.GetProperty("lossAt").GetDateTimeOffset().AddMinutes(1), action);
                            Assert.Equal(action.AddMinutes(1), x.GetProperty("through").GetDateTimeOffset());
                        }
                    }
                }
                results.Add(result);
            }
        }
        Assert.Equal(75, results.Select(x => x.Day).Distinct().Count());
        Assert.True(openings > 0);
        Assert.Equal("d64d7fb2a310865c66225f17b9da297a6734d33fb3bc36e1a4827545a844c85d",
            NasdaqExposedBenchmarkCommand.Digest(oldRuns.OrderBy(x => x.Day).ToArray()));
        if (Environment.GetEnvironmentVariable("MONEYWAY_ER_DEV_EXPORT") is ("1" or "2") and var pass)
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
