using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string QualityName = "nasdaq-structural-target-quality-entry-economics-v1";
    private const string QualitySeal = "1bde4b8f4274f208e3d2241d2c03f1e585c7666ca0ab0f2a964fc0e3ef8401ef";
    private const string TimingTrace = "cbae864dc65c023f87ebf584f018ca530d31f45656aa16646fc877ddb7d1ab34";

    private sealed record QualityDay(DateOnly Day, NasdaqV4Window Window, NasdaqV4Objective Objective,
        string Timing, ScOriginPolicy Sc, int Candidates, QualityArm Arm);

    private static object CompareQuality(NasdaqV4Market market, NasdaqV4Window window, NasdaqV4Report? report,
        NasdaqIntegratedPrefix[] prefixes, JsonElement source, JsonElement timing, JsonElement control,
        List<QualityDay> results)
    {
        var objective = source.GetProperty("objective").Deserialize<NasdaqV4Objective>(Json);
        var original = source.GetProperty("originalSlot").Deserialize<ContinuationSlot>(Json)!;
        Assert.Equal(source.GetProperty("originalSlot").GetRawText(), timing.GetProperty("original").GetRawText());
        var candidates = control.GetProperty("candidates").EnumerateArray().ToDictionary(x => x.GetProperty("key").GetString()!);
        var routes = source.GetProperty("inventory").EnumerateArray().ToArray();
        Assert.Equal(candidates.Keys.Order(), routes.Select(c => c.GetProperty("key").GetString()).Order());
        var run = report?.Runs.Single(r => r.Objective == objective);
        var origins = run?.Routes.Where(r => r.Decision.Entry?.Downstream.Branches.Single().Trigger.Kind ==
            M5ConfirmationKind.StructuralChange).ToDictionary(r => r.Key, r =>
                Rebind(market.Day, market.PacketSha256, candidates[r.Key], prefixes[^1].Rows.ToArray()));
        var inventory = new Dictionary<string, QualityInventory>();
        var contexts = new List<object>();
        var policies = timing.GetProperty("arms").EnumerateArray().Select(a =>
            a.GetProperty("result").Deserialize<ProtectionResult>(Json)!).ToArray();
        foreach (var t in policies.Where(t => t.Timing == ProtectionPolicy.P0T1))
            Assert.Equal(JsonSerializer.Serialize(t.Slot, Json), JsonSerializer.Serialize(policies.Single(other =>
                other.Timing == ProtectionPolicy.P0T0 && other.Policy == t.Policy).Slot, Json));
        var retained = policies.Where(t => t.Timing != ProtectionPolicy.P0T1).ToArray();
        Assert.Equal(9, retained.Length);
        foreach (var t in retained.Cast<ProtectionResult?>().Prepend(null))
        {
            var label = t?.Timing.ToString() ?? "V4";
            var sc = t?.Policy ?? ScOriginPolicy.Control;
            var baseline = t?.Slot ?? original;
            QualityArm[] arms;
            var bindings = new List<string>();
            if (report == null)
            {
                Assert.Null(baseline.Reserved);
                Assert.Empty(t?.Paths ?? []);
                arms = Enum.GetValues<QualityPolicy>().Select(p => new QualityArm(p, 0, baseline,
                    "None", null, null, null, null, null, null)).ToArray();
            }
            else
            {
                var comparison = NasdaqTargetLifecycle.Compare(market, report, run!, prefixes, origins!, t);
                arms = comparison.Arms;
                foreach (var item in comparison.Inventory)
                {
                    var s = item.Source;
                    var id = FormattableString.Invariant($"{s.Key}/{s.Signal:O}");
                    if (!inventory.TryAdd(id, item))
                        Assert.Equal(JsonSerializer.Serialize(inventory[id], Json), JsonSerializer.Serialize(item, Json));
                    bindings.Add(id);
                    Assert.True(s.Protection <= s.Signal && s.Signal < report.ExclusiveEndUtc);
                    Assert.All(item.Levels, l => Assert.True(l.Known <= s.Signal && !(l.FirstContact > s.Signal)));
                    Assert.All(item.Choices.Where(c => c.Selection.Geometry != null), c =>
                    {
                        Assert.Equal(s.Stop, c.Selection.Geometry!.Stop);
                        Assert.Equal(c.Selection.Price, c.Selection.Geometry.Target);
                        Assert.All(c.Selection.Ids.Where(_ => c.Policy != QualityPolicy.F), key =>
                        {
                            var l = item.Levels.Single(r => r.Id == key);
                            Assert.Equal("Untouched", l.Status);
                            Assert.Null(l.FirstContact);
                            Assert.Equal(l.Price, c.Selection.Price);
                        });
                    });
                }
            }
            Assert.Equal(6, arms.Length);
            var a = arms.Single(x => x.Policy == QualityPolicy.A);
            Assert.Equal(JsonSerializer.Serialize(baseline, Json), JsonSerializer.Serialize(a.Slot, Json));
            foreach (var arm in arms)
            {
                Assert.False(arm.EntryAuthorized || arm.CanonicalAdmissionPermitted);
                Assert.Equal(baseline.Outcome?.EntryUtc != null, arm.Pair != null);
                if (arm.Pair?.Outcome is { } pair)
                {
                    Assert.Equal(baseline.Outcome!.EntryUtc, pair.EntryUtc);
                    Assert.Equal(baseline.Outcome.EntryPrice, pair.EntryPrice);
                    Assert.Equal(baseline.Outcome.StopPivotId, pair.StopPivotId);
                    if (arm.Change == "Preserved")
                    {
                        Assert.Equal(arm.Slot.Outcome!.GrossR, pair.GrossR);
                        Assert.Equal(arm.Slot.Outcome.ExitEvidenceCloseUtc, pair.ExitEvidenceCloseUtc);
                        Assert.Equal(arm.Slot.Outcome.Status, pair.Status);
                    }
                }
                if (arm.Observation is { } observation)
                {
                    Assert.True(arm.Slot.Outcome!.EntryUtc > arm.Slot.Reserved &&
                        arm.Slot.Outcome.EntryUtc < report!.ExclusiveEndUtc);
                    Assert.Null(observation.NetR);
                    Assert.True(observation.Path.Through <= report.AsOfUtc);
                }
                if (objective == NasdaqV4Objective.B && t != null)
                {
                    if (market.Day == new DateOnly(2026, 8, 13)) Assert.Null(arm.Slot.Outcome?.EntryUtc);
                    if (market.Day == new DateOnly(2026, 8, 26) ||
                        market.Day == new DateOnly(2026, 9, 4) && sc != ScOriginPolicy.Control)
                        Assert.Null(arm.Slot.Reserved);
                }
                results.Add(new(market.Day, window, objective, label, sc, routes.Length, arm));
            }
            var waits = t?.Paths.Select(p => new { p.Key, p.TriggerId, p.First, p.Terminal,
                p.GeometryAvailableAtUtc, vetoes = p.Events[^1].Vetoes, last = p.Events[^1].AsOfUtc });
            contexts.Add(new { timing = label, sc, bindings, waits, arms });
        }
        return new { objective, routes, inventory, contexts };
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void TargetQualityDevelopmentComparison()
    {
        Read(Document(PersistenceName + "-protocol.md"), PersistenceSeal);
        Read(Document(TimingName + "-protocol.md"), TimingSeal);
        Read(Document(QualityName + "-protocol.md"), QualitySeal);
        Read(Document("nasdaq-integrated-v4-independent-economics-v1-approval.json"),
            "00dc149aac2dc5f30a2c9dae4f5a1a3ab6ae8b84ec89a27d1f22f130120f63dd");
        var clocks = Days(TimingName, TimingTrace);
        var history = Days(PersistenceName, PersistenceTrace);
        Read(Document(StopName + ".ndjson"), StopTrace);
        Read(Document(StopName + "-protocol.md"), StopSeal);
        Read(Document(OriginName + "-protocol.md"), OriginSeal);
        Read(Document(OriginName + ".ndjson"), ScTrace);
        var frozen = Days(V4Name, V4Result);
        var lines = new List<string>();
        var results = new List<QualityDay>();
        foreach (var (scope, data) in Population())
        {
            var frames = data.Frames.ToDictionary(f => f.Timeframe,
                f => NasdaqRetrospectiveDevelopmentCommand.Project(f, 3, scope));
            var hash = scope.PacketSha256 ?? "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b";
            foreach (var day in scope.Sessions)
            {
                var prep = NasdaqRetrospectiveScope.Preparation(day);
                var end = prep.AddMinutes(210);
                var limit = new[] { prep.AddHours(16), scope.RawEnd.AddHours(-3) }.Min();
                CandleSeries Slice(string name, DateTimeOffset from, DateTimeOffset until)
                {
                    var s = frames[name];
                    return new(s.ProviderId, s.Symbol, s.Timeframe,
                        s.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= until));
                }
                var market = new NasdaqV4Market(scope.DatasetId, day, hash,
                    Slice("H4", scope.RawStart.AddHours(-3), end), Slice("H1", prep.AddHours(-15), prep),
                    Slice("M5", prep.AddHours(-6), end), Slice("M1", prep.AddHours(-6), limit));
                Assert.Equal(hash, frozen[day].GetProperty("hash").GetString());
                var horizon = frozen[day].GetProperty("horizon").GetDateTimeOffset();
                var windows = new List<object>();
                foreach (var window in Enum.GetValues<NasdaqV4Window>())
                {
                    var expected = frozen[day].GetProperty(window == NasdaqV4Window.Research ? "research" : "audited");
                    var source = history[day].GetProperty("windows").EnumerateArray().Single(w =>
                        w.GetProperty("window").GetString() == window.ToString());
                    var runs = source.GetProperty("runs").EnumerateArray().ToArray();
                    var prefixes = new List<NasdaqIntegratedPrefix>();
                    var paired = clocks[day].GetProperty("windows").EnumerateArray()
                        .Single(w => w.GetProperty("window").GetString() == window.ToString());
                    NasdaqV4Report? report = null;
                    // No other V4 route reaches an M1 decision where a new final TP could be evaluated.
                    if (runs.SelectMany(r => r.GetProperty("inventory").EnumerateArray()).Any(c =>
                        c.GetProperty("original").GetProperty("aligned").ValueKind != JsonValueKind.Null))
                    {
                        report = NasdaqIntegratedV4.Replay(market, window, horizon, context =>
                        {
                            var prefix = NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, hash);
                            prefixes.Add(prefix);
                            return prefix;
                        });
                        VerifyV4(report);
                        Assert.Equal(expected.GetRawText(), JsonSerializer.Serialize(V4Evidence(report), Json));
                    }
                    var comparison = runs.Select(r => CompareQuality(market, window, report, prefixes.ToArray(), r,
                        paired.GetProperty("paired").EnumerateArray().Single(x =>
                            x.GetProperty("objective").GetString() == r.GetProperty("objective").GetString()),
                        expected, results)).ToArray();
                    windows.Add(new { window, end = source.GetProperty("exclusiveEndUtc"), comparison });
                }
                lines.Add(JsonSerializer.Serialize(new { day, hash, horizon, windows,
                    canonicalAdmissionPermitted = false, brokerExecution = false, operationalSignal = false,
                    humanValidationRequired = true }, Json));
            }
        }
        Assert.Equal(75, lines.Count);
        var summaries = results.GroupBy(r => (r.Window, r.Objective, r.Timing, r.Sc, r.Arm.Policy))
            .Select(QualitySummary).ToArray();
        Assert.Equal(240, summaries.Length);
        var digest = Publish(".ndjson", string.Join('\n', lines) + "\n");
        Publish("-metrics.json", JsonSerializer.Serialize(new { NasdaqTargetQuality.Id, QualitySeal, V4Result,
            PersistenceTrace, TimingTrace, digest, summaries },
            new JsonSerializerOptions(Json) { WriteIndented = true, NewLine = "\n" }) + "\n");

        string Publish(string suffix, string content)
        {
            var path = Document(QualityName + suffix);
            var bytes = Encoding.UTF8.GetBytes(content);
            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            output.WriteLine(suffix + " " + hash);
            if (Environment.GetEnvironmentVariable("MONEYWAY_QUALITY_EXPORT") == "1")
            {
                using var file = new FileStream(path, FileMode.CreateNew);
                file.Write(bytes);
            }
            else Assert.Equal(Read(path, hash), content);
            return hash;
        }
    }
}
