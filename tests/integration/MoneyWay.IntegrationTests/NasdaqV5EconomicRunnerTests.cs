using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private static string V5Metadata(string relative) =>
        File.ReadAllText(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../..", relative)));

    [Fact]
    public void V5EconomicAuthorizationRejectsBeforeAnyMetadataOrContent()
    {
        var valid = NasdaqV5EconomicRunner.Development;
        var attempts = 0;
        foreach (var request in Enum.GetValues<NasdaqEvidenceExposure>()
                     .Where(e => e != NasdaqEvidenceExposure.Development).Select(e => valid with { Exposure = e })
                     .Concat([valid with { Population = "H-RETRO-04" }, valid with { PopulationSha256 = new string('0', 64) },
                         valid with { Engine = "V6" }, valid with { FreezeSha256 = "changed" },
                         valid with { ProtocolSha256 = "changed" }, valid with { SpecificRelease = false },
                         valid with { ReadAllowed = false }]))
            Assert.Throws<UnauthorizedAccessException>(() => NasdaqV5EconomicRunner.Run(request, _ =>
            {
                attempts++;
                return "";
            }));
        Assert.Equal(0, attempts);
    }

    [Theory]
    [InlineData("-freeze.json")]
    [InlineData("-configuration.json")]
    [InlineData("-economics-v1-protocol.md")]
    [InlineData("-inventory.json")]
    [InlineData("NasdaqIntegratedV5.cs")]
    [InlineData("NasdaqIntegratedV4.cs")]
    public void V5EconomicChangedSealedInputRejected(string suffix)
    {
        var error = Assert.Throws<InvalidDataException>(() => NasdaqV5EconomicRunner.Run(NasdaqV5EconomicRunner.Development,
            path => V5Metadata(path) + (path.EndsWith(suffix, StringComparison.Ordinal) ? "!" : "")));
        Assert.Contains(suffix, error.Message);
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void V5EconomicDevelopment()
    {
        var expected = Days(V5Name, "dd9f3acad5060aa3bb4de15481de8fa143db01df6bde56e20c279af62abbc595");
        var metrics = JsonSerializer.Deserialize<JsonElement>(Read(Document(V5Name + "-metrics.json"),
            "b9f1c1e400754330ab81703dd1cc1b664ca52eca4c809360172fd8d07ad09a3d"));
        var seen = new HashSet<(DateOnly, string)>();
        var bytes = NasdaqV5EconomicRunner.Run(NasdaqV5EconomicRunner.Development, V5Metadata, (day, label, arm) =>
        {
            Assert.True(seen.Add((day, label)));
            var original = expected[day].GetProperty("windows").EnumerateArray()
                .SelectMany(w => w.GetProperty("series").EnumerateArray())
                .Single(r => r.GetProperty("label").GetString() == label);
            MatchV5(original.GetProperty("arm"), arm, $"{day}/{label}");
            if (seen.Count % 420 == 0) output.WriteLine($"Matched {seen.Count} frozen results.");
        });
        Assert.Equal(2100, seen.Count);
        var report = JsonSerializer.Deserialize<JsonElement>(bytes);
        var arms = report.GetProperty("arms").EnumerateArray().ToArray();
        Assert.Equal(28, arms.Length);
        foreach (var arm in arms)
        {
            var id = arm.GetProperty("id").GetString()!;
            var summary = metrics.GetProperty("summaries").EnumerateArray().Select(s => s.GetProperty("summary")).Single(s =>
            {
                string Prop(string name) => s.GetProperty(name).GetString()!;
                return id.Contains("/" + Prop("window") + "/") && id.Contains("/Session-" + Prop("objective")) &&
                    (Prop("timing") == "V4" ? id.StartsWith(NasdaqIntegratedV4.Id, StringComparison.Ordinal) :
                    id.EndsWith($"/SC-{Prop("sc")}/{Prop("timing")}/SL-A/TP-{Prop("policy")}", StringComparison.Ordinal));
            });
            var economics = summary.GetProperty("economics");
            var m = arm.GetProperty("metrics");
            var gross = m.GetProperty("gross");
            Assert.Equal(75, m.GetProperty("scheduledSessions").GetInt32());
            Assert.Equal(152, arm.GetProperty("candidates").GetInt32());
            Assert.Equal(JsonValueKind.Null, m.GetProperty("net").ValueKind);
            foreach (var (key, value) in new[] { ("trades", arm.GetProperty("positions")), ("wins", arm.GetProperty("winners")),
                         ("losses", arm.GetProperty("losers")), ("resolved", m.GetProperty("resolved")),
                         ("grossR", gross.GetProperty("totalR")), ("meanR", gross.GetProperty("outcomeExpectancyR")),
                         ("profitFactor", gross.GetProperty("profitFactor")), ("maxDrawdownR", gross.GetProperty("maximumDrawdownR")) })
                Assert.True(JsonElement.DeepEquals(economics.GetProperty(key), value), $"{id}/{key}");
            foreach (var row in arm.GetProperty("ledger").EnumerateArray())
            {
                var day = expected[row.GetProperty("day").Deserialize<DateOnly>()];
                Assert.Equal(day.GetProperty("packetSha256").GetString(), row.GetProperty("packet").GetString());
                Assert.Equal(day.GetProperty("horizon").GetDateTimeOffset(), row.GetProperty("horizon").GetDateTimeOffset());
            }
        }
        var pairs = report.GetProperty("contrasts");
        Assert.Equal(9, pairs.GetArrayLength());
        Assert.Equal(8, pairs[2].GetProperty("sameEntryResolved").GetInt32());
        Assert.Equal(74, pairs[2].GetProperty("observable").GetInt32());
        Assert.Equal(4.161058m, decimal.Round(pairs[2].GetProperty("sameEntryDifferenceR").GetDecimal(), 6));
        foreach (var flag in new[] { "independentEvaluationAuthorized", "independentEvaluationExecuted",
                     "independentProfitabilityEstablished", "canonicalAdmissionPermitted", "operationalSignal",
                     "brokerExecution", "deploymentAuthorized" }) Assert.False(report.GetProperty(flag).GetBoolean());

        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        output.WriteLine(hash);
        var path = Document("nasdaq-integrated-v5-independent-economics-v1-development.json");
        if (Environment.GetEnvironmentVariable("MONEYWAY_V5_ECONOMIC_EXPORT") == "1")
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(bytes);
        }
        else Assert.Equal(Read(path, hash), Encoding.UTF8.GetString(bytes));
    }
}
