using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string EconomicName = "nasdaq-integrated-v4-independent-economics-v1";
    private static string EconomicConfiguration() => Read(Document(EconomicName + "-configuration.json"),
        NasdaqV4EconomicRunner.ConfigurationSha256);

    [Theory]
    [InlineData(NasdaqEvidenceExposure.Validation)]
    [InlineData(NasdaqEvidenceExposure.HeldOut)]
    [InlineData(NasdaqEvidenceExposure.Unknown)]
    [InlineData(NasdaqEvidenceExposure.MentorExposed)]
    [InlineData(NasdaqEvidenceExposure.Prospective)]
    public void V4EconomicRejectsBeforeAnyRead(NasdaqEvidenceExposure exposure)
    {
        var calls = 0;
        Assert.Throws<UnauthorizedAccessException>(() => NasdaqV4EconomicRunner.Run(exposure, () =>
        {
            calls++;
            return "";
        }));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void V4EconomicRejectsParameterOrPopulationSubstitution()
    {
        foreach (var token in new[] { "AuditedWindow", "2026-07-03", "NominalPlusThree", "DevelopmentOnly" })
            Assert.Throws<InvalidDataException>(() => NasdaqV4EconomicRunner.Run(NasdaqEvidenceExposure.Development,
                () => EconomicConfiguration().Replace(token, "changed")));
    }

    [Fact]
    public void V4EconomicCalendarExcludesWarmupsPreviousAndProtectedExposure()
    {
        var days = NasdaqV4EconomicRunner.ProposedDates();
        Assert.Equal(1043, days.Length);
        var start = new DateTimeOffset(2021, 12, 27, 0, 0, 0, TimeSpan.Zero);
        var end = new DateTimeOffset(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);
        NasdaqV4EconomicRunner.CheckDisjoint(start, end, days, []);
        Assert.Throws<ArgumentException>(() => NasdaqV4EconomicRunner.CheckDisjoint(start, end, days, [new(2021, 12, 26)]));
        Assert.Throws<ArgumentException>(() => NasdaqV4EconomicRunner.CheckDisjoint(start, end, days, [days[10]]));
        Assert.Throws<ArgumentException>(() => NasdaqV4EconomicRunner.CheckDisjoint(start, end, [days[0], days[0]], []));
        foreach (var day in new DateOnly[] { new(2026, 6, 25), new(2026, 6, 30), new(2026, 7, 14),
                     new(2026, 9, 8), new(2026, 11, 23), new(2026, 11, 24), new(2026, 12, 22) })
        {
            var prep = NasdaqRetrospectiveScope.Preparation(day);
            Assert.Throws<ArgumentException>(() =>
                NasdaqV4EconomicRunner.CheckDisjoint(prep.AddDays(-3), prep.AddDays(1), [day], []));
        }
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void V4EconomicDevelopmentReproducesEachSealedSlot()
    {
        var config = JsonSerializer.Deserialize<JsonElement>(EconomicConfiguration());
        var repo = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Document("x"))!, "../.."));
        foreach (var artifact in config.GetProperty("artifacts").EnumerateObject())
            Read(Path.Combine(repo, artifact.Name), artifact.Value.GetString()!);
        var bytes = NasdaqV4EconomicRunner.Run(NasdaqEvidenceExposure.Development, EconomicConfiguration);
        var result = JsonSerializer.Deserialize<JsonElement>(bytes);
        var baseline = Days(V4Name, "4382b622288a20f8ba59ab307a25898796ed929aaa56953d055b3e6619546eac");
        Assert.Equal(4, result.GetProperty("arms").GetArrayLength());
        Assert.Equal(6, result.GetProperty("pairs").GetArrayLength());
        foreach (var arm in result.GetProperty("arms").EnumerateArray())
        {
            var metrics = arm.GetProperty("metrics");
            var a = metrics.GetProperty("identity").GetProperty("laneId").GetString() == "A";
            var research = metrics.GetProperty("identity").GetProperty("armId").GetString() == "Research";
            Assert.Equal(75, metrics.GetProperty("scheduledSessions").GetInt32());
            Assert.Equal(152, arm.GetProperty("candidates").GetInt32());
            Assert.Equal(147, arm.GetProperty("uniqueCrossings").GetInt32());
            Assert.Equal(a ? 4 : 5, arm.GetProperty("undefinedScPositions").GetInt32());
            Assert.Equal(a ? 1.979031m : 0.979031m, decimal.Round(metrics.GetProperty("gross").GetProperty("totalR").GetDecimal(), 6));
            Assert.Equal(JsonValueKind.Null, metrics.GetProperty("net").ValueKind);
            Assert.Equal("Inconclusive", arm.GetProperty("grossDiagnostic").GetString());
            foreach (var row in arm.GetProperty("ledger").EnumerateArray())
            {
                var control = baseline[row.GetProperty("day").Deserialize<DateOnly>()];
                Assert.Equal(control.GetProperty("horizon").GetDateTimeOffset(), row.GetProperty("horizon").GetDateTimeOffset());
                Assert.Equal(control.GetProperty("hash").GetString(), row.GetProperty("packet").GetString());
                var slot = control.GetProperty(research ? "research" : "audited").GetProperty("runs")[a ? 0 : 1].GetProperty("slot");
                Assert.True(JsonElement.DeepEquals(slot, row.GetProperty("slot")));
            }
        }
        foreach (var flag in new[] { "independentEvaluationAuthorized", "independentEvaluationExecuted",
                     "economicEvidenceSufficient", "netProfitabilitySupported", "strategicEligibilityEstablished",
                     "operationalPromotionAuthorized", "canonicalAdmissionPermitted", "brokerExecutionEnabled", "operationalSignal" })
            Assert.False(result.GetProperty(flag).GetBoolean());
        var digest = Convert.ToHexStringLower(SHA256.HashData(bytes));
        output.WriteLine("Development SHA-256 " + digest);
        var path = Document(EconomicName + "-development.json");
        if (Environment.GetEnvironmentVariable("MONEYWAY_V4_ECONOMIC_EXPORT") == "1")
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(bytes);
        }
        else Assert.Equal(Read(path, digest), Encoding.UTF8.GetString(bytes));
    }
}
