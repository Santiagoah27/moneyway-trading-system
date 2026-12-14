using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.PaperTrading;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.PaperTrading;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

// This pin comes from the trusted supervisor's verified archive discovery, never from file metadata.
public sealed record NasdaqPaperPublicationPin(string PointerPath, string PointerSha256, string ManifestPath,
    string ManifestSha256, string JournalPath, DateOnly SessionDate, DateTimeOffset AvailableAtUtc);

public sealed record NasdaqPaperPublicationBinding(Guid SessionId, string CandidateId, string BindingReference,
    string EntryReference, string RiskReference, string? ApprovalReference);

public enum NasdaqPaperPublicationStatus { EvidenceUnavailable, NoSimulatedEntry, ConflictingPosition, Evaluated }

public sealed record NasdaqPaperPublicationResult(NasdaqPaperPublicationStatus Status, string? ReportSha256 = null,
    PaperSessionResult? Session = null);

public sealed class NasdaqPaperPublicationAccounting(SupervisedPaperSession session)
{
    private static readonly JsonSerializerOptions Json = new(Mt5CausalAvailabilityCommand.Json)
    {
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true
    };

    private sealed record Envelope(string ManifestSha256, string ObserverJournalSha256, PublishedReport Demo);
    private sealed record PublishedReport(string Schema, DateOnly SessionDate, Mt5ReceiptPrefixBoundary Boundary,
        int ReceiptsConsumed, NasdaqConditionalDemoUpdate[] Progress, bool CanonicalAdmissionPermitted, bool ExecutionReady,
        PublishedPriceBasis Latest);
    private sealed record PublishedPriceBasis(string PriceBasis, bool AuthenticatedTemporalAvailability,
        bool CanonicalAdmissionPermitted, bool ExecutionReady, bool OperationalSignal);

    public async Task<NasdaqPaperPublicationResult> ProcessAsync(NasdaqPaperPublicationPin pin,
        NasdaqPaperPublicationBinding binding, DateTimeOffset asOfUtc, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (asOfUtc == default || asOfUtc.Offset != TimeSpan.Zero || pin.AvailableAtUtc == default ||
            pin.AvailableAtUtc.Offset != TimeSpan.Zero || pin.AvailableAtUtc > asOfUtc || binding.SessionId == Guid.Empty)
            return new(NasdaqPaperPublicationStatus.EvidenceUnavailable);

        var version = binding.CandidateId switch
        {
            NasdaqConditionalH1LifecycleProjectorV2.CandidateId => "2.0.0",
            NasdaqConditionalH1LifecycleProjectorV3.CandidateId => "3.0.0",
            _ => null
        };
        if (version is null) return new(NasdaqPaperPublicationStatus.EvidenceUnavailable);
        NasdaqConditionalDemoPublication publication;
        PublishedReport report;
        IReadOnlyDictionary<long, Mt5LocalReceiptLabel> observed;
        try
        {
            (publication, report, observed) = Read(pin);
        }
        catch (Exception error) when (error is IOException or JsonException or UnauthorizedAccessException or ArgumentException)
        {
            return new(NasdaqPaperPublicationStatus.EvidenceUnavailable);
        }

        var lane = report.Progress.Where(row => row.CandidateId == binding.CandidateId).ToArray();
        var entered = lane.Where(row => row.Outcome?.EntryUtc is not null).ToArray();
        if (entered.Length == 0)
            return new(NasdaqPaperPublicationStatus.NoSimulatedEntry, publication.ReportSha256);

        var first = entered[0];
        var entry = first.Outcome!;
        var terms = Terms(entry);
        var last = lane[^1];
        if (string.IsNullOrWhiteSpace(entry.RealignmentId) || terms is null || entry.EntryUtc!.Value.Offset != TimeSpan.Zero ||
            entry.EntryUtc > first.ObservedAtHostUtcCandidate ||
            entered.Any(row => row.Outcome!.EntryUtc != entry.EntryUtc ||
                row.Outcome.RealignmentId != entry.RealignmentId || Terms(row.Outcome) != terms))
            return new(NasdaqPaperPublicationStatus.ConflictingPosition, publication.ReportSha256);

        var resolved = entered.Where(row => row.Outcome!.Status is
            NasdaqResearchTradeStatus.TakeProfit or NasdaqResearchTradeStatus.StopLoss).ToArray();
        ResearchOutcome? outcome = null;
        DateTimeOffset? outcomeObserved = null;
        PaperPublishedReceipt? outcomeReceipt = null;
        if (resolved.Length > 0)
        {
            var terminal = resolved[0].Outcome!;
            if (last.Outcome is null || Result(last.Outcome) != Result(terminal) ||
                resolved.Any(row => Result(row.Outcome!) != Result(terminal)) ||
                terminal.GrossR is not { } gross || terminal.ExitPrice is null ||
                terminal.ExitEvidenceCloseUtc is not { } exit)
                return new(NasdaqPaperPublicationStatus.ConflictingPosition, publication.ReportSha256);
            outcome = new(entry.RealignmentId, ResearchOutcomeState.Resolved, exit, gross);
            outcomeObserved = resolved[0].ObservedAtHostUtcCandidate;
            outcomeReceipt = Receipt(resolved[0]);
        }

        var trade = new PaperPublishedTrade(binding.SessionId, new(binding.CandidateId, version, PaperEvidenceClass.ConditionalOhlc),
            Mt5ReceiptCutDiagnostic.SupportedSource.NativeSymbol, pin.ManifestSha256, entry.RealignmentId, entry.EntryUtc.Value,
            first.ObservedAtHostUtcCandidate, terms, Receipt(first), outcome, outcomeObserved, outcomeReceipt);
        var result = await session.ProcessPublishedTradeAsync(trade, binding.BindingReference, binding.EntryReference,
            binding.RiskReference, binding.ApprovalReference, asOfUtc, token);
        return new(NasdaqPaperPublicationStatus.Evaluated, publication.ReportSha256, result);

        PaperPublishedReceipt Receipt(NasdaqConditionalDemoUpdate row) =>
            new(row.ReceiptSequence, observed[row.ReceiptSequence].Sha256);
    }

    private static (NasdaqConditionalDemoPublication, PublishedReport, IReadOnlyDictionary<long, Mt5LocalReceiptLabel>)
        Read(NasdaqPaperPublicationPin pin)
    {
        RequireLocalFile(pin.PointerPath);
        RequireLocalFile(pin.ManifestPath);
        RequireLocalFile(pin.JournalPath);
        var manifest = JsonSerializer.Deserialize<NasdaqConditionalDemoObserverManifest>(
            NasdaqConditionalDemoPublication.ReadPinned(pin.ManifestPath, pin.ManifestSha256), Json);
        if (manifest is not { Schema: NasdaqConditionalDemoObserver.Schema } || manifest.Date != pin.SessionDate ||
            !Path.GetFullPath(manifest.ObserverJournal).Equals(Path.GetFullPath(pin.JournalPath), StringComparison.OrdinalIgnoreCase))
            throw new JsonException("Publication manifest or observer journal mismatch.");
        var publication = NasdaqConditionalDemoPublication.ReadPinnedPointer(pin.PointerPath, pin.PointerSha256);
        if (publication.ManifestSha256 != pin.ManifestSha256) throw new JsonException("Publication manifest digest mismatch.");
        var directory = Path.GetDirectoryName(pin.PointerPath)!;
        RequireLocalFile(Path.Combine(directory, publication.ReportSha256 + ".json"));
        var launch = Path.Combine(Path.GetDirectoryName(pin.JournalPath)!, "observer-launch.json");
        RequireLocalFile(launch);
        _ = NasdaqConditionalDemoPublication.ReadPinned(launch, publication.ObserverLaunchSha256);
        var journal = new byte[publication.JournalBytes];
        using (var file = new FileStream(pin.JournalPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            file.ReadExactly(journal);
        if (journal[^1] != (byte)'\n' || NasdaqConditionalDemoPublication.Hash(journal) != publication.JournalSha256)
            throw new JsonException("Publication observer journal prefix mismatch.");
        var labels = Mt5CausalAvailabilityCommand.ParseLabels(journal, includeMonotonic: false).Select(row => row.Receipt).ToArray();
        if (labels.Length == 0 || labels.Any(row => row.ObservedAtHostUtcCandidate == default ||
                row.ObservedAtHostUtcCandidate.Offset != TimeSpan.Zero || !NasdaqConditionalDemoPublication.IsSha256(row.Sha256)) ||
            labels.Zip(labels.Skip(1)).Any(pair => pair.First.Sequence >= pair.Second.Sequence ||
                pair.First.ObservedAtHostUtcCandidate > pair.Second.ObservedAtHostUtcCandidate))
            throw new JsonException("Invalid observer discovery prefix.");
        var envelope = JsonSerializer.Deserialize<Envelope>(publication.ReadReport(directory), Json);
        var frontier = labels[^1];
        var observed = labels.ToDictionary(row => row.Sequence);
        if (envelope is not { Demo: { Schema: "moneyway.nasdaq-conditional-demo.v1", CanonicalAdmissionPermitted: false,
                ExecutionReady: false, Progress: not null, Boundary: not null,
                Latest: { PriceBasis: "HypotheticalModeledOHLC", AuthenticatedTemporalAvailability: false,
                    CanonicalAdmissionPermitted: false, ExecutionReady: false, OperationalSignal: false } } report } ||
            envelope.ManifestSha256 != publication.ManifestSha256 || envelope.ObserverJournalSha256 != publication.JournalSha256 ||
            report.SessionDate != pin.SessionDate || report.ReceiptsConsumed != labels.Length ||
            report.Boundary.Sequence != frontier.Sequence || report.Boundary.RecordSha256 != frontier.Sha256 ||
            frontier.ObservedAtHostUtcCandidate > pin.AvailableAtUtc ||
            report.Progress.Any(row => row is null || !observed.TryGetValue(row.ReceiptSequence, out var cut) ||
                row.ObservedAtHostUtcCandidate != cut.ObservedAtHostUtcCandidate || row.ObservedAtHostUtcCandidate.Offset != TimeSpan.Zero) ||
            report.Progress.Zip(report.Progress.Skip(1)).Any(pair => pair.First.ReceiptSequence > pair.Second.ReceiptSequence))
            throw new JsonException("Publication does not match its observable receipt frontier.");
        return (publication, report, observed);
    }

    private static PaperPublishedEntryTerms? Terms(NasdaqResearchSimulationOutcome row) =>
        row is { Direction: M5FvgDirection.Bullish, EntryPrice: { } price, Stop: { } stop, Target: { } target } &&
            stop < price && price < target ||
        row is { Direction: M5FvgDirection.Bearish, EntryPrice: { } sell, Stop: { } sellStop, Target: { } sellTarget } &&
            sellTarget < sell && sell < sellStop
            ? new(row.Direction.ToString(), row.EntryPrice!.Value, row.Stop!.Value, row.Target!.Value) : null;

    private static (NasdaqResearchTradeStatus, DateTimeOffset?, decimal?, decimal?) Result(NasdaqResearchSimulationOutcome row) =>
        (row.Status, row.ExitEvidenceCloseUtc, row.ExitPrice, row.GrossR);

    private static void RequireLocalFile(string path)
    {
        if (!Path.IsPathFullyQualified(path) || path.StartsWith(@"\\", StringComparison.Ordinal) ||
            path.StartsWith("//", StringComparison.Ordinal) || File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("A regular local publication artifact is required.");
        for (var parent = new FileInfo(path).Directory; parent is not null; parent = parent.Parent)
            if (parent.Attributes.HasFlag(FileAttributes.ReparsePoint))
                throw new IOException("A local publication directory is required.");
    }
}
