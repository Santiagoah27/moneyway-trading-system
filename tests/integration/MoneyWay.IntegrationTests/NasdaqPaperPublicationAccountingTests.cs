using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.PaperTrading;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.PaperTrading;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.TestFixtures;
using MoneyWay.Worker;
using static MoneyWay.TestFixtures.PaperSessionSyntheticFixture;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqPaperPublicationAccountingTests
{
    [Fact]
    public async Task VerifiedPublicationReconcilesOnlyTheSignedCandidateAndExactValuation()
    {
        using var files = new PublicationFiles();
        using var evidence = new PaperSessionSyntheticFixture();
        var store = new Store();
        var adapter = Create();
        var id = Guid.NewGuid();
        var account = Guid.NewGuid();
        var candidate = NasdaqConditionalH1LifecycleProjectorV2.CandidateId;
        var scope = new PaperAccountScope(candidate, "2.0.0", PaperEvidenceClass.ConditionalOhlc);
        store.Opening = new(account, "USD", scope, 10_000m, 10_000m, []);
        var binding = evidence.Add(PaperSessionEvidenceKind.Binding, new PaperSessionBinding(id, account, scope,
            "US100", Configuration with { Sha256 = files.ManifestSha256 }, Policy), At);
        var risk = evidence.Add(PaperSessionEvidenceKind.Risk,
            new PaperSessionRisk(binding.Hash, Guid.NewGuid(), "position", "USD", 5m, At.AddMinutes(1), Policy), At.AddMinutes(2));
        var entry = evidence.Add(PaperSessionEvidenceKind.Entry,
            new PaperSessionEntry(binding.Hash, "position", risk.Hash, At.AddMinutes(5))
            { PublishedTerms = new("Bullish", 100m, 95m, 110m), PublicationReceipt = new(1, new string('a', 64)) }, At.AddMinutes(6));
        var references = new NasdaqPaperPublicationBinding(id, candidate, binding.Reference, entry.Reference, risk.Reference, null);

        var abstained = files.Publish(new NasdaqConditionalDemoUpdate(candidate, At.AddMinutes(6), 1, "Abstained", "CausalM1Coverage", null));
        var noEntry = await adapter.ProcessAsync(abstained, references, Cut, default);
        Assert.Equal(NasdaqPaperPublicationStatus.NoSimulatedEntry, noEntry.Status);
        Assert.Empty(store.Journal);

        var open = new NasdaqResearchSimulationOutcome("position", At.AddMinutes(5), M5FvgDirection.Bullish, 1,
            95m, 110m, NasdaqResearchTradeStatus.Incomplete, "Open", At.AddMinutes(5), 100m);
        var start = new NasdaqConditionalDemoUpdate(candidate, At.AddMinutes(6), 1, "Open", null, open);
        var opened = files.Publish(start);
        Assert.Equal(NasdaqPaperPublicationStatus.EvidenceUnavailable,
            (await adapter.ProcessAsync(opened, references, Cut.AddTicks(-1), default)).Status);
        Assert.Equal(PaperSessionStatus.RiskAuthorizationUnavailable,
            (await adapter.ProcessAsync(opened, references with { RiskReference = "missing" }, Cut, default)).Session!.Status);
        Assert.Equal(PaperSessionStatus.PublishedPositionOpen, (await adapter.ProcessAsync(opened, references, Cut, default)).Session!.Status);
        Assert.Empty(store.Posted);

        var close = new NasdaqConditionalDemoUpdate(candidate, At.AddMinutes(11), 2, "TakeProfit", null, open with
        {
            Status = NasdaqResearchTradeStatus.TakeProfit, ExitEvidenceCloseUtc = At.AddMinutes(10), ExitPrice = 110m,
            GrossR = 2m
        });
        var settled = files.Publish(start, close);
        var wrongBracket = files.Publish(start, close with { Outcome = close.Outcome! with { Stop = 96m } });
        Assert.Equal(NasdaqPaperPublicationStatus.ConflictingPosition,
            (await adapter.ProcessAsync(wrongBracket, references, Cut, default)).Status);
        var result = evidence.AddOutcome(id, "position", entry.Hash, 2m, receipt: new(2, new string('a', 64)));
        var preview = await adapter.ProcessAsync(settled, references, Cut, default);
        Assert.Equal(PaperOutcomeAccountingStatus.AuthorizationUnavailable, preview.Session!.Accounting!.Status);
        var approval = evidence.Add(PaperSessionEvidenceKind.Approval,
            new PaperSessionApproval(entry.Hash, result.Hash, preview.Session.Accounting.ValuationSha256!), Cut);
        var approved = references with { ApprovalReference = approval.Reference };
        var recorded = await Create().ProcessAsync(settled, approved, Cut, default);
        Assert.Equal(10_010m, recorded.Session!.Balance!.CurrentBalance);
        Assert.Equal(PaperOutcomeAccountingStatus.AlreadyRecorded,
            (await Create().ProcessAsync(settled, approved, Cut, default)).Session!.Accounting!.Status);
        Assert.Single(store.Posted);
        Assert.Equal(NasdaqPaperPublicationStatus.NoSimulatedEntry, (await adapter.ProcessAsync(settled,
            references with { CandidateId = NasdaqConditionalH1LifecycleProjectorV3.CandidateId }, Cut, default)).Status);

        var changedResult = files.Publish(start, close with { Outcome = close.Outcome! with { GrossR = 3m } });
        Assert.Equal(PaperSessionStatus.PublicationMismatch,
            (await adapter.ProcessAsync(changedResult, approved, Cut, default)).Session!.Status);
        File.AppendAllText(settled.PointerPath, " ");
        Assert.Equal(NasdaqPaperPublicationStatus.EvidenceUnavailable,
            (await adapter.ProcessAsync(settled, approved, Cut, default)).Status);

        NasdaqPaperPublicationAccounting Create() => new(new(store, store, evidence, evidence.Verifier()));
    }

    private sealed class PublicationFiles : IDisposable
    {
        private static readonly JsonSerializerOptions Labels = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        private readonly DirectoryInfo root = Directory.CreateTempSubdirectory("moneyway-paper-publication-");
        private readonly DateOnly date = new(2026, 12, 13);
        private readonly string manifest;
        private readonly string journal;
        private readonly string launchSha256;
        public string ManifestSha256 { get; }

        public PublicationFiles()
        {
            journal = Path.Combine(root.FullName, "journal.jsonl");
            var launch = Path.Combine(root.FullName, "observer-launch.json");
            File.WriteAllText(launch, "{}");
            launchSha256 = NasdaqConditionalDemoPublication.Hash(File.ReadAllBytes(launch));
            manifest = Path.Combine(root.FullName, "manifest.json");
            var bytes = JsonSerializer.SerializeToUtf8Bytes(new NasdaqConditionalDemoObserverManifest(
                NasdaqConditionalDemoObserver.Schema, date, root.FullName, journal, null!), Mt5CausalAvailabilityCommand.Json);
            File.WriteAllBytes(manifest, bytes);
            ManifestSha256 = NasdaqConditionalDemoPublication.Hash(bytes);
            File.WriteAllText(journal, Label(1) + Label(2));
        }

        private static string Label(long sequence) => JsonSerializer.Serialize(new Mt5LocalReceiptLabel(sequence,
            new string('a', 64), At.AddMinutes(sequence == 1 ? 6 : 11)), Labels) + "\n";

        internal NasdaqPaperPublicationPin Publish(params NasdaqConditionalDemoUpdate[] updates)
        {
            var sequence = updates[^1].ReceiptSequence;
            var prefix = System.Text.Encoding.UTF8.GetBytes(sequence == 1 ? Label(1) : Label(1) + Label(2));
            var journalSha256 = NasdaqConditionalDemoPublication.Hash(prefix);
            var report = JsonSerializer.SerializeToUtf8Bytes(new
            {
                ManifestSha256, ObserverJournalSha256 = journalSha256,
                Demo = new NasdaqConditionalDemoReport(date, new Mt5ReceiptPrefixBoundary(sequence, new string('a', 64)),
                    (int)sequence, updates, new(updates[^1].ObservedAtHostUtcCandidate, null!, null, null, null, [], []))
            }, Mt5CausalAvailabilityCommand.Json);
            var directory = root.CreateSubdirectory(Guid.NewGuid().ToString("N")).FullName;
            new NasdaqConditionalDemoPublication(ManifestSha256, launchSha256, prefix.Length, journalSha256,
                NasdaqConditionalDemoPublication.Hash(report)).Publish(directory, report);
            var pointer = Path.Combine(directory, "latest.json");
            return new(pointer, NasdaqConditionalDemoPublication.Hash(File.ReadAllBytes(pointer)), manifest, ManifestSha256, journal, date, Cut);
        }

        public void Dispose() => root.Delete(recursive: true);
    }

    private sealed class Store : IPaperLedger, IPaperSessionJournal
    {
        public PaperLedgerSnapshot Opening { get; set; } = null!;
        public Dictionary<(Guid, string), PaperSessionJournalEntry> Journal { get; } = [];
        public Dictionary<Guid, decimal> Posted { get; } = [];

        public Task<PaperLedgerSnapshot?> ReadAsync(Guid id, CancellationToken token) =>
            Task.FromResult<PaperLedgerSnapshot?>(id == Opening.AccountId
                ? Opening with { CurrentBalance = Opening.CurrentBalance + Posted.Values.Sum() } : null);

        public Task<PaperOutcomeWriteStatus> PostOutcomeAsync(PaperAuthorizedOutcome request, CancellationToken token) =>
            Task.FromResult(Posted.TryAdd(request.Intent.MovementId, request.Intent.Valuation.GrossHypotheticalPnl)
                ? PaperOutcomeWriteStatus.Recorded : PaperOutcomeWriteStatus.AlreadyRecorded);

        public Task<PaperSessionJournalEntry?> ReadAsync(Guid id, string key, CancellationToken token) =>
            Task.FromResult(Journal.GetValueOrDefault((id, key)));

        public Task<PaperSessionJournalWrite> AppendAsync(PaperSessionJournalEntry entry, CancellationToken token) =>
            Task.FromResult(Journal.TryAdd((entry.SessionId, entry.Key), entry) ? PaperSessionJournalWrite.Recorded :
                Journal[(entry.SessionId, entry.Key)] == entry ? PaperSessionJournalWrite.AlreadyRecorded : PaperSessionJournalWrite.Conflict);

        public Task<PaperLedgerSnapshot> InitializeAsync(PaperAccountOpening request, CancellationToken token) =>
            throw new NotSupportedException();

        public Task PostValuationAsync(Guid id, PaperValuation request, CancellationToken token) => throw new NotSupportedException();

        public Task ReverseValuationAsync(Guid id, Guid reversal, Guid original, PaperProvenance provenance,
            CancellationToken token) => throw new NotSupportedException();
    }
}
