using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Worker.NasdaqControlledRetrospectiveManifest;
using static MoneyWay.Worker.NasdaqExposedBenchmark;

namespace MoneyWay.Worker;

// Separate from both the Development runner and the earlier signed Consolidated study.
internal static class NasdaqExposedBenchmarkCommand
{
    internal const string Scope = "f998756cfd9237c3a2da0c23500990f94871318eff3831072ac4e5c8a152456e";
    internal const string Screen = "1ff3014981942cb43ab5e81b3debef1e7a78550856a1b15b21e0653584e5ec03";
    internal const string Protocol = "245775a4a39dfcfdabcac47fcfba943180528fbae4c9ede827cbd71b481012c2";
    private const string Original = "99099ddc7e387a2c204fd350bd99a2adfdd1ecdaa9700f982798beff79cac217";
    private const string Input = "C:/MoneyWay/session/nasdaq-controlled-retrospective-stage1-r3-b4f3ef35ad7d/sealed";
    private const string Base = "C:/MoneyWay/session/nasdaq-v5-exposed-benchmark-v1-r2-80d46c836dfc";
    private static readonly string[] Ids = ["2022", "2023", "2024", "jan-sep-2025", "oct-dec-2025"];
    private static readonly JsonSerializerOptions Options = new(Json) { AllowDuplicateProperties = false };
    internal sealed record Payload(string Classification, string Approval, string Cohort, DateOnly Day,
        string? Previous, V5EconomicRow[] Rows, TargetDivergence[] Divergences);
    internal sealed record Checkpoint(string Hash, Payload Payload);
    internal static string Digest<T>(T value) => NasdaqEvidenceSources.Hash(JsonSerializer.SerializeToUtf8Bytes(value, Options));
    internal static string Destination(string key) => Path.GetFullPath(Path.Combine(Base, "results", key));

    internal static ControlledApprovalEvidence Authorize(ControlledOwnerTrust trust, byte[] record, byte[] signature)
    {
        var binary = ControlledExecutable.Current();
        var approval = trust.Verify(record, signature, Scope, binary, "summary", Destination("summary"));
        foreach (var id in Ids) trust.Verify(record, signature, Scope, binary, id, Destination(id));
        return approval;
    }

    internal static ControlledCohort[] Select(ControlledAuthorization authorization)
    {
        Validate(authorization);
        var selected = Ids.Select(id => authorization.Cohorts.Single(c => c.Id == id)).ToArray();
        if (selected.Sum(c => c.Sessions.Length) != 1038 || selected.Sum(c => c.Shards.Length) != 16 ||
            selected.SelectMany(c => c.Sessions).Any(d => d.Year is < 2022 or > 2025 ||
                NasdaqRetrospectiveScope.IsProtected(d)))
            throw new ArgumentException("Exposed benchmark calendar mismatch.");
        return selected;
    }

    internal static int Execute(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            if (args.Length != 1) throw new ArgumentException("No input, date or destination overrides permitted.");
            var verified = Authorize(ControlledOwnerTrust.FromWindows(), NasdaqEvidenceSources.Read(Base + "/owner-approval.json"),
                NasdaqEvidenceSources.Read(Base + "/owner-approval.sig"));
            var revision = JsonSerializer.Deserialize<JsonElement>(NasdaqEvidenceSources.ReadPinned(Base + "/revision.json", Scope));
            if (revision.GetProperty("originalScopeSha256").GetString() != Screen ||
                revision.GetProperty("classification").GetString() != Classification ||
                revision.GetProperty("protocolSha256").GetString() != Protocol)
                throw new InvalidDataException("Unexpected diagnostic amendment.");
            var scope = JsonSerializer.Deserialize<JsonElement>(NasdaqEvidenceSources.ReadPinned(Base + "/scope.json", Screen));
            if (scope.GetProperty("classification").GetString() != Classification ||
                scope.GetProperty("priorManifestSha256").GetString() != Original ||
                scope.GetProperty("freezeSha256").GetString() != NasdaqV5EconomicRunner.FreezeSha256 ||
                scope.GetProperty("independentProtocolSha256").GetString() != NasdaqV5EconomicRunner.ProtocolSha256 ||
                scope.GetProperty("protocolSha256").GetString() != Protocol)
                throw new InvalidDataException("Unexpected economic scope.");
            var freeze = JsonSerializer.Deserialize<JsonElement>(
                NasdaqEvidenceSources.ReadPinned(Base + "/freeze.json", NasdaqV5EconomicRunner.FreezeSha256));
            NasdaqEvidenceSources.ReadPinned(Base + "/protocol.md", Protocol);
            VerifyEngines(freeze);
            var cohorts = Select(JsonSerializer.Deserialize<ControlledAuthorization>(
                NasdaqEvidenceSources.ReadPinned(Input + "/execution-manifest.json", Original), Options)!);
            var summary = Destination("summary");
            var lease = Path.Combine(summary, ".lease");
            NasdaqSessionLiquidityResearchCommand.Guard(lease);
            using var exclusive = File.Open(lease, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            WriteOnce(Path.Combine(summary, "binding.json"), new { Classification, Scope, verified });
            var passes = new List<List<Checkpoint>>();
            foreach (var pass in new[] { 1, 2 })
            {
                var all = new List<Checkpoint>();
                passes.Add(all);
                foreach (var cohort in cohorts)
                {
                    var directory = Path.Combine(Destination(cohort.Id), "pass-" + pass);
                    NasdaqSessionLiquidityResearchCommand.Guard(directory);
                    Directory.CreateDirectory(directory);
                    var prefix = ReadPrefix(directory, cohort, verified.RecordSha256);
                    if (prefix.Count != cohort.Sessions.Length)
                    {
                        var log = Path.Combine(directory, "access.ndjson");
                        NasdaqSessionLiquidityResearchCommand.Guard(log);
                        var request = new
                        {
                            Classification, Scope, Original, verified, pass, cohort.Id, priorCompleted = prefix.Count,
                            requestedMaxSessions = 20, intendedArtifacts = cohort.Shards.SelectMany(s => s.Frames
                                .SelectMany(f => new[] { f.Original, f.Metadata }).Append(s.Packet)).ToArray()
                        };
                        File.AppendAllText(log, JsonSerializer.Serialize(request, Options) + "\n");
                        var calendars = scope.GetProperty("cohorts").EnumerateArray()
                            .Single(g => g.GetProperty("id").GetString() == cohort.Id).GetProperty("screens");
                        Batch(cohort, calendars, directory, prefix, verified.RecordSha256);
                        output.WriteLine($"{Classification} pass {pass}, {cohort.Id}: {prefix.Count}/{cohort.Sessions.Length}");
                        return 0;
                    }
                    if (pass == 2)
                    {
                        var reference = ReadPrefix(Path.Combine(Destination(cohort.Id), "pass-1"), cohort, verified.RecordSha256);
                        if (!prefix.Select(r => r.Hash).SequenceEqual(reference.Select(r => r.Hash)))
                            throw new InvalidDataException("Replay diverged. Preserve both runs.");
                    }
                    all.AddRange(prefix);
                }
            }
            var prefixOnly = scope.GetProperty("prefixOnly").Deserialize<DateOnly[]>()!;
            var dates = NasdaqV4EconomicRunner.ProposedDates();
            var first = Digest(Report(passes[0], prefixOnly, dates));
            var report = Report(passes[1], prefixOnly, dates);
            var second = Digest(report);
            if (first != second) throw new InvalidDataException("Economic summary mismatch.");
            WriteOnce(Path.Combine(summary, "benchmark.json"), report);
            WriteOnce(Path.Combine(summary, "complete.json"), new { Classification, Scope, verified, first, second });
            output.WriteLine($"Two matching exposed replays: {second}");
            return 0;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or InvalidDataException
            or IOException or JsonException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        {
            error.WriteLine($"Exposed benchmark blocked: {ex.Message}");
            return 2;
        }
    }

    internal static void VerifyEngines(JsonElement freeze)
    {
        var ids = freeze.GetProperty("controls").Deserialize<string[]>()!.Concat(freeze.GetProperty("configurations")
            .EnumerateArray().Select(x => x.GetProperty("id").GetString()!)).ToHashSet();
        if (freeze.GetProperty("id").GetString() != NasdaqIntegratedV5.Id ||
            Windows.SelectMany(Labels).Any(label => !ids.Contains(label)))
            throw new InvalidDataException("Unknown economic arm.");
    }

    internal static object Report(IEnumerable<Checkpoint> records, DateOnly[] prefixOnly, DateOnly[] dates)
    {
        var rows = records.SelectMany(r => r.Payload.Rows).ToList();
        foreach (var day in prefixOnly)
        foreach (var window in Windows)
            rows.AddRange(Unavailable(day, Scope, window, NasdaqRetrospectiveScope.Preparation(day)
                .AddMinutes(window == NasdaqV4Window.AuditedWindow ? 180 : 210), "PrefixOnly"));
        var plans = new[] { 5, 10 }.Where(n => n <= dates.Length)
            .Select(n => ResearchBlockPlan.Generate(new(n, 49999, 20261203, 0.05m, 0), dates)).ToArray();
        return Summarize(dates, rows.OrderBy(r => r.Source.Day).ToArray(), Scope, plans,
            records.SelectMany(r => r.Payload.Divergences).ToArray());
    }

    private static void Batch(ControlledCohort cohort, JsonElement screens, string directory, List<Checkpoint> prefix,
        string approval)
    {
        var series = LoadSealedCohort(cohort);
        var packet = Digest(cohort.Shards);
        var start = cohort.Shards[0].RawStart.AddHours(-3);
        NasdaqV4Market Market(DateOnly day) => MarketFor(cohort.Id, packet, day, series);
        foreach (var window in Windows)
        {
            var cutoff = window == NasdaqV4Window.AuditedWindow ? 180 : 210;
            var expected = screens.EnumerateArray().Single(s => s.GetProperty("offset").GetInt32() == 3 &&
                s.GetProperty("cutoffMinutes").GetInt32() == cutoff).GetProperty("calendarSha256").GetString();
            if (CalendarHash(cohort.Sessions.Select(day => Inspect(Market(day), start, window))) != expected)
                throw new InvalidDataException("Recomputed strict coverage differs from approved metadata.");
        }
        foreach (var day in cohort.Sessions.Skip(prefix.Count).Take(20))
        {
            Checkpoint checkpoint;
            try
            {
                checkpoint = Evaluate(Market(day), start, approval, prefix.LastOrDefault()?.Hash);
            }
            catch (UnverifiedPair failure)
            {
                WriteOnce(Path.Combine(directory, "blocked-divergence.json"), new { approval, Scope, failure.Evidence });
                throw;
            }
            WriteOnce(SessionPath(directory, day), checkpoint);
            prefix.Add(checkpoint);
            if (day == new DateOnly(2022, 1, 5)) break; // Inspect the first incident before advancing.
        }
    }

    internal static Checkpoint Evaluate(NasdaqV4Market market, DateTimeOffset start, string approval, string? previous)
    {
        var divergences = new List<TargetDivergence>();
        var rows = Windows.SelectMany(w => Replay(market, start, w, divergences)).ToArray();
        var item = new Payload(Classification, approval, market.Dataset, market.Day, previous, rows, divergences.ToArray());
        VerifyPairEvidence(item);
        return new(Digest(item), item);
    }

    internal static NasdaqV4Market MarketFor(string cohort, string packet, DateOnly day,
        Dictionary<string, CandleSeries> frames)
    {
        var prep = NasdaqRetrospectiveScope.Preparation(day);
        CandleSeries Slice(string key, DateTimeOffset from, DateTimeOffset until)
        {
            var source = frames[key];
            var list = source.Candles;
            int low = 0, high = list.Count;
            while (low < high)
            {
                var mid = low + (high - low) / 2;
                if (list[mid].OpenTimeUtc < from) low = mid + 1;
                else high = mid;
            }
            return new(source.ProviderId, source.Symbol, source.Timeframe,
                list.Skip(low).TakeWhile(c => c.CloseTimeUtc <= until));
        }
        return new(cohort, day, packet, Slice("H4", DateTimeOffset.MinValue, prep.AddMinutes(210)),
            Slice("H1", prep.AddHours(-15), prep), Slice("M5", prep.AddHours(-6), prep.AddMinutes(210)),
            Slice("M1", prep.AddHours(-6), prep.AddHours(16)));
    }

    private static Dictionary<string, CandleSeries> LoadSealedCohort(ControlledCohort cohort)
    {
        // Same packet contract as the controlled replay. Only one cohort and one projection in memory.
        var groups = new Dictionary<string, List<CandleSeries>>();
        foreach (var shard in cohort.Shards)
        {
            foreach (var pin in shard.Frames)
            {
                Verify(Input, pin.Metadata);
                Verify(Input, pin.Original);
            }
            var packet = JsonSerializer.Deserialize<ControlledPacket>(Read(Input, shard.Packet), Options)!;
            if (packet.Schema != "moneyway.controlled-retrospective-raw.v1" || packet.Exposure != Mode ||
                packet.Provider != "OANDA Global Markets Limited" || packet.Server != "OANDA_Global-Demo-1" ||
                packet.Symbol != "US100" || !packet.Demo || packet.ClockRepresentation != "UnshiftedCopyRatesRangeIntegers" ||
                packet.Frames.Length != 4 || !shard.Frames.Select(f => f.Timeframe).ToHashSet()
                    .SetEquals(packet.Frames.Select(f => f.Timeframe)))
                throw new InvalidDataException("Unrecognized historical packet.");
            foreach (var frame in packet.Frames)
            {
                var pin = shard.Frames.Single(f => f.Timeframe == frame.Timeframe);
                if (frame.OriginalSha256 != pin.Original.Sha256 || frame.MetadataSha256 != pin.Metadata.Sha256 ||
                    frame.Bars.Length == 0 || frame.Bars.Zip(frame.Bars.Skip(1)).Any(p => p.First.OriginalTime >= p.Second.OriginalTime))
                    throw new InvalidDataException("Original identity or ordering mismatch.");
                if (!groups.TryGetValue(frame.Timeframe, out var parts)) groups.Add(frame.Timeframe, parts = []);
                parts.Add(NasdaqRetrospectiveDevelopmentCommand.Project(frame, 3,
                    new(cohort.Id, shard.RawStart, shard.RawEnd, cohort.Sessions, null, null)));
            }
        }
        return groups.ToDictionary(g => g.Key, g => new CandleSeries(g.Value[0].ProviderId,
            g.Value[0].Symbol, g.Value[0].Timeframe, g.Value.SelectMany(s => s.Candles)));
    }

    private static List<Checkpoint> ReadPrefix(string directory, ControlledCohort cohort, string approval)
    {
        var result = new List<Checkpoint>();
        NasdaqSessionLiquidityResearchCommand.Guard(directory);
        foreach (var file in Directory.GetFiles(directory, "session-*.json").Order(StringComparer.Ordinal))
        {
            if (result.Count >= cohort.Sessions.Length || file != SessionPath(directory, cohort.Sessions[result.Count]))
                throw new InvalidDataException("Unexpected checkpoint or missing prefix.");
            result.Add(Decode(NasdaqEvidenceSources.Read(file), cohort.Id, cohort.Sessions[result.Count],
                Digest(cohort.Shards), approval, result.LastOrDefault()?.Hash));
        }
        return result;
    }

    internal static Checkpoint Decode(byte[] data, string cohort, DateOnly day, string packet, string approval, string? previous)
    {
        var row = JsonSerializer.Deserialize<Checkpoint>(data, Options)!;
        var p = row.Payload;
        if (p.Classification != Classification || p.Cohort != cohort || p.Day != day ||
            p.Approval != approval || p.Previous != previous || row.Hash != Digest(p) ||
            !p.Rows.Select(r => r.Label).SequenceEqual(Windows.SelectMany(Labels)) ||
            p.Rows.Any(r => r.Source.Day != p.Day || r.Source.Packet != packet) ||
            !data.AsSpan().SequenceEqual(JsonSerializer.SerializeToUtf8Bytes(row, Options)))
            throw new InvalidDataException("Checkpoint integrity or authorization mismatch.");
        VerifyPairEvidence(p);
        return row;
    }

    private static void VerifyPairEvidence(Payload item)
    {
        if (item.Day == new DateOnly(2022, 1, 5) && item.Divergences.Length == 0)
            throw new InvalidDataException("First incident not reproduced.");
        foreach (var window in Windows)
        {
            var incident = item.Divergences.SingleOrDefault(d => d.Window == window);
            var arms = item.Rows.Where(r => r.Source.Window == window).ToArray();
            if (arms.Length != 3 || !arms.Select(r => r.Label).SequenceEqual(Labels(window)))
                throw new InvalidDataException("Missing economic arm.");
            try
            {
                NasdaqIntegratedV5.RequireSameEntry(arms[1].Source.Slot, arms[2].Source.Slot);
                if (incident != null) throw new InvalidDataException("Spurious incident.");
            }
            catch (InvalidOperationException e) when (e.Message == NasdaqExposedDivergence.Rejection)
            {
                if (incident is not { Verified: true } || incident.Day != item.Day || incident.Packet != arms[0].Source.Packet ||
                    Digest(incident.A) != Digest(arms[1].Source.Slot) || Digest(incident.B) != Digest(arms[2].Source.Slot))
                    throw new InvalidDataException("Unverified pair difference.");
            }
        }
    }

    private static string SessionPath(string directory, DateOnly day) =>
        Path.Combine(directory, FormattableString.Invariant($"session-{day:yyyy-MM-dd}.json"));

    private static void WriteOnce<T>(string file, T value)
    {
        NasdaqSessionLiquidityResearchCommand.Guard(file);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, Options);
        if (File.Exists(file))
        {
            if (!File.ReadAllBytes(file).AsSpan().SequenceEqual(bytes))
                throw new InvalidDataException("Existing evidence differs.");
            return;
        }
        var temp = file + ".pending";
        NasdaqSessionLiquidityResearchCommand.Guard(temp);
        using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes);
            stream.Flush(true);
        }
        File.Move(temp, file);
    }
}
