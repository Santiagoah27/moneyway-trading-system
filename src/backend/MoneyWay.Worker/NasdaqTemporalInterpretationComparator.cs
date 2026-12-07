using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqTemporalHypothesis(string Id, int OffsetSeconds, DateTimeOffset FromUtc,
    DateTimeOffset ThroughUtc, string ProvenanceSha256, string Assumption, string? ProvenancePath = null);
internal sealed record NasdaqTemporalComparisonRequest(string Schema, DateTimeOffset AsOfUtc,
    IReadOnlyList<string> RequiredHypothesisIds, IReadOnlyList<NasdaqTemporalHypothesis> Hypotheses,
    IReadOnlyList<NasdaqTemporalComparisonWindow> Windows);
internal sealed record NasdaqTemporalComparisonWindow(string Rule, string Timeframe, DateTimeOffset FromUtc, DateTimeOffset ToUtc);
internal sealed record NasdaqTemporalComparisonBar(Mt5NativeTimestamp NativeOpen, DateTimeOffset ModeledOpen,
    DateTimeOffset ModeledClose, DateTimeOffset ObservedByHostUtcCandidate, Mt5LifecycleReference Receipt,
    Mt5LifecycleValues Values, bool ClosedAndVisible);
internal sealed record NasdaqTemporalComparisonRule(NasdaqTemporalComparisonWindow Window,
    IReadOnlyList<NasdaqTemporalComparisonBar> Members, bool Complete, decimal? High, decimal? Low,
    IReadOnlyList<string> CoverageIssues);
internal sealed record NasdaqTemporalComparisonArm(NasdaqTemporalHypothesis Hypothesis,
    IReadOnlyList<NasdaqTemporalComparisonRule> Rules, IReadOnlyList<string> CloseOrder);
internal sealed record NasdaqTemporalComparison(string Verdict, DateTimeOffset AsOfUtc, Mt5ReceiptPrefixBoundary? Anchor,
    Mt5ReceiptPrefixBoundary Boundary, string? PrefixManifestSha256, IReadOnlyList<NasdaqTemporalComparisonArm> Arms,
    IReadOnlyList<string> Differences, IReadOnlyList<string> Blockers)
{
    public string Schema => "moneyway.nasdaq-temporal-interpretation-comparison.v1";
    public bool DiagnosticOnly => true;
    public bool CanonicalAdmissionPermitted => false;
    public bool CanonicalReady => false;
    public bool OperationalSignal => false;
    public string StrategyEvaluation => "NotEvaluated_RequiresExistingResearchAdmission";
    public string HistoricalGrid => "Unqualified";
    public string AvailabilityBasis => "FirstUsableHistoricalInVerifiedHostReceiptPrefix";
    public string? ObservationContinuity { get; init; }
    public IReadOnlyList<string> PrefixDiagnostics { get; init; } = [];
}

/// <summary>Compares modeled observations from an already verified diagnostic cut without producing replay inputs.</summary>
internal static class NasdaqTemporalInterpretationComparator
{
    internal static NasdaqTemporalComparison Compare(Mt5ReceiptCutReport cut, DateTimeOffset asOfUtc,
        IReadOnlyList<string> requiredHypothesisIds, IReadOnlyList<NasdaqTemporalHypothesis> hypotheses,
        IReadOnlyList<NasdaqTemporalComparisonWindow> windows)
    {
        NasdaqTemporalComparison Result(string verdict, IReadOnlyList<NasdaqTemporalComparisonArm> arms,
            IReadOnlyList<string> differences, IReadOnlyList<string> blockers) =>
            new(verdict, asOfUtc, cut.Anchor, cut.Boundary, cut.PrefixManifestSha256, arms, differences, blockers)
            { ObservationContinuity = cut.ObservationContinuity, PrefixDiagnostics = cut.Diagnostics };
        if (asOfUtc.Offset != TimeSpan.Zero || cut.Integrity != Mt5ReceiptStatus.Validated ||
            cut.ExpectedSource != Mt5ReceiptCutDiagnostic.SupportedSource || cut.Anchor is null ||
            cut.Boundary.Sequence <= cut.Anchor.Sequence || !Digest(cut.PrefixManifestSha256) ||
            cut.CutLocalReceiptClockLabel is not { Offset.Ticks: 0 } frontier || frontier > asOfUtc)
            return Result("InsufficientEvidence", [], [], ["VerifiedObservableDiagnosticPrefixRequired"]);
        var ordered = hypotheses.OrderBy(h => h.Id, StringComparer.Ordinal).ToArray();
        if (ordered.Length < 2 || ordered.Select(h => h.Id).Distinct(StringComparer.Ordinal).Count() != ordered.Length ||
            !ordered.Select(h => h.Id).SequenceEqual(requiredHypothesisIds.Order(StringComparer.Ordinal)) ||
            ordered.Any(h => string.IsNullOrWhiteSpace(h.Id) || string.IsNullOrWhiteSpace(h.Assumption) ||
                !Digest(h.ProvenanceSha256) || h.OffsetSeconds is < -50400 or > 50400 ||
                h.FromUtc.Offset != TimeSpan.Zero || h.ThroughUtc.Offset != TimeSpan.Zero ||
                h.FromUtc >= h.ThroughUtc || asOfUtc > h.ThroughUtc))
            return Result("InsufficientEvidence", [], [], ["IncompleteOrUnscopedInterpretationSet"]);
        if (windows.Count == 0 || windows.Select(w => w.Rule).Distinct(StringComparer.Ordinal).Count() != windows.Count ||
            windows.Any(w => string.IsNullOrWhiteSpace(w.Rule) || !NasdaqEvidenceCoverage.Timeframes.ContainsKey(w.Timeframe) ||
                w.FromUtc.Offset != TimeSpan.Zero || w.ToUtc.Offset != TimeSpan.Zero ||
                w.FromUtc.Ticks % TimeSpan.TicksPerSecond != 0 || w.ToUtc.Ticks % TimeSpan.TicksPerSecond != 0 ||
                w.FromUtc >= w.ToUtc || w.ToUtc > asOfUtc || ordered.Any(h => w.FromUtc < h.FromUtc)))
            return Result("InsufficientEvidence", [], [], ["InvalidOrUnsupportedComparisonWindow"]);

        var arms = ordered.Select(h => Project(h, cut, windows, frontier)).ToArray();
        var baseline = arms[0];
        var differences = baseline.Rules.Where((rule, index) => arms.Skip(1).Any(arm =>
            !rule.Members.Select(Identity).SequenceEqual(arm.Rules[index].Members.Select(Identity)) ||
            !rule.CoverageIssues.SequenceEqual(arm.Rules[index].CoverageIssues) ||
            rule.High != arm.Rules[index].High || rule.Low != arm.Rules[index].Low))
            .Select(rule => rule.Window.Rule).ToList();
        if (arms.Skip(1).Any(arm => !baseline.CloseOrder.SequenceEqual(arm.CloseOrder)))
            differences.Add("ModeledCloseOrdering");
        var blockers = arms.SelectMany(arm => arm.Rules.SelectMany(rule => rule.CoverageIssues
            .Select(issue => $"{arm.Hypothesis.Id}:{rule.Window.Rule}:{issue}"))).ToArray();
        return Result(blockers.Length > 0 ? "InsufficientEvidence" : differences.Count > 0 ? "Divergent" : "Invariant",
            arms, differences, blockers);
    }

    private static object Identity(NasdaqTemporalComparisonBar bar) =>
        (bar.NativeOpen, bar.Receipt, bar.Values, bar.ClosedAndVisible, bar.ObservedByHostUtcCandidate);

    internal static NasdaqTemporalComparisonArm Project(NasdaqTemporalHypothesis h, Mt5ReceiptCutReport cut,
        IReadOnlyList<NasdaqTemporalComparisonWindow> windows, DateTimeOffset frontier)
    {
        var rules = windows.OrderBy(w => w.Rule, StringComparer.Ordinal).Select(window =>
        {
            var duration = NasdaqEvidenceCoverage.Duration(NasdaqEvidenceCoverage.Timeframes[window.Timeframe]);
            var firstNative = window.FromUtc.ToUnixTimeSeconds() + h.OffsetSeconds;
            var endNative = window.ToUtc.ToUnixTimeSeconds() + h.OffsetSeconds;
            var samples = cut.Samples.Where(s => s.Timeframe == window.Timeframe &&
                s.OpenTimeNative.Raw >= firstNative && s.OpenTimeNative.Raw < endNative &&
                s.LocalReceiptClockLabel is { } label && label.Offset == TimeSpan.Zero && label <= frontier &&
                s.FirstUsableHistorical.Receipt.Sequence > cut.Anchor!.Sequence &&
                s.FirstUsableHistorical.Receipt.Sequence <= cut.Boundary.Sequence).ToArray();
            var members = samples.Select(s =>
            {
                var open = DateTimeOffset.FromUnixTimeSeconds(s.OpenTimeNative.Raw - h.OffsetSeconds);
                var close = open + duration;
                var first = s.FirstUsableHistorical;
                return new NasdaqTemporalComparisonBar(s.OpenTimeNative, open, close, s.LocalReceiptClockLabel!.Value,
                    first.Receipt, first.Values, close <= s.LocalReceiptClockLabel.Value &&
                    first.SourcePosition > 0 && first.Usable && first.ReceiptStatus == Mt5ReceiptStatus.Validated);
            }).OrderBy(s => s.ModeledOpen).ThenBy(s => s.Receipt.Sequence)
                .ThenBy(s => s.Receipt.RecordSha256, StringComparer.Ordinal).ToArray();
            var issues = new List<string>();
            if (members.Length == 0 || members[0].ModeledOpen != window.FromUtc || members[^1].ModeledClose != window.ToUtc)
                issues.Add("WindowEdgesNotCovered");
            if (members.Zip(members.Skip(1)).Any(pair => pair.First.ModeledClose != pair.Second.ModeledOpen))
                issues.Add("MissingDuplicateOrOverlappingSlots");
            if (samples.Any(s => s.SpansInterruption))
                issues.Add("ObservedInterruption");
            if (members.Any(b => !b.ClosedAndVisible || b.Values.ExactOhlc() is null))
                issues.Add("UsableClosedBarNotEstablished");
            var complete = issues.Count == 0;
            return new NasdaqTemporalComparisonRule(window, members, complete,
                complete && window.Timeframe == "H1" ? members.Max(b => b.Values.ExactOhlc()!.Value.High) : null,
                complete && window.Timeframe == "H1" ? members.Min(b => b.Values.ExactOhlc()!.Value.Low) : null, issues.ToArray());
        }).ToArray();
        var order = rules.SelectMany(rule => rule.Members.Where(b => b.ClosedAndVisible &&
                b.ModeledClose <= rule.Window.ToUtc).Select(b =>
                (b.ModeledClose, Id: FormattableString.Invariant($"{rule.Window.Rule}:{b.NativeOpen.Raw}"))))
            .GroupBy(b => b.ModeledClose).OrderBy(group => group.Key)
            .Select(group => string.Join("|", group.Select(b => b.Id).Order(StringComparer.Ordinal))).ToArray();
        return new(h, rules, order);
    }

    private static bool Digest(string? value) => value is { Length: 64 } && value.All(char.IsAsciiHexDigit);
}
