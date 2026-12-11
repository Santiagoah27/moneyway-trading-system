using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Strategies.Nasdaq.Liquidity;
using MoneyWay.Domain.MarketData;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqCausalPreparationResult(string Status, string? Reason, DateTimeOffset DecisionUtc,
    int? EstimatedOffsetSeconds, decimal? EstimatedUncertaintyMs, DateTimeOffset? ExpiresUtc,
    IReadOnlyList<Mt5LocalReceiptLabel> CalibrationReceipts,
    IReadOnlyList<NasdaqProspectiveReplayArmAvailability> Arms, IReadOnlyList<NasdaqSessionReference> H1Sessions,
    IReadOnlyList<NasdaqPersistentH4Decision> H4Decisions)
{
    public string Schema => "moneyway.nasdaq-causal-preparation.v1";
    public string Mapping => "CausalProspectiveEstimate";
    public string SimulatedOutcomes => "NotEvaluated";
    public bool CanonicalReady => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public NasdaqProspectiveDecisionResearch? DecisionConsumer { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public NasdaqEffectivePreparationTrace? EffectivePreparation { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public NasdaqQualifiedWarmupTrace? QualifiedWarmup { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public NasdaqLowerTimeframeBoundaryTrace? LowerTimeframeBoundary { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public NasdaqClosureAwareTrace? ClosureSchedule { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public NasdaqClosureAwareInventory? ClosureAwareInventory { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public NasdaqLowerWarmupTrace? LowerTimeframeWarmup { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public NasdaqConditionalClosureTrace? ConditionalProviderClosure { get; init; }
}

internal static class NasdaqCausalPreparationReplay
{
    private static readonly MarketDataProviderId Provider = new("oanda-global-markets-mt5-demo");
    private static readonly MarketSymbol Symbol = new("US100");

    internal static NasdaqCausalPreparationResult Evaluate(DateTimeOffset decision, NasdaqResearchClockRequest request,
        NasdaqProspectiveShadowReport shadow, IReadOnlyList<NasdaqResearchClockLabel> journal,
        IReadOnlyList<NasdaqResearchClockPoint> points, bool clockOnly = false, NasdaqPreparationNativeGrid? nativeGrid = null,
        Mt5ReceiptRecord? warmupSnapshot = null, NasdaqClosureAwareManifest? closureManifest = null,
        NasdaqLowerWarmupInput? lowerWarmupInput = null, IReadOnlyList<Mt5ExecutionCapture>? closureQuotes = null,
        Mt5ReceiptBatch? closureBatch = null)
    {
        NasdaqConditionalClosureTrace? hypothesis = null;
        var window = NasdaqTradingWindowAlignment.Evaluate(decision, decision);
        if (window.PreparationUtc is not { } preparation || window.EventBogota is not { } local ||
            DateOnly.FromDateTime(local.DateTime) != shadow.DeclaredDevelopmentDate)
            return Block("InvalidDecisionDateOrClock");
        var downstream = request.DecisionConsumer is not null;
        var lifecycleVersion = request.DecisionConsumer?.LifecycleResearchVersion;
        var effectivePolicy = clockOnly ? null : request.EffectivePreparation;
        var closureAware = effectivePolicy?.ClosureAwareCoverage is not null;
        var effective = effectivePolicy?.EffectiveAsOfUtc ?? preparation;
        if (downstream && request.DecisionConsumer!.Version != NasdaqProspectiveDecisionConsumer.Version)
            return Block("UnsupportedProspectiveDecisionPolicy");
        if (lifecycleVersion is not null &&
            (lifecycleVersion != NasdaqProspectiveLifecycleResearch.CandidateId ||
             request.DecisionConsumer is { Quote: not null } or { Entry: not null } or { RequireContinuationFvg: true }))
            return Block("InvalidProspectiveLifecycleResearchPolicy");
        if (request.DecisionConsumer?.ConditionalProviderClosure is { } conditionalPolicy)
        {
            if (clockOnly || lifecycleVersion != NasdaqProspectiveLifecycleResearch.CandidateId || closureAware ||
                request.DecisionConsumer.EntryFeasibility is not null ||
                NasdaqConditionalProviderClosure.Declare(conditionalPolicy, shadow.DeclaredDevelopmentDate) is not { } declared)
                return Block("InvalidConditionalProviderClosurePolicy");
            hypothesis = declared;
            if (closureQuotes is null)
                return Block("ConditionalClosureEvidencePinsUnavailable");
        }
        if (decision < preparation || (!clockOnly && ((!downstream && decision >= window.Candidate!.StartUtc) ||
            (downstream && (decision < window.Candidate!.StartUtc || decision >= window.Candidate.EndUtc)))))
            return Block(downstream ? "OutsideTradingWindow" : "OnlyPreparationDecisionsSupported");
        if (effectivePolicy is not null && (effectivePolicy.Version != NasdaqEffectivePreparation.Version || effectivePolicy.GridEvidence is null ||
            effective.Offset != TimeSpan.Zero || effective < preparation || effective >= window.Candidate!.StartUtc ||
            effective > decision || (!downstream && effective != decision)))
            return Block("InvalidEffectivePreparationCut");
        if (request.CausalPolicy is not { MaximumValidityMs: > 0, MaximumDriftPpm: >= 0 and <= 1_000_000 } policy ||
            request.HostDeviationBudgetMs is < 0 or > 60_000 ||
            request.From.Offset != TimeSpan.Zero || request.Through.Offset != TimeSpan.Zero ||
            request.From >= request.Through || decision < request.From || decision > request.Through)
            return Block("ExplicitCausalPolicyAndDecisionScopeRequired");
        if (lifecycleVersion is not null && string.IsNullOrWhiteSpace(policy.Basis?.Sha256))
            return Block("ExplicitLifecycleTemporalProvenanceRequired");
        if (shadow.Evidence is not { Integrity: Mt5ReceiptStatus.Validated, CutLocalReceiptClockLabel: { } cutTime } cut ||
            cutTime.AddMilliseconds(request.HostDeviationBudgetMs) > decision)
            return Block("ReceiptCutNotObservableAtDecision");

        // Freeze calibration before preparation even when reviewing preparation later.
        var available = points.Where(point => point.BindingReceipt is { } binding &&
                point.After <= binding.ObservedAtHostUtcCandidate && shadow.DiscoveryPrefix.Contains(binding) &&
                binding.ObservedAtHostUtcCandidate.AddMilliseconds(request.HostDeviationBudgetMs) < preparation)
            .OrderBy(point => point.Before).ToArray();
        if (available.Length < 2)
            return Block("IndependentPointsNotObservableBeforePreparation");
        if (policy.DeclaredAtHostUtcCandidate.Offset != TimeSpan.Zero ||
            policy.DeclaredAtHostUtcCandidate == default || policy.DeclaredAtHostUtcCandidate >= available[0].Before)
            return Block("ClockPolicyNotDeclaredBeforeCalibration");
        if (policy.MaximumValidityMs >= (DateTimeOffset.MaxValue - available[^1].After).TotalMilliseconds)
            return Block("InvalidClockEstimateValidity");
        var expiry = available[^1].After.AddMilliseconds(policy.MaximumValidityMs);
        if (decision >= expiry)
            return Block("ClockEstimateExpired");
        if (available.Zip(available.Skip(1)).Any(pair =>
                (pair.Second.Before - pair.First.After).TotalMilliseconds >= policy.MaximumValidityMs))
            return Block("CalibrationContinuityGap");
        var labelsThroughCut = shadow.DiscoveryPrefix.OrderBy(row => row.Sequence).ToArray();
        if ((downstream || effectivePolicy is not null) && (!labelsThroughCut.SequenceEqual(shadow.DiscoveryPrefix) ||
            labelsThroughCut.Select(row => row.Sequence).Distinct().Count() != labelsThroughCut.Length ||
            labelsThroughCut.Any(row => row.Sequence > shadow.Boundary.Sequence ||
                row.ObservedAtHostUtcCandidate.AddMilliseconds(request.HostDeviationBudgetMs) > decision)))
            return Block("DecisionReceiptOrderInvalid");
        if (labelsThroughCut.Zip(labelsThroughCut.Skip(1)).Any(pair =>
                (pair.Second.ObservedAtHostUtcCandidate - pair.First.ObservedAtHostUtcCandidate).TotalMilliseconds >=
                    policy.MaximumValidityMs))
            return Block("AcquisitionContinuityGap");
        var fit = NasdaqProspectiveClockResearch.Assess(request with
        {
            From = available[0].After, Through = available[^1].Before, Boundaries = []
        }, shadow, journal, available, verifyOnly: true);
        if (fit.OffsetSeconds is not { } offset || fit.ModeledUncertaintyMs is not { } error)
            return Block(fit.Reason ?? "ClockEstimateUnavailable");
        if (hypothesis is not null && offset != hypothesis.NativeMinusUtcSeconds)
            return Block("ConditionalClosureClockDisagreesWithAssumption");
        decimal UncertaintyAt(DateTimeOffset at) => error +
            decimal.Ceiling((decimal)(at - available[0].After).TotalMilliseconds * policy.MaximumDriftPpm / 1_000_000m);
        var uncertainty = UncertaintyAt(decision);
        if (clockOnly)
            return new("CausalClockAvailable", null, decision, offset, uncertainty, expiry,
                available.Select(point => point.BindingReceipt!).DistinctBy(receipt => receipt.Sequence).ToArray(), [], [], []);
        var supportStart = request.From > available[0].After ? request.From : available[0].After;
        var h4Start = preparation.AddHours(-40);
        var h1 = NasdaqEvidenceCoverage.Timeframes["H1"];
        var sessions = new NasdaqSessionLiquidityCalculator();
        var windows = sessions.CalculateExplicitSessions(new(Provider, Symbol, h1, []), shadow.DeclaredDevelopmentDate, decision);
        var asiaStart = windows.Single(session => session.Session == "Asia").StartUtc;
        var londonStart = windows.Single(session => session.Session == "London").StartUtc;
        if (effectivePolicy is not null && NasdaqEffectivePreparation.Validate(nativeGrid, shadow, preparation, effective, offset,
                request.HostDeviationBudgetMs, h4Start, asiaStart, londonStart) is { } gridBlock)
            return Block(gridBlock);
        var boundaries = request.Boundaries.Concat(windows.SelectMany(session => new[] { session.StartUtc, session.EndUtc }))
            .Append(preparation).Concat(downstream ? [window.Candidate!.StartUtc, window.Candidate.EndUtc] : []).ToArray();
        var discoveries = shadow.DiscoveryPrefix.ToDictionary(row => row.Sequence);
        if (hypothesis is not null)
        {
            if (hypothesis.ModeledClosureStartUtc != asiaStart || hypothesis.ModeledClosureEndUtc != asiaStart.AddHours(1))
                return Block("ConditionalClosureOutsideApprovedAsiaSlot");
            if (NasdaqConditionalProviderClosure.EvidenceBlock(hypothesis, decision, request.HostDeviationBudgetMs, cut,
                discoveries, available, closureQuotes!, closureBatch) is { } blocker)
                return Block(blocker);
        }
        NasdaqClosureAwareTrace? closure = null;
        IReadOnlySet<DateTimeOffset>? conflictingSlots = null;
        if (closureAware)
        {
            if (request.DecisionConsumer?.Entry is { } entry && !NasdaqProspectiveEntry.AuthorizesProfile(entry, effectivePolicy, request.DecisionConsumer))
                return Block("ClosureAwareSimulationProfileMismatch");
            if (request.DecisionConsumer?.RequireContinuationFvg == true) return Block("ClosureAwareProfileRequiresOptionalFvg");
            var verified = NasdaqClosureAwareCoverage.Resolve(effectivePolicy!, closureManifest, shadow, asiaStart, preparation,
                request.HostDeviationBudgetMs);
            if (verified.Blocker is { } blocker) return Block(blocker);
            closure = verified.Trace!;
            conflictingSlots = NasdaqClosureAwareCoverage.FindConflicts(closure, cut, discoveries, asiaStart, preparation,
                effective, supportStart, (double)UncertaintyAt(effective), offset, request.HostDeviationBudgetMs);
        }
        NasdaqLowerTimeframeBoundaryTrace? lowerBoundary = null;
        var boundaryVersion = request.DecisionConsumer?.LowerTimeframeBoundaryVersion ??
            (effectivePolicy?.LowerTimeframeWarmup is not null ? NasdaqLowerTimeframeBoundary.Version : null);
        if (boundaryVersion is not null)
        {
            var resolved = NasdaqLowerTimeframeBoundary.Resolve(boundaryVersion, effectivePolicy is null ? null : nativeGrid,
                shadow, decision, londonStart, preparation, window.Candidate!, offset, request.HostDeviationBudgetMs, uncertainty);
            if (resolved.Blocker is { } blocker) return Block(blocker);
            lowerBoundary = resolved.Trace;
        }
        NasdaqQualifiedWarmupTrace? warmup = null;
        NasdaqLowerWarmupSnapshot? lowerWarmup = null;
        if (effectivePolicy?.LowerTimeframeWarmup is not null)
        {
            if (request.Boundaries.Any(boundary => boundary >= londonStart && boundary <= preparation))
                return Block("LowerWarmupHistoricalBoundaryUnqualified");
            if (closure is not null && NasdaqClosureAwareCoverage.QuotedTicks(londonStart, preparation, closure.QuotedUtc) !=
                (preparation - londonStart).Ticks)
                return Block("LowerWarmupLondonQuoteCoverageNotContinuous");
            var resolved = NasdaqLowerWarmup.Resolve(effectivePolicy, lowerWarmupInput, shadow, cut, lowerBoundary,
                londonStart, preparation, offset, request.HostDeviationBudgetMs, (double)UncertaintyAt(effective),
                sample => Project(sample, atPreparation: true));
            if (resolved.Blocker is { } blocker) return Block(blocker);
            lowerWarmup = resolved.Snapshot;
        }
        if (effectivePolicy?.QualifiedWarmup is { } warmupPolicy)
        {
            var resolved = NasdaqQualifiedWarmup.Resolve(warmupPolicy, nativeGrid!, warmupSnapshot, cut, discoveries,
                effective, request.HostDeviationBudgetMs, offset, effectivePolicy.GridEvidence.Sha256);
            if (resolved.Blocker is { } blocker) return Block(blocker);
            warmup = resolved.Trace;
            cut = cut with { Samples = [.. cut.Samples.Where(sample => sample.Timeframe is not ("H4" or "H1")), .. resolved.Samples] };
        }
        var rows = cut.Samples.Where(sample => sample.Timeframe is "H4" or "H1").Select(sample => Project(sample)).OfType<Candle>().ToArray();
        if (warmup is not null)
        {
            var admitted = rows.Select(row => (row.Timeframe, row.OpenTimeUtc)).ToHashSet();
            warmup = warmup with { Bars = warmup.Bars.Where(bar => admitted.Contains(
                (NasdaqEvidenceCoverage.Timeframes[bar.Timeframe], bar.NominalOpenUtc))).ToArray() };
        }
        if (rows.GroupBy(row => row.Timeframe).Any(group =>
            {
                var ordered = group.OrderBy(row => row.OpenTimeUtc).ToArray();
                return ordered.Zip(ordered.Skip(1)).Any(pair => pair.First.CloseTimeUtc > pair.Second.OpenTimeUtc);
            }))
            return Block("ModeledCandleSeriesOverlaps");
        var series = NasdaqEvidenceCoverage.Timeframes.Values.Select(frame => new CandleSeries(Provider, Symbol, frame,
            rows.Where(row => row.Timeframe == frame).OrderBy(row => row.OpenTimeUtc))).ToArray();
        var hour = series.Single(source => source.Timeframe == h1);
        var inventory = closure is null ? null : NasdaqClosureAwareInventory.Evaluate(hour, shadow.DeclaredDevelopmentDate,
            effective, closure.QuotedUtc, conflictingSlots!);
        var conditional = hypothesis is null ? null : NasdaqConditionalProviderClosure.Inventory(hypothesis, hour,
            shadow.DeclaredDevelopmentDate, effective, preparation, NasdaqClosureAwareCoverage.FindConflicts(
                NasdaqConditionalProviderClosure.RequiredCoverage(hypothesis, preparation), cut, discoveries, asiaStart, preparation,
                effective, supportStart, (double)UncertaintyAt(effective), offset, request.HostDeviationBudgetMs));
        if (hypothesis is not null)
            hypothesis = hypothesis with { Slots = conditional!.Inventory.Slots };
        var actualSessions = conditional?.Inventory.Sessions ?? inventory?.Sessions ?? sessions.CalculateExplicitSessions(hour,
            shadow.DeclaredDevelopmentDate, effectivePolicy is null ? decision : effective);
        var h4 = series.Single(source => source.Timeframe == NasdaqEvidenceCoverage.Timeframes["H4"]);
        var h4Complete = (warmup is not null || supportStart <= h4Start) &&
            Enumerable.Range(0, 10).All(index => h4.Candles.Any(row => row.OpenTimeUtc == h4Start.AddHours(index * 4)));
        var h1Complete = actualSessions.All(session => session.IsComplete);
        if (conditional is not null && conditional.Inventory.Slots.Any(slot =>
            slot.OpenUtc == hypothesis!.ModeledClosureStartUtc && slot.Status == "ConflictingEvidence"))
            return Result("Abstained", "HypothesizedClosureContradictedByCandle", []);
        if (conditional is not null && !h1Complete)
            return Result("Abstained", "ConditionalClosureRequiredH1InventoryUnavailable", []);
        if (lifecycleVersion is not null && !h1Complete)
            return Result("Abstained", "RequiredH1InventoryUnavailable_NoQuoteClosureWaiver", []);
        if (closureAware && !h1Complete)
            return Result("Abstained", "ClosureAwareH1InventoryUnavailable", []);
        if (!h4Complete && !h1Complete)
            return Result("Abstained", "RequiredWarmupOrBoundaryEvidenceUnavailable", []);

        if (downstream)
        {
            var evaluation = NasdaqProspectiveDecisionConsumer.Evaluate(decision, shadow.DeclaredDevelopmentDate,
                window.Candidate!, londonStart,
                request.DecisionConsumer!, series, h4Complete ? h4Start : null, h1Complete, cut, discoveries, sample => Project(sample),
                offset, uncertainty, request.HostDeviationBudgetMs, warmup, lowerBoundary, inventory, lowerWarmup,
                effective, policy.Basis?.Sha256 ?? string.Empty, conditional);
            return Result(evaluation.Status, evaluation.Reason, []) with { DecisionConsumer = evaluation };
        }

        // There are no trading-window decisions in this invocation. This is the frozen
        // preparation research on the receipt-visible synchronized sources.
        var replay = new CompareNasdaqH4LiquidityUseCase().Execute(new("prospective-clock-preparation",
            shadow.DeclaredDevelopmentDate, decision, series, h4Complete ? h4Start : null, "CausalProspectiveEstimate", PreparedInventory: inventory));
        var h4Decisions = h4Complete ? replay.Arms.Select(arm => arm.H4).OfType<NasdaqPersistentH4Decision>().ToArray() : [];
        return Result("ResearchPreparationEvaluated", null, h4Decisions);

        Candle? Project(Mt5ReceiptCutSample sample, bool atPreparation = false)
        {
            var receipt = sample.FirstUsableHistorical.Receipt;
            if (!sample.FirstUsableHistorical.Usable || sample.FirstUsableHistorical.SourcePosition <= 0 ||
                !discoveries.TryGetValue(receipt.Sequence, out var discovery) || discovery.Sha256 != receipt.RecordSha256 ||
                sample.LocalReceiptClockLabel != discovery.ObservedAtHostUtcCandidate || receipt.Sequence > shadow.Boundary.Sequence ||
                sample.FirstUsableHistorical.Values.ExactOhlc() is not { } price)
                return null;
            var frame = NasdaqEvidenceCoverage.Timeframes[sample.Timeframe];
            var open = DateTimeOffset.FromUnixTimeSeconds(checked(sample.OpenTimeNative.Raw - offset));
            var close = open + NasdaqEvidenceCoverage.Duration(frame);
            var availableBy = discovery.ObservedAtHostUtcCandidate.AddMilliseconds(request.HostDeviationBudgetMs);
            var h4Frame = frame == NasdaqEvidenceCoverage.Timeframes["H4"];
            var usePreparationGrid = effectivePolicy is not null && (h4Frame || frame == h1);
            if (usePreparationGrid && (open < (h4Frame ? h4Start : asiaStart) || close > preparation ||
                (open - (h4Frame ? h4Start : asiaStart)).Ticks % NasdaqEvidenceCoverage.Duration(frame).Ticks != 0))
                return null;
            var cutoff = usePreparationGrid || atPreparation ? effective : h4Frame || (downstream && frame == h1) ? preparation : decision;
            // The independent grid resolves discrete preparation slots only. Clock bounds still govern receipt and close visibility.
            var radius = (double)(usePreparationGrid || atPreparation ? UncertaintyAt(effective) : uncertainty);
            var guardedBoundaries = usePreparationGrid ? request.Boundaries : boundaries;
            var useLowerGrid = lowerBoundary is not null && sample.Timeframe is "M5" or "M1";
            if (((!usePreparationGrid || warmup is null) && open.AddMilliseconds(-radius) < supportStart) ||
                close.AddMilliseconds(radius) > cutoff ||
                availableBy > cutoff || close.AddMilliseconds(radius) > discovery.ObservedAtHostUtcCandidate.AddMilliseconds(-request.HostDeviationBudgetMs) ||
                ((atPreparation ? radius : (double)uncertainty) > 0 && guardedBoundaries.Any(boundary => Ambiguous(open, boundary) || Ambiguous(close, boundary))))
                return null;
            return new(Provider, Symbol, frame, open, close, price.Open, price.High, price.Low, price.Close, null);

            bool Ambiguous(DateTimeOffset edge, DateTimeOffset boundary) => Math.Abs((boundary - edge).TotalMilliseconds) <= radius &&
                (!useLowerGrid || request.Boundaries.Contains(boundary) || !lowerBoundary!.ResolvesContact(boundary, edge));
        }

        NasdaqCausalPreparationResult Result(string status, string? reason, NasdaqPersistentH4Decision[] decisions)
        {
            var arms = new[] { new NasdaqProspectiveReplayArmAvailability(H1Arm(), h1Complete ? "Evaluated" : "Abstained",
                h1Complete ? [] : ["AsiaLondonWarmupOrBoundaryUnavailable"]) }.Concat(H4PivotProfile.InitialResearchProfiles.Select(profile =>
                    new NasdaqProspectiveReplayArmAvailability(profile.Id, h4Complete ? "Evaluated" : "Abstained",
                        h4Complete ? [] : ["H4WarmupOrPreparationBoundaryUnavailable"]))).ToArray();
            return new(status, reason, decision, offset, uncertainty, expiry, available.Select(point => point.BindingReceipt!)
                .DistinctBy(receipt => receipt.Sequence).ToArray(), arms, actualSessions, decisions)
                { EffectivePreparation = Trace(), QualifiedWarmup = warmup, LowerTimeframeBoundary = lowerBoundary,
                    ClosureSchedule = closure, ClosureAwareInventory = inventory, LowerTimeframeWarmup = lowerWarmup?.Trace,
                    ConditionalProviderClosure = hypothesis };
        }
        NasdaqCausalPreparationResult Block(string reason) =>
            new("Abstained", reason, decision, null, null, null, [], new[] { H1Arm() }
                .Concat(H4PivotProfile.InitialResearchProfiles.Select(profile => profile.Id))
                .Select(arm => new NasdaqProspectiveReplayArmAvailability(arm, "Abstained", [reason])).ToArray(), [], [])
            {
                EffectivePreparation = request.EffectivePreparation is { } configured && !clockOnly &&
                    window.PreparationUtc is { } nominal && configured.GridEvidence is { } pin
                    ? new(configured.Version, nominal, configured.EffectiveAsOfUtc, pin.Sha256, null, null)
                    : null,
                ConditionalProviderClosure = hypothesis
            };
        string H1Arm() => hypothesis is not null ? NasdaqConditionalProviderClosure.CandidateId :
            request.EffectivePreparation?.ClosureAwareCoverage is not null && !clockOnly
            ? NasdaqClosureAwareInventory.ProfileId : "CompleteH1Inventory";
        NasdaqEffectivePreparationTrace? Trace() => effectivePolicy is null ? null :
            new(effectivePolicy.Version, preparation, effective, effectivePolicy.GridEvidence.Sha256,
                nativeGrid?.AvailableByUtc, nativeGrid?.BindingReceipt);
    }
}
