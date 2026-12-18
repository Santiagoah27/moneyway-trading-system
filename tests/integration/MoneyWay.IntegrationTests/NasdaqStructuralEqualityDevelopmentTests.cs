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

public sealed class NasdaqStructuralEqualityDevelopmentTests
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private sealed record Candidate(string CandidateId, string Category, DateTimeOffset Crossing, bool Equality, string Stop,
        string[] Blockers);
    private sealed record Session(DateOnly Day, Candidate[] Candidates);
    private sealed record Dataset(string Path, string PacketSha256, DateOnly[] Sessions);

    private static string Read(string path, string hash)
    {
        var text = File.ReadAllText(path).Replace("\r\n", "\n");
        Assert.Equal(hash, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text))));
        return text;
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void ReconstructFrozenEqualities()
    {
        var root = Environment.GetEnvironmentVariable("MONEYWAY_BINDING_DEVELOPMENT_ROOT")!;
        var docs = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../..", "docs/research"));
        var path = Path.Combine(docs, "nasdaq-integrated-development-v1");
        var inventory = Read(path + "-sessions.ndjson", "57798ddb0c7323a9b572ae87ad34a3071587b7ae9ec7cc406b067e1acfe9bacb");
        var sessions = inventory.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => JsonSerializer.Deserialize<Session>(line, Json)!).ToDictionary(s => s.Day);
        Assert.Equal(64, sessions.Count);
        using var protocol = JsonDocument.Parse(Read(path + ".json", "80b2263394268f2176c929924a365e7b2093c3f46e1e598a41d9d61d09712f38"));
        var output = new List<string>();
        var days = new HashSet<DateOnly>();
        foreach (var dataset in protocol.RootElement.GetProperty("population").Deserialize<Dataset[]>(Json)!)
        {
            var hash = dataset.PacketSha256;
            var packet = JsonSerializer.Deserialize<Packet>(NasdaqEvidenceSources.ReadPinned(
                Path.Combine(root, dataset.Path), hash), Json)!;
            ValidateIdentity(packet);
            Assert.Equal(dataset.Sessions, packet.Sessions);
            var scope = NasdaqRetrospectiveAuthorization.Load().Resolve(hash, packet.Sessions);
            var frames = packet.Frames.ToDictionary(f => f.Timeframe, f => Project(f, 3, scope));
            foreach (var day in packet.Sessions)
            {
                var affected = sessions[day].Candidates.Where(c => c.Equality).ToArray();
                if (affected.Length == 0) continue;
                days.Add(day);
                var prep = NasdaqRetrospectiveScope.Preparation(day);
                var end = prep.AddMinutes(210);
                CandleSeries Slice(string key)
                {
                    var s = frames[key];
                    var start = key == "H4" ? scope.RawStart.AddHours(-3) : prep.AddHours(key == "H1" ? -15 : -6);
                    return new(s.ProviderId, s.Symbol, s.Timeframe, s.Candles.Where(c =>
                        c.OpenTimeUtc >= start && c.CloseTimeUtc <= (key == "H1" ? prep : end)));
                }
                var cursor = new CanonicalMultiTimeframeReplayCursor([Slice("H4"), Slice("H1"), Slice("M5"), Slice("M1")]);
                var prefixes = new List<NasdaqIntegratedPrefix>();
                while (cursor.TryAdvance(out var frame) && frame!.AsOfUtc < end)
                {
                    if (frame.AsOfUtc < prep.AddMinutes(35) || frame.AsOfUtc.Minute % 5 != 0) continue;
                    var context = new CreateStrategyReplayContextUseCase().ExecuteCanonical(MoneyWayNasdaqStrategyDefinition.Instance, frame);
                    prefixes.Add(NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, context, hash));
                }
                foreach (var candidate in affected)
                    output.Add(JsonSerializer.Serialize(Audit(day, candidate, prefixes), Json));
            }
        }
        Assert.Equal(47, output.Count);
        Assert.Equal(38, days.Count);
        var result = string.Join("\n", output) + "\n";
        var export = Environment.GetEnvironmentVariable("MONEYWAY_EQUALITY_EXPORT");
        if (export != null)
        {
            using var file = new FileStream(export, FileMode.CreateNew);
            file.Write(Encoding.UTF8.GetBytes(result));
        }
        else Assert.Equal(File.ReadAllText(Path.Combine(docs, "nasdaq-structural-equality-audit-v1.ndjson"))
            .Replace("\r\n", "\n"), result);
    }

    private static object Audit(DateOnly day, Candidate candidate, List<NasdaqIntegratedPrefix> prefixes)
    {
        var start = candidate.Crossing;
        var cutoff = start.AddMinutes(5);
        var initial = prefixes.Single(p => p.AsOfUtc == cutoff);
        var first = NasdaqStructuralEqualityAudit.Evaluate(initial, candidate.Category);
        Assert.Equal("StructuralAvailabilityUnavailable", candidate.Stop);
        Assert.Null(first.Baseline.StructuralEvidence);
        Assert.Equal(StructuralTiming.BoundaryEquality, first.Timing);
        Assert.Equal(start, first.Dependency!.AvailableAtUtc);
        Assert.Equal(start, first.Baseline.Anchor!.Candle.OpenTimeUtc);
        Assert.Equal(6, first.Families.Count);
        var hit = first.Baseline.Contrast!.FirstDemonstratedCrossing!.Evidence;
        Assert.EndsWith("/" + hit.EvidenceId, candidate.CandidateId);
        Assert.Equal(start, hit.Candle.OpenTimeUtc);
        var last = first;
        var through = cutoff;
        foreach (var prefix in prefixes.Where(p => p.AsOfUtc > cutoff))
        {
            if (last.State != "WaitingForConfirmation") break;
            last = NasdaqStructuralEqualityAudit.Evaluate(prefix, candidate.Category);
            through = prefix.AsOfUtc;
        }
        var families = first.Families.Select(f => new
        {
            family = f.SwingVariantId ?? f.HypothesisId, f.Status,
            side = f.StructuralReference?.Side, price = f.StructuralReference?.Price,
            sources = f.StructuralReference?.Sources.Select(c => c.OpenTimeUtc),
            available = f.StructuralReference?.AvailableAtUtc,
            timing = NasdaqStructuralEqualityAudit.Classify(f.StructuralReference?.AvailableAtUtc, hit.Candle),
            pivot = f.BoundedDetector?.Status, pullback = f.BoundedDetector?.PullbackStart?.OpenTimeUtc,
            confirmed = f.BoundedDetector?.ConfirmationAtUtc
        });
        return new
        {
            day, candidate.CandidateId, candidate.Category, initial.Provenance, candidate.Blockers,
            earliest = start, latest = hit.Candle.CloseTimeUtc, open = hit.Candle.Open,
            level = first.Baseline.Reference!.Price, anchor = first.Baseline.Anchor.EvidenceId,
            dependency = first.Dependency.EvidenceId, nominal = first.Dependency.AvailableAtUtc,
            recorded = (DateTimeOffset?)null, cutoff, first.Timing, families, through, last.State,
            arbitration = last.Arbitration.Reason, claims = last.Diagnostic.Claims?.Select(c => new
                { c.Id, c.Kind, c.ConfirmedAtUtc, c.SourceReference })
        };
    }
}
