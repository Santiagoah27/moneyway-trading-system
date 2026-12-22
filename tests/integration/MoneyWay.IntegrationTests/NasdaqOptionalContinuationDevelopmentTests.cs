using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;
using static MoneyWay.Worker.NasdaqRetrospectiveDevelopmentCommand;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string ContinuationStudy = "nasdaq-optional-continuation-causal-m1-v1";
    private const string ContinuationSeal = "cacb2d1ef9c2aa40b8ad0741a638a1dc4f6b4be2aeb1a190f9e7e77e702cf066";
    private const string MemoryControl = "b7f8d736517dd4a82b5d0a2c66fea7da559275dcd17df005bfadff0dea483373";

    private static object Progress(IReadOnlyList<NasdaqDownstreamCut> cuts, NasdaqIntegratedEntryReport? entry,
        string state)
    {
        var attempt = cuts.FirstOrDefault(c => c.Scan?.Attempts.Count > 0)?.Scan?.Attempts[0];
        var decision = entry?.Decision ?? cuts.LastOrDefault();
        var support = decision?.Continuation;
        var formation = support?.Formation;
        var signal = decision?.Scan?.Attempts.FirstOrDefault(a => a.WindowEligible);
        return new
        {
            state, at = decision?.AsOfUtc, firstFvg = cuts.FirstOrDefault(c => c.Continuation != null)?.AsOfUtc,
            support = formation == null ? null : new
            {
                formation.Id, formation.SourceProvenance, formation.FormationUtc, formation.LowerBoundary,
                formation.UpperBoundary, state = support!.StateAt(decision!.AsOfUtc, false)
            },
            pullStart = attempt?.StartUtc, pull = attempt?.ObservedAtUtc, boundPull = signal?.ObservedAtUtc,
            observed = signal?.ConfirmedAtUtc, aligned = entry?.SignalCloseUtc, signal = entry?.Signal?.EvidenceId,
            stop = entry?.ActiveStop?.Id, sl = entry?.ActiveStop?.Price, tp = entry?.ProposedTarget?.TargetPrice,
            targets = entry?.ProposedTarget?.SelectedIds, entry?.Geometry, entry?.Blockers
        };
    }

    private static object Route(IntegratedExperimentLane lane, ContinuationDecision d)
    {
        var path = lane.Path;
        var source = path?.Source;
        var branch = path?.Branches.Single();
        var cuts = branch?.Cuts ?? [];
        var cancel = cuts.FirstOrDefault(c => c.TargetContact != null || c.OppositeTake != null ||
            c.Origin?.InvalidationUtc <= c.AsOfUtc || c.Continuation?.InversionUtc <= c.AsOfUtc);
        var signal = d.Last?.Scan?.FirstRealignmentUtc;
        var cut = d.Last?.AsOfUtc;
        if (path != null)
        {
            Assert.NotEmpty(d.Cuts);
            var active = path.Source.Replacement!.Anchor;
            var confirmed = path.Source.EvaluatedM5!;
            var late = path.Source with { EvaluatedM5 = confirmed with { AvailableAtUtc = confirmed.AvailableAtUtc.AddTicks(1) } };
            Assert.Equal("TriggerAvailabilityUnverified", NasdaqOptionalContinuation.Follow(
                lane with { Path = path with { Source = late } }, cuts[^1].AsOfUtc).State);
            var missing = cuts[0] with { Evidence = cuts[0].Evidence.Where(r => r.EvidenceId != active.EvidenceId).ToArray() };
            var broken = path with { Branches = [branch! with { Cuts = [missing] }] };
            Assert.Equal("MissingTriggerDependency", NasdaqOptionalContinuation.Follow(
                lane with { Path = broken }, cuts[0].AsOfUtc).State);
            Assert.Equal("TriggerArbitrationUnresolved", NasdaqOptionalContinuation.Follow(lane with
                { Path = path with { Source = path.Source with { DocumentaryReady = false } } }, cuts[0].AsOfUtc).State);
        }
        if (path != null && cut.HasValue)
        {
            Assert.DoesNotContain(d.State, new[] { "ActiveAnchorUnverified", "TriggerAvailabilityUnverified",
                "IncompleteOrDelayedEvidence", "MissingTriggerDependency" });
            var prefix = path with { Branches = [branch! with { Cuts = cuts.Take(d.Cuts.Length).ToArray() }] };
            var earlier = NasdaqOptionalContinuation.Follow(lane with { Path = prefix, Entry = null, Tp = null,
                Contact = null, Terminal = "Hidden" }, cut.Value);
            Assert.Equal(JsonSerializer.Serialize(Progress(d.Cuts, d.Entry, d.State), Json),
                JsonSerializer.Serialize(Progress(earlier.Cuts, earlier.Entry, earlier.State), Json));
            Assert.All(d.Cuts, c => Assert.All(c.Evidence, e => Assert.True(e.AvailableAtUtc <= c.AsOfUtc)));
            if (d.Entry != null)
            {
                Assert.True(signal == cut && signal > branch!.Trigger.ConfirmedAtUtc);
                Assert.True(!d.Supported || d.Last!.Continuation!.Formation.FormationUtc < signal);
                Assert.True(cancel == null || signal < cancel.AsOfUtc);
                if (signal == lane.Entry?.SignalCloseUtc) Assert.Equal(lane.Entry!.Geometry, d.Entry.Geometry);
            }
        }
        return new
        {
            lane.Key, trigger = branch?.Trigger.Kind, triggerId = branch?.MarketEvent.MarketEventId,
            origin = branch?.Trigger.OriginZone?.Formation.Id, branch?.TriggerValidity,
            closed = branch?.Trigger.ConfirmedAtUtc, available = source?.EvaluatedM5?.AvailableAtUtc,
            firstCut = cuts.FirstOrDefault()?.AsOfUtc, anchor = source?.Replacement?.Anchor.EvidenceId,
            target = new { lane.Objective.Status, lane.SelectedAt, lane.Objective.Selected?.Price, lane.Contact },
            cancellation = cancel?.AsOfUtc, cancel?.State, order = cancel == null ? "NoCancellation" :
                signal == null ? "StoppedWithoutAlignment" : signal == cancel.AsOfUtc ? "SameCut" : "EarlierAlignment",
            a = Progress(cuts, lane.Entry, lane.Terminal),
            b = d.Entry != null && !d.Supported ? "RequiredContinuationFvgUnavailableAtRealignment" : d.State,
            triggerAnchored = Progress(d.Cuts, d.Entry, d.State)
        };
    }

    private static object CompareContinuation(DateOnly day, string dataset, NasdaqH4PolicyReport report,
        NasdaqIntegratedTrace trace, CandleSeries post, NasdaqObservedCandle[] rows, DateTimeOffset horizon,
        JsonElement expected, JsonElement[] candidates, List<(DateOnly Day, string Label, NasdaqResearchSimulationOutcome? Outcome)> results)
    {
        var a = report.Runs.Single(r => r.Policy == NasdaqH4Policy.Contextual);
        var control = a.Reservation.Control;
        var lanes = NasdaqIntegratedComparisonV3Tests.ProjectArm(control, trace, post).GetProperty("rows").EnumerateArray().ToArray();
        var description = Describe(control.Arm, a, a, lanes, lanes.Length);
        Assert.True(JsonElement.DeepEquals(expected.GetProperty("description"), JsonSerializer.SerializeToElement(description, Json)));
        var milestones = expected.GetProperty("milestones").EnumerateArray().ToArray();
        Assert.Equal(candidates.Length, lanes.Length);
        for (var i = 0; i < lanes.Length; i++)
        {
            foreach (var field in new[] { "key", "fvg", "pullback", "aligned", "geometry" })
                Assert.True(JsonElement.DeepEquals(milestones[i].GetProperty(field), lanes[i].GetProperty(field)));
            var frozen = candidates[i].GetProperty("factors")[0].GetProperty("resolved").GetBoolean();
            Assert.Equal(candidates[i].GetProperty("key").GetString(), control.Lanes[i].Key);
            Assert.Equal(frozen, lanes[i].GetProperty("resolved").GetBoolean());
            if (!frozen) Assert.Null(control.Lanes[i].Path);
        }

        var objective = control.Arm == NasdaqIntegratedArm.B ? "A" : "B";
        var episode = trace.Steps[0].Episode;
        var prep = NasdaqIntegratedComparisonV3.Observe(dataset, day, episode.AsOfUtc, episode, null);
        var decisions = control.Lanes.Select(l => NasdaqOptionalContinuation.Follow(l, horizon)).ToArray();
        var routes = control.Lanes.Zip(decisions, Route).ToArray();
        var baseline = new ContinuationSlot(a.Result?.Reservation.ReservedAtUtc, a.FirstOrigins,
            a.Result?.Reason ?? "NoGeometry", a.Result?.Outcome, a.Reservation.Group?.Status.ToString());
        ContinuationSlot Project(bool required)
        {
            ContinuationSlot Run(NasdaqObservedCandle[] evidence, DateTimeOffset at) =>
                NasdaqOptionalContinuation.Reserve(day, prep, report, control, decisions, evidence, at, required);
            var full = Run(rows, horizon);
            if (full.Reserved is { } at)
            {
                var first = Run(rows.Where(r => r.AvailableAtUtc <= at).ToArray(), at);
                Assert.Equal(full.Reserved, first.Reserved);
                Assert.Equal(full.Keys, first.Keys);
                Assert.Null(first.Outcome?.EntryUtc);
            }
            Assert.False(full.CanonicalAdmissionPermitted || full.EntryAuthorized || full.OperationalSignal);
            return full;
        }
        var b = Project(true);
        var c = Project(false);
        Assert.Equal(b.Reserved, c.Reserved);
        Assert.Equal(b.Keys, c.Keys);
        if (b.Outcome?.EntryUtc != null) Assert.Equal("Retained", NasdaqIntegratedComparisonV3.Pair(b.Outcome, c.Outcome));
        foreach (var (label, slot) in new[] { ("A", baseline), ("B", b), ("C", c) })
            results.Add((day, objective + "/" + label, slot.Outcome));
        return new { objective, routes, a = baseline, b, c,
            ab = NasdaqIntegratedComparisonV3.Pair(baseline.Outcome, b.Outcome),
            ac = NasdaqIntegratedComparisonV3.Pair(baseline.Outcome, c.Outcome) };
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void OptionalContinuationDevelopment()
    {
        Read(Document(ContinuationStudy + "-protocol.md"), ContinuationSeal);
        var expected = Read(Document(Study + ".ndjson"), MemoryControl)
            .Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(s => JsonSerializer.Deserialize<JsonElement>(s))
            .Where(x => x.TryGetProperty("day", out _)).ToDictionary(x => x.GetProperty("day").Deserialize<DateOnly>());
        var lines = new List<string>();
        var results = new List<(DateOnly Day, string Label, NasdaqResearchSimulationOutcome? Outcome)>();
        var count = 0;
        var eligible = 0;
        foreach (var (scope, data) in Population())
        {
            var frames = data.Frames.ToDictionary(f => f.Timeframe, f => Project(f, 3, scope));
            foreach (var day in scope.Sessions)
            {
                var baseline = expected[day];
                var hash = baseline.GetProperty("hash").GetString()!;
                Assert.Equal(scope.PacketSha256 ?? "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b", hash);
                var prep = NasdaqRetrospectiveScope.Preparation(day);
                var horizon = baseline.GetProperty("horizon").GetDateTimeOffset();
                var candidates = baseline.GetProperty("observations").EnumerateArray().ToArray();
                count += candidates.Length;
                eligible += candidates.Count(c => c.GetProperty("factors")[0].GetProperty("resolved").GetBoolean());
                var runs = new List<object>();
                foreach (var (arm, report, trace, post) in Replay(day, scope, hash, frames, horizon))
                {
                    var rows = post.Candles.Concat(frames["M5"].Candles.Where(c =>
                        c.OpenTimeUtc >= prep.AddHours(-6) && c.CloseTimeUtc <= prep.AddMinutes(210))).Select(c =>
                        new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc:O}")).ToArray();
                    var original = baseline.GetProperty("sharedDownstream").EnumerateArray().Single(x =>
                        x.GetProperty("description").GetProperty("arm").GetString() == arm.ToString());
                    runs.Add(CompareContinuation(day, scope.DatasetId, report, trace, post, rows, horizon,
                        original, candidates, results));
                }
                lines.Add(JsonSerializer.Serialize(new { day, hash, horizon, runs }, Json));
            }
        }
        Assert.Equal(75, lines.Count);
        Assert.Equal(152, count);
        Assert.Equal(51, eligible);
        Assert.Equal(450, results.Count);
        Assert.Equal(-1m, results.Single(x => x.Day == new DateOnly(2026, 9, 4) && x.Label == "B/A").Outcome!.GrossR);
        var totals = results.GroupBy(s => s.Label).Select(g => new { g.Key,
            economics = IntegratedEconomics.Measure(g.Select(s => (s.Day, s.Outcome))) });
        lines.Add(JsonSerializer.Serialize(new { ContinuationSeal, MemoryControl, totals }, Json));
        var text = string.Join('\n', lines) + "\n";
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        output.WriteLine("Continuation LF SHA-256 " + digest);
        var path = Document(ContinuationStudy + ".ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_CONTINUATION_EXPORT") == "1")
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(text));
        }
        else Assert.Equal(Read(path, digest), text);
    }
}
