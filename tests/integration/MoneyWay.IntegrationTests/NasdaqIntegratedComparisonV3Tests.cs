using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.MarketData.Replay;
using MoneyWay.Application.StrategyDefinitions.Nasdaq;
using MoneyWay.Application.StrategyReplay;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;
using static MoneyWay.Worker.NasdaqRetrospectiveDevelopmentCommand;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqIntegratedComparisonV3Tests(Xunit.Abstractions.ITestOutputHelper output)
{
    private const string Seal = "80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }, MaxDepth = 128
    };

    private sealed record Dataset(string DatasetId, string Path, string PacketSha256, DateOnly[] Sessions,
        Dictionary<string, NasdaqRetrospectiveSourcePin> Sources);

    private static string Read(string path, string seal)
    {
        var content = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.Equal(seal, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(content))));
        return content;
    }

    private const string Name = "nasdaq-integrated-v3-causal-comparison-v1";
    private const string Protocol = "564c04fd8f414df940847e32db5f16546aa8a27d70b41f4fef1d91ae493b1a69";
    private const string Control = "31bb3ae05e22e46854d6422c734e65d42438ac1f673ce5a7a3e9101aa9a20c79";
    private const string Membership = "0375e0875ad19941265e47b711c99dfdfaa9b82bc6d04eb36b1e8b64b5cdccf5";

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void CompareFrozenDevelopment()
    {
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        var docs = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../..", "docs/research"));
        string P(string file) => Path.Combine(docs, file);
        Read(P(Name + "-protocol.md"), Protocol);
        Read(P("nasdaq-h4-structural-reference-lineage-v1.ndjson"),
            "08b1b9e26b1628ad6af48b5b5c56c7fc283f77d97504e063b362fb4fb43542ff");
        Read(P("nasdaq-integrated-development-v2-protocol.md"),
            "1a38ac1c718380aba591530daffd8b47db54e9c999e5f82632e7f87ad7ade913");
        using var inventory = JsonDocument.Parse(Read(P("nasdaq-integrated-development-v1.json"), Seal));
        var datasets = inventory.RootElement.GetProperty("population").Deserialize<Dataset[]>(Json)!;
        Dictionary<DateOnly, JsonElement> Index(string file, string hash) =>
            Read(P(file + ".ndjson"), hash).Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(l => JsonSerializer.Deserialize<JsonElement>(l)).ToDictionary(d => d.GetProperty("day").Deserialize<DateOnly>());
        var frozen = Index("nasdaq-integrated-development-v2", Control);
        var prior = Index("nasdaq-h4-causal-structural-turn-membership-v1", Membership);
        Assert.Equal(385, prior.Values.Sum(d => d.GetProperty("comparisons").GetArrayLength()));
        var lines = new List<string>();
        var keys = new HashSet<string>();
        var alternatives = new HashSet<string>();
        var totals = new List<(DateOnly Day, NasdaqIntegratedArm Arm, NasdaqResearchSimulationOutcome? Ab,
            NasdaqResearchSimulationOutcome? C)>();
        foreach (var dataset in datasets)
        {
            var hash = dataset.PacketSha256;
            var packet = JsonSerializer.Deserialize<Packet>(NasdaqEvidenceSources.ReadPinned(
                Path.Combine(root, dataset.Path), hash), Json)!;
            ValidateIdentity(packet);
            var scope = NasdaqRetrospectiveAuthorization.Load().Resolve(hash, packet.Sessions);
            Assert.Equal(dataset.Sessions, packet.Sessions);
            Assert.Equal(4, packet.Frames.Length);
            foreach (var frame in packet.Frames)
                Assert.Equal(dataset.Sources[frame.Timeframe], new NasdaqRetrospectiveSourcePin(frame.OriginalSha256, frame.MetadataSha256));
            var frames = packet.Frames.ToDictionary(f => f.Timeframe, f => Project(f, 3, scope));
            var controls = new[] { 0, 2 }.Select(offset => Project(packet.Frames.Single(f => f.Timeframe == "H1"), offset, scope)).ToArray();
            foreach (var day in dataset.Sessions)
            {
                var a = frozen[day];
                var h = prior[day];
                Assert.Equal(hash, a.GetProperty("hash").GetString());
                Assert.Equal(hash, h.GetProperty("packet").GetString());
                Assert.Equal(dataset.DatasetId, h.GetProperty("datasetId").GetString());
                var prep = NasdaqRetrospectiveScope.Preparation(day);
                var counts = controls.Select(s => s.Candles.Count(c => c.OpenTimeUtc >= prep.AddHours(-15) && c.CloseTimeUtc <= prep)).ToArray();
                Assert.Equal(counts, a.GetProperty("controls").Deserialize<int[]>());
                var result = Replay(day, scope, hash, frames, a, h);
                foreach (var gate in result.Gates)
                {
                    Assert.True(keys.Add(gate.Key));
                    if (gate.Cross.OppositeAlternatives.Length > 0)
                    {
                        Assert.False(gate.Passed);
                        alternatives.Add(gate.Key);
                    }
                }
                totals.AddRange(result.Totals);
                lines.Add(JsonSerializer.Serialize(result.Trace, Json));
            }
        }
        Assert.Equal(64, lines.Count);
        Assert.Equal(136, keys.Count);
        Assert.Equal(5, alternatives.Count);
        object Summary(IEnumerable<(DateOnly Day, NasdaqIntegratedArm Arm, NasdaqResearchSimulationOutcome? Ab,
            NasdaqResearchSimulationOutcome? C)> sample) => new
        {
            ab = IntegratedEconomics.Measure(sample.Select(x => (x.Day, x.Ab))),
            c = IntegratedEconomics.Measure(sample.Select(x => (x.Day, x.C)))
        };
        lines.Add(JsonSerializer.Serialize(new { experiment = NasdaqIntegratedComparisonV3.Id, Protocol, Control,
            Membership, metrics = totals.GroupBy(x => x.Arm).Select(g => new { configuration = g.Key,
                total = Summary(g), months = g.GroupBy(x => x.Day.Month).Select(m => new { month = m.Key, metrics = Summary(m) }) }) }, Json));
        var text = string.Join('\n', lines) + "\n";
        var digest = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
        output.WriteLine("Integrated comparison LF SHA-256 " + digest);
        var path = P(Name + ".ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_COMPARISON_EXPORT") == "1")
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(text));
        }
        else Assert.Equal(Read(path, digest), text);
    }

    private sealed record Session(object Trace, IntegratedH4Gate[] Gates,
        (DateOnly Day, NasdaqIntegratedArm Arm, NasdaqResearchSimulationOutcome? Ab, NasdaqResearchSimulationOutcome? C)[] Totals);

    private static Session Replay(DateOnly day, NasdaqRetrospectiveScope scope, string hash,
        Dictionary<string, CandleSeries> frames, JsonElement baseline, JsonElement previous)
    {
        var prep = NasdaqRetrospectiveScope.Preparation(day);
        var end = prep.AddMinutes(210);
        var limit = new[] { prep.AddHours(16), scope.RawEnd.AddHours(-3) }.Min();
        CandleSeries Slice(string key, DateTimeOffset from, DateTimeOffset until)
        {
            var s = frames[key];
            return new(s.ProviderId, s.Symbol, s.Timeframe, s.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= until));
        }
        var request = new NasdaqConditionalLifecycleRequest(day, end, Slice("H1", prep.AddHours(-15), prep),
            Slice("M5", prep.AddHours(-6), end), Slice("M1", prep.AddHours(-6), end),
            $"{scope.DatasetId} | {hash} | ADR0030 | offset 3h");
        var post = Slice("M1", prep.AddHours(-6), limit);
        var cursor = new CanonicalMultiTimeframeReplayCursor([request.H1, request.M5, request.M1,
            Slice("H4", scope.RawStart.AddHours(-3), end)]);
        var prefixes = new List<NasdaqIntegratedPrefix>();
        while (cursor.TryAdvance(out var frame) && frame!.AsOfUtc < end)
        {
            if (frame.AsOfUtc < prep) continue;
            var context = new CreateStrategyReplayContextUseCase().ExecuteCanonical(MoneyWayNasdaqStrategyDefinition.Instance, frame);
            prefixes.Add(NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, hash));
        }
        // The 08:30 snapshot closes the last pre-window bar. Eligibility requires expectedMinutes > 0.
        var opening = prep.AddMinutes(30);
        Assert.Equal(210, prefixes.Count);
        var trace = NasdaqIntegratedCausalLifecycle.Run(day, new(NasdaqIntegratedCoverage.StrictDevelopment), end,
            prefixes.Where(p => p.AsOfUtc != opening));
        var complete = request.H1.Candles.Count == 15 && request.M1.Candles.Count == 570 &&
            request.M5.Candles.Count == 114 && trace.Steps.Count == 209 && trace.Stop == "ExclusiveWindowEnd";
        Assert.True(complete, $"{day}: {trace.Stop}");
        var horizon = baseline.GetProperty("horizon").GetDateTimeOffset();
        var observations = post.Candles.Concat(request.M5.Candles).Select(c =>
            new NasdaqObservedCandle(c, c.CloseTimeUtc, $"{c.Timeframe}/{c.OpenTimeUtc:O}")).ToArray();
        var contexts = new SortedDictionary<DateTimeOffset, object>();
        var cached = new Dictionary<(DateTimeOffset, string?), IntegratedH4Cut>();
        IntegratedH4Cut At(DateTimeOffset at, IntegratedH4Gate? gate)
        {
            if (cached.TryGetValue((at, gate?.Key), out var cut)) return cut;
            Assert.True(at >= prep && at <= horizon && (gate == null || gate.Cross.AsOfUtc <= at));
            var episode = prefixes.FirstOrDefault(p => p.AsOfUtc == at)?.Episode;
            if (episode == null)
            {
                var rows = frames["H4"].Candles.Where(c => c.CloseTimeUtc <= at).Select(c =>
                {
                    var raw = c.OpenTimeUtc.AddHours(3).ToUnixTimeSeconds();
                    return new NasdaqH4Source(raw, new(c, c.CloseTimeUtc, $"H4/{raw}"));
                }).ToArray();
                episode = NasdaqH4ReceiptCompatibility.Compare(day, at, H4ClockBasis.DevelopmentNominalPlusThree,
                    rows, hash, null).Episode;
            }
            if (!contexts.ContainsKey(episode.ExpectedCloseUtc))
            {
                var h = NasdaqH4CausalStructuralTurnMembership.Evaluate(scope.DatasetId, day, episode, at);
                contexts.Add(episode.ExpectedCloseUtc, new { episode.RequiredBars, episode.Blocker, h.E, h.F,
                    h.PriorOpposition, h.IndependentOpposition, h.Turns, h.Edges,
                    sources = episode.Sources.Select(s => new { s.Observation.EvidenceId,
                        s.Observation.Candle.OpenTimeUtc, s.Observation.Candle.CloseTimeUtc, s.Observation.AvailableAtUtc }) });
            }
            var probe = gate == null ? null : new NasdaqH4DirectionProbe(gate.Side, gate.Cross.AsOfUtc, gate.Key);
            cut = NasdaqIntegratedComparisonV3.Observe(scope.DatasetId, day, at, episode, probe);
            cached.Add((at, gate?.Key), cut);
            return cut;
        }

        var arms = new List<object>();
        var totals = new List<(DateOnly, NasdaqIntegratedArm, NasdaqResearchSimulationOutcome?, NasdaqResearchSimulationOutcome?)>();
        var preparation = At(prep, null);
        IntegratedH4Gate[]? common = null;
        foreach (var arm in new[] { NasdaqIntegratedArm.B, NasdaqIntegratedArm.C })
        {
            var comparison = NasdaqIntegratedComparisonV3.Run(scope.DatasetId, arm, trace, prefixes, observations, horizon, hash);
            Assert.False(comparison.EntryAuthorized || comparison.CanonicalAdmissionPermitted ||
                comparison.GrantsStrategicProgression || comparison.OperationalSignal);
            Assert.Equal(JsonSerializer.Serialize(preparation, Json), JsonSerializer.Serialize(comparison.Preparation, Json));
            var diagnostic = comparison.Diagnostic;
            var filtered = comparison.Filtered;
            var a = baseline.GetProperty("arms")[(int)arm];
            var b = ProjectArm(diagnostic, trace, post);
            // V2 writes the projected element inside a second serialization (including escaped UTC offsets).
            Assert.Equal(a.GetRawText(), JsonSerializer.Serialize(b, Json));
            var c = ProjectArm(filtered, trace, post);
            var byKey = comparison.Gates.ToDictionary(g => g.Key);
            if (common == null)
            {
                common = comparison.Gates;
                foreach (var old in previous.GetProperty("comparisons").EnumerateArray())
                {
                    var g = byKey[old.GetProperty("id").GetString()!];
                    var at = old.GetProperty("at").GetDateTimeOffset();
                    var stage = old.GetProperty("stage").GetString();
                    var check = At(at, stage == "Preparation" ? null : g);
                    var expected = old.GetProperty("comparison").GetProperty("results")[1];
                    Assert.Equal(expected.GetProperty("e").GetString(), check.E.ToString());
                    Assert.Equal(expected.GetProperty("f").GetString(), check.F.ToString());
                    if (stage == "Cross")
                    {
                        Assert.Equal(old.GetProperty("side").GetString(), g.Side.ToString());
                        Assert.Equal(JsonSerializer.Serialize(check, Json), JsonSerializer.Serialize(g.Cross, Json));
                    }
                }
            }
            else Assert.Equal(JsonSerializer.Serialize(common, Json), JsonSerializer.Serialize(comparison.Gates, Json));

            var retained = c.GetProperty("rows").EnumerateArray().ToDictionary(r => r.GetProperty("key").GetString()!);
            var pairs = new List<object>();
            foreach (var row in b.GetProperty("rows").EnumerateArray())
            {
                var key = row.GetProperty("key").GetString()!;
                var gate = byKey[key];
                Assert.Equal(gate.Passed, retained.ContainsKey(key));
                Assert.Equal(row.GetProperty("known").GetDateTimeOffset(), gate.Cross.AsOfUtc);
                var stages = new List<object>();
                void Stage(string name, DateTimeOffset? when, string branches)
                {
                    if (when is { } time) stages.Add(new { name, branches, evidence = At(time, gate) });
                }
                var shared = gate.Passed ? "ABC" : "AB";
                foreach (var name in new[] { "confirmation", "fvg", "pullback", "aligned" })
                    Stage(name, row.GetProperty(name).Deserialize<DateTimeOffset?>(), shared);
                if (row.GetProperty("geometry").ValueKind == JsonValueKind.Object)
                    Stage("decision", row.GetProperty("aligned").GetDateTimeOffset(), shared);
                void SessionCuts(JsonElement lane, NasdaqIntegratedOutcomeReport? simulation, string branch)
                {
                    if (!lane.GetProperty("attempt").GetBoolean()) return;
                    Stage("reservation", simulation!.Reservation.ReservedAtUtc, branch);
                    Stage("entryEvidence", simulation.Outcome?.EntryEvidenceCloseUtc, branch);
                    if (simulation.Outcome?.EntryUtc != null)
                        Stage("outcome", simulation.Outcome.ExitEvidenceCloseUtc ?? horizon, branch);
                }
                SessionCuts(row, diagnostic.Simulation, "AB");
                if (gate.Passed)
                {
                    var kept = retained[key];
                    foreach (var field in row.EnumerateObject().Where(p => p.Name is not ("result" or "attempt")))
                        Assert.Equal(field.Value.GetRawText(), kept.GetProperty(field.Name).GetRawText());
                    SessionCuts(kept, filtered.Simulation, "C");
                }
                pairs.Add(new { key, controlTerminal = row.GetProperty("terminal"),
                    experimentalTerminal = gate.Passed ? retained[key].GetProperty("terminal").GetString() : $"H4/{gate.Decision}",
                    gate.FirstDivergenceUtc, stages });
            }
            var control = diagnostic.Simulation?.Outcome;
            var experimental = filtered.Simulation?.Outcome;
            totals.Add((day, arm, control, experimental));
            var first = comparison.Gates.Where(g => !g.Passed).Select(g => g.FirstDivergenceUtc).Min();
            arms.Add(new { configuration = arm, aEqualsB = true, firstDivergenceUtc = first,
                firstReasons = comparison.Gates.Where(g => !g.Passed && g.FirstDivergenceUtc == first).Select(g => new { g.Key, g.Decision }),
                ab = b, c, pairs, tradeChange = NasdaqIntegratedComparisonV3.Pair(control, experimental) });
        }
        return new(new { day, scope.DatasetId, hash, horizon, preparation, contexts, gates = common, arms },
            common!, totals.ToArray());
    }

    // Reproduce the complete frozen V2 wire format for exact comparison, including null fields.
    internal static JsonElement ProjectArm(IntegratedExperimentResult run, NasdaqIntegratedTrace trace, CandleSeries post)
    {
        var arm = run.Arm;
        var simulation = run.Simulation;
        var reserved = simulation?.Reservation.ReservedAtUtc;
        var outcome = simulation?.Outcome;
        var rows = new List<object>();
        foreach (var lane in run.Lanes)
        {
            var group = trace.Steps.SelectMany(s => s.References.Where(r => r.CandidateId == lane.Key)
                .Select(r => (s.AsOfUtc, Ref: r))).ToArray();
            var first = group[0].Ref;
            var last = group[^1].Ref;
            var branch = lane.Path?.Branches.Single();
            var entry = lane.Entry;
            var confirmed = group.FirstOrDefault(x => x.Ref.Replacement is { Compatible: true, Claims.Count: > 0 }).Ref;
            var attempt = entry?.Geometry != null && entry.AsOfUtc == reserved;
            var anchors = group.Where(x => x.Ref.Replaced).Select(x => new
                { x.AsOfUtc, anchor = x.Ref.Replacement?.Anchor.Candle.OpenTimeUtc });
            var target = lane.Objective.Selected;
            var cuts = branch?.Cuts ?? [];
            var aligned = entry?.SignalCloseUtc;
            rows.Add(new
            {
                lane.Key, first.Category, first.Price, crossing = first.Crossing!.Candle.OpenTimeUtc,
                known = first.Crossing.AvailableAtUtc, first.Preparation, first.Window, first.Episode,
                original = last.OriginalAnchor?.Candle.OpenTimeUtc, anchors,
                active = last.Replacement?.Anchor.Candle.OpenTimeUtc, last.DemonstratedIntervals,
                structural = last.Progress != "StructuralAvailabilityUnavailable" && last.Replacement != null,
                confirmed = confirmed != null, confirmation = confirmed?.EvaluatedM5?.AvailableAtUtc,
                claims = confirmed?.Replacement?.Claims.Select(x => x.Id),
                arbitration = confirmed?.Replacement?.Arbitration.Reason,
                resolved = group.Any(x => x.Ref.DocumentaryReady), trigger = branch?.Trigger.Kind,
                branch?.TriggerValidity, marketEvent = branch?.MarketEvent.MarketEventId,
                objective = new { lane.Objective.Status, lane.SelectedAt, target?.Price,
                    ids = target?.References.Select(r => r.Id), lane.Contact },
                fvg = cuts.FirstOrDefault(c => c.Continuation != null)?.AsOfUtc,
                pullback = cuts.FirstOrDefault(c => c.Scan?.Attempts.Count > 0)?.AsOfUtc,
                aligned, stop = entry?.ActiveStop, lane.Tp, entry?.Geometry, lane.Terminal, attempt,
                result = attempt ? simulation!.Reason : null,
                transitions = cuts.Where((c, i) => i == 0 || cuts[i - 1].State != c.State)
                    .Select(c => new { c.AsOfUtc, c.State, zone = c.Continuation?.Formation.Id }),
                blockers = (lane.Path?.Source ?? last).Blockers.Concat(entry?.Blockers ?? []).Distinct()
            });
        }
        return JsonSerializer.SerializeToElement(new { arm, run.ConfigurationId, rows, reserved,
            simulation?.Reason, outcome, excursion = Excursion(outcome, post) }, Json);
    }

    private static object? Excursion(NasdaqResearchSimulationOutcome? trade, CandleSeries minutes)
    {
        if (trade?.EntryPrice is not { } price || trade.ExitEvidenceCloseUtc is not { } exit) return null;
        var bars = minutes.Candles.Where(c => c.OpenTimeUtc >= trade.EntryUtc && c.CloseTimeUtc < exit).ToArray();
        if (bars.Length == 0) return null;
        var buy = trade.Direction == M5FvgDirection.Bullish;
        return new { minutes = bars.Length, mfe = bars.Max(c => buy ? c.High - price : price - c.Low),
            mae = bars.Max(c => buy ? price - c.Low : c.High - price) };
    }
}
