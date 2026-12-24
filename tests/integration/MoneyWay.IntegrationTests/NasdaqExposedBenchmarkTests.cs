using System.Security.Cryptography;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;
using Benchmark = MoneyWay.Worker.NasdaqExposedBenchmark;
using Runner = MoneyWay.Worker.NasdaqExposedBenchmarkCommand;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string BenchmarkName = "nasdaq-integrated-v5-exposed-benchmark-v1";

    [Theory]
    [InlineData("Validation")]
    [InlineData("HeldOut")]
    [InlineData("Development")]
    [InlineData("Independent")]
    public void ExposedBenchmarkCannotBeRedirected(string population)
    {
        using var error = new StringWriter();
        Assert.Equal(2, Runner.Execute(["nasdaq-exposed-v5-benchmark", population], TextWriter.Null, error));
        Assert.Contains("overrides", error.ToString());
    }

    [Fact]
    public void ExposedBenchmarkBindsAllDestinationsAndRejectsLegacyAuthority()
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
        Assert.Throws<ArgumentException>(() => Check(record with { ManifestSha256 = Runner.Screen }));
        Assert.Throws<ArgumentException>(() => Check(record, true));
        Assert.Throws<ArgumentException>(() => Check(record with { ManifestSha256 = NasdaqV5EconomicRunner.ProtocolSha256 }));
        Assert.Throws<ArgumentException>(() => Check(record with { OperatorSid = "other" }));
        Assert.Throws<ArgumentException>(() => Check(record with { Executable = record.Executable with { WorkerSha256 = "" } }));
        foreach (var id in destinations.Keys)
            Assert.Throws<ArgumentException>(() => Check(record with { Destinations = new(destinations) { [id] = "other" } }));
    }

    [Fact]
    public void ExposedBenchmarkFrozenScopeIsNotAnIndependentPopulation()
    {
        var scope = JsonSerializer.Deserialize<JsonElement>(Read(Document(BenchmarkName + "-scope.json"), Runner.Screen));
        var revision = JsonSerializer.Deserialize<JsonElement>(Read(Document(BenchmarkName + "-revision-2.json"), Runner.Scope));
        Assert.Equal(Runner.Screen, revision.GetProperty("originalScopeSha256").GetString());
        Assert.Equal(NasdaqV5EconomicRunner.FreezeSha256, revision.GetProperty("freezeSha256").GetString());
        Read(Document(BenchmarkName + "-protocol.md"), Runner.Protocol);
        Assert.Equal(Runner.Protocol, scope.GetProperty("protocolSha256").GetString());
        Assert.Equal(Benchmark.Classification, scope.GetProperty("classification").GetString());
        Assert.False(scope.GetProperty("independent").GetBoolean());
        Assert.False(scope.GetProperty("futureProposal").GetProperty("qualified").GetBoolean());
        Assert.Equal(NasdaqV5EconomicRunner.ProtocolSha256, scope.GetProperty("independentProtocolSha256").GetString());
        var freeze = JsonSerializer.Deserialize<JsonElement>(Read(Document(V5Name + "-freeze.json"),
            NasdaqV5EconomicRunner.FreezeSha256));
        Runner.VerifyEngines(freeze);
        Assert.Throws<InvalidDataException>(() => Runner.VerifyEngines(JsonSerializer.SerializeToElement(
            new { id = NasdaqIntegratedV5.Id, controls = Array.Empty<string>(), configurations = Array.Empty<object>() })));
        var groups = scope.GetProperty("cohorts").EnumerateArray().ToArray();
        Assert.Equal(1038, groups.Sum(g => g.GetProperty("dates").GetInt32()));
        Assert.Equal(5, scope.GetProperty("prefixOnly").GetArrayLength());
        foreach (var (cut, expected) in new[] { (180, 900), (210, 899) })
        {
            var count = groups.Sum(g => g.GetProperty("screens").EnumerateArray()
                .Single(s => s.GetProperty("offset").GetInt32() == 3 && s.GetProperty("cutoffMinutes").GetInt32() == cut)
                .GetProperty("counts").GetProperty("Covered").GetInt32());
            Assert.Equal(expected, count);
        }
    }

    public sealed class MetadataFactAttribute : FactAttribute
    {
        public MetadataFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("MONEYWAY_EXPOSED_METADATA") != "1")
                Skip = "Requires specific access to the prior execution manifest only.";
        }
    }

    [MetadataFact]
    public void ExposedBenchmarkPriorManifestOnly()
    {
        var scope = JsonSerializer.Deserialize<JsonElement>(Read(Document(BenchmarkName + "-scope.json"), Runner.Screen));
        var manifest = NasdaqEvidenceSources.ReadPinned(
            "C:/MoneyWay/session/nasdaq-controlled-retrospective-stage1-r3-b4f3ef35ad7d/sealed/execution-manifest.json",
            scope.GetProperty("priorManifestSha256").GetString());
        var source = JsonSerializer.Deserialize<ControlledAuthorization>(manifest, NasdaqControlledRetrospectiveManifest.Json)!;
        var selected = Runner.Select(source);
        var dates = selected.SelectMany(c => c.Sessions).Concat(scope.GetProperty("prefixOnly").Deserialize<DateOnly[]>()!);
        Assert.Equal(NasdaqV4EconomicRunner.ProposedDates(), dates.Order());
        Assert.Equal(16, selected.Sum(c => c.Shards.Length));
        foreach (var exposure in new[] { "Validation", "HeldOut" })
            Assert.Throws<ArgumentException>(() => Runner.Select(source with { Exposure = exposure }));
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ExposedBenchmarkStrictCutsAndFirstGap()
    {
        var market = V5Sessions().First(s => s.Market.Day is { Month: 8, Day: 25 }).Market;
        var prep = NasdaqRetrospectiveScope.Preparation(market.Day);
        var start = prep.AddHours(-40);
        CandleSeries Remove(CandleSeries source, int minute) => new(source.ProviderId, source.Symbol, source.Timeframe,
            source.Candles.Where(c => c.CloseTimeUtc != prep.AddMinutes(minute)));
        BenchmarkCut Check(NasdaqV4Market m) => Benchmark.Inspect(m, start, NasdaqV4Window.AuditedWindow);
        Assert.Null(Check(market).Missing);
        Assert.Equal("H4Scope", Benchmark.Inspect(market, start.AddTicks(1), NasdaqV4Window.Research).Missing);
        Assert.Equal("MissingH1", Check(market with { H1 = Remove(market.H1, 0) }).Missing);
        Assert.Equal("MissingM5", Check(market with { M5 = Remove(market.M5, 175) }).Missing);
        Assert.Equal("MissingM1", Check(market with { M1 = Remove(market.M1, 179) }).Missing);
        var gap = market with { M1 = Remove(market.M1, 180) };
        Assert.Null(Check(gap).Missing);
        Assert.Equal(179, Check(gap).MinutesAfterPreparation);
        Assert.Equal(prep.AddMinutes(180), Check(gap).Horizon);
        Assert.Equal("MissingM1", Benchmark.Inspect(gap, start, NasdaqV4Window.Research).Missing);
        Assert.Equal(prep.AddMinutes(214), Check(market with { M1 = Remove(market.M1, 215) }).Horizon);
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ExposedBenchmarkReplaysAndResumesOnlyExactDevelopmentControls()
    {
        var expected = Days(V5Name, "dd9f3acad5060aa3bb4de15481de8fa143db01df6bde56e20c279af62abbc595");
        var market = V5Sessions().First(s => s.Market.Day is { Month: 8, Day: 25 }).Market;
        var day = market.Day;
        var start = NasdaqRetrospectiveScope.Preparation(day).AddHours(-40);
        var sliced = Runner.MarketFor(market.Dataset, market.PacketSha256, day, new()
            { ["M1"] = market.M1, ["M5"] = market.M5, ["H1"] = market.H1, ["H4"] = market.H4 });
        var checkpoint = Runner.Evaluate(sliced, start, "fixture", null);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(checkpoint, NasdaqControlledRetrospectiveManifest.Json);
        var restored = Runner.Decode(bytes, market.Dataset, day, market.PacketSha256, "fixture", null);
        Assert.Equal(checkpoint.Hash, Runner.Evaluate(market, start, "fixture", null).Hash);
        Assert.Throws<InvalidDataException>(() => Runner.Decode(bytes, market.Dataset, day, market.PacketSha256, "fixture", "x"));
        Assert.Throws<InvalidDataException>(() => Runner.Decode(bytes, market.Dataset, day, market.PacketSha256, "other", null));
        Assert.Throws<InvalidDataException>(() => Runner.Decode([.. bytes, 32], market.Dataset, day, market.PacketSha256, "fixture", null));
        var rows = JsonSerializer.Deserialize<JsonElement>(bytes).GetProperty("payload").GetProperty("rows");
        Assert.Equal(6, rows.GetArrayLength());
        foreach (var row in rows.EnumerateArray())
        {
            var original = expected[day].GetProperty("windows").EnumerateArray()
                .SelectMany(w => w.GetProperty("series").EnumerateArray())
                .Single(r => r.GetProperty("label").GetString() == row.GetProperty("label").GetString());
            Assert.True(JsonElement.DeepEquals(original.GetProperty("arm").GetProperty("slot"),
                row.GetProperty("source").GetProperty("slot")));
        }
        var excluded = day.AddDays(-1);
        var report = Runner.Report([restored], [excluded], [excluded, day]);
        Assert.Equal(Runner.Digest(report), Runner.Digest(Runner.Report([checkpoint], [excluded], [excluded, day])));
        var result = JsonSerializer.SerializeToElement(report, Json);
        Assert.False(result.GetProperty("independent").GetBoolean());
        Assert.False(result.GetProperty("brokerExecution").GetBoolean());
        foreach (var window in result.GetProperty("reports").EnumerateArray())
        {
            Assert.Equal(3, window.GetProperty("comparisons").GetArrayLength());
            foreach (var arm in window.GetProperty("arms").EnumerateArray())
            {
                var summary = arm.GetProperty("report");
                Assert.Equal(1, summary.GetProperty("eligible").GetInt32());
                Assert.Equal(JsonValueKind.Null, summary.GetProperty("ledger")[0].GetProperty("sessionR").ValueKind);
            }
        }
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public void ExposedBenchmarkRequiresProofOfIndividualVeto(bool buy, bool gap)
    {
        var day = new DateOnly(2026, 7, 22);
        var t = NasdaqRetrospectiveScope.Preparation(day).AddHours(1);
        var sign = buy ? 1 : -1;
        var price = gap ? 100 + sign : 100;
        var reason = gap ? "ModeledOpenOutsideBracket" : "TargetTouchedBeforeModeledEntry";
        var rejection = new NasdaqResearchSimulationOutcome("signal", t, buy ? M5FvgDirection.Bullish : M5FvgDirection.Bearish,
            1, 100 - sign, 100 + sign, NasdaqResearchTradeStatus.Rejected, reason) { StopPivotId = "pivot" };
        var open = rejection with { Target = 100 + 2 * sign, EntryUtc = t.AddMinutes(1), EntryPrice = price,
            EntryEvidenceCloseUtc = t.AddMinutes(2), Status = NasdaqResearchTradeStatus.Incomplete, Reason = "Pending" };
        var a = new ContinuationSlot(t, ["key"], reason, rejection);
        var b = new ContinuationSlot(t, ["key"], "Pending", open);
        Candle Minute(DateTimeOffset at, decimal o, decimal h, decimal l) =>
            new(NasdaqEvidenceSources.Provider, NasdaqEvidenceSources.Instrument, new(1, TimeframeUnit.Minute),
                at, at.AddMinutes(1), o, h, l, o, 1);
        var data = new Dictionary<DateTimeOffset, Candle>
        {
            [t] = Minute(t, 100, buy && !gap ? 101 : 100, !buy && !gap ? 99 : 100),
            [t.AddMinutes(1)] = Minute(t.AddMinutes(1), price, price, price)
        };
        TargetDivergence Inspect(ContinuationSlot other) => NasdaqExposedDivergence.Inspect(day,
            NasdaqV4Window.AuditedWindow, "fixture", a, other, t.AddHours(1), t.AddMinutes(2), data);
        var incident = Inspect(b);
        Assert.True(incident.Verified);
        Assert.Equal("TP-A/" + reason, incident.Cause);
        Assert.Equal(new[] { "EntryUtc", "EntryPrice", "EntryEvidenceCloseUtc" }, incident.Fields);
        Assert.Null(incident.PairedDifferenceR);
        Assert.False(incident.PairedAttributionAllowed);
        Assert.False(Inspect(b with { Keys = ["changed"] }).Verified);
        Assert.False(Inspect(b with { Outcome = open with { Stop = 80 } }).Verified);
        Assert.False(Inspect(b with { Outcome = open with { EntryPrice = 999 } }).Verified);
        Assert.False(Inspect(b with { Outcome = open with { EntryUtc = t } }).Verified);
        data.Remove(t);
        Assert.False(Inspect(b).Verified);
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ExposedBenchmarkSyntheticWaitingTouchPreservesStandaloneButMasksBothBPairs()
    {
        var m = V5Sessions().First(s => s.Market.Day is { Month: 8, Day: 25 }).Market;
        var prep = NasdaqRetrospectiveScope.Preparation(m.Day);
        var at = prep.AddMinutes(112);
        var one = m.M1;
        var five = m.M5;
        // In-memory counterexample with a separate identity. The waiting wick reaches only the nearest TP.
        var synthetic = m with
        {
            PacketSha256 = Runner.Digest("synthetic-waiting-touch"),
            M5 = new(five.ProviderId, five.Symbol, five.Timeframe, five.Candles.Select(c =>
                c.OpenTimeUtc > at || c.CloseTimeUtc <= at ? c : new Candle(c.ProviderId, c.Symbol, c.Timeframe,
                    c.OpenTimeUtc, c.CloseTimeUtc, c.Open, Math.Max(29210.8m, c.High), c.Low, c.Close, c.Volume))),
            M1 = new(one.ProviderId, one.Symbol, one.Timeframe, one.Candles.Select(c => c.OpenTimeUtc != at ? c :
                new Candle(c.ProviderId, c.Symbol, c.Timeframe, at, c.CloseTimeUtc, c.Open, 29210.8m, c.Low, c.Close, c.Volume)))
        };
        var sample = Runner.Evaluate(synthetic, prep.AddHours(-40), "fixture", null);
        var data = JsonSerializer.SerializeToUtf8Bytes(sample, NasdaqControlledRetrospectiveManifest.Json);
        var restored = Runner.Decode(data, m.Dataset, m.Day, synthetic.PacketSha256, "fixture", null);
        var report = JsonSerializer.SerializeToElement(Runner.Report([restored], [], [m.Day]), Json);
        foreach (var win in report.GetProperty("reports").EnumerateArray())
        {
            var d = Assert.Single(win.GetProperty("divergences").EnumerateArray());
            Assert.Equal("TP-A/TargetTouchedBeforeModeledEntry", d.GetProperty("cause").GetString());
            Assert.True(d.GetProperty("verified").GetBoolean());
            Assert.Equal(1, win.GetProperty("arms")[2].GetProperty("affectedPositions").GetInt32());
            Assert.Equal(1, win.GetProperty("arms")[2].GetProperty("report").GetProperty("positions").GetInt32());
            foreach (var pair in win.GetProperty("comparisons").EnumerateArray().Skip(1))
            {
                Assert.Equal(0, pair.GetProperty("observable").GetInt32());
                Assert.Equal(JsonValueKind.Null, pair.GetProperty("totalDifferenceR").ValueKind);
                Assert.Equal(JsonValueKind.Null, pair.GetProperty("pairs")[0].GetProperty("difference").ValueKind);
            }
        }
    }
}
