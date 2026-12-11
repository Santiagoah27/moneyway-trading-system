using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqProspectiveQuoteBinding(string RealignmentId, NasdaqEvidenceFile Evidence,
    NasdaqEvidenceFile Response, NasdaqEvidenceFile ReviewBasis, Mt5ExecutionReplayQualification Qualification);

internal sealed record NasdaqProspectiveDecisionPolicy(string Version, bool RequireContinuationFvg,
    NasdaqProspectiveQuoteBinding? Quote = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    NasdaqProspectiveEntryRequest? Entry = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    string? LowerTimeframeBoundaryVersion = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    string? LifecycleResearchVersion = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    NasdaqProspectiveFeasibilityRequest? EntryFeasibility = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    NasdaqConditionalClosurePolicy? ConditionalProviderClosure = null);

internal sealed record NasdaqProspectiveDecisionCandle(string Timeframe, Mt5NativeTimestamp NativeOpen,
    DateTimeOffset NominalClose, DateTimeOffset? EarliestOpen, DateTimeOffset? LatestClose, DateTimeOffset AvailableBy,
    long Sequence, string ReceiptSha256, string? ProbeSha256)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool HistoricalWarmup { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? HistoricalExportSha256 { get; init; }
}

internal sealed record NasdaqProspectiveDecisionEvent(string RealignmentId, DateTimeOffset SignalUtc,
    DateTimeOffset AsOfUtc, IReadOnlyList<NasdaqResearchFvgBranch> Fvg, string? ExecutionEvidenceSha256,
    string? ExecutionQualificationBasisSha256, string ExecutionBindingStatus,
    IReadOnlyList<StructuralTargetEvaluation> Targets, IReadOnlyList<NasdaqProspectiveProtectionReview> Protection);

internal sealed record NasdaqProspectiveDecisionArm(string Arm, string Status, NasdaqPersistentH4Decision? H4,
    IReadOnlyList<NasdaqLiquidityInventoryDecision> Liquidity, IReadOnlyList<NasdaqLiquidityResearchProgress> Progress,
    IReadOnlyList<NasdaqProspectiveDecisionEvent> Events);

internal sealed record NasdaqProspectiveDecisionResearch(string Status, string? Reason, DateTimeOffset AsOfUtc,
    string Configuration, bool RequireContinuationFvg, Mt5ReceiptPrefixBoundary Boundary,
    IReadOnlyList<NasdaqProspectiveDecisionCandle> Prefix, IReadOnlyList<NasdaqProspectiveDecisionArm> Arms)
{
    public string ReservationPolicy => NasdaqSessionAttemptReservationV2.CandidateId;
    public string SimulatedEntry => "NotEvaluated_NoApprovedProspectiveEntryTiming";
    public string StandardEvaluation => "NotEvaluated";
    public decimal? NetR => null;
    public bool CanonicalReady => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool IndependentDatasetQualified => false;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? HistoricalConsumedLiquidity { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public NasdaqProspectiveLifecycleReport? LifecycleResearch { get; init; }
}

internal static class NasdaqProspectiveDecisionConsumer
{
    internal const string Version = "nasdaq-causal-receipt-decision-v1";

    internal static NasdaqProspectiveDecisionResearch Evaluate(DateTimeOffset at, DateOnly date, NasdaqWindowTiming window,
        DateTimeOffset londonStart, NasdaqProspectiveDecisionPolicy policy, IReadOnlyList<CandleSeries> preparation,
        DateTimeOffset? h4Start, bool h1Complete, Mt5ReceiptCutReport cut, IReadOnlyDictionary<long, Mt5LocalReceiptLabel> discoveries,
        Func<Mt5ReceiptCutSample, Candle?> project, int offset, decimal uncertainty, int hostBudget,
        NasdaqQualifiedWarmupTrace? warmup, NasdaqLowerTimeframeBoundaryTrace? lowerBoundary,
        NasdaqClosureAwareInventory? inventory, NasdaqLowerWarmupSnapshot? lowerWarmup,
        DateTimeOffset effectivePreparation, string clockBasisSha256,
        NasdaqConditionalClosureAdmission? conditionalClosure = null)
    {
        var prefix = new List<NasdaqProspectiveDecisionCandle>();
        var radius = (double)uncertainty;
        HashSet<string>? historicallyConsumed = null;
        NasdaqProspectiveDecisionResearch Result(string status, string? reason, IReadOnlyList<NasdaqProspectiveDecisionArm>? arms = null) =>
            new(status, reason, at, Version, policy.RequireContinuationFvg, cut.Boundary, prefix.ToArray(), arms ?? [])
            { HistoricalConsumedLiquidity = historicallyConsumed?.Order(StringComparer.Ordinal).ToArray() };
        if (!h1Complete) return Result("Abstained", "AsiaLondonWarmupOrBoundaryUnavailable");
        // Keep the original phase windows. The shared clock shift cannot change relative bar ordering.
        // A qualified discrete slot still needs a closed, observable bar. Require coverage through the latest plausible cut.
        var coverageCut = at.AddMilliseconds(lowerBoundary is null ? -radius : radius);
        var byTimeframe = new List<CandleSeries>();
        foreach (var stream in preparation)
        {
            var period = NasdaqEvidenceCoverage.Duration(stream.Timeframe);
            var lower = period <= TimeSpan.FromMinutes(5);
            var rows = new List<Candle>();
            var name = stream.Timeframe.Amount == 1 ? "M1" : "M5";
            var prior = lower && lowerWarmup is not null
                ? lowerWarmup.Candles.Where(item => item.Candle.Timeframe == stream.Timeframe).ToDictionary(item => item.Native.Raw)
                : null;
            if (prior is not null)
                foreach (var item in prior.Values.OrderBy(item => item.Candle.OpenTimeUtc))
                {
                    var trace = lowerWarmup!.Trace;
                    rows.Add(item.Candle);
                    prefix.Add(new(name, item.Native, item.Candle.CloseTimeUtc, null, null, trace.QualifiedAvailableUpperUtc,
                        trace.SnapshotReceipt.Sequence, trace.SnapshotReceipt.RecordSha256!, null)
                        { HistoricalWarmup = true, HistoricalExportSha256 = name == "M1" ? trace.M1Sha256 : trace.M5Sha256 });
                }
            foreach (var sample in cut.Samples.Where(sample => NasdaqEvidenceCoverage.Timeframes[sample.Timeframe] == stream.Timeframe)
                .OrderBy(sample => sample.OpenTimeNative.Raw))
            {
                var nominalOpen = DateTimeOffset.FromUnixTimeSeconds(checked(sample.OpenTimeNative.Raw - offset));
                var reference = sample.FirstUsableHistorical.Receipt;
                var nominalClose = nominalOpen + period;
                if (lower && lowerBoundary is not null && nominalClose.AddMilliseconds(radius) > londonStart &&
                    nominalClose.AddMilliseconds(-radius) <= coverageCut &&
                    !lowerBoundary.OnGrid(nominalOpen, period) && sample.FirstUsableHistorical is { Usable: true, SourcePosition: > 0 } &&
                    discoveries.TryGetValue(reference.Sequence, out var discovery) && discovery.Sha256 == reference.RecordSha256 &&
                    discovery.ObservedAtHostUtcCandidate == sample.LocalReceiptClockLabel)
                    return Result("Abstained", "LowerTimeframeNativeSlotConflict");
                if (lower && nominalOpen < londonStart) continue;
                if (project(sample) is not { } candle) continue;
                if (reference.ProbeSha256 is not { } probeHash) continue;
                if (!lower && !stream.Candles.Any(prepared => prepared.OpenTimeUtc == candle.OpenTimeUtc)) continue;
                if (prior is not null && nominalOpen < lowerWarmup!.Trace.NominalHandoffUtc)
                {
                    if (!prior.TryGetValue(sample.OpenTimeNative.Raw, out var imported) || !NasdaqLowerWarmup.SameOhlc(imported.Candle, candle))
                        return Result("Abstained", "LowerWarmupOverlapConflict");
                    continue;
                }
                rows.Add(candle);
                // Qualified preparation rows carry their grid membership in the warmup trace; the live clock radius is not projected backwards.
                var qualified = !lower && warmup is not null;
                var availableBy = qualified ? warmup!.QualificationAvailabilityUpperUtc :
                    discoveries[reference.Sequence].ObservedAtHostUtcCandidate.AddMilliseconds(hostBudget);
                if (lower && lowerBoundary is not null && lowerBoundary.QualificationAvailabilityUpperUtc > availableBy)
                    availableBy = lowerBoundary.QualificationAvailabilityUpperUtc;
                prefix.Add(new(sample.Timeframe, sample.OpenTimeNative, candle.CloseTimeUtc,
                    qualified ? null : candle.OpenTimeUtc.AddMilliseconds(-radius),
                    qualified ? null : candle.CloseTimeUtc.AddMilliseconds(radius),
                    availableBy, reference.Sequence, reference.RecordSha256, probeHash));
            }
            if (lower && !Continuous(rows, londonStart, coverageCut, period))
                return Result("Abstained", "LowerTimeframeAvailabilityGapOrAmbiguousBoundary");
            byTimeframe.Add(new(stream.ProviderId, stream.Symbol, stream.Timeframe, rows));
        }

        if (at.AddMilliseconds(-radius) < window.StartUtc || at.AddMilliseconds(radius) >= window.EndUtc)
            return Result("Abstained", "AmbiguousDecisionWindowBoundary");
        if (policy.LifecycleResearchVersion is not null)
        {
            var lifecycle = NasdaqProspectiveLifecycleResearch.Evaluate(at, date, effectivePreparation,
                clockBasisSha256, offset, radius, byTimeframe, prefix, discoveries, conditionalClosure);
            return Result(lifecycle.Status, lifecycle.Reason) with { LifecycleResearch = lifecycle };
        }
        var m5 = byTimeframe.Single(series => series.Timeframe == NasdaqEvidenceCoverage.Timeframes["M5"]);
        var comparison = new CompareNasdaqH4LiquidityUseCase().CompareScenarios(new("prospective-receipt-decision-v1", date, at,
            byTimeframe, h4Start, "CausalProspectiveEstimate", PreparedInventory: inventory));
        var fvg = NasdaqResearchFvgConfirmation.Inspect(comparison).ToDictionary(arm => arm.Arm, StringComparer.Ordinal);
        var liveFrom = lowerWarmup?.Trace.EffectiveAsOfUtc ?? inventory?.EffectiveAsOfUtc;
        var liveEvidence = liveFrom is null ? null : prefix.Where(bar => !bar.HistoricalWarmup).ToDictionary(bar => (bar.Timeframe, bar.NominalClose));
        historicallyConsumed = lowerWarmup is null ? null : comparison.Baseline.DocumentaryPaths
            .Select(path => path.LiquidityTake).OfType<ContextualLiquidityObservation>()
            .Where(take => take.Candle.OpenTimeUtc < lowerWarmup.Trace.NominalHandoffUtc && take.Relationship.StrictPenetration)
            .Select(take => take.ReferenceId).ToHashSet(StringComparer.Ordinal);
        var arms = comparison.Baseline.Arms.Select(arm => Arm(arm.Id, arm))
            .Concat(comparison.ScenarioArms.Select(arm => Arm("ScenarioContext/" + arm.Progression.Id, arm.Progression))).ToArray();
        return Result("ResearchDecisionEvaluated", null, arms);

        NasdaqProspectiveDecisionArm Arm(string key, NasdaqH4LiquidityArm arm)
        {
            if (key != (inventory?.CandidateProfile ?? "CompleteH1Inventory") && h4Start is null)
                return new(key, "H4WarmupUnavailable", null, [], [], []);
            var paths = liveFrom is null ? arm.Paths : arm.Paths.Select(ReviewProgress).ToArray();
            var events = paths.Where(path => path.MarketRealignmentId is not null && path.RealignmentAtUtc is not null)
                .GroupBy(path => path.MarketRealignmentId!, StringComparer.Ordinal)
                .OrderBy(group => group.First().RealignmentAtUtc).ThenBy(group => group.Key, StringComparer.Ordinal)
                .Select(group =>
                {
                    var branches = fvg[key].Branches.Where(branch => branch.RealignmentId == group.Key && (liveFrom is null ||
                        group.Any(path => path.EpisodeId == branch.EpisodeId && path.ConfigurationId == branch.ConfigurationId &&
                            path.M1Profile == branch.M1Profile))).ToArray();
                    var (quote, quoteStatus) = ReadQuote(policy.Quote, group.Key, at, hostBudget);
                    var geometry = comparison.Baseline.GeometryByMarketRealignmentId[group.Key];
                    return new NasdaqProspectiveDecisionEvent(group.Key, group.First().RealignmentAtUtc!.Value, at, branches,
                        quote?.Qualification?.EvidenceSha256, quote?.Qualification?.BasisSha256, quoteStatus, geometry.Targets,
                        NasdaqSessionAttemptReservationV2.ReviewProspective(geometry, m5, at,
                            !policy.RequireContinuationFvg || branches.Any(branch => branch.CompleteGeometry && branch.EligibleZones.Count != 0),
                            quote));
                }).ToArray();
            return new(key, "ResearchOnly", arm.H4, arm.Inventory, paths, events);

            NasdaqLiquidityResearchProgress ReviewProgress(NasdaqLiquidityResearchProgress path)
            {
                if (historicallyConsumed?.Contains(path.ReferenceId) == true && path.TakeAtUtc is not null)
                    return SuppressProgress(path, "HistoricalLiquidityAlreadyConsumed");
                var live = RequireLiveProgress(path, liveEvidence!, liveFrom!.Value, radius);
                if (lowerWarmup is not null && live.MarketRealignmentId is { } id &&
                    comparison.Baseline.GeometryByMarketRealignmentId[id].Targets.Any(target =>
                        target.Profile.Policy == StructuralTargetPolicy.NearestAuditedSessionExtreme &&
                        target.Candidates.Any(candidate => target.SelectedIds.Contains(candidate.Id) &&
                            candidate.PriorInteraction?.FirstObservedReach?.OpenTimeUtc < lowerWarmup.Trace.NominalHandoffUtc)))
                    return SuppressProgress(live, "HistoricalTargetAlreadyReached");
                return live;
            }
        }
    }

    internal static NasdaqLiquidityResearchProgress RequireLiveProgress(NasdaqLiquidityResearchProgress path,
        IReadOnlyDictionary<(string, DateTimeOffset), NasdaqProspectiveDecisionCandle> evidence, DateTimeOffset effective, double radius)
    {
        var steps = new (string Frame, DateTimeOffset? Close)[]
            { ("M5", path.TakeAtUtc), ("M5", path.TriggerAtUtc), ("M1", path.PullbackAtUtc), ("M1", path.RealignmentAtUtc) };
        DateTimeOffset? previous = null;
        foreach (var (frame, close) in steps)
        {
            if (close is not { } time) continue;
            if (!evidence.TryGetValue((frame, time), out var bar) || bar.HistoricalWarmup || bar.EarliestOpen is not { } open || open < effective)
                return SuppressProgress(path, "TrackedTransitionRequiresLiveEvidence");
            if (previous >= time.AddMilliseconds(-radius)) return SuppressProgress(path, "TrackedTransitionOrderAmbiguous");
            previous = bar.AvailableBy;
        }
        return path;

    }

    private static NasdaqLiquidityResearchProgress SuppressProgress(NasdaqLiquidityResearchProgress path, string reason) => path with
    {
        LastStage = NasdaqLiquidityResearchStage.LiquidityReference, FirstBlock = reason, TakeId = null, TakeAtUtc = null,
        TriggerAtUtc = null, TriggerObservationIds = [], TriggerMarketEventIds = [], PullbackAtUtc = null, PullbackId = null,
        RealignmentAtUtc = null, MarketRealignmentId = null, OptionalFvgStatus = null, StructuralSl = false, StructuralTp = false
    };

    internal static bool Continuous(IReadOnlyList<Candle> candles, DateTimeOffset start, DateTimeOffset through, TimeSpan period)
    {
        var expected = start;
        foreach (var candle in candles)
        {
            if (candle.OpenTimeUtc != expected || candle.CloseTimeUtc - candle.OpenTimeUtc != period) return false;
            expected = candle.CloseTimeUtc;
        }
        return candles.Count > 0 && through - expected < period;
    }

    internal static (Mt5CorrelatedExecutionInput? Input, string Status) ReadQuote(
        NasdaqProspectiveQuoteBinding? quote, string eventId, DateTimeOffset at, int margin)
    {
        if (quote is null || quote.RealignmentId != eventId) return (null, "DecisionQuoteUnavailable");
        if (quote.Qualification is not { } qualification || quote.ReviewBasis is not { } basis ||
            qualification.BasisSha256 != basis.Sha256)
            return (null, "ExecutionQualificationBasisUnavailable");
        if (qualification.DecisionAtUtc != at) return (null, "ExecutionQualificationDecisionMismatch");
        if (qualification.QualificationAvailableByUtc > at.AddMilliseconds(-margin))
            return (null, "ExecutionQualificationNotYetObservable");
        try
        {
            _ = NasdaqEvidenceSources.ReadPinned(basis.Path, basis.Sha256);
            return (new(Mt5CorrelatedExecutionEvidence.Read(NasdaqEvidenceSources.ReadPinned(quote.Evidence.Path, quote.Evidence.Sha256),
                quote.Evidence.Sha256, NasdaqEvidenceSources.ReadPinned(quote.Response.Path, quote.Response.Sha256), quote.Response.Sha256),
                qualification), "PinnedExecutionEvidenceLoaded");
        }
        catch (Exception error) when (error is IOException or ArgumentException or InvalidOperationException or UnauthorizedAccessException)
        {
            return (null, "ExecutionEvidenceUnreadableOrHashMismatch");
        }
    }
}
