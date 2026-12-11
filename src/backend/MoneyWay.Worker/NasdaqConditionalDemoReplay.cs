using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqConditionalDemoUpdate(string CandidateId, DateTimeOffset ObservedAtHostUtcCandidate,
    long ReceiptSequence, string State, string? Reason, NasdaqResearchSimulationOutcome? Outcome);

internal sealed record NasdaqConditionalDemoReport(DateOnly SessionDate, Mt5ReceiptPrefixBoundary Boundary, int ReceiptsConsumed,
    IReadOnlyList<NasdaqConditionalDemoUpdate> Progress, NasdaqConditionalReceiptSimulationReport Latest)
{
    public string Schema => "moneyway.nasdaq-conditional-demo.v1";
    public bool CanonicalAdmissionPermitted => false;
    public bool ExecutionReady => false;
}

internal static class NasdaqConditionalDemoReplay
{
    internal const string View = "conditional-demo";

    internal static NasdaqConditionalDemoReport Run(NasdaqConditionalReceiptSimulationRequest request, Mt5ReceiptBatch batch,
        IReadOnlyList<Mt5LocalReceiptLabel> labels, DateOnly date, Mt5ReceiptCutReport finalCut,
        IReadOnlyList<Mt5ExecutionCapture> quotes, NasdaqConditionalDemoReport? prior = null,
        Dictionary<string, NasdaqConditionalReceiptSimulationLane>? carriedLanes = null, CancellationToken cancellation = default)
    {
        var latest = NasdaqConditionalReceiptSimulation.Evaluate(request, finalCut, labels, date, batch, quotes);
        if (latest.Blocker == "VerifiedDevelopmentReceiptFrontierRequired" || latest.Blocker == "ReceiptDiscoveryOrderInvalid" ||
            latest.Blocker == "ActualPreparationDiscoveryRequired" || latest.Blocker == "InvalidConditionalProviderClosurePolicy")
            return new(date, request.Boundary, 0, [], latest);

        var inspector = new Mt5ReceiptCutDiagnostic();
        var previous = carriedLanes ?? new Dictionary<string, NasdaqConditionalReceiptSimulationLane>(StringComparer.Ordinal);
        var progress = prior?.Progress.ToList() ?? [];
        var lastUpdate = progress.GroupBy(update => update.CandidateId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Last(), StringComparer.Ordinal);
        var count = 0;
        var prefix = new List<Mt5LocalReceiptLabel>();
        var records = batch.Records.OrderBy(record => record.FileName, StringComparer.Ordinal).ToArray();
        var recordCount = 0;
        foreach (var row in labels.Where(row => row.Sequence > request.Anchor.Sequence && row.Sequence <= request.Boundary.Sequence))
        {
            cancellation.ThrowIfCancellationRequested();
            prefix.Add(row);
            count++;
            if (row.Sequence < request.Preparation.Boundary.Sequence || row.Sequence <= prior?.Boundary.Sequence) continue;
            var boundary = new Mt5ReceiptPrefixBoundary(row.Sequence, row.Sha256);
            while (recordCount < records.Length &&
                string.CompareOrdinal(records[recordCount].FileName, boundary.RecordFile) <= 0)
                recordCount++;
            var prefixBatch = batch with { Records = new ArraySegment<Mt5ReceiptRecord>(records, 0, recordCount) };
            var cut = boundary == finalCut.Boundary ? finalCut :
                inspector.Inspect(prefixBatch, finalCut.ExpectedSource, boundary, request.Anchor, prefix);
            latest = NasdaqConditionalReceiptSimulation.Evaluate(request with
            {
                Boundary = boundary, ObservedThroughHostUtcCandidate = row.ObservedAtHostUtcCandidate
            }, cut, prefix, date, prefixBatch, quotes, previous);
            if (latest.Blocker is { } blocker)
                Record(new("Session", row.ObservedAtHostUtcCandidate, row.Sequence, "Abstained", blocker, null));
            foreach (var lane in latest.Lanes)
            {
                previous[lane.Lifecycle.CandidateId] = lane;
                Record(Update(lane, row.ObservedAtHostUtcCandidate, row.Sequence));
            }
        }
        return new(date, request.Boundary, count, progress.AsReadOnly(), latest);

        void Record(NasdaqConditionalDemoUpdate update)
        {
            if (lastUpdate.TryGetValue(update.CandidateId, out var prior) && prior.State == update.State &&
                prior.Reason == update.Reason && Position(prior.Outcome) == Position(update.Outcome)) return;
            lastUpdate[update.CandidateId] = update;
            progress.Add(update);
        }

        static (string?, DateTimeOffset?, decimal?, decimal?, decimal?, DateTimeOffset?, decimal?, decimal?) Position(
            NasdaqResearchSimulationOutcome? outcome) =>
            (outcome?.RealignmentId, outcome?.EntryUtc, outcome?.EntryPrice, outcome?.Stop, outcome?.Target,
                outcome?.ExitEvidenceCloseUtc, outcome?.ExitPrice, outcome?.GrossR);
    }

    internal static NasdaqConditionalDemoUpdate Update(NasdaqConditionalReceiptSimulationLane lane, DateTimeOffset observed, long sequence)
    {
        var outcome = lane.Simulation?.Outcome;
        var state = outcome is { EntryUtc: not null, Status: NasdaqResearchTradeStatus.Incomplete } ? "Open" :
            outcome?.Status.ToString() ?? lane.Lifecycle.NominalProjection?.State.ToString() ?? "Abstained";
        var reason = outcome?.Reason ?? lane.Lifecycle.Blocker ?? lane.Lifecycle.NominalProjection?.Reason;
        return new(lane.Lifecycle.CandidateId, observed, sequence, state, reason, outcome);
    }
}
