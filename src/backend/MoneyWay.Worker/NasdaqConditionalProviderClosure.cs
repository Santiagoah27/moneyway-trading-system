using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqConditionalClosureQuote(NasdaqEvidenceFile Evidence, NasdaqEvidenceFile Response);

internal sealed record NasdaqConditionalClosurePolicy(string Version, DateOnly DevelopmentDate, int NativeMinusUtcSeconds,
    long ClosedFromNative, long ClosedThroughNative, NasdaqEvidenceFile Provenance, NasdaqConditionalClosureQuote[]? Quotes = null);

internal sealed record NasdaqConditionalClosureTrace(string CandidateId, int NativeMinusUtcSeconds, long ClosedFromNative,
    long ClosedThroughNative, string ProvenanceSha256, DateTimeOffset ModeledClosureStartUtc, DateTimeOffset ModeledClosureEndUtc,
    IReadOnlyList<NasdaqClosureAwareSlot>? Slots = null)
{
    public string CoverageAssumption => "DocumentedTradingBreakHypothesizedAsFullQuoteClosure";
    public bool VerifiedQuoteClosure => false;
    public bool AuthenticatedTemporalMapping => false;
    public bool QualifiedAdmissionPermitted => false;
    public IReadOnlyList<string> UnresolvedEvidence =>
        ["ExactDemoQuoteScheduleNotVerified", "ProviderHistoricTimestampMappingNotAuthenticated"];
}

internal sealed record NasdaqConditionalClosureAdmission(NasdaqConditionalClosureTrace Trace, NasdaqPreparedH1Inventory Inventory);

internal static class NasdaqConditionalProviderClosure
{
    internal const string CandidateId = NasdaqPreparedH1Inventory.ConditionalClosureId;
    internal const int OffsetSeconds = 7200;
    private const int HourSeconds = 3600;

    internal static NasdaqConditionalClosureTrace? Declare(NasdaqConditionalClosurePolicy policy, DateOnly date)
    {
        if (policy.Version != CandidateId || date != policy.DevelopmentDate || date == default ||
            date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday ||
            policy.NativeMinusUtcSeconds != OffsetSeconds || policy.Provenance?.Sha256 is not { Length: 64 } hash ||
            hash.Any(character => character is not (>= '0' and <= '9' or >= 'a' and <= 'f')) || policy.Quotes is { Length: > 16 })
            return null;
        var midnight = new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero).ToUnixTimeSeconds();
        if (policy.ClosedFromNative != midnight || policy.ClosedThroughNative != midnight + HourSeconds)
            return null;
        var start = DateTimeOffset.FromUnixTimeSeconds(midnight - OffsetSeconds);
        return new(CandidateId, OffsetSeconds, midnight, midnight + HourSeconds, hash, start, start.AddHours(1));
    }

    internal static NasdaqConditionalClosureAdmission Inventory(NasdaqConditionalClosureTrace trace, CandleSeries h1, DateOnly date,
        DateTimeOffset effective, DateTimeOffset preparation, IReadOnlySet<DateTimeOffset> conflicts) =>
        new(trace, NasdaqPreparedH1Inventory.Build(h1, date, effective, RequiredCoverage(trace, preparation),
            conflicts, CandidateId, CandidateId));

    internal static IReadOnlyList<NasdaqCoverageInterval> RequiredCoverage(NasdaqConditionalClosureTrace trace, DateTimeOffset preparation) =>
        [new(trace.ModeledClosureEndUtc, preparation)];

    internal static string? EvidenceBlock(NasdaqConditionalClosureTrace trace, DateTimeOffset at, int hostBudget,
        Mt5ReceiptCutReport cut, IReadOnlyDictionary<long, Mt5LocalReceiptLabel> discoveries,
        IReadOnlyList<NasdaqResearchClockPoint> points, IReadOnlyList<Mt5ExecutionCapture> quotes, Mt5ReceiptBatch? batch)
    {
        var asOfLabel = at.AddMilliseconds(-hostBudget);
        bool Visible(long sequence, string? hash) => sequence <= cut.Boundary.Sequence &&
            discoveries.TryGetValue(sequence, out var label) && label.Sha256 == hash && label.ObservedAtHostUtcCandidate <= asOfLabel;
        bool Overlaps(string frame, long open) => frame is "H1" or "M5" or "M1" &&
            open < trace.ClosedThroughNative &&
            open > trace.ClosedFromNative - (long)NasdaqEvidenceCoverage.Duration(NasdaqEvidenceCoverage.Timeframes[frame]).TotalSeconds;
        bool Inside(long nativeMs) => nativeMs >= trace.ClosedFromNative * 1000 && nativeMs < trace.ClosedThroughNative * 1000;
        if (quotes.Any(quote => quote.ReceiptHostUtcCandidate <= asOfLabel && Inside(quote.NativeQuoteTimeMs)) ||
            points.Any(point => point.BindingReceipt is { } binding && Visible(binding.Sequence, binding.Sha256) && Inside(point.NativeTickMs)))
            return "HypothesizedClosureContradictedByQuote";
        if (cut.Samples.Any(sample => Overlaps(sample.Timeframe, sample.OpenTimeNative.Raw) &&
                Visible(sample.FirstUsableHistorical.Receipt.Sequence, sample.FirstUsableHistorical.Receipt.RecordSha256)) ||
            batch?.Records.Any(record => record.CompleteNativeSampleObserved && record.Observation is { } observation &&
                Visible(observation.Metadata.Sequence, observation.RecordSha256) && observation.Timeframes.Any(frame =>
                    frame.HeadConsistent == true && frame.Bars.Any(bar => bar.OhlcValid &&
                        Overlaps(frame.Timeframe, bar.OpenTimeNative.Raw)))) == true)
            return "HypothesizedClosureContradictedByCandle";
        return null;
    }
}
