using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqQualifiedWarmupPolicy(string Version, Mt5ReceiptPrefixBoundary Snapshot);

internal sealed record NasdaqQualifiedWarmupBar(string Timeframe, Mt5NativeTimestamp NativeOpen,
    DateTimeOffset NominalOpenUtc, DateTimeOffset NominalCloseUtc, int HistoricalSourcePosition,
    ulong CopyStartedElapsedUs, ulong CopyFinishedElapsedUs);

internal sealed record NasdaqQualifiedWarmupTrace(string Version, Mt5LifecycleReference Snapshot,
    DateTimeOffset FirstVerifiedSnapshotAvailabilityUpperUtc, Mt5ReceiptPrefixBoundary QualificationReceipt,
    string GridEvidenceSha256, string QualificationProvenanceSha256, DateTimeOffset QualificationAvailabilityUpperUtc,
    DateTimeOffset EffectiveAsOfUtc, IReadOnlyList<NasdaqQualifiedWarmupBar> Bars);

internal static class NasdaqQualifiedWarmup
{
    internal const string Version = "EXP-NQ-QUALIFIED-WARMUP-SNAPSHOT-V1";

    internal static (NasdaqQualifiedWarmupTrace? Trace, Mt5ReceiptCutSample[] Samples, string? Blocker) Resolve(
        NasdaqQualifiedWarmupPolicy policy, NasdaqPreparationNativeGrid grid, Mt5ReceiptRecord? record,
        Mt5ReceiptCutReport cut, IReadOnlyDictionary<long, Mt5LocalReceiptLabel> discoveries,
        DateTimeOffset effective, int hostBudget, int offset, string gridHash)
    {
        if (policy.Version != Version || policy.Snapshot is not { } pin || grid.QualifiedSnapshot != pin)
            return (null, [], "QualifiedWarmupPolicyOrBindingMismatch");
        if (!discoveries.TryGetValue(pin.Sequence, out var discovery) || discovery.Sha256 != pin.RecordSha256 ||
            discovery.ObservedAtHostUtcCandidate.AddMilliseconds(hostBudget) > effective)
            return (null, [], "QualifiedWarmupSnapshotNotObservable");
        var snapshotAvailable = discovery.ObservedAtHostUtcCandidate.AddMilliseconds(hostBudget);
        if (record is not { CompleteNativeSampleObserved: true, Observation: { } snapshot } ||
            snapshot.Metadata.Sequence != pin.Sequence || snapshot.RecordSha256 != pin.RecordSha256 ||
            snapshot.DirectoryScope != cut.DirectoryScope || snapshot.Metadata.ProbeSha256 is null ||
            snapshot.Company != grid.Company || snapshot.Server != grid.Server || snapshot.NativeSymbol != grid.Symbol ||
            snapshot.Demo != grid.Demo || pin.Sequence > grid.BindingReceipt.Sequence || grid.AvailableByUtc < snapshotAvailable)
            return (null, [], "QualifiedWarmupSnapshotIntegrityOrOrderInvalid");

        var source = new Mt5LifecycleReference(snapshot.RecordFile, snapshot.RecordSha256, pin.Sequence,
            snapshot.Metadata.RunId, snapshot.Metadata.PollSequence, snapshot.Metadata.Event,
            snapshot.Metadata.ProbeFile, snapshot.Metadata.ProbeSha256);
        var samples = new List<Mt5ReceiptCutSample>();
        var bars = new List<NasdaqQualifiedWarmupBar>();
        var prior = cut.Samples.Where(sample => sample.FirstUsableHistorical.Receipt.Sequence <= pin.Sequence)
            .ToLookup(sample => (sample.Timeframe, sample.OpenTimeNative.Raw));
        foreach (var frame in snapshot.Timeframes.Where(frame => frame.Timeframe is "H4" or "H1"))
        {
            var period = (long)NasdaqEvidenceCoverage.Duration(NasdaqEvidenceCoverage.Timeframes[frame.Timeframe]).TotalSeconds;
            if (frame.PeriodSeconds != period || frame.SynchronizedBefore is not { Value: 1, ErrorCode: 0 } ||
                frame.SynchronizedAfter is not { Value: 1, ErrorCode: 0 } || frame.HeadConsistent != true ||
                frame.CopyStartedElapsedUs is not { } started || frame.CopyFinishedElapsedUs is not { } finished || finished < started)
                return (null, [], "QualifiedWarmupFrameUnusable");
            var start = frame.Timeframe == "H4" ? grid.H4StartNative : grid.AsiaStartNative;
            foreach (var bar in frame.Bars.Where(bar => bar.SeriesPosition > 0 && bar.OpenTimeNative.Raw >= start &&
                         bar.OpenTimeNative.Raw <= grid.PreparationNative - period).OrderBy(bar => bar.OpenTimeNative.Raw))
            {
                var raw = bar.OpenTimeNative.Raw;
                if ((raw - start) % period != 0)
                    return (null, [], "QualifiedWarmupNativeGridConflict");
                var values = new Mt5LifecycleValues(bar.OpenLiteral, bar.HighLiteral, bar.LowLiteral, bar.CloseLiteral);
                if (!bar.OhlcValid || values.ExactOhlc() is not { } ohlc || prior[(frame.Timeframe, raw)].Any(sample =>
                        sample.FirstUsableHistorical.Values.ExactOhlc() != ohlc))
                    return (null, [], "QualifiedWarmupPriceEvidenceConflict");
                var open = DateTimeOffset.FromUnixTimeSeconds(raw - offset);
                bars.Add(new(frame.Timeframe, bar.OpenTimeNative, open, open.AddSeconds(period), bar.SeriesPosition, started, finished));
                samples.Add(new(frame.Timeframe, bar.OpenTimeNative,
                    new(source, bar.SeriesPosition, values, Mt5ReceiptStatus.Validated, true, true, true),
                    snapshot.GeneratedGmtCandidate, discovery.ObservedAtHostUtcCandidate, false, 0));
            }
        }
        return (new(Version, source, snapshotAvailable, grid.BindingReceipt, gridHash, grid.Provenance.Sha256,
            grid.AvailableByUtc.AddMilliseconds(hostBudget), effective, bars), [.. samples], null);
    }
}
