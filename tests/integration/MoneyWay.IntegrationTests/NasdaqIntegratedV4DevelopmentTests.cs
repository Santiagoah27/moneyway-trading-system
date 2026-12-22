using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string V4Name = "nasdaq-integrated-v4-causal-lifecycle-v1";
    private const string V4Protocol = "f158f6a70a52699c7c334670d562594966ce95596bc7aa154d7bd032af255c22";
    private const string PublishedC = "5ee8f96169dc87ae7323a0bbfdc58e7cda45b04e86d305184295b42b43a4c7d7";

    private static Dictionary<DateOnly, JsonElement> Days(string file, string sha) =>
        Read(Document(file + ".ndjson"), sha).Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => JsonSerializer.Deserialize<JsonElement>(s)).Where(x => x.TryGetProperty("day", out _))
            .ToDictionary(x => x.GetProperty("day").Deserialize<DateOnly>());

    private static object V4Evidence(NasdaqV4Report report)
    {
        return new
        {
            report.Window, report.ConfigurationId, report.ExclusiveEndUtc, report.Preparation,
            lastPrefix = report.Trace.Steps[^1].AsOfUtc,
            levels = report.Levels.Select(r => new { r.Id, r.Category, r.Price, r.FormationAtUtc, r.AvailableAtUtc,
                r.CoverageStatus, sources = r.SourceCandles.Select(c => c.OpenTimeUtc) }),
            candidates = report.Candidates.Select(c =>
            {
                var lane = c.Reference;
                var lineage = c.Context.Baseline;
                return new
                {
                    c.Key, lane.Category, lane.Direction, lane.Price, cross = lane.Crossing!.AvailableAtUtc,
                    lane.DemonstratedIntervals, original = lane.OriginalAnchor?.EvidenceId,
                    revisions = c.Revisions.Select(r => r.EvidenceId), active = lane.Replacement?.Anchor.EvidenceId,
                    c.Structural, c.Confirmed, c.Resolved, c.Order, lane.Progress, lane.Blockers,
                    confirmation = c.Confirmed ? lane.Replacement!.Arbitration.AsOfUtc : (DateTimeOffset?)null,
                    sc = lane.Replacement?.Arbitration.StructuralChanges.Select(e => e.MarketEventId),
                    ifvg = lane.Replacement?.Arbitration.Inversions.Select(e => e.MarketEventId),
                    validity = c.Order == "StructuralChange" ? "ScInvalidationUndefined" :
                        c.Order == "IFVG" ? "OriginZoneDependent" : null,
                    c.Memory, c.Independent,
                    h4 = new
                    {
                        c.Gate, c.Context.IndependentOpposition, c.Context.PriorOpposition,
                        lineage.Control.MissingOpensUtc, lineage.Control.DuplicateOpensUtc,
                        profiles = lineage.Control.Profiles.Select(p => new { p.Validity, p.ScenarioGate,
                            p.BreakoutWithoutCompletePairs, p.Contributions, events = p.Scenarios.Select(s =>
                                new { s.CandleId, s.AvailableUtc, s.ObservedBreakout, s.OrderingUnresolved, s.Exclusion }) }),
                        lineage.Links, c.Context.Turns, c.Context.Edges
                    }
                };
            }),
            runs = report.Runs.Select(r => new
            {
                r.Objective, r.Slot, routes = r.Routes.Select(l =>
                {
                    var d = l.Decision;
                    return new
                    {
                        l.Key, l.FirstBlocker, l.SelectedAt, l.Objective.Status, l.Objective.Selected?.Price,
                        references = l.Objective.Selected?.References.Select(x => x.Id),
                        path = Progress(d.Cuts, d.Entry, d.State),
                        targetContact = d.Last?.TargetContact?.AvailableAtUtc,
                        opposite = d.Last?.OppositeTake?.AvailableAtUtc,
                        origin = d.Last?.Origin?.Formation.Id, invalidation = d.Last?.Origin?.InvalidationUtc,
                        inversion = d.Last?.Continuation?.InversionUtc
                    };
                })
            }),
            report.AuthenticatedAvailability, report.OperationalSignal, report.EntryAuthorized,
            report.CanonicalAdmissionPermitted, report.GrantsStrategicProgression, report.HumanValidationRequired
        };
    }

    private static void VerifyV4(NasdaqV4Report r)
    {
        Assert.False(r.AuthenticatedAvailability || r.EntryAuthorized || r.OperationalSignal ||
            r.GrantsStrategicProgression || r.CanonicalAdmissionPermitted);
        Assert.True(r.HumanValidationRequired);
        var end = r.ExclusiveEndUtc;
        Assert.Equal(r.AsOfUtc >= end, r.AcquisitionClosed);
        Assert.All(r.Trace.Steps, s => Assert.True(s.AsOfUtc < end && s.AsOfUtc <= r.AsOfUtc));
        foreach (var c in r.Candidates)
        {
            Assert.True(c.Gate.Cross.AsOfUtc < end);
            Assert.Equal(c.Gate.Cross.AsOfUtc, c.Context.Baseline.Control.QueryUtc);
            Assert.All(c.Revisions, a => Assert.True(a.AvailableAtUtc < end));
            Assert.All(c.Independent?.Inversions ?? [], z => Assert.True(z.Formation < z.Inversion && z.Inversion < end));
            if (c.Order == "EqualCloseUnknownOrder" || c.Independent?.State == "InversionWithoutScOrder")
                Assert.False(c.Resolved);
        }
        foreach (var run in r.Runs)
        {
            var slot = run.Slot;
            Assert.Empty(slot.Keys.Intersect(r.Expired(run.Objective)));
            Assert.True(slot.Reserved == null || slot.Reserved < end);
            Assert.True(slot.Outcome?.EntryUtc == null || slot.Outcome.EntryUtc < end);
            if (slot.Outcome?.EntryUtc != null)
            {
                Assert.Equal(slot.Reserved!.Value.AddMinutes(1), slot.Outcome.EntryUtc);
                Assert.True(slot.Outcome.EntryEvidenceCloseUtc <= r.AsOfUtc);
            }
            if (slot.Reason == "ConflictingSetupEvidence") Assert.Null(slot.Outcome);
            Assert.Equal(r.Candidates.Select(c => c.Key), run.Routes.Select(l => l.Key));
            foreach (var route in run.Routes)
            {
                var candidate = r.Candidates.Single(c => c.Key == route.Key);
                var d = route.Decision;
                if (!candidate.Resolved) Assert.Empty(d.Cuts);
                Assert.All(d.Cuts, cut =>
                {
                    Assert.True(cut.AsOfUtc < end && cut.AsOfUtc <= r.AsOfUtc);
                    Assert.All(cut.Evidence, e => Assert.True(e.AvailableAtUtc <= cut.AsOfUtc));
                });
                if (d.Entry is not { } entry) continue;
                var branch = entry.Downstream.Branches.Single();
                Assert.Equal(entry.SignalCloseUtc, branch.FirstComplete?.Scan?.FirstRealignmentUtc);
                Assert.Equal(candidate.Reference.EvaluatedM5!.AvailableAtUtc, entry.Decision!.Scan!.Anchor.AtUtc);
                Assert.Equal(end, entry.Decision.Scan.Anchor.WindowCloseUtc);
                if (branch.Trigger.Kind == M5ConfirmationKind.StructuralChange)
                    Assert.Contains("ScInvalidationUndefined", entry.Blockers);
                if (entry.ActiveStop == null) Assert.Null(entry.Geometry);
                if (d.Supported) Assert.True(entry.Decision.Continuation!.Formation.FormationUtc < entry.AsOfUtc);
            }
        }
    }

    private static void MatchPublished(NasdaqV4Report research, JsonElement control, JsonElement m5)
    {
        Assert.Equal(control.GetProperty("horizon").GetDateTimeOffset(), research.AsOfUtc);
        Assert.Equal(control.GetProperty("hash").GetString(), research.PacketSha256);
        var frozen = m5.GetProperty("observations").EnumerateArray().ToArray();
        Assert.Equal(frozen.Select(x => x.GetProperty("key").GetString()), research.Candidates.Select(c => c.Key));
        foreach (var c in research.Candidates)
        {
            var prior = frozen.Single(x => x.GetProperty("key").GetString() == c.Key);
            Assert.Equal(prior.GetProperty("factors")[0].GetProperty("order").GetString(), c.Order);
            Assert.True(JsonElement.DeepEquals(prior.GetProperty("memory"), JsonSerializer.SerializeToElement(c.Memory, Json)), c.Key);
            Assert.True(JsonElement.DeepEquals(prior.GetProperty("independent"), JsonSerializer.SerializeToElement(c.Independent, Json)), c.Key);
        }
        foreach (var run in research.Runs)
        {
            var published = control.GetProperty("runs")[(int)run.Objective];
            Assert.True(JsonElement.DeepEquals(published.GetProperty("c"), JsonSerializer.SerializeToElement(run.Slot, Json)),
                $"{research.Day} {run.Objective} reservation or outcome changed.");
            foreach (var route in run.Routes.Where(l => research.Candidates.Single(c => c.Key == l.Key).Resolved))
            {
                var prior = published.GetProperty("routes").EnumerateArray().Single(x => x.GetProperty("key").GetString() == route.Key);
                var d = route.Decision;
                Assert.True(JsonElement.DeepEquals(prior.GetProperty("triggerAnchored"),
                    JsonSerializer.SerializeToElement(Progress(d.Cuts, d.Entry, d.State), Json)), $"{route.Key}/{run.Objective}");
            }
        }
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void IntegratedV4Development()
    {
        Read(Document(V4Name + "-protocol.md"), V4Protocol);
        var published = Days(ContinuationStudy, PublishedC);
        var memory = Days(Study, MemoryControl);
        var lines = new List<string>();
        var results = new List<(DateOnly Day, NasdaqV4Window Window, NasdaqV4Objective Objective,
            NasdaqResearchSimulationOutcome? Outcome)>();
        var counts = new int[4];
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
                // Keep the original management horizon even when acquisition stops at 11:00.
                var horizon = end;
                foreach (var c in market.M1.Candles.Where(c => c.OpenTimeUtc >= end))
                {
                    if (c.OpenTimeUtc != horizon || c.CloseTimeUtc != horizon.AddMinutes(1)) break;
                    horizon = c.CloseTimeUtc;
                }
                NasdaqV4Report ReplayV4(NasdaqV4Window window, DateTimeOffset at, NasdaqV4Market source) =>
                    NasdaqIntegratedV4.Replay(source, window, at, context =>
                        NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, hash));
                var research = ReplayV4(NasdaqV4Window.Research, horizon, market);
                var audited = ReplayV4(NasdaqV4Window.AuditedWindow, horizon, market);
                VerifyV4(research);
                VerifyV4(audited);
                MatchPublished(research, published[day], memory[day]);
                Assert.Equal(209, research.Trace.Steps.Count);
                Assert.Equal(179, audited.Trace.Steps.Count);
                Assert.Equal(research.Trace.Steps.Take(179).Select(s => s.AsOfUtc),
                    audited.Trace.Steps.Select(s => s.AsOfUtc));
                Assert.Equal(research.Candidates.Where(c => c.Gate.Cross.AsOfUtc < audited.ExclusiveEndUtc)
                    .Select(c => c.Key), audited.Candidates.Select(c => c.Key));
                counts[0] += research.Candidates.Length;
                counts[1] += research.Candidates.Count(c => c.Resolved);
                counts[2] += research.Candidates.Count(c => c.Order == "EqualCloseUnknownOrder");
                counts[3] += research.Candidates.Count(c => c.Independent?.State == "InversionWithoutScOrder");

                foreach (var r in new[] { research, audited })
                foreach (var run in r.Runs) results.Add((day, r.Window, run.Objective, run.Slot.Outcome));
                if (day == scope.Sessions[0])
                {
                    var at = prep.AddMinutes(37);
                    var trimmed = market with { M1 = Slice("M1", prep.AddHours(-6), at),
                        M5 = Slice("M5", prep.AddHours(-6), at), H4 = Slice("H4", scope.RawStart.AddHours(-3), at) };
                    var full = ReplayV4(NasdaqV4Window.AuditedWindow, at, market);
                    VerifyV4(full);
                    Assert.False(full.AcquisitionClosed);
                    Assert.Empty(full.Expired(NasdaqV4Objective.B));
                    Assert.Equal(JsonSerializer.Serialize(V4Evidence(full), Json),
                        JsonSerializer.Serialize(V4Evidence(ReplayV4(NasdaqV4Window.AuditedWindow, at, trimmed)), Json));
                    Assert.Throws<ArgumentException>(() => ReplayV4(NasdaqV4Window.Research, at.AddMinutes(1), trimmed));
                    Assert.Throws<ArgumentException>(() => NasdaqIntegratedV4.Replay(market,
                        NasdaqV4Window.Research, at, context =>
                        {
                            var prefix = NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, hash);
                            return prefix with { Rows = prefix.Rows.Select(x => x with
                                { AvailableAtUtc = x.AvailableAtUtc.AddTicks(1) }).ToArray() };
                        }));
                }
                foreach (var reservation in audited.Runs.Select(r => r.Slot.Reserved).OfType<DateTimeOffset>().Distinct())
                {
                    var partial = ReplayV4(NasdaqV4Window.AuditedWindow, reservation, market);
                    foreach (var run in audited.Runs.Where(r => r.Slot.Reserved == reservation))
                    {
                        var bounded = partial.Runs.Single(r => r.Objective == run.Objective);
                        Assert.Equal(run.Slot.Keys, bounded.Slot.Keys);
                        Assert.Equal(run.Slot.Reserved, bounded.Slot.Reserved);
                        Assert.Null(bounded.Slot.Outcome?.EntryUtc);
                        foreach (var key in run.Slot.Keys)
                        {
                            var frozen = run.Routes.Single(r => r.Key == key).Decision;
                            var earlier = bounded.Routes.Single(r => r.Key == key).Decision;
                            Assert.Equal(frozen.Entry!.Geometry, earlier.Entry!.Geometry);
                            Assert.Equal(frozen.Entry.ActiveStop!.Id, earlier.Entry.ActiveStop!.Id);
                            Assert.Equal(frozen.Entry.ProposedTarget!.SelectedIds, earlier.Entry.ProposedTarget!.SelectedIds);
                        }
                    }
                }
                lines.Add(JsonSerializer.Serialize(new { day, hash, horizon,
                    research = V4Evidence(research), audited = V4Evidence(audited) }, Json));
            }
        }
        Assert.Equal(new[] { 152, 51, 36, 42 }, counts);
        Assert.Equal(75, lines.Count);
        Assert.Equal(300, results.Count);
        var totals = results.GroupBy(x => (x.Window, x.Objective)).Select(g => new { g.Key.Window, g.Key.Objective,
            economics = IntegratedEconomics.Measure(g.Select(x => (x.Day, x.Outcome))) });
        lines.Add(JsonSerializer.Serialize(new { V4Protocol, PublishedC, MemoryControl, totals }, Json));
        var text = string.Join('\n', lines) + "\n";
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        output.WriteLine("Integrated V4 LF SHA-256 " + digest);
        var path = Document(V4Name + ".ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_V4_EXPORT") == "1")
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(text));
        }
        else Assert.Equal(Read(path, digest), text);
    }
}
