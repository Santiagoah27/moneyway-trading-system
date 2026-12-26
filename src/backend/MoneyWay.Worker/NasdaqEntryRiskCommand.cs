using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Worker.NasdaqControlledRetrospectiveManifest;
using static MoneyWay.Worker.NasdaqExposedBenchmark;
using R2 = MoneyWay.Worker.NasdaqExposedBenchmarkCommand;

namespace MoneyWay.Worker;

internal static class NasdaqEntryRiskCommand
{
    internal const string Scope = "0556a5e24133a5bbd1442849fd379ff17ee61f461f063759268a781d1deefcb7";
    internal const string Base = "C:/MoneyWay/session/nasdaq-entry-risk-v1-a62718c39dd6";
    private const string Input = "C:/MoneyWay/session/nasdaq-controlled-retrospective-stage1-r3-b4f3ef35ad7d/sealed";
    private static readonly string[] Ids = ["2022", "2023", "2024", "jan-sep-2025", "oct-dec-2025"];
    private static readonly JsonSerializerOptions Options = new(Json) { AllowDuplicateProperties = false };
    internal sealed record Pin(DateOnly Day, string Cohort, string RowsSha256, string ProfitSha256);
    internal sealed record Session(DateOnly Day, string Cohort, string Approval, string? Previous,
        string ControlsSha256, RiskWindow[] Windows);

    internal static string Destination(string id) => Path.GetFullPath(Path.Combine(Base, "results", id));

    internal static ControlledApprovalEvidence Authorize(ControlledOwnerTrust trust, byte[] record, byte[] signature)
    {
        var binary = ControlledExecutable.Current();
        var approval = trust.Verify(record, signature, Scope, binary, "summary", Destination("summary"));
        foreach (var id in Ids) trust.Verify(record, signature, Scope, binary, id, Destination(id));
        return approval;
    }

    internal static int Execute(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            if (args is not ["nasdaq-entry-risk"]) throw new ArgumentException("No overrides permitted.");
            var approval = Authorize(ControlledOwnerTrust.FromWindows(), NasdaqEvidenceSources.Read(Base + "/owner-approval.json"),
                NasdaqEvidenceSources.Read(Base + "/owner-approval.sig"));
            var plan = JsonSerializer.Deserialize<JsonElement>(NasdaqEvidenceSources.ReadPinned(Base + "/manifest.json", Scope));
            string Get(string key) => plan.GetProperty(key).GetString()!;
            if (Get("id") != NasdaqEntryRisk.Id || Get("lifecycle") != NasdaqV5EconomicRunner.FreezeSha256)
                throw new InvalidDataException("Unexpected lifecycle.");
            if (Get("control") != NasdaqProfitProtectionCommand.Scope || Get("controlRecord") != PriorRecord)
                throw new InvalidDataException("Mismatched controls.");
            NasdaqEvidenceSources.ReadPinned(Base + "/phase-1.md", Get("attribution"));
            NasdaqEvidenceSources.ReadPinned(Base + "/protocol.md", Get("protocol"));
            NasdaqEvidenceSources.ReadPinned(Base + "/membership.tsv", Get("membership"));
            NasdaqEvidenceSources.ReadPinned(Base + "/clock.json", Get("clock"));
            R2.VerifyEngines(JsonSerializer.Deserialize<JsonElement>(
                NasdaqEvidenceSources.ReadPinned(Base + "/freeze.json", Get("lifecycle"))));
            var cohorts = R2.Select(JsonSerializer.Deserialize<ControlledAuthorization>(
                NasdaqEvidenceSources.ReadPinned(Input + "/execution-manifest.json", Get("original")), Options)!);
            var pins = plan.GetProperty("sessions").Deserialize<Pin[]>(Options)!;
            if (pins.Length != 583 || !pins.Select(x => x.Day).SequenceEqual(pins.Select(x => x.Day).Distinct().Order()) ||
                pins.Any(p => !cohorts.Single(c => c.Id == p.Cohort).Sessions.Contains(p.Day)))
                throw new InvalidDataException("Invalid P1 selection.");
            var lease = Path.Combine(Destination("summary"), ".lease");
            NasdaqSessionLiquidityResearchCommand.Guard(lease);
            using var exclusive = File.Open(lease, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            WriteOnce(Path.Combine(Destination("summary"), "binding.json"), new { Scope, approval });
            var hashes = new List<string>();
            foreach (var pass in new[] { 1, 2 })
            {
                var current = new List<string>();
                foreach (var cohort in cohorts)
                {
                    var days = pins.Where(p => p.Cohort == cohort.Id).ToArray();
                    current.AddRange(ProcessCohort(cohort, days, pass, approval.RecordSha256, output));
                }
                if (pass == 1) hashes.AddRange(current);
                else if (!current.SequenceEqual(hashes)) throw new InvalidDataException("Non-deterministic replay.");
            }
            WriteOnce(Path.Combine(Destination("summary"), "complete.json"), new { Scope, approval, hashes, passes = 2 });
            output.WriteLine($"Two matching P1 replays {R2.Digest(hashes)}");
            return 0;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or InvalidDataException
            or IOException or JsonException or UnauthorizedAccessException or System.Security.Cryptography.CryptographicException)
        {
            error.WriteLine($"P1 blocked: {ex.Message}");
            return 2;
        }
    }

    private static string[] ProcessCohort(ControlledCohort cohort, Pin[] days, int pass, string approval, TextWriter output)
    {
        var directory = Path.Combine(Destination(cohort.Id), "pass-" + pass);
        NasdaqSessionLiquidityResearchCommand.Guard(directory);
        Directory.CreateDirectory(directory);
        var log = Path.Combine(directory, "access.ndjson");
        NasdaqSessionLiquidityResearchCommand.Guard(log);
        File.AppendAllText(log, JsonSerializer.Serialize(new
        {
            Scope, approval, pass, cohort.Id, days, requestedAt = DateTimeOffset.UtcNow,
            intendedArtifacts = cohort.Shards.SelectMany(s => s.Frames.SelectMany(f =>
                new[] { f.Original, f.Metadata }).Append(s.Packet)).ToArray()
        }, Options) + "\n");
        var frames = LoadSealedCohort(cohort);
        var packet = R2.Digest(cohort.Shards);
        var hashes = new List<string>();
        string? prior = null;
        foreach (var pin in days)
        {
            var market = R2.MarketFor(cohort.Id, packet, pin.Day, frames);
            var session = ReplayDay(market, frames["M5"], cohort.Shards[0].RawStart.AddHours(-3), approval,
                hashes.LastOrDefault(), pin, prior, out _);
            prior = pin.ProfitSha256;
            var hash = R2.Digest(session);
            WriteOnce(Path.Combine(directory, FormattableString.Invariant($"session-{pin.Day:yyyy-MM-dd}.json")),
                new { hash, session });
            hashes.Add(hash);
            if (hashes.Count % 20 == 0 || hashes.Count == days.Length)
                output.WriteLine($"P1 pass {pass} {cohort.Id} {hashes.Count}/{days.Length}");
        }
        return hashes.ToArray();
    }

    private const string PriorRecord = "815a3446b8838d30d703f1d237b23d4653d5b7e85d28ff5d5bb3986d60c597f7";

    internal static Session ReplayDay(NasdaqV4Market market, CandleSeries five, DateTimeOffset start,
        string approval, string? previous, Pin? pin, string? prior, out NasdaqProfitProtectionCommand.Session control)
    {
        if (pin == null && approval != "Development" || pin != null && pin.Day != market.Day)
            throw new InvalidDataException("Missing or mismatched day.");
        control = NasdaqProfitProtectionCommand.ReplayDay(market, five, start,
            pin == null ? "Development" : PriorRecord, prior, pin?.RowsSha256);
        var digest = R2.Digest(control);
        if (pin != null && pin.ProfitSha256 != digest)
            throw new InvalidDataException($"Prior management mismatch {market.Day}.");
        var traces = new List<RiskWindow>();
        foreach (var window in Windows)
        {
            var rows = control.Controls.Where(r => r.Source.Window == window).ToArray();
            var audit = control.Windows.Single(t => t.Window == window).Management;
            var cut = Inspect(market, start, window);
            if (cut.Missing != null)
                throw new InvalidDataException($"Incomplete acquisition {market.Day} {window} {cut.Missing}.");
            var prep = NasdaqRetrospectiveScope.Preparation(market.Day);
            var one = market.M1;
            var clipped = market with { M1 = new(one.ProviderId, one.Symbol, one.Timeframe,
                one.Candles.Where(c => c.CloseTimeUtc <= prep.AddMinutes(cut.MinutesAfterPreparation))) };
            var configs = NasdaqIntegratedV5.Matrix(window).Where(c => c.Objective == NasdaqV4Objective.B &&
                c.Target == QualityPolicy.A && c.Sc is ScOriginPolicy.Control or ScOriginPolicy.B1);
            NasdaqIntegratedPrefix? final = null;
            var replay = NasdaqIntegratedV5.Replay(clipped, window, cut.Horizon, c =>
                final = NasdaqIntegratedLifecycleEvidence.FromDevelopment(market.Day, c, market.PacketSha256), configs);
            if (R2.Digest(replay.Runs.Single(r => r.Configuration.PrincipalPair).Slot) != R2.Digest(rows[1].Source.Slot))
                throw new InvalidDataException("Signal mismatch.");
            var extended = new CandleSeries(five.ProviderId, five.Symbol, five.Timeframe,
                five.Candles.Where(c => c.OpenTimeUtc >= prep.AddHours(-6) && c.CloseTimeUtc <= cut.Horizon));
            traces.Add(NasdaqEntryRisk.Inspect(replay, clipped, extended, final!.Rows.ToArray(), rows, audit, cut.Horizon));
        }
        return new(market.Day, market.Dataset, approval, previous, digest, traces.ToArray());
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
