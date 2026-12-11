using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqClosureAwareCoveragePolicy(string Version, NasdaqEvidenceFile Manifest);
internal sealed record NasdaqScheduleWindow(DateTimeOffset Start, DateTimeOffset End);
internal sealed record NasdaqDatedScheduleException(DateOnly LocalDate, NasdaqScheduleWindow Scope,
    NasdaqScheduleWindow[] Quote, NasdaqScheduleWindow[] Trade, NasdaqEvidenceFile Provenance);
internal sealed record NasdaqClosureAwareManifest(string Version, DateOnly DevelopmentDate, string Company, string Server,
    string Symbol, bool Demo, string Zone, NasdaqScheduleWindow Scope, string NativeGridSha256,
    Mt5ReceiptPrefixBoundary BindingReceipt, DateTimeOffset AvailableByUtc, NasdaqEvidenceFile QuoteProvenance,
    NasdaqEvidenceFile TradeProvenance, NasdaqScheduleWindow[] Quote, NasdaqScheduleWindow[] Trade, NasdaqDatedScheduleException[] Exceptions);
internal sealed record NasdaqClosureAwareTrace(string ManifestSha256, string NativeGridSha256,
    Mt5ReceiptPrefixBoundary BindingReceipt, DateTimeOffset QualificationAvailabilityUpperUtc, string Zone,
    IReadOnlyList<NasdaqCoverageInterval> QuotedUtc, IReadOnlyList<NasdaqCoverageInterval> TradeUtc);

internal static class NasdaqClosureAwareCoverage
{
    internal const int MaxIntervals = 32;

    internal static (NasdaqClosureAwareTrace? Trace, string? Blocker) Resolve(NasdaqEffectivePreparationPolicy policy,
        NasdaqClosureAwareManifest? manifest, NasdaqProspectiveShadowReport shadow, DateTimeOffset asiaStart,
        DateTimeOffset preparation, int hostBudget)
    {
        var coverage = policy.ClosureAwareCoverage!;
        if (coverage.Version != NasdaqClosureAwareInventory.PolicyId)
            return (null, "UnsupportedH1CoveragePolicy");
        if (manifest is null || !NasdaqEffectivePreparation.IsObservable(manifest.BindingReceipt, manifest.AvailableByUtc, shadow,
                policy.EffectiveAsOfUtc, hostBudget))
            return (null, "ClosureScheduleNotObservable");
        var source = shadow.Evidence!.ExpectedSource;
        if (manifest.Version != coverage.Version || manifest.DevelopmentDate != shadow.DeclaredDevelopmentDate || !manifest.Demo ||
            manifest.Company != source.Company || manifest.Server != source.Server || manifest.Symbol != source.NativeSymbol ||
            manifest.NativeGridSha256 != policy.GridEvidence.Sha256 || manifest.Scope is not { } scope ||
            scope.Start != asiaStart || scope.End != preparation)
            return (null, "ClosureScheduleIdentityOrGridMismatch");
        if (manifest.Zone is not { Length: > 0 and <= 128 } || !TimeZoneInfo.TryFindSystemTimeZoneById(manifest.Zone, out var zone) ||
            !Valid(scope, zone) || !ValidList(manifest.Quote, scope, zone) || !ValidList(manifest.Trade, scope, zone) ||
            manifest.Exceptions is not { Length: <= MaxIntervals } || manifest.Exceptions.Any(item => item?.Scope is null ||
                item.LocalDate != DateOnly.FromDateTime(item.Scope.Start.DateTime) || item.Scope.End.DateTime > item.Scope.Start.Date.AddDays(1) ||
                !ValidWithin(item.Scope, scope, zone) || !ValidList(item.Quote, item.Scope, zone) || !ValidList(item.Trade, item.Scope, zone)) ||
            Overlaps(manifest.Exceptions.Select(item => item.Scope)))
            return (null, "ClosureScheduleAmbiguousOrConflicting");

        var quote = Apply(manifest.Quote, manifest.Exceptions, item => item.Quote);
        var trade = Apply(manifest.Trade, manifest.Exceptions, item => item.Trade);
        if (trade.Any(interval => QuotedTicks(interval.StartUtc, interval.EndUtc, quote) != (interval.EndUtc - interval.StartUtc).Ticks))
            return (null, "ClosureTradeOutsideQuotedSchedule");
        return (new(coverage.Manifest.Sha256, manifest.NativeGridSha256, manifest.BindingReceipt,
            manifest.AvailableByUtc.AddMilliseconds(hostBudget), manifest.Zone, Array.AsReadOnly(quote), Array.AsReadOnly(trade)), null);
    }

    internal static IReadOnlySet<DateTimeOffset> FindConflicts(NasdaqClosureAwareTrace schedule, Mt5ReceiptCutReport cut,
        IReadOnlyDictionary<long, Mt5LocalReceiptLabel> discoveries, DateTimeOffset start, DateTimeOffset end,
        DateTimeOffset effective, DateTimeOffset supportStart, double liveRadius, int offset, int hostBudget) =>
        FindConflicts(schedule.QuotedUtc, cut, discoveries, start, end, effective, supportStart, liveRadius, offset, hostBudget);

    internal static IReadOnlySet<DateTimeOffset> FindConflicts(IReadOnlyList<NasdaqCoverageInterval> quoted, Mt5ReceiptCutReport cut,
        IReadOnlyDictionary<long, Mt5LocalReceiptLabel> discoveries, DateTimeOffset start, DateTimeOffset end,
        DateTimeOffset effective, DateTimeOffset supportStart, double liveRadius, int offset, int hostBudget)
    {
        var conflicting = new HashSet<DateTimeOffset>();
        foreach (var frame in cut.Samples.Where(Visible).GroupBy(sample => sample.Timeframe))
        {
            var period = NasdaqEvidenceCoverage.Duration(NasdaqEvidenceCoverage.Timeframes[frame.Key]);
            var opens = frame.Select(sample => DateTimeOffset.FromUnixTimeSeconds(sample.OpenTimeNative.Raw - offset))
                .Where(open => open < end && open + period > start).Order().ToArray();
            foreach (var open in opens)
                if (QuotedTicks(open, open + period, quoted) == 0 ||
                    frame.Key == "H1" && (open - start).Ticks % period.Ticks != 0)
                    Mark(open, open + period);

            // A lower-frame gap is known only when both neighboring closed samples were observable at this cut.
            if (frame.Key is "M1" or "M5")
                foreach (var (left, right) in opens.Zip(opens.Skip(1)))
                    if (left + period < right && QuotedTicks(left + period, right, quoted) > 0)
                        foreach (var interval in quoted)
                            Mark(Max(left + period, interval.StartUtc), Min(right, interval.EndUtc));
        }
        return conflicting;

        bool Visible(Mt5ReceiptCutSample sample)
        {
            var historical = sample.FirstUsableHistorical;
            if (sample.Timeframe is not ("H1" or "M5" or "M1") || !historical.Usable || historical.SourcePosition <= 0 ||
                !discoveries.TryGetValue(historical.Receipt.Sequence, out var receipt) || historical.Receipt.RecordSha256 != receipt.Sha256 ||
                sample.LocalReceiptClockLabel != receipt.ObservedAtHostUtcCandidate ||
                receipt.ObservedAtHostUtcCandidate.AddMilliseconds(hostBudget) > effective) return false;
            if (sample.Timeframe == "H1") return true;
            var open = DateTimeOffset.FromUnixTimeSeconds(sample.OpenTimeNative.Raw - offset);
            var period = NasdaqEvidenceCoverage.Duration(NasdaqEvidenceCoverage.Timeframes[sample.Timeframe]);
            return open.AddMilliseconds(-liveRadius) >= supportStart &&
                (open + period).AddMilliseconds(liveRadius) <= receipt.ObservedAtHostUtcCandidate.AddMilliseconds(-hostBudget);
        }

        void Mark(DateTimeOffset from, DateTimeOffset through)
        {
            if (from >= through) return;
            for (var slot = start; slot < end; slot = slot.AddHours(1))
                if (slot < through && from < slot.AddHours(1)) conflicting.Add(slot);
        }
    }

    private static bool Valid(NasdaqScheduleWindow interval, TimeZoneInfo zone) => interval.Start < interval.End &&
        interval.Start.Offset == interval.End.Offset && Match(interval.Start, zone) && Match(interval.End, zone);

    private static bool Match(DateTimeOffset time, TimeZoneInfo zone) => !zone.IsAmbiguousTime(time.DateTime) &&
        !zone.IsInvalidTime(time.DateTime) && zone.GetUtcOffset(time.DateTime) == time.Offset;

    private static bool ValidWithin(NasdaqScheduleWindow interval, NasdaqScheduleWindow scope, TimeZoneInfo zone) =>
        interval.Start >= scope.Start && interval.End <= scope.End && Valid(interval, zone);

    private static bool ValidList(NasdaqScheduleWindow[]? intervals, NasdaqScheduleWindow scope, TimeZoneInfo zone) =>
        intervals is { Length: <= MaxIntervals } && intervals.All(interval => interval is not null && ValidWithin(interval, scope, zone)) &&
        !Overlaps(intervals);

    private static bool Overlaps(IEnumerable<NasdaqScheduleWindow> intervals)
    {
        var ordered = intervals.OrderBy(interval => interval.Start).ToArray();
        return ordered.Zip(ordered.Skip(1)).Any(pair => pair.First.End > pair.Second.Start);
    }

    private static NasdaqCoverageInterval[] Apply(NasdaqScheduleWindow[] baseline, NasdaqDatedScheduleException[] exceptions,
        Func<NasdaqDatedScheduleException, NasdaqScheduleWindow[]> replacement)
    {
        IEnumerable<NasdaqScheduleWindow> intervals = baseline;
        foreach (var item in exceptions.OrderBy(item => item.Scope.Start))
        {
            intervals = intervals.SelectMany(interval => interval.End <= item.Scope.Start || interval.Start >= item.Scope.End
                ? [interval] : new[] { interval with { End = item.Scope.Start }, interval with { Start = item.Scope.End } }
                    .Where(piece => piece.Start < piece.End)).Concat(replacement(item)).ToArray();
        }
        return intervals.OrderBy(interval => interval.Start).Select(interval => new NasdaqCoverageInterval(
            interval.Start.ToUniversalTime(), interval.End.ToUniversalTime())).ToArray();
    }

    internal static long QuotedTicks(DateTimeOffset from, DateTimeOffset through, IReadOnlyList<NasdaqCoverageInterval> schedule) =>
        schedule.Sum(interval => Math.Max(0, (Min(through, interval.EndUtc) - Max(from, interval.StartUtc)).Ticks));
    private static DateTimeOffset Min(DateTimeOffset left, DateTimeOffset right) => left < right ? left : right;
    private static DateTimeOffset Max(DateTimeOffset left, DateTimeOffset right) => left > right ? left : right;
}
