using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqConditionalDemoObserverManifest(string Schema, DateOnly Date, string SourceDirectory,
    string ObserverJournal, NasdaqConditionalClosurePolicy Closure);

internal sealed class NasdaqConditionalDemoObserver(IConfiguration configuration, ILogger<NasdaqConditionalDemoObserver> logger)
    : BackgroundService
{
    internal const string Schema = "moneyway.nasdaq-conditional-demo-observer.v1";
    private sealed record ObserverLaunch(ObserverBaseline Baseline, DateTimeOffset StartedAtHostUtcCandidate, DateTimeOffset DeadlineUtc);
    private sealed record ObserverBaseline(long Sequence, string Sha256);
    private static readonly JsonSerializerOptions ObserverJson = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase, AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var settings = configuration.GetSection("NasdaqConditionalDemo");
        var manifestHash = settings["ManifestSha256"]?.ToLowerInvariant();
        var manifestPath = LocalPath(settings["ManifestPath"]);
        var output = LocalPath(settings["PublicationDirectory"]);
        if (!NasdaqConditionalDemoPublication.IsSha256(manifestHash))
            throw new ArgumentException("An explicit conditional Demo manifest digest is required.");
        var manifest = JsonSerializer.Deserialize<NasdaqConditionalDemoObserverManifest>(
            NasdaqEvidenceSources.ReadPinned(manifestPath, manifestHash!),
            new JsonSerializerOptions(Mt5CausalAvailabilityCommand.Json)
            {
                RespectRequiredConstructorParameters = true, AllowDuplicateProperties = false
            });
        if (manifest is not { Schema: Schema, Closure: not null } ||
            NasdaqConditionalProviderClosure.Declare(manifest.Closure, manifest.Date) is null ||
            Mt5CausalAvailabilityCommand.ReadClosureResearchEvidence(manifest.Closure) is not { } quotes)
            throw new ArgumentException("An explicit session, anchor and pinned conditional hypothesis are required.");

        var source = LocalPath(manifest.SourceDirectory);
        var journal = LocalPath(manifest.ObserverJournal);
        var launch = Path.Combine(Path.GetDirectoryName(journal)!, "observer-launch.json");
        NasdaqSessionLiquidityResearchCommand.Guard(journal);
        NasdaqSessionLiquidityResearchCommand.Guard(launch);
        if (Contains(source, output) || Contains(output, source) || Contains(Path.GetDirectoryName(journal)!, output) ||
            Contains(output, journal) || Contains(output, manifestPath))
            throw new ArgumentException("Use a separate directory for conditional Demo publications.");
        for (DirectoryInfo? parent = new(output); parent is not null; parent = parent.Parent)
            if (parent.Exists && (parent.Attributes.HasFlag(FileAttributes.ReparsePoint) ||
                Path.Exists(Path.Combine(parent.FullName, ".git"))))
                throw new ArgumentException("The publication directory must be outside Git and use local directories.");
        Directory.CreateDirectory(output);
        using var writer = new FileStream(Path.Combine(output, "publisher.lock"), FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
        NasdaqConditionalDemoPublication? published = null;
        try { published = NasdaqConditionalDemoPublication.Read(output); }
        catch (FileNotFoundException) { }
        if (published is not null)
        {
            if (published.ManifestSha256 != manifestHash)
                throw new InvalidOperationException("The publication directory is bound to another session manifest.");
            _ = published.ReadReport(output);
        }

        NasdaqConditionalDemoReport? previous = null;
        var lanes = new Dictionary<string, NasdaqConditionalReceiptSimulationLane>(StringComparer.Ordinal);
        var inspector = new Mt5ReceiptCutDiagnostic();
        var reader = new LocalMt5CollectorReceiptReader();
        var nominal = TimeZoneInfo.ConvertTimeToUtc(manifest.Date.ToDateTime(NasdaqTradingWindowAlignment.Preparation),
            NasdaqSupervisedSessionPolicy.Zone);
        var lastIssue = string.Empty;
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        do
        {
            try
            {
                Process();
                lastIssue = string.Empty;
            }
            catch (FileNotFoundException) when (published is null) { }
            catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException or ArgumentException)
            {
                if (lastIssue == error.Message) continue;
                lastIssue = error.Message;
                logger.LogWarning("Conditional Demo publication held · {Reason}", lastIssue);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));

        void Process()
        {
            if (File.GetAttributes(journal).HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("Observer journal must be a local file.");
            using var file = new FileStream(journal, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (file.Length > LocalMt5CollectorReceiptReader.MaxFileBytes) throw new IOException("Observer journal exceeds its bound.");
            var snapshot = new byte[file.Length];
            file.ReadExactly(snapshot);
            var bytes = snapshot.AsSpan(0, snapshot.AsSpan().LastIndexOf((byte)'\n') + 1);
            if (published is not null && (bytes.Length < published.JournalBytes ||
                NasdaqConditionalDemoPublication.Hash(bytes[..published.JournalBytes]) != published.JournalSha256))
                throw new IOException("The published observer journal prefix changed.");
            if (bytes.Length == (published?.JournalBytes ?? 0)) return;

            var labels = Mt5CausalAvailabilityCommand.ParseLabels(bytes.ToArray(), includeMonotonic: false)
                .Select(row => row.Receipt).ToArray();
            if (labels.Length == 0) return;
            using var launchFile = new FileStream(launch, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (launchFile.Length <= 0 || launchFile.Length > 8192 || File.GetAttributes(launch).HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("Observer launch metadata unavailable.");
            var launchBytes = new byte[launchFile.Length];
            launchFile.ReadExactly(launchBytes);
            var launchHash = NasdaqConditionalDemoPublication.Hash(launchBytes);
            if (published is not null && launchHash != published.ObserverLaunchSha256)
                throw new IOException("The published observer launch metadata changed.");
            var observer = JsonSerializer.Deserialize<ObserverLaunch>(launchBytes, ObserverJson);
            if (observer is not { Baseline.Sequence: > 0 } ||
                observer.StartedAtHostUtcCandidate == default || observer.StartedAtHostUtcCandidate.Offset != TimeSpan.Zero ||
                observer.DeadlineUtc.Offset != TimeSpan.Zero ||
                labels[0].ObservedAtHostUtcCandidate < observer.StartedAtHostUtcCandidate ||
                labels[^1].ObservedAtHostUtcCandidate >= observer.DeadlineUtc)
                throw new JsonException("Discoveries must belong to the published observer run.");
            var anchor = new Mt5ReceiptPrefixBoundary(observer.Baseline.Sequence, observer.Baseline.Sha256);
            if (labels.Length != bytes.Count((byte)'\n') || labels[0].Sequence <= anchor.Sequence ||
                labels.Zip(labels.Skip(1)).Any(pair => pair.First.Sequence >= pair.Second.Sequence ||
                    pair.First.ObservedAtHostUtcCandidate > pair.Second.ObservedAtHostUtcCandidate))
                throw new JsonException("Observer discoveries require ascending receipt order and actual discovery time.");
            var ready = labels.FirstOrDefault(label => label.ObservedAtHostUtcCandidate >= nominal);
            if (ready is null) return;
            var last = labels[^1];
            var boundary = new Mt5ReceiptPrefixBoundary(last.Sequence, last.Sha256);
            var preparation = new NasdaqProspectiveEntryCut(ready.ObservedAtHostUtcCandidate, new(ready.Sequence, ready.Sha256));
            var batch = reader.ReadDiagnosticRange(source, anchor, boundary);
            var cut = inspector.Inspect(batch, Mt5ReceiptCutDiagnostic.SupportedSource, boundary, anchor, labels);
            var request = new NasdaqConditionalReceiptSimulationRequest(NasdaqConditionalReceiptSimulation.Version,
                manifest.Date, anchor, boundary, last.ObservedAtHostUtcCandidate, preparation, manifest.Closure);
            var nextLanes = new Dictionary<string, NasdaqConditionalReceiptSimulationLane>(lanes, StringComparer.Ordinal);
            var report = NasdaqConditionalDemoReplay.Run(request, batch, labels, manifest.Date, cut, quotes, previous, nextLanes, stoppingToken);
            if (report.ReceiptsConsumed == 0) throw new IOException(report.Latest.Blocker ?? "Conditional Demo receipt cut unavailable.");

            var journalHash = NasdaqConditionalDemoPublication.Hash(bytes);
            var payload = JsonSerializer.SerializeToUtf8Bytes(new
            {
                ManifestSha256 = manifestHash, ObserverJournalSha256 = journalHash, Demo = report
            }, Mt5CausalAvailabilityCommand.Json);
            var next = new NasdaqConditionalDemoPublication(manifestHash!, launchHash, bytes.Length, journalHash,
                NasdaqConditionalDemoPublication.Hash(payload));
            next.Publish(output, payload);
            published = next;
            previous = report;
            lanes = nextLanes;
        }
    }

    private static string LocalPath(string? path) =>
        path is not null && Path.IsPathFullyQualified(path) && !path.StartsWith(@"\\", StringComparison.Ordinal) &&
        !path.StartsWith("//", StringComparison.Ordinal)
            ? Path.GetFullPath(path) : throw new ArgumentException("An absolute local Demo path is required.");

    private static bool Contains(string directory, string path)
    {
        var relative = Path.GetRelativePath(directory, path);
        return !Path.IsPathRooted(relative) && relative != ".." &&
            !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal);
    }
}
