using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqLowerWarmupPolicy(string Version, NasdaqEvidenceFile Manifest);
internal sealed record NasdaqLowerWarmupManifest(string Version, DateOnly DevelopmentDate, string Company, string Server,
    string Symbol, bool Demo, string PreparationGridSha256, NasdaqEvidenceFile HistoricalGridBasis, NasdaqEvidenceFile AcquisitionBasis,
    long M1LondonOpenNative, long M5LondonOpenNative, long PreparationNative, bool SynchronizedBefore, bool SynchronizedAfter,
    DateTimeOffset CaptureStartedUtc, DateTimeOffset CaptureFinishedUtc, Mt5ReceiptPrefixBoundary SnapshotReceipt,
    Mt5ReceiptPrefixBoundary QualificationReceipt, DateTimeOffset QualificationAvailableByUtc, NasdaqEvidenceFile M1, NasdaqEvidenceFile M5);
internal sealed record NasdaqLowerWarmupAcquisition(string Company, string Server, string Symbol, bool Demo,
    DateTimeOffset CaptureStartedUtc, DateTimeOffset CaptureFinishedUtc,
    Mt5ReceiptPrefixBoundary SnapshotReceipt, string M1Sha256, string M5Sha256, bool SynchronizedBefore, bool SynchronizedAfter);
internal sealed record NasdaqLowerWarmupHistoricalGrid(DateOnly DevelopmentDate, string Company, string Server, string Symbol, bool Demo,
    DateTimeOffset LondonUtc, DateTimeOffset PreparationUtc, long LondonOpenNative, long PreparationNative,
    string EvidenceKind, NasdaqEvidenceFile SourceEvidence);
internal sealed record NasdaqLowerWarmupRow(string Frame, Mt5NativeTimestamp Open, decimal PriceOpen, decimal High, decimal Low, decimal Close);
internal sealed record NasdaqLowerWarmupInput(NasdaqLowerWarmupManifest Manifest, IReadOnlyList<NasdaqLowerWarmupRow> Rows,
    NasdaqLowerWarmupHistoricalGrid Grid);
internal sealed record NasdaqLowerWarmupTrace(string Version, string ManifestSha256, string HistoricalGridSha256,
    string HistoricalGridEvidenceKind, string HistoricalGridSourceSha256, string AcquisitionSha256,
    string M1Sha256, string M5Sha256, DateTimeOffset CaptureStartedHostUtc, DateTimeOffset CaptureFinishedHostUtc,
    Mt5ReceiptPrefixBoundary SnapshotReceipt, Mt5ReceiptPrefixBoundary QualificationReceipt, DateTimeOffset SnapshotAvailableUpperUtc,
    DateTimeOffset QualifiedAvailableUpperUtc, DateTimeOffset NominalLondonUtc, DateTimeOffset NominalHandoffUtc,
    DateTimeOffset EffectiveAsOfUtc, IReadOnlyList<Mt5LocalReceiptLabel> OverlapReceipts);
internal sealed record NasdaqLowerWarmupSnapshot(NasdaqLowerWarmupTrace Trace, IReadOnlyList<(Mt5NativeTimestamp Native, Candle Candle)> Candles);

internal static class NasdaqLowerWarmup
{
    internal const string Version = "EXP-NQ-QUALIFIED-LOWER-TIMEFRAME-WARMUP-V1";
    internal const int M1Count = 360, M5Count = 72;

    internal static (NasdaqLowerWarmupSnapshot? Snapshot, string? Blocker) Resolve(NasdaqEffectivePreparationPolicy policy,
        NasdaqLowerWarmupInput? input, NasdaqProspectiveShadowReport shadow, Mt5ReceiptCutReport cut,
        NasdaqLowerTimeframeBoundaryTrace? liveGrid, DateTimeOffset london, DateTimeOffset prep,
        int offset, int hostBudget, double radius, Func<Mt5ReceiptCutSample, Candle?> projectOverlap)
    {
        var configuration = policy.LowerTimeframeWarmup!;
        var effective = policy.EffectiveAsOfUtc;
        if (configuration.Version != Version || configuration.Manifest is null) return (null, "UnsupportedLowerWarmupPolicy");
        if (liveGrid is null || liveGrid.QualificationAvailabilityUpperUtc > effective)
            return (null, "LowerWarmupLiveGridNotObservableAtPreparation");
        if (input?.Manifest is not { } evidence ||
            !NasdaqEffectivePreparation.IsObservable(evidence.QualificationReceipt, evidence.QualificationAvailableByUtc, shadow, effective, hostBudget))
            return (null, "LowerWarmupQualificationNotObservable");
        var source = cut.ExpectedSource;
        if (evidence.Version != Version || evidence.DevelopmentDate != shadow.DeclaredDevelopmentDate ||
            !evidence.Demo || !source.Demo || evidence.Company != source.Company || evidence.Server != source.Server ||
            evidence.Symbol != source.NativeSymbol || evidence.PreparationGridSha256 != policy.GridEvidence.Sha256 ||
            evidence.HistoricalGridBasis is null || evidence.AcquisitionBasis is null ||
            evidence.M1LondonOpenNative != london.ToUnixTimeSeconds() + offset ||
            evidence.M5LondonOpenNative != evidence.M1LondonOpenNative || evidence.PreparationNative != prep.ToUnixTimeSeconds() + offset ||
            input.Grid is not { LondonUtc.Offset.Ticks: 0, PreparationUtc.Offset.Ticks: 0, SourceEvidence: not null } historicalGrid ||
            historicalGrid.EvidenceKind is not ("DatedProviderMapping" or "SameFeedIndependentUtcInterval") ||
            historicalGrid.DevelopmentDate != evidence.DevelopmentDate || historicalGrid.Company != source.Company ||
            historicalGrid.Server != source.Server || historicalGrid.Symbol != source.NativeSymbol || !historicalGrid.Demo ||
            historicalGrid.LondonUtc != london || historicalGrid.PreparationUtc != prep ||
            historicalGrid.LondonOpenNative != evidence.M1LondonOpenNative || historicalGrid.PreparationNative != evidence.PreparationNative)
            return (null, "LowerWarmupHistoricalGridAmbiguousOrMismatched");

        var label = shadow.DiscoveryPrefix.SingleOrDefault(row => row.Sequence == evidence.SnapshotReceipt?.Sequence &&
            row.Sha256 == evidence.SnapshotReceipt.RecordSha256);
        if (label is null || label.Sequence > evidence.QualificationReceipt.Sequence ||
            label.ObservedAtHostUtcCandidate.AddMilliseconds(hostBudget) > evidence.QualificationAvailableByUtc ||
            !evidence.SynchronizedBefore || !evidence.SynchronizedAfter || evidence.CaptureStartedUtc.Offset != TimeSpan.Zero ||
            evidence.CaptureFinishedUtc.Offset != TimeSpan.Zero || evidence.CaptureStartedUtc > evidence.CaptureFinishedUtc ||
            evidence.CaptureStartedUtc < prep.AddMilliseconds(radius + hostBudget) ||
            evidence.CaptureFinishedUtc > label.ObservedAtHostUtcCandidate.AddMilliseconds(-2 * hostBudget))
            return (null, "LowerWarmupAcquisitionOrClosureUnproven");
        if (input.Rows.Count != M1Count + M5Count) return (null, "LowerWarmupCoverageIncomplete");

        var qualified = new List<(Mt5NativeTimestamp Native, Candle Candle)>();
        var overlapReceipts = new List<Mt5LocalReceiptLabel>();
        foreach (var name in new[] { "M1", "M5" })
        {
            var frame = NasdaqEvidenceCoverage.Timeframes[name];
            var period = NasdaqEvidenceCoverage.Duration(frame);
            var rows = input.Rows.Where(row => row.Frame == name).OrderBy(row => row.Open.Raw).ToArray();
            if (rows.Length != (name == "M1" ? M1Count : M5Count)) return (null, "LowerWarmupCoverageIncomplete");
            var live = cut.Samples.Where(sample => sample.Timeframe == name && sample.OpenTimeNative.Raw < evidence.PreparationNative)
                .Select(sample => (Sample: sample, Candle: projectOverlap(sample))).Where(pair => pair.Candle is not null)
                .ToDictionary(pair => pair.Sample.OpenTimeNative.Raw);
            for (var i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                var open = london.AddTicks(period.Ticks * i);
                if (row.Open.Raw != open.ToUnixTimeSeconds() + offset || open + period > prep)
                    return (null, "LowerWarmupCoverageIncompleteOrOffGrid");
                if (row.High < Math.Max(row.PriceOpen, row.Close) || row.Low > Math.Min(row.PriceOpen, row.Close) || row.High < row.Low)
                    return (null, "LowerWarmupInvalidOhlc");
                var candle = new Candle(NasdaqEvidenceSources.Provider, NasdaqEvidenceSources.Instrument, frame,
                    open, open + period, row.PriceOpen, row.High, row.Low, row.Close, null);
                if (live.TryGetValue(row.Open.Raw, out var observed))
                {
                    if (!SameOhlc(candle, observed.Candle!)) return (null, "LowerWarmupOverlapConflict");
                    overlapReceipts.Add(new(observed.Sample.FirstUsableHistorical.Receipt.Sequence,
                        observed.Sample.FirstUsableHistorical.Receipt.RecordSha256, observed.Sample.LocalReceiptClockLabel!.Value));
                }
                else if (open >= prep.AddMinutes(-5)) return (null, "LowerWarmupOverlapUnavailable");
                qualified.Add((row.Open, candle));
            }
        }
        for (var index = 0; index < M5Count; index++)
        {
            var five = qualified[M1Count + index].Candle;
            var minutes = qualified.Skip(index * 5).Take(5).Select(item => item.Candle).ToArray();
            if (five.Open != minutes[0].Open || five.Close != minutes[^1].Close ||
                five.High != minutes.Max(bar => bar.High) || five.Low != minutes.Min(bar => bar.Low))
                return (null, "LowerWarmupCrossTimeframeConflict");
        }
        return (new(new(Version, configuration.Manifest.Sha256, evidence.HistoricalGridBasis.Sha256,
            historicalGrid.EvidenceKind, historicalGrid.SourceEvidence.Sha256, evidence.AcquisitionBasis.Sha256,
            evidence.M1.Sha256, evidence.M5.Sha256, evidence.CaptureStartedUtc, evidence.CaptureFinishedUtc, evidence.SnapshotReceipt!,
            evidence.QualificationReceipt, label.ObservedAtHostUtcCandidate.AddMilliseconds(hostBudget),
            evidence.QualificationAvailableByUtc.AddMilliseconds(hostBudget), london, prep, effective,
            Array.AsReadOnly(overlapReceipts.Distinct().OrderBy(receipt => receipt.Sequence).ToArray())), qualified.AsReadOnly()), null);
    }

    internal static bool SameOhlc(Candle first, Candle second) =>
        (first.Open, first.High, first.Low, first.Close) == (second.Open, second.High, second.Low, second.Close);
}
