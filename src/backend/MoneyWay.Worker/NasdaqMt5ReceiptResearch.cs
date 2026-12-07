using System.Globalization;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqMt5ReceiptResearchReport(DateOnly AcquisitionDate, Mt5ReceiptPrefixBoundary? Anchor,
    Mt5ReceiptPrefixBoundary Boundary, string? PrefixManifestSha256, Mt5ReceiptStatus CutIntegrity,
    IReadOnlyList<string> CutDiagnostics, IReadOnlyList<string> Blockers,
    IReadOnlyList<NasdaqNativeResearchFrame> Frames)
{
    public string Schema => "moneyway.nasdaq-mt5-native-receipt-research";
    public int Version => 1;
    public string CandidateId => NasdaqNativeReceiptPivotResearch.CandidateId;
    public int LeftBars => NasdaqNativeReceiptPivotResearch.LeftBars;
    public int RightBars => NasdaqNativeReceiptPivotResearch.RightBars;
    public string Exposure => "ProspectiveDevelopment";
    public string AvailabilityBasis => "first_usable_historical_in_pinned_local_receipt_order";
    public string SessionClassification => "AbstainedNativeCoordinatesOnly";
    public DateTimeOffset? AuthenticatedAvailabilityUtc => null;
    public string ClockUncertainty => "Unresolved";
    public string ProviderFinalization => "Unresolved";
    public bool CanonicalReady => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

internal static class NasdaqMt5ReceiptResearch
{
    internal static NasdaqMt5ReceiptResearchReport Evaluate(Mt5ReceiptCutReport cut,
        IReadOnlyList<Mt5LocalReceiptLabel> journal, DateOnly date, DateOnly? earliestAcquisitionDate = null)
    {
        var blockers = ScopeBlockers(cut, journal, date, earliestAcquisitionDate);
        return new(date, cut.Anchor, cut.Boundary, cut.PrefixManifestSha256, cut.Integrity, cut.Diagnostics, blockers.AsReadOnly(),
            blockers.Count == 0 ? NasdaqEvidenceCoverage.Timeframes.Select(frame => EvaluateFrame(frame.Key,
                (int)NasdaqEvidenceCoverage.Duration(frame.Value).TotalSeconds, cut)).ToArray() : []);
    }

    internal static List<string> ScopeBlockers(Mt5ReceiptCutReport cut,
        IReadOnlyList<Mt5LocalReceiptLabel> journal, DateOnly date, DateOnly? earliestAcquisitionDate = null)
    {
        var blockers = new List<string>();
        var startDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(
            NasdaqEvidenceReadinessCommand.ProspectiveStart, NasdaqSupervisedSessionPolicy.Zone).DateTime);
        if (date < startDate || NasdaqEvidenceReadinessCommand.KnownExposure(date) is
            not (null or NasdaqEvidenceExposure.Development or NasdaqEvidenceExposure.Prospective))
            blockers.Add("protected_or_pre_prospective_acquisition_date");
        if (cut.Integrity != Mt5ReceiptStatus.Validated || cut.Anchor is null)
            blockers.Add("validated_anchored_cut_required");
        if (cut.CutLocalReceiptClockLabel is null || cut.Diagnostics.Contains("local_receipt_clock_labels_incomplete") ||
            cut.Notices.Any(n => n.Reason is "local_receipt_clock_regressed" or "local_receipt_label_conflict"))
            blockers.Add("complete_ordered_discovery_labels_required");
        if (journal.Where(row => row.Sequence > (cut.Anchor?.Sequence ?? 0) && row.Sequence <= cut.Boundary.Sequence)
            .Any(row =>
            {
                var acquired = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(row.ObservedAtHostUtcCandidate,
                    NasdaqSupervisedSessionPolicy.Zone).DateTime);
                return acquired < (earliestAcquisitionDate ?? date) || acquired > date ||
                    (earliestAcquisitionDate is not null && NasdaqRetrospectiveScope.IsProtected(acquired));
            }))
            blockers.Add("discovery_label_outside_declared_bogota_date");

        // Compare native calendar labels. This boundary deliberately performs no time conversion of market data.
        var floor = startDate.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture);
        if (cut.Samples.Select(s => s.OpenTimeNative).Concat(cut.Exclusions.Select(e => e.OpenTimeNative))
            .Any(open => string.CompareOrdinal(open.Display[..10], floor) < 0))
            blockers.Add("pre_prospective_native_history_outside_research_scope");

        return blockers;
    }

    private static NasdaqNativeResearchFrame EvaluateFrame(string timeframe, int periodSeconds, Mt5ReceiptCutReport cut)
    {
        var bars = new List<NasdaqNativeResearchBar>();
        var excludedPrecision = 0;
        foreach (var sample in cut.Samples.Where(s => s.Timeframe == timeframe))
        {
            var first = sample.FirstUsableHistorical;
            if (first.Values.ExactExtremes() is { } prices)
                bars.Add(new(sample.OpenTimeNative, first.Receipt.Sequence, prices.High, prices.Low));
            else
                excludedPrecision++;
        }
        var ambiguous = cut.Timeframes.Any(f => f.Timeframe == timeframe && f.HeadRegressions > 0);
        return NasdaqNativeReceiptPivotResearch.Evaluate(timeframe, periodSeconds, cut.Boundary.Sequence,
            bars, excludedPrecision, ambiguous);
    }
}
