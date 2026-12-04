using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.MarketData.Replay;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqResearchClockRequest(DateTimeOffset From, DateTimeOffset Through,
    int HostDeviationBudgetMs, NasdaqEvidenceFile[] Sidecars, DateTimeOffset[] Boundaries,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    NasdaqCausalClockPolicy? CausalPolicy = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    NasdaqProspectiveDecisionPolicy? DecisionConsumer = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    NasdaqEffectivePreparationPolicy? EffectivePreparation = null);
internal sealed record NasdaqCausalClockPolicy(long MaximumValidityMs, decimal MaximumDriftPpm,
    DateTimeOffset DeclaredAtHostUtcCandidate, NasdaqEvidenceFile Basis);
internal sealed record NasdaqResearchClockLabel(Mt5LocalReceiptLabel Receipt, long? MonotonicNs);
internal sealed record NasdaqResearchClockPoint(string Nonce, string SidecarSha256, string ReferenceHost,
    long NativeTickMs, DateTimeOffset Before, DateTimeOffset After, long MonotonicBefore, long MonotonicAfter,
    long MonotonicFrequency, decimal ReferenceDeviationMs)
{
    // Derived from the verified prefix, never submitted by the clock request.
    internal Mt5LocalReceiptLabel? BindingReceipt { get; init; }
}
internal sealed record NasdaqResearchClockBar(Mt5ReceiptCutSample Evidence, DateTimeOffset ModeledOpen,
    DateTimeOffset ModeledClose, DateTimeOffset EarliestOpen, DateTimeOffset LatestClose)
{
    public long AvailableFromReceiptSequence => Evidence.FirstUsableHistorical.Receipt.Sequence;
}
internal sealed record NasdaqResearchClockAssessment(string Status, string? Reason, int? OffsetSeconds,
    int? ModeledUncertaintyMs, IReadOnlyList<NasdaqResearchClockBar> SynchronizedSnapshot, int Excluded,
    IReadOnlyList<NasdaqResearchClockPoint> Points)
{
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

internal static class NasdaqProspectiveClockResearch
{
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");
    private static readonly int[] Hypotheses = [7200, 10800];

    internal static NasdaqResearchClockAssessment Assess(NasdaqResearchClockRequest request,
        NasdaqProspectiveShadowReport shadow, IReadOnlyList<NasdaqResearchClockLabel> journal,
        IReadOnlyList<NasdaqResearchClockPoint> points, bool verifyOnly = false)
    {
        NasdaqResearchClockAssessment Abstain(string reason) => new("Abstained", reason, null, null, [], 0, points);
        if (shadow.Evidence is not { } cut || cut.Anchor is null || cut.CutLocalReceiptClockLabel is not { } cutTime)
            return Abstain("UnverifiedReceiptScopeOrIntegrity");
        if (request.From.Offset != TimeSpan.Zero || request.Through.Offset != TimeSpan.Zero || request.From >= request.Through ||
            request.Through > cutTime || request.HostDeviationBudgetMs < (verifyOnly ? 0 : 1) || request.HostDeviationBudgetMs > 60_000 ||
            request.Boundaries.Any(boundary => boundary.Offset != TimeSpan.Zero || boundary < request.From || boundary > request.Through))
            return Abstain("InvalidOrFutureRequestedInterval");
        if (points.Count < 2 || points.Select(point => point.Nonce).Distinct(StringComparer.Ordinal).Count() != points.Count)
            return Abstain("IndependentBracketingPointsRequired");
        var ordered = points.OrderBy(point => point.Before).ToArray();
        if (ordered[0].After > request.From || ordered[^1].Before < request.Through ||
            ordered.Zip(ordered.Skip(1)).Any(pair => pair.First.After >= pair.Second.Before))
            return Abstain("ConsumedIntervalNotBracketed");
        if (ordered.Select(point => point.ReferenceHost).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 1 ||
            ordered.Select(point => point.MonotonicFrequency).Distinct().Count() != 1 ||
            ordered.Any(point => point.MonotonicFrequency <= 0 || point.MonotonicBefore < 0 ||
                point.MonotonicAfter < point.MonotonicBefore || point.ReferenceDeviationMs < 0 ||
                point.ReferenceDeviationMs > request.HostDeviationBudgetMs ||
                Math.Abs((decimal)(point.After - point.Before).TotalMilliseconds -
                    (point.MonotonicAfter - point.MonotonicBefore) * 1000m / point.MonotonicFrequency) > request.HostDeviationBudgetMs) ||
            ordered.Zip(ordered.Skip(1)).Any(pair => pair.First.MonotonicAfter >= pair.Second.MonotonicBefore ||
                Math.Abs((decimal)(pair.Second.Before - pair.First.After).TotalMilliseconds -
                    (pair.Second.MonotonicBefore - pair.First.MonotonicAfter) * 1000m / pair.First.MonotonicFrequency) >
                    request.HostDeviationBudgetMs))
            return Abstain("PointReferenceOrClockDiscontinuity");
        if (cut.Notices.Any(notice => notice.Reason is "collector_clock_candidate_regressed" or "local_receipt_clock_regressed"
                or "collector_run_changed" or "acquisition_interrupted_or_connection_unconfirmed") ||
            cut.Timeframes.Any(frame => frame.HeadRegressions > 0 || frame.NonPeriodHeadAdvancements > 0))
            return Abstain("CollectorClockOrRunDiscontinuity");

        var labels = journal.Where(label => label.Receipt.Sequence > cut.Anchor.Sequence && label.Receipt.Sequence <= cut.Boundary.Sequence)
            .OrderBy(label => label.Receipt.Sequence).ToArray();
        if (labels.Length < 2 || labels[0].Receipt.ObservedAtHostUtcCandidate > request.From ||
            labels[^1].Receipt.ObservedAtHostUtcCandidate < request.Through || labels.Any(label => label.MonotonicNs is null or < 0))
            return Abstain("MonotonicReceiptCoverageMissing");
        decimal Drift(NasdaqResearchClockLabel first, NasdaqResearchClockLabel last) =>
            Math.Abs((decimal)(last.Receipt.ObservedAtHostUtcCandidate - first.Receipt.ObservedAtHostUtcCandidate).TotalMilliseconds -
                (last.MonotonicNs!.Value - first.MonotonicNs!.Value) / 1_000_000m);
        if (labels.Zip(labels.Skip(1)).Any(pair => pair.First.MonotonicNs >= pair.Second.MonotonicNs ||
                Drift(pair.First, pair.Second) > request.HostDeviationBudgetMs) ||
            labels.Any(label => Drift(labels[0], label) > request.HostDeviationBudgetMs))
            return Abstain("ReceiptClockDiscontinuity");

        var fits = ordered.Select(point => Hypotheses.Where(offset =>
        {
            var modeled = DateTimeOffset.FromUnixTimeMilliseconds(checked(point.NativeTickMs - offset * 1000L));
            return modeled >= point.Before && modeled <= point.After;
        }).ToArray()).ToArray();
        if (fits.Any(offsets => offsets.Length != 1) || fits.Select(offsets => offsets[0]).Distinct().Count() != 1)
            return Abstain("OffsetNotUniqueAndConsistent");
        var offset = fits[0][0];
        var uncertainty = checked(request.HostDeviationBudgetMs +
            (int)Math.Ceiling(ordered.Max(point => (point.After - point.Before).TotalMilliseconds)));
        if (verifyOnly)
            return new("ClockPointsConsistent", null, offset, uncertainty, [], 0, ordered);
        var samples = new List<(NasdaqResearchClockBar Bar, Candle Candle)>();
        var excluded = 0;
        foreach (var sample in cut.Samples)
        {
            var timeframe = NasdaqEvidenceCoverage.Timeframes[sample.Timeframe];
            var period = NasdaqEvidenceCoverage.Duration(timeframe);
            var open = DateTimeOffset.FromUnixTimeSeconds(checked(sample.OpenTimeNative.Raw - offset));
            var close = open + period;
            if (close < request.From || open > request.Through) continue;
            var earliestOpen = open.AddMilliseconds(-uncertainty);
            var latestClose = close.AddMilliseconds(uncertainty);
            var label = sample.LocalReceiptClockLabel;
            if (earliestOpen < request.From || latestClose > request.Through || label is null || label > cutTime ||
                latestClose > label.Value.AddMilliseconds(-request.HostDeviationBudgetMs) ||
                request.Boundaries.Any(boundary => (boundary >= earliestOpen && boundary <= open.AddMilliseconds(uncertainty)) ||
                    (boundary >= close.AddMilliseconds(-uncertainty) && boundary <= latestClose)) ||
                sample.FirstUsableHistorical.Values.ExactOhlc() is not { } price)
            {
                excluded++;
                continue;
            }
            samples.Add((new(sample, open, close, earliestOpen, latestClose),
                new(Provider, Symbol, timeframe, open, close, price.Open, price.High, price.Low, price.Close, null)));
        }
        if (samples.GroupBy(item => item.Candle.Timeframe).Any(group => group.OrderBy(item => item.Candle.OpenTimeUtc)
            .Zip(group.OrderBy(item => item.Candle.OpenTimeUtc).Skip(1))
            .Any(pair => pair.First.Candle.CloseTimeUtc > pair.Second.Candle.OpenTimeUtc)))
            return Abstain("NativeSeriesOverlap");

        var series = NasdaqEvidenceCoverage.Timeframes.Values.Select(timeframe => new CandleSeries(Provider, Symbol, timeframe,
            samples.Select(item => item.Candle).Where(candle => candle.Timeframe == timeframe).OrderBy(candle => candle.OpenTimeUtc)));
        var cursor = new CanonicalMultiTimeframeReplayCursor(series);
        // Only the assembled snapshot at the verified receipt cut is exposed. Intermediate nominal
        // close frames are never sent to a strategy evaluator or presented as observed availability.
        var byCandle = samples.ToDictionary(item => item.Candle, item => item.Bar);
        CanonicalMultiTimeframeReplayFrame? last = null;
        while (cursor.TryAdvance(out var frame)) last = frame;
        var snapshot = last?.FramesByTimeframe.SelectMany(frame => frame.Value.AvailableCandles.Select(candle => byCandle[candle])).ToArray() ?? [];
        return new(snapshot.Length > 0 ? "ResearchOnlySnapshotAtReceiptCut" : "Abstained",
            snapshot.Length == 0 ? "NoBoundarySafeObservedSamples" : null, offset, uncertainty, snapshot, excluded, ordered);
    }

    internal static NasdaqResearchClockPoint ReadPoint(NasdaqEvidenceFile file, NasdaqProspectiveShadowReport shadow,
        DateOnly? earliestPointDate = null) =>
        ReadPointCore(file, shadow, earliestPointDate, null)!;

    internal static NasdaqResearchClockPoint? ReadCausalPoint(NasdaqEvidenceFile file, NasdaqProspectiveShadowReport shadow,
        DateOnly? earliestPointDate, DateTimeOffset preparation, int hostBudgetMs) =>
        ReadPointCore(file, shadow, earliestPointDate, (preparation, hostBudgetMs));

    private static NasdaqResearchClockPoint? ReadPointCore(NasdaqEvidenceFile file, NasdaqProspectiveShadowReport shadow,
        DateOnly? earliestPointDate, (DateTimeOffset Preparation, int BudgetMs)? causalFrontier)
    {
        using var json = JsonDocument.Parse(NasdaqEvidenceSources.ReadPinned(file.Path, file.Sha256));
        var root = json.RootElement;
        var cut = shadow.Evidence;
        if (causalFrontier is { } frontier &&
            root.TryGetProperty("receipt_cut", out var citedCut) && citedCut.ValueKind == JsonValueKind.Object &&
            citedCut.TryGetProperty("cut_receipt", out var citedReceipt) && citedReceipt.ValueKind == JsonValueKind.Object &&
            citedReceipt.TryGetProperty("sequence", out var sequence) && sequence.TryGetInt64(out var number) &&
            (number > shadow.Boundary.Sequence || shadow.DiscoveryPrefix.Any(row => row.Sequence == number &&
                row.ObservedAtHostUtcCandidate.AddMilliseconds(frontier.BudgetMs) >= frontier.Preparation)))
            return null;
        if (cut?.Anchor is null || root.GetProperty("schema").GetString() != "moneyway.nasdaq-prospective-temporal-basis-sidecar" ||
            root.GetProperty("version").GetInt32() != 1 || !root.GetProperty("UtcCorrelationCandidate").GetBoolean() ||
            root.GetProperty("UtcMappingVerified").GetBoolean() || root.GetProperty("CanonicalAdmissionPermitted").GetBoolean() ||
            root.GetProperty("OperationalSignal").GetBoolean())
            throw new JsonException("Unlinked or incompatible clock sidecar.");
        var pointDate = DateOnly.ParseExact(root.GetProperty("session").GetProperty("date").GetString()!,
            "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        if (pointDate < (earliestPointDate ?? shadow.DeclaredDevelopmentDate) || pointDate > shadow.DeclaredDevelopmentDate ||
            (earliestPointDate is not null && NasdaqRetrospectiveScope.IsProtected(pointDate)))
            throw new JsonException("Clock sidecar date is outside the authorized acquisition scope.");
        var source = root.GetProperty("source");
        if (source.GetProperty("company").GetString() != cut.ExpectedSource.Company ||
            source.GetProperty("server").GetString() != cut.ExpectedSource.Server ||
            source.GetProperty("symbol").GetString() != cut.ExpectedSource.NativeSymbol || !source.GetProperty("demo").GetBoolean())
            throw new JsonException("Sidecar source differs from the receipt prefix.");
        var sideCut = root.GetProperty("receipt_cut");
        var anchor = sideCut.GetProperty("anchor");
        var receipt = sideCut.GetProperty("cut_receipt");
        var cutSequence = receipt.GetProperty("sequence").GetInt64();
        var label = shadow.DiscoveryPrefix.SingleOrDefault(row => row.Sequence == cutSequence);
        if (anchor.GetProperty("sequence").GetInt64() != cut.Anchor.Sequence ||
            anchor.GetProperty("record_sha256").GetString() != cut.Anchor.RecordSha256 ||
            label is null || receipt.GetProperty("sha256").GetString() != label.Sha256)
            throw new JsonException("Sidecar receipt or anchor is outside this verified prefix.");
        var tick = root.GetProperty("correlated_tick");
        var nonce = tick.GetProperty("nonce").GetString();
        var nativeTick = tick.GetProperty("tick_native").GetProperty("time_msc").GetInt64();
        var m1 = root.GetProperty("same_session_link").GetProperty("matching_m1");
        var nativeOpen = m1.GetProperty("native_open").GetProperty("raw").GetInt64();
        var linked = m1.GetProperty("first_usable_historical").GetProperty("receipt");
        var sample = cut.Samples.SingleOrDefault(item => item.Timeframe == "M1" && item.OpenTimeNative.Raw == nativeOpen);
        var evidence = sample?.FirstUsableHistorical.Receipt;
        var bounds = tick.GetProperty("host_brackets");
        var before = bounds.GetProperty("request_publish_before");
        var after = bounds.GetProperty("receipt_after");
        var first = before.GetProperty("utc_candidate").GetDateTimeOffset();
        var last = after.GetProperty("utc_candidate").GetDateTimeOffset();
        DateOnly BogotaDate(DateTimeOffset utc) => DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTime(utc, NasdaqSupervisedSessionPolicy.Zone).DateTime);
        if (!NasdaqRetrospectiveScope.IsSha256(nonce) || evidence is null ||
            evidence.Sequence != linked.GetProperty("sequence").GetInt64() || evidence.Sequence > cutSequence ||
            evidence.RecordSha256 != linked.GetProperty("record_sha256").GetString() ||
            evidence.ProbeSha256 != linked.GetProperty("probe_sha256").GetString() ||
            nativeTick < nativeOpen * 1000 || nativeTick >= (nativeOpen + 60) * 1000 ||
            first.Offset != TimeSpan.Zero || last.Offset != TimeSpan.Zero || first > last ||
            BogotaDate(first) != pointDate || BogotaDate(last) != pointDate ||
            BogotaDate(label.ObservedAtHostUtcCandidate) != pointDate ||
            sample!.LocalReceiptClockLabel is not { } firstReceiptLabel ||
            last > firstReceiptLabel || last > label.ObservedAtHostUtcCandidate)
            throw new JsonException("Sidecar clock point lacks its exact usable M1 receipt.");
        var reference = tick.GetProperty("utc_reference");
        var measurements = new[] { reference.GetProperty("before"), reference.GetProperty("after") };
        string? host = null;
        decimal deviation = 0;
        for (var index = 0; index < measurements.Length; index++)
        {
            var measurement = measurements[index];
            var parsed = measurement.GetProperty("parsed");
            var current = parsed.GetProperty("reference_host").GetString();
            var query = measurement.GetProperty("query");
            var queryStart = query.GetProperty("utc_before_candidate").GetDateTimeOffset();
            var queryEnd = query.GetProperty("utc_after_candidate").GetDateTimeOffset();
            if (string.IsNullOrWhiteSpace(current) || (host is not null && !host.Equals(current, StringComparison.OrdinalIgnoreCase)) ||
                parsed.GetProperty("status").GetString() != "context_specific" ||
                queryStart.Offset != TimeSpan.Zero || queryEnd.Offset != TimeSpan.Zero || queryStart > queryEnd ||
                queryEnd > label.ObservedAtHostUtcCandidate ||
                (index == 0 ? queryEnd > first : queryStart < last) ||
                parsed.GetProperty("samples").GetArrayLength() == 0)
                throw new JsonException("Sidecar reference unavailable at its cut.");
            host = current;
            foreach (var reading in parsed.GetProperty("samples").EnumerateArray())
            {
                var rtt = reading.GetProperty("reported_roundtrip_seconds").GetDecimal();
                if (rtt < 0) throw new JsonException("Invalid reference round trip.");
                deviation = Math.Max(deviation, (Math.Abs(reading.GetProperty("reported_ntp_offset_seconds").GetDecimal()) + rtt / 2) * 1000);
            }
        }
        return new(nonce!, file.Sha256, host!, nativeTick, first, last, before.GetProperty("monotonic").GetInt64(),
            after.GetProperty("monotonic").GetInt64(), bounds.GetProperty("monotonic_frequency").GetInt64(), deviation)
        { BindingReceipt = label };
    }
}
