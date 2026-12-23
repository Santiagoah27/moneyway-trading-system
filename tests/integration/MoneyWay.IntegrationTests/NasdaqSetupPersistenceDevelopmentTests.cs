using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string PersistenceName = "nasdaq-causal-setup-persistence-first-executable-realignment-v1";
    private const string PersistenceSeal = "4e81ca593b5620edfe2c8b82c78cbdbea4aeeaa6e0cc472ff004cf7cb2974087";
    private const string StopTrace = "59b9d263a276752898c1d46a948f62654ca3e84ac0c9fd1ed8ca8bb6f4202bb8";

    private sealed record PersistenceDay(DateOnly Day, NasdaqV4Window Window, NasdaqV4Objective Objective,
        int Candidates, int InitialGeometries, PersistenceRun Result, string Change, string[] Triggers);

    private static object ComparePersistence(NasdaqV4Market market, NasdaqV4Report report, NasdaqV4Run run,
        NasdaqIntegratedPrefix[] prefixes, JsonElement control, List<PersistenceDay> results)
    {
        var candidates = control.GetProperty("candidates").EnumerateArray().ToDictionary(x => x.GetProperty("key").GetString()!);
        var origins = run.Routes.Where(r => r.Decision.Entry?.Downstream.Branches.Single().Trigger.Kind ==
            M5ConfirmationKind.StructuralChange).ToDictionary(r => r.Key, r =>
                Rebind(report.Day, report.PacketSha256, candidates[r.Key], prefixes[^1].Rows.ToArray()));
        var inventory = run.Routes.Select(r =>
        {
            var c = report.Candidates.Single(x => x.Key == r.Key);
            var branch = r.Decision.Entry?.Downstream.Branches.Single();
            return new
            {
                r.Key, c.Reference.Category, c.Reference.Price, c.Reference.Direction, c.Order,
                crossingId = c.Reference.Crossing!.EvidenceId, crossing = c.Reference.Crossing.AvailableAtUtc,
                anchor = c.Reference.Replacement?.Anchor.EvidenceId, triggerId = branch?.MarketEvent.MarketEventId,
                trigger = branch?.Trigger.ConfirmedAtUtc, reference = branch?.MarketEvent.ReferenceKey,
                validity = branch?.TriggerValidity, r.FirstBlocker, r.SelectedAt, objective = r.Objective.Selected?.Price,
                objectiveIds = r.Objective.Selected?.References.Select(x => x.Id),
                signal = r.Decision.Entry?.Signal?.Candle.Close,
                original = Progress(r.Decision.Cuts, r.Decision.Entry, r.Decision.State)
            };
        }).ToArray();
        var variants = NasdaqSetupPersistence.Compare(market, report, run, prefixes, origins);
        Assert.Equal(12, variants.Length);
        var comparisons = variants.Select(result =>
        {
            var slot = result.Slot;
            if (result.Arm is PersistenceArm.A or PersistenceArm.D && result.Policy == ScOriginPolicy.Control)
                Assert.Equal(JsonSerializer.Serialize(run.Slot, Json), JsonSerializer.Serialize(slot, Json));
            Assert.False(result.EntryAuthorized || result.CanonicalAdmissionPermitted || result.OperationalSignal);
            Assert.True(slot.Reserved == null || slot.Reserved < report.ExclusiveEndUtc);
            Assert.True(slot.Outcome?.EntryUtc == null || slot.Outcome.EntryUtc > slot.Reserved &&
                slot.Outcome.EntryUtc < report.ExclusiveEndUtc);
            foreach (var t in result.Trails)
            {
                Assert.Equal("ActiveStructuralStopUnavailable", run.Routes.Single(r => r.Key == t.Key).Decision.State);
                Assert.All(t.Cuts, x =>
                {
                    Assert.True(x.At < report.ExclusiveEndUtc && !(x.At > slot.Reserved));
                    Assert.True(x.Stop == null || x.Stop.ConfirmedAtUtc <= x.At);
                    Assert.True(x.ScLoss == null || x.ScLoss <= x.At);
                    if (!x.Eligible) return;
                    Assert.True(x.At > t.First && x.Aligned && x.Start >= t.First && x.Observed < x.At);
                    Assert.True(x.Arrival <= x.At && x.Stop != null && x.Vetoes.Length == 0);
                    if (result.Arm == PersistenceArm.C)
                        Assert.True(x.Start >= x.Arrival && x.Start >= x.Stop!.ConfirmedAtUtc);
                });
                Assert.True(t.Cuts.Count(x => x.Eligible) <= 1);
                Assert.All(t.Cuts.SkipLast(1), x => Assert.Empty(x.Vetoes));
                if (t.Key.StartsWith("20260904/LL", StringComparison.Ordinal) && result.Policy != ScOriginPolicy.Control &&
                    result.Arm != PersistenceArm.A)
                {
                    Assert.DoesNotContain(t.Cuts, x => x.Eligible);
                    Assert.Equal(new DateTimeOffset(2026, 9, 4, 15, result.Policy == ScOriginPolicy.B1 ? 35 : 20, 0,
                        TimeSpan.Zero), t.Cuts.Last().ScLoss);
                }
                if (t.Key.StartsWith("20260904/AH", StringComparison.Ordinal) && result.Arm != PersistenceArm.A)
                {
                    Assert.Contains("LocalTargetConsumed", t.Cuts.Last().Vetoes);
                    Assert.DoesNotContain(t.Key, slot.Keys);
                }
                if (t.Key.StartsWith("20260825/LL", StringComparison.Ordinal) && result.Arm != PersistenceArm.A)
                {
                    Assert.Equal(new DateTimeOffset(2026, 8, 25, 14, 48, 0, TimeSpan.Zero), t.First);
                    Assert.Null(t.Cuts[0].Stop);
                    var arrived = t.Cuts.First(x => x.Arrival != null);
                    Assert.Equal(t.First.AddMinutes(2), arrived.At);
                    Assert.Equal(29136.9m, arrived.Stop!.Price);
                    Assert.True(arrived.Stop.ExtremeCloseUtc <= t.First);
                }
            }
            // Regression witnesses, isolated from decisions and frozen before the repeat.
            if (run.Objective == NasdaqV4Objective.B && result.Arm is PersistenceArm.B or PersistenceArm.C)
            {
                if (market.Day == new DateOnly(2026, 8, 25))
                {
                    var trail = Assert.Single(result.Trails);
                    var early = trail.Cuts.Single(x => x.At == trail.First.AddMinutes(4));
                    Assert.True(early.Aligned && early.Start < early.Arrival);
                    Assert.Equal(result.Arm == PersistenceArm.B, early.Eligible);
                    var signal = Assert.Single(trail.Cuts, x => x.Eligible);
                    Assert.Equal(trail.First.AddMinutes(result.Arm == PersistenceArm.B ? 4 : 23), signal.At);
                    Assert.Equal(signal.At.AddMinutes(1), slot.Outcome?.EntryUtc);
                }
                if (market.Day == new DateOnly(2026, 8, 26))
                {
                    Assert.All(result.Trails, t =>
                    {
                        Assert.Contains("ContinuationInverted", t.Cuts.Last().Vetoes);
                        Assert.Null(t.Cuts.Last().Arrival);
                    });
                }
                if (market.Day == new DateOnly(2026, 8, 13))
                {
                    Assert.Equal(2, slot.Keys.Length);
                    Assert.Equal("ConflictingSetupEvidence", slot.Reason);
                    Assert.Null(slot.Outcome?.EntryUtc);
                }
                if (market.Day == new DateOnly(2026, 9, 4) && result.Policy != ScOriginPolicy.Control)
                    Assert.Null(slot.Outcome?.EntryUtc);
            }
            var original = run.Slot.Outcome?.EntryUtc;
            var actual = slot.Outcome?.EntryUtc;
            var change = actual == null ? original == null ? "None" : "Removed" :
                original == null ? "New" : original == actual && run.Slot.Keys.SequenceEqual(slot.Keys)
                    ? "Preserved" : "Replaced";
            var triggers = slot.Keys.Select(k => inventory.Single(c => c.Key == k).Order).Distinct().ToArray();
            results.Add(new(report.Day, report.Window, run.Objective, inventory.Length,
                run.Routes.Count(r => r.Decision.Entry?.Geometry != null), result, change, triggers));
            return new { change, triggers, result };
        }).ToArray();
        return new { run.Objective, originalSlot = run.Slot, inventory, comparisons };
    }

    private static object PersistenceSummary(IGrouping<(NasdaqV4Window Window, NasdaqV4Objective Objective,
        PersistenceArm Arm, ScOriginPolicy Policy), PersistenceDay> g)
    {
        Assert.Equal(75, g.Count());
        Assert.Equal(152, g.Sum(d => d.Candidates));
        var trails = g.SelectMany(d => d.Result.Trails).ToArray();
        var a = g.Key.Objective == NasdaqV4Objective.A;
        Assert.Equal(a ? 11 : 20, trails.Length);
        Assert.Equal(a ? 8 : 15, trails.DistinctBy(t => t.TriggerId).Count());
        object CountTrails(Func<PersistenceTrail, bool> test)
        {
            var set = trails.Where(test).ToArray();
            var events = set.DistinctBy(t => t.TriggerId).ToArray();
            return new { associations = set.Length, events = events.Length,
                sessions = set.DistinctBy(t => t.Key[..8]).Count(),
                sc = events.Count(t => t.Kind == "StructuralChange"), ifvg = events.Count(t => t.Kind == "IFVG") };
        }
        object CountMinutes(Func<PersistenceCut, bool> test)
        {
            var set = trails.SelectMany(t => t.Cuts.Where(x => x.At > t.First && test(x))
                .Select(x => (t.Direction, x.At, t.Key, t.TriggerId))).ToArray();
            return new { associations = set.Length, m1 = set.DistinctBy(x => (x.Direction, x.At)).Count(),
                setups = set.DistinctBy(x => x.TriggerId).Count(), keys = set.DistinctBy(x => x.Key).Count() };
        }
        var opened = g.Where(d => d.Result.Slot.Outcome?.EntryUtc != null).ToArray();
        return new
        {
            g.Key.Window, g.Key.Objective, g.Key.Arm, g.Key.Policy, candidates = g.Sum(d => d.Candidates),
            missing = CountTrails(_ => true),
            waiting = CountTrails(t => t.Cuts.FirstOrDefault()?.State == "WaitingForStructuralProtection"),
            protectedLater = CountTrails(t => t.Cuts.Any(x => x.Arrival != null)),
            cancelledDuringWait = CountTrails(t => t.Cuts.Length > 1 && t.Cuts[^1].Vetoes.Length != 0),
            terminals = trails.GroupBy(t => t.Terminal).ToDictionary(x => x.Key, x => x.Count()),
            pullbacks = CountMinutes(x => x.Observed == x.At),
            observed = CountMinutes(x => x.Aligned), eligible = CountMinutes(x => x.Eligible),
            sameClose = CountMinutes(x => x.Eligible && x.Timing == "SameClose"),
            swingOnly = CountMinutes(x => x.SwingOnly != null && x.Vetoes.Length == 0),
            diagnostic = CountMinutes(x => !x.Eligible && x.Geometry?.Geometry != null),
            delayedGeometry = CountMinutes(x => x.Eligible && x.Geometry?.Geometry != null),
            geometries = g.Sum(d => d.InitialGeometries + d.Result.Trails.Count(t => t.Cuts.Any(x => x.Eligible && x.Geometry?.Geometry != null))),
            reservations = g.Count(d => d.Result.Slot.Reserved != null),
            preserved = g.Count(d => d.Change == "Preserved"), removed = g.Count(d => d.Change is "Removed" or "Replaced"),
            added = g.Count(d => d.Change is "New" or "Replaced"),
            ifvgEntries = opened.Count(d => d.Triggers.Contains("IFVG")),
            economics = IntegratedEconomics.Measure(g.Select(d => (d.Day, d.Result.Slot.Outcome))),
            incremental = IntegratedEconomics.Measure(g.Select(d => (d.Day,
                d.Change is "New" or "Replaced" ? d.Result.Slot.Outcome : null)))
        };
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void SetupPersistenceDevelopmentComparison()
    {
        Read(Document(PersistenceName + "-protocol.md"), PersistenceSeal);
        Read(Document(StopName + ".ndjson"), StopTrace);
        Read(Document(StopName + "-protocol.md"), StopSeal);
        Read(Document(OriginName + "-protocol.md"), OriginSeal);
        Read(Document(OriginName + ".ndjson"), ScTrace);
        var frozen = Days(V4Name, V4Result);
        var lines = new List<string>();
        var results = new List<PersistenceDay>();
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
                var firstWindow = results.Count;
                foreach (var window in Enum.GetValues<NasdaqV4Window>())
                {
                    var prefixes = new List<NasdaqIntegratedPrefix>();
                    var report = NasdaqIntegratedV4.Replay(market, window, horizon, context =>
                    {
                        var prefix = NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, hash);
                        prefixes.Add(prefix);
                        return prefix;
                    });
                    VerifyV4(report);
                    var expected = frozen[day].GetProperty(window == NasdaqV4Window.Research ? "research" : "audited");
                    Assert.Equal(expected.GetRawText(), JsonSerializer.Serialize(V4Evidence(report), Json));
                    var runs = report.Runs.Select(run =>
                        ComparePersistence(market, report, run, prefixes.ToArray(), expected, results)).ToArray();
                    windows.Add(new { window, report.ExclusiveEndUtc, runs });
                }
                // The longer acquisition suffix cannot rewrite the earlier prefix.
                var pair = results.Skip(firstWindow).GroupBy(x => (x.Objective, x.Result.Arm, x.Result.Policy));
                foreach (var group in pair)
                {
                    var shortRun = group.Single(x => x.Window == NasdaqV4Window.AuditedWindow).Result;
                    var longRun = group.Single(x => x.Window == NasdaqV4Window.Research).Result;
                    foreach (var trail in shortRun.Trails)
                    {
                        var extended = longRun.Trails.Single(x => x.Key == trail.Key);
                        Assert.Equal(JsonSerializer.Serialize(trail.Cuts.Select(x => x with { Attempt = null }), Json),
                            JsonSerializer.Serialize(extended.Cuts.TakeWhile(x => x.At < prep.AddHours(3))
                                .Select(x => x with { Attempt = null }), Json));
                    }
                }
                lines.Add(JsonSerializer.Serialize(new { day, hash, horizon, windows, canonicalAdmissionPermitted = false,
                    operationalSignal = false, brokerExecution = false, humanValidationRequired = true }, Json));
            }
        }
        Assert.Equal(75, lines.Count);
        var summaries = results.GroupBy(r => (r.Window, r.Objective, r.Result.Arm, r.Result.Policy)).Select(PersistenceSummary).ToArray();
        Assert.Equal(48, summaries.Length);
        var digest = Publish(".ndjson", string.Join('\n', lines) + "\n");
        Publish("-metrics.json", JsonSerializer.Serialize(new { PersistenceSeal, StopTrace, StopSeal, V4Result, ScTrace, digest, summaries },
            new JsonSerializerOptions(Json) { WriteIndented = true, NewLine = "\n" }) + "\n");

        string Publish(string suffix, string content)
        {
            var path = Document(PersistenceName + suffix);
            var bytes = Encoding.UTF8.GetBytes(content);
            var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            output.WriteLine(suffix + " " + hash);
            if (Environment.GetEnvironmentVariable("MONEYWAY_PERSISTENCE_EXPORT") == "1")
            {
                using var file = new FileStream(path, FileMode.CreateNew);
                file.Write(bytes);
            }
            else Assert.Equal(Read(path, hash), content);
            return hash;
        }
    }
}
