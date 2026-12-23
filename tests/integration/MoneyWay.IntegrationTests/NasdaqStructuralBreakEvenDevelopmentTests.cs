using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string ManagementName = "nasdaq-structural-break-even-multi-objective-trade-management-v1";
    private const string ManagementSeal = "bcfe7a9f175612cf3c1dbd49ea666ee8a677a543fa716fe2ae1176f08eaa1cc1";
    private const string QualityTrace = "e52c8a5fbeb9b658f23cff673eafb3c3ddb95275662f6d260f6e7f2b02a83a0c";

    private sealed record ManagementDay(DateOnly Day, NasdaqV4Window Window, NasdaqV4Objective Objective,
        string Timing, ScOriginPolicy Sc, int Candidates, ContinuationSlot Reservation, BreakEvenStudy? Study);

    private static object Manage(NasdaqV4Market market, NasdaqV4Window window, DateTimeOffset horizon,
        DateTimeOffset end, JsonElement control, JsonElement frozen, JsonElement replay, List<ManagementDay> results)
    {
        var objective = frozen.GetProperty("objective").Deserialize<NasdaqV4Objective>(Json);
        var categories = control.GetProperty("levels").EnumerateArray().ToDictionary(l =>
            l.GetProperty("id").GetString()!, l => l.GetProperty("category").GetString()!);
        var routes = frozen.GetProperty("routes").EnumerateArray().ToArray();
        Assert.Equal(frozen.GetRawText(), replay.GetRawText());
        var outputs = new List<object>();
        foreach (var context in frozen.GetProperty("contexts").EnumerateArray())
        {
            var timing = context.GetProperty("timing").GetString()!;
            var sc = context.GetProperty("sc").Deserialize<ScOriginPolicy>(Json);
            var counterpart = replay.GetProperty("contexts").EnumerateArray().Single(c =>
                c.GetProperty("timing").GetString() == timing && c.GetProperty("sc").GetString() == sc.ToString());
            var reservation = context.GetProperty("arms").Deserialize<QualityArm[]>(Json)!
                .Single(a => a.Policy == QualityPolicy.B).Slot;
            BreakEvenStudy? Simulate(JsonElement run, JsonElement variant)
            {
                var arms = variant.GetProperty("arms").Deserialize<QualityArm[]>(Json)!;
                var extension = arms.Single(a => a.Policy == QualityPolicy.B);
                if (extension.Slot.Outcome?.EntryUtc == null)
                {
                    Assert.All(arms, a => Assert.Null(a.Slot.Outcome?.EntryUtc));
                    return null;
                }
                var key = Assert.Single(extension.Slot.Keys);
                var binding = variant.GetProperty("bindings").EnumerateArray().Single(b =>
                    b.GetString()!.StartsWith(key + "/", StringComparison.Ordinal)).GetString()!;
                var inventory = run.GetProperty("inventory").GetProperty(binding).Deserialize<QualityInventory>(Json)!;
                var study = NasdaqBreakEvenStudy.Evaluate(arms, inventory, categories, market, horizon, end);
                Assert.False(study.BrokerExecution || study.CanonicalAdmissionPermitted);
                Assert.Equal(7, study.Comparisons.Length);
                var original = extension.Slot.Outcome;
                foreach (var comparison in study.Comparisons)
                {
                    var p = comparison.Path;
                    var trade = p.Outcome;
                    Assert.Equal(original.EntryUtc, trade.EntryUtc);
                    Assert.Equal(original.EntryPrice, trade.EntryPrice);
                    Assert.Equal(original.RealignmentId, trade.RealignmentId);
                    Assert.Equal(original.StopPivotId, trade.StopPivotId);
                    Assert.Equal(original.Stop, trade.Stop);
                    Assert.Equal(study.Reservation, trade.AvailableAtUtc);
                    Assert.True(trade.EntryUtc > study.Reservation && trade.EntryUtc < end && p.ThroughUtc <= horizon);
                    if (p.Activated)
                    {
                        Assert.True(p.Contact!.IntervalStartUtc >= trade.EntryUtc);
                        Assert.Equal(p.Contact.AvailableAtUtc, p.DecisionAtUtc);
                        Assert.Equal(p.DecisionAtUtc, p.EffectiveFromUtc);
                        Assert.True(trade.ExitEvidenceCloseUtc == null || trade.ExitEvidenceCloseUtc > p.EffectiveFromUtc);
                    }
                    if (trade.Status is NasdaqResearchTradeStatus.Unresolved or NasdaqResearchTradeStatus.Incomplete)
                        Assert.Null(trade.GrossR);
                    if (p.Arm is BreakEvenArm.C1 or BreakEvenArm.C2 && !p.Level.Eligible)
                        Assert.Equal(JsonSerializer.Serialize(original, Json), JsonSerializer.Serialize(trade, Json));
                }
                return study;
            }

            var isolated = Simulate(frozen, context);
            var full = Simulate(replay, counterpart);
            Assert.Equal(JsonSerializer.Serialize(isolated, Json), JsonSerializer.Serialize(full, Json));
            if (objective == NasdaqV4Objective.B && timing == "P1T1" && sc != ScOriginPolicy.Control)
            {
                if (market.Day == new DateOnly(2026, 8, 13))
                    Assert.Equal("ConflictingSetupEvidence", reservation.Reason);
                if (market.Day == new DateOnly(2026, 8, 26) || market.Day == new DateOnly(2026, 9, 4))
                    Assert.Null(reservation.Reserved);
                if (market.Day == new DateOnly(2026, 8, 31))
                    Assert.Equal("CoincidentFinal", full!.Comparisons.Single(p => p.Path.Arm == BreakEvenArm.C2).Path.Level.State);
                if (market.Day == new DateOnly(2026, 8, 25))
                    Assert.Equal(NasdaqResearchTradeStatus.Incomplete,
                        full!.Comparisons.Single(p => p.Path.Arm == BreakEvenArm.A2).Path.Outcome.Status);
            }
            results.Add(new(market.Day, window, objective, timing, sc, routes.Length, reservation, full));
            outputs.Add(new { timing, sc, reservation.Reserved, reservation.Keys, reservation.Reason,
                isolatedMatchesLifecycle = true, study = full });
        }
        return new { objective, candidates = routes.Select(r => r.GetProperty("key")), outputs };
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void StructuralBreakEvenDevelopmentComparison()
    {
        Read(Document(PersistenceName + "-protocol.md"), PersistenceSeal);
        Read(Document(TimingName + "-protocol.md"), TimingSeal);
        Read(Document(QualityName + "-protocol.md"), QualitySeal);
        Read(Document("nasdaq-integrated-v4-independent-economics-v1-approval.json"),
            "00dc149aac2dc5f30a2c9dae4f5a1a3ab6ae8b84ec89a27d1f22f130120f63dd");
        Read(Document(ManagementName + "-protocol.md"), ManagementSeal);
        Read(Document(QualityName + "-metrics.json"), "560fa1408314ad26146508a699853b80080146a265d83664ca6a7c0b0e37832b");
        var frozenQuality = Days(QualityName, QualityTrace);
        var clocks = Days(TimingName, TimingTrace);
        var history = Days(PersistenceName, PersistenceTrace);
        Read(Document(StopName + ".ndjson"), StopTrace);
        Read(Document(StopName + "-protocol.md"), StopSeal);
        Read(Document(OriginName + "-protocol.md"), OriginSeal);
        Read(Document(OriginName + ".ndjson"), ScTrace);
        var frozen = Days(V4Name, V4Result);
        var lines = new List<string>();
        var results = new List<ManagementDay>();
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
                    var baseline = frozenQuality[day].GetProperty("windows").EnumerateArray().Single(x =>
                        x.GetProperty("window").GetString() == window.ToString());
                    var management = runs.Select(r =>
                    {
                        var name = r.GetProperty("objective").GetString();
                        var prior = baseline.GetProperty("comparison").EnumerateArray().Single(x =>
                            x.GetProperty("objective").GetString() == name);
                        var timing = paired.GetProperty("paired").EnumerateArray().Single(x =>
                            x.GetProperty("objective").GetString() == name);
                        var lifecycle = CompareQuality(market, window, report, prefixes.ToArray(), r,
                            timing, expected, []);
                        return Manage(market, window, horizon, baseline.GetProperty("end").GetDateTimeOffset(),
                            expected, prior, JsonSerializer.SerializeToElement(lifecycle, Json), results);
                    }).ToArray();
                    windows.Add(new { window, end = baseline.GetProperty("end"), management });
                }
                lines.Add(JsonSerializer.Serialize(new { day, hash, horizon, windows, brokerExecution = false,
                    canonicalAdmissionPermitted = false, operationalSignal = false }, Json));
            }
        }
        Assert.Equal(75, lines.Count);
        var summaries = results.GroupBy(r => (r.Window, r.Objective, r.Timing, r.Sc))
            .SelectMany(g => Enum.GetValues<BreakEvenArm>().Select(arm => ManagementSummary(g, arm))).ToArray();
        Assert.Equal(280, summaries.Length);
        var digest = Publish(".ndjson", string.Join('\n', lines) + "\n");
        Publish("-metrics.json", JsonSerializer.Serialize(new { NasdaqStructuralBreakEven.Id, ManagementSeal,
            QualitySeal, QualityTrace, TimingTrace, V4Result, digest, summaries },
            new JsonSerializerOptions(Json) { WriteIndented = true, NewLine = "\n" }) + "\n");

        string Publish(string suffix, string content)
        {
            var path = Document(ManagementName + suffix);
            var bytes = Encoding.UTF8.GetBytes(content);
            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            output.WriteLine(suffix + " " + hash);
            if (Environment.GetEnvironmentVariable("MONEYWAY_BE_EXPORT") == "1")
            {
                using var file = new FileStream(path, FileMode.CreateNew);
                file.Write(bytes);
            }
            else Assert.Equal(Read(path, hash), content);
            return hash;
        }
    }
}
