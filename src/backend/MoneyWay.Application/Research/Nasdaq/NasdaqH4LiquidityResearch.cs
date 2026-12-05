using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqLiquidityResearchStage { None, H4, LiquidityReference, Take, Trigger, Pullback, Realignment, StructuralReferences }

public sealed record NasdaqPersistentH4Decision(string ProfileId, DateTimeOffset PreparationUtc, string Status,
    H4ResearchDirection? Direction, H4MarketStructureObservation? Structure, H4CausalContextState? Context,
    Candle? InvalidatingClose);

public sealed record NasdaqLiquidityResearchProgress(string EpisodeId, string ConfigurationId, M1RealignmentProfile M1Profile,
    string ReferenceId, string? TakeId, NasdaqLiquidityResearchStage LastStage, string FirstBlock,
    DateTimeOffset? TakeAtUtc, DateTimeOffset? TriggerAtUtc, DateTimeOffset? PullbackAtUtc, DateTimeOffset? RealignmentAtUtc,
    IReadOnlyList<string> TriggerObservationIds, IReadOnlyList<string> TriggerMarketEventIds, string? PullbackId,
    string? MarketRealignmentId, string? OptionalFvgStatus, bool StructuralSl, bool StructuralTp, IReadOnlyList<string> CompetingReferenceIds)
{
    public TimeSpan? TakeToTrigger => TriggerAtUtc - TakeAtUtc;
    public TimeSpan? TriggerToRealignment => RealignmentAtUtc - TriggerAtUtc;
}

public sealed record NasdaqLiquidityInventoryDecision(ContextualLiquidityReference Reference, string Status);
public sealed record NasdaqLiquidityResearchBlock(string Reason, int Associations);

public sealed record NasdaqH4LiquidityArm(string Id, NasdaqPersistentH4Decision? H4,
    IReadOnlyList<NasdaqLiquidityInventoryDecision> Inventory, IReadOnlyList<NasdaqLiquidityResearchProgress> Paths)
{
    public int References => Inventory.Count(row => row.Status == "Eligible");
    public int Setups => Paths.Select(row => row.TakeId).OfType<string>().Distinct(StringComparer.Ordinal).Count();
    public int Triggers => Paths.SelectMany(row => row.TriggerMarketEventIds).Distinct(StringComparer.Ordinal).Count();
    public int Pullbacks => Paths.Select(row => row.PullbackId).OfType<string>().Distinct(StringComparer.Ordinal).Count();
    public int Realignments => RealignmentsWhere(_ => true);
    public int StructuralSl => RealignmentsWhere(row => row.StructuralSl);
    public int StructuralTp => RealignmentsWhere(row => row.StructuralTp);
    public int BothReferences => RealignmentsWhere(row => row.StructuralSl && row.StructuralTp);
    public NasdaqLiquidityResearchStage LongestChain => Paths.Select(row => row.LastStage).DefaultIfEmpty(
        H4?.Direction is not null ? NasdaqLiquidityResearchStage.H4 : NasdaqLiquidityResearchStage.None).Max();
    public IReadOnlyList<NasdaqLiquidityResearchBlock> FirstBlocks => Paths.GroupBy(row => row.FirstBlock, StringComparer.Ordinal)
        .OrderBy(group => group.Key, StringComparer.Ordinal).Select(group => new NasdaqLiquidityResearchBlock(group.Key, group.Count())).ToArray();

    private int RealignmentsWhere(Func<NasdaqLiquidityResearchProgress, bool> filter) =>
        Paths.Where(filter).Select(row => row.MarketRealignmentId).OfType<string>().Distinct(StringComparer.Ordinal).Count();
}

public sealed record NasdaqH4LiquidityResearchReport(string DatasetId, DateOnly OperatingDate, string Provider,
    string Instrument, string SourceProvenance, NasdaqResearchReplayCutoff ReplayCutoff, DateTimeOffset PreparationUtc, NasdaqTradingWindowComparison Window,
    NasdaqDownstreamSummary FrozenControl, NasdaqResearchChainOutcome FrozenControlOutcome,
    IReadOnlyList<string> UnavailableLiquidityReferences, IReadOnlyList<NasdaqH4LiquidityArm> Arms,
    IReadOnlyList<NasdaqDownstreamPath> DocumentaryPaths,
    IReadOnlyDictionary<string, NasdaqDownstreamGeometry> GeometryByMarketRealignmentId)
{
    public const string ResearchId = "EXP-NQ-H4-LIQUIDITY-CHAIN-V1";
    public string CandidateId => ResearchId;
    public string Version => "1.0.0";
    public string FrozenControlCandidateId => "EXP-NQ-TRIGGER-ANCHORED-DOWNSTREAM-RESEARCH-V1";
    public bool IndependentHumanValidation => false;
    public bool AuthenticatedTemporalAvailability => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

public sealed record NasdaqH4PreparationComparison(NasdaqH4LiquidityResearchReport Baseline,
    IReadOnlyList<NasdaqH4LiquidityArm> LatestClosedArms)
{
    public const string CandidateId = "EXP-NQ-H4-LATEST-CLOSED-PREPARATION-V1";
}

/// <summary>Connects preparation-time structure to candidate relevance and projects the existing downstream evidence.</summary>
public sealed class CompareNasdaqH4LiquidityUseCase
{
    private static readonly Timeframe H4 = new(4, TimeframeUnit.Hour);
    private static readonly Timeframe H1 = new(1, TimeframeUnit.Hour);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);

    public NasdaqH4LiquidityResearchReport Execute(NasdaqResearchReplayRequest request) =>
        Evaluate(request).Baseline;

    public NasdaqH4PreparationComparison ComparePreparation(NasdaqResearchReplayRequest request)
    {
        var comparison = Evaluate(request, compareLatestClosed: true);
        return new(comparison.Baseline, comparison.LatestClosed);
    }

    public NasdaqH4ScenarioComparison CompareScenarios(NasdaqResearchReplayRequest request)
    {
        var comparison = Evaluate(request, compareScenarios: true);
        return new(comparison.Baseline, comparison.Scenarios);
    }

    public NasdaqH4FakeoutComparison CompareFakeout(NasdaqResearchReplayRequest request)
    {
        var comparison = Evaluate(request, compareScenarios: true, compareFakeout: true);
        return new(new(comparison.Baseline, comparison.Scenarios), new(comparison.Baseline, comparison.Fakeout));
    }

    public NasdaqH4WickfillComparison CompareWickfill(NasdaqResearchReplayRequest request)
    {
        var comparison = Evaluate(request, compareScenarios: true, compareFakeout: true, compareWickfill: true);
        return new(new(new(comparison.Baseline, comparison.Scenarios), new(comparison.Baseline, comparison.Fakeout)),
            comparison.Wickfill);
    }

    public NasdaqH4WickfillContextComparison CompareWickfillContext(NasdaqResearchReplayRequest request)
    {
        var comparison = Evaluate(request, compareScenarios: true, compareFakeout: true, compareWickfill: true,
            compareWickfillContext: true);
        var frozen = new NasdaqH4WickfillComparison(new(new(comparison.Baseline, comparison.Scenarios),
            new(comparison.Baseline, comparison.Fakeout)), comparison.Wickfill);
        return new(frozen, comparison.WickfillContext);
    }

    public NasdaqH4FakeoutContextComparison CompareFakeoutContext(NasdaqResearchReplayRequest request)
    {
        var comparison = Evaluate(request, compareScenarios: true, compareFakeout: true, compareWickfill: true,
            compareWickfillContext: true, compareFakeoutContext: true);
        var frozen = new NasdaqH4WickfillComparison(new(new(comparison.Baseline, comparison.Scenarios),
            new(comparison.Baseline, comparison.Fakeout)), comparison.Wickfill);
        return new(new(frozen, comparison.WickfillContext), comparison.FakeoutContext);
    }

    private static (NasdaqH4LiquidityResearchReport Baseline, IReadOnlyList<NasdaqH4LiquidityArm> LatestClosed,
        IReadOnlyList<NasdaqH4ScenarioArm> Scenarios, IReadOnlyList<NasdaqH4ScenarioArm> Fakeout,
        IReadOnlyList<NasdaqH4WickfillArm> Wickfill, IReadOnlyList<NasdaqH4WickfillContextArm> WickfillContext,
        IReadOnlyList<NasdaqH4FakeoutContextArm> FakeoutContext) Evaluate(
        NasdaqResearchReplayRequest request, bool compareLatestClosed = false, bool compareScenarios = false,
        bool compareFakeout = false, bool compareWickfill = false, bool compareWickfillContext = false,
        bool compareFakeoutContext = false)
    {
        var upstream = new CompareNasdaqOptionalFvgPathsUseCase().Execute(request, out var baseline);
        var downstream = EvaluateNasdaqTriggerAnchoredDownstreamUseCase.Project(upstream, baseline.Preparation.Profiles,
            request.OriginalSources.Single(series => series.Timeframe == M5), request.OriginalSources.Single(series => series.Timeframe == H1),
            request.PreparedInventory);
        var prep = baseline.Preparation.ScheduledUtc;
        var h4 = request.OriginalSources.Single(series => series.Timeframe == H4);
        var rows = upstream.M5Evidence.Where(row => row.Configuration.WindowPolicy == M5SequenceWindowPolicy.WindowEventOnly)
            .ToDictionary(row => (row.Episode.Id, row.Configuration.Id));
        var paths = downstream.Paths.Where(path => rows.ContainsKey((path.EpisodeId, path.Configuration.Id))).ToArray();
        var inventory = rows.Values.Select(row => row.Episode.Selection.LiquidityReference)
            .DistinctBy(reference => reference.Id).OrderBy(reference => reference.Id, StringComparer.Ordinal).ToArray();
        var arms = new List<NasdaqH4LiquidityArm> { Project(request.PreparedInventory?.CandidateProfile ?? "CompleteH1Inventory", null) };
        var latestArms = new List<NasdaqH4LiquidityArm>();
        var scenarioArms = new List<NasdaqH4ScenarioArm>();
        var fakeoutArms = new List<NasdaqH4ScenarioArm>();
        var wickfillArms = new List<NasdaqH4WickfillArm>();
        var contextArms = new List<NasdaqH4WickfillContextArm>();
        var fakeoutContextArms = new List<NasdaqH4FakeoutContextArm>();
        foreach (var profile in H4PivotProfile.InitialResearchProfiles)
        {
            var decision = EvaluatePreparation(request, h4, prep, profile, requireExactClose: true, out var evidence);
            arms.Add(Project(profile.Id, decision));
            if (compareLatestClosed)
                latestArms.Add(Project(profile.Id, EvaluatePreparation(request, h4, prep, profile, requireExactClose: false, out _)));
            if (compareScenarios)
            {
                var assessment = evidence is null ? new(decision, null, null, [], "WickfillDefinitionUnresolved")
                    : NasdaqH4ScenarioResearch.Assess(evidence);
                scenarioArms.Add(new(assessment, Project(profile.Id, assessment.Decision, "OppositeSideToScenarioDirection")));
                if (compareFakeout)
                {
                    var extendedEvidence = request.H4HistoryStartUtc is { } start && evidence is not null
                        ? new EvaluateH4CausalContextResearchUseCase().Execute(
                            new(h4, start, prep, profile, request.SourceProvenance, request.H4DocumentedClosures),
                            NasdaqH4FakeoutComparison.ReturnHorizon)
                        : null;
                    var extended = extendedEvidence is null ? assessment : NasdaqH4ScenarioResearch.AssessFakeout(extendedEvidence);
                    fakeoutArms.Add(new(extended, Project(profile.Id, extended.Decision, "OppositeSideToScenarioDirection")));
                    if (compareWickfill)
                    {
                        var wickfill = extendedEvidence is null ? new(extended, null, [])
                            : NasdaqH4WickfillResearch.Assess(extendedEvidence, extended);
                        wickfillArms.Add(new(wickfill,
                            Project(profile.Id, wickfill.Scenario.Decision, "OppositeSideToScenarioDirection")));
                        if (compareWickfillContext)
                        {
                            var context = extendedEvidence is null ? (wickfill.Scenario, null, [], decision.Status)
                                : NasdaqH4WickfillContextResearch.Assess(extendedEvidence, wickfill);
                            contextArms.Add(new(new(context.Item1,
                                Project(profile.Id, context.Item1.Decision, "OppositeSideToScenarioDirection")),
                                context.Item2, context.Item3, context.Item4));
                            if (compareFakeoutContext)
                            {
                                var retained = extendedEvidence is null ? (context.Item1, null, context.Item4)
                                    : NasdaqH4FakeoutContextResearch.Assess(extendedEvidence, context.Item1);
                                fakeoutContextArms.Add(new(new(retained.Item1,
                                    Project(profile.Id, retained.Item1.Decision, "OppositeSideToScenarioDirection")),
                                    retained.Item2 ?? [], extendedEvidence?.DelayedEvidence ?? [], retained.Item3));
                            }
                        }
                    }
                }
            }
        }

        var report = new NasdaqH4LiquidityResearchReport(upstream.DatasetId, upstream.OperatingDate, upstream.Provider, upstream.Instrument,
            upstream.SourceProvenance, upstream.ReplayCutoff, prep, upstream.Window, downstream.Summary, downstream.BaselineOutcome,
            upstream.UnavailableLiquidityReferences, arms.AsReadOnly(), Array.AsReadOnly(paths), downstream.GeometryByMarketRealignmentId);
        return (report, latestArms.AsReadOnly(), scenarioArms.AsReadOnly(), fakeoutArms.AsReadOnly(), wickfillArms.AsReadOnly(),
            contextArms.AsReadOnly(), fakeoutContextArms.AsReadOnly());

        NasdaqH4LiquidityArm Project(string id, NasdaqPersistentH4Decision? decision, string oppositeSide = "OppositeSideToPersistentStructure")
        {
            var selected = inventory.Select(reference => new NasdaqLiquidityInventoryDecision(reference,
                decision is null ? "Eligible" : decision.Direction is not { } direction ? decision.Status :
                reference.HighSide == (direction == H4ResearchDirection.Sell) ? "Eligible" : oppositeSide)).ToArray();
            var byId = selected.ToDictionary(item => item.Reference.Id, StringComparer.Ordinal);
            return new(id, decision, selected, paths.Select(path =>
            {
                var row = rows[(path.EpisodeId, path.Configuration.Id)];
                return Progress(row, path, byId[row.Episode.Selection.LiquidityReference.Id], decision, inventory);
            }).ToArray());
        }
    }

    private static NasdaqPersistentH4Decision EvaluatePreparation(NasdaqResearchReplayRequest request, CandleSeries series,
        DateTimeOffset preparation, H4PivotProfile profile, bool requireExactClose, out H4CausalContextObservation? evidence)
    {
        evidence = null;
        if (request.CutoffUtc < preparation)
            return new(profile.Id, preparation, "PreparationCutoffNotReached", null, null, null, null);
        if (request.H4HistoryStartUtc is not { } start || start >= preparation)
            return new(profile.Id, preparation, "H4RequestedHistoryUnavailable", null, null, null, null);
        if (!requireExactClose && series.Candles.LastOrDefault(candle =>
                candle.OpenTimeUtc >= start && candle.CloseTimeUtc <= preparation) is { } latest)
        {
            // Preserve the 40-hour window. Its leading partial H4 slot is outside the eligible history.
            // Align to the grid, not the first observed row, so missing full slots still fail closed.
            var phase = (latest.OpenTimeUtc - start).Ticks % TimeSpan.FromHours(4).Ticks;
            start = start.AddTicks(phase);
        }
        evidence = new EvaluateH4CausalContextResearchUseCase().Execute(
            new(series, start, preparation, profile, request.SourceProvenance, request.H4DocumentedClosures),
            EvaluateNasdaqEndToEndResearchUseCase.H4ContextHorizons[0]);
        return AssessPreparation(evidence, requireExactClose);
    }

    internal static NasdaqPersistentH4Decision AssessPreparation(H4CausalContextObservation evidence, bool requireExactClose = true)
    {
        var structure = evidence.StructureEvidence;
        NasdaqPersistentH4Decision Result(string status, H4ResearchDirection? direction = null, Candle? invalidation = null) =>
            new(structure.Profile.Id, evidence.AsOfUtc, status, direction, structure, evidence.ContextState, invalidation);

        if (structure.Status is H4ResearchStatus.MissingSourceIntervals or H4ResearchStatus.InsufficientHistory
            || requireExactClose && structure.LastNominalCloseUtc != evidence.AsOfUtc)
            return Result("H4PreparationSourceUnavailable");
        if (evidence.ContextState == H4CausalContextState.Ambiguous || evidence.StructureState == H4CausalStructureState.Ambiguous)
            return Result("AmbiguousH4Preparation");
        if (evidence.ConfirmedStructureDirection is not { } direction || structure.CurrentHigh is not { } high || structure.CurrentLow is not { } low)
            return Result("UnconfirmedH4Structure");
        if (high.ExtremeOpenUtc == low.ExtremeOpenUtc || high.Price <= low.Price)
            return Result("AmbiguousH4Pair");
        var confirmedAt = high.ConfirmedAtUtc > low.ConfirmedAtUtc ? high.ConfirmedAtUtc : low.ConfirmedAtUtc;
        var invalidation = evidence.ClosedSourceCandles.FirstOrDefault(candle =>
            candle.CloseTimeUtc >= confirmedAt && (direction == H4ResearchDirection.Buy ? candle.Close < low.Price : candle.Close > high.Price));
        return invalidation is not null ? Result("H4ProtectivePivotBroken", invalidation: invalidation) :
            Result("PersistentConfirmedH4Structure", direction);
    }

    private static NasdaqLiquidityResearchProgress Progress(M5SequenceResult row, NasdaqDownstreamPath path,
        NasdaqLiquidityInventoryDecision decision, NasdaqPersistentH4Decision? h4, IReadOnlyList<ContextualLiquidityReference> inventory)
    {
        var stage = h4?.Direction is not null ? NasdaqLiquidityResearchStage.H4 : NasdaqLiquidityResearchStage.None;
        ContextualLiquidityObservation? take = null;
        NasdaqDownstreamTrigger[] triggers = [];
        M1CountertrendAttempt? pullback = null;
        string? realignment = null;
        string? fvg = null;
        var sl = false;
        var tp = false;
        string[] competing = [];
        NasdaqLiquidityResearchProgress Stop(string reason) =>
            new(path.EpisodeId, path.Configuration.Id, path.Profile, decision.Reference.Id, take?.Id, stage, reason,
                take?.AvailableAtUtc, triggers.FirstOrDefault()?.ConfirmedAtUtc, pullback?.First.CloseTimeUtc,
                realignment is not null ? path.AssessmentUtc : null,
                triggers.Select(item => item.ConfirmationId).ToArray(),
                triggers.Select(item => item.MarketEventId).Distinct(StringComparer.Ordinal).ToArray(), pullback?.Id,
                realignment, fvg, sl, tp, competing);

        if (decision.Status != "Eligible") return Stop(decision.Status);
        stage = NasdaqLiquidityResearchStage.LiquidityReference;
        if (row.SweepReason != "Eligible" || row.Episode.Selection.Event is not { } sweep) return Stop(row.SweepReason);
        if (h4 is not null && sweep.Candle.OpenTimeUtc < h4.PreparationUtc) return Stop("TakeBeganBeforeH4Assessment");
        var contenders = inventory.Where(level => level.Id != decision.Reference.Id && level.AvailableAtUtc <= sweep.Candle.OpenTimeUtc
            && AnalyzeLondonAsiaInteractionUseCase.ObserveSide(sweep.Candle, level.Price, level.HighSide).StrictPenetration).ToArray();
        competing = contenders.Select(level => level.Id).ToArray();
        if (contenders.Any(level => level.HighSide != decision.Reference.HighSide)) return Stop("OppositeSweepsAtSameClose");
        take = sweep;
        stage = NasdaqLiquidityResearchStage.Take;
        if (row.Confirmations.Any(item => item.Reason == "SameSweepClose" && item.WithinWindow))
            return Stop("UnresolvedTakeTriggerOrder");
        if (path.Triggers.Select(trigger => trigger.MarketEventId).Distinct(StringComparer.Ordinal).Skip(1).Any())
            return Stop("AmbiguousFirstTrigger");
        if (path.Triggers.Count == 0) return Stop(row.FirstOutcome.ToString());
        triggers = path.Triggers.ToArray();
        stage = NasdaqLiquidityResearchStage.Trigger;
        fvg = triggers[0].OptionalFvgStatus;
        var origin = triggers[0].OriginZone;
        var gap = path.M5SourceGaps.Where(g => g.ClosureEvidence is null && g.EndUtc > triggers[0].ConfirmedAtUtc)
            .Select(g => (DateTimeOffset?)g.ObservedAtUtc).Min();
        var sourceLimit = new[] { gap, origin?.EvidenceLimitedAtUtc }.Min();
        string? InterruptionAt(DateTimeOffset asOf)
        {
            var invalidation = origin?.InvalidationUtc;
            if (invalidation <= asOf && (sourceLimit is null || invalidation < sourceLimit))
                return "TriggerContextInvalidated";
            return sourceLimit <= asOf ? "TriggerSourceEvidenceUnavailable" : null;
        }

        var scanThrough = path.AssessmentUtc < row.WindowCloseUtc ? path.AssessmentUtc : row.WindowCloseUtc.AddTicks(-1);
        var eligibleAttempt = path.Pullback is { ContinuousFromAnchor: true } observed && observed.ObservedAtUtc <= scanThrough
            ? observed : null;
        var beforePullback = InterruptionAt(eligibleAttempt?.ObservedAtUtc ?? scanThrough);
        if (eligibleAttempt is not { } attempt || beforePullback is not null)
            return Stop(beforePullback ?? path.M1Outcome);
        pullback = attempt;
        stage = NasdaqLiquidityResearchStage.Pullback;
        var beforeRealignment = InterruptionAt(scanThrough);
        if (path.MarketRealignmentId is not { } id || beforeRealignment is not null)
            return Stop(beforeRealignment ?? path.M1Outcome);
        realignment = id;
        stage = NasdaqLiquidityResearchStage.Realignment;
        sl = path.StructuralSlCandidateAvailable;
        tp = path.StructuralTpCandidateAvailable;
        if (!sl || !tp) return Stop((sl, tp) switch
        {
            (false, false) => "StructuralSlAndTpUnavailable",
            (false, _) => "StructuralSlUnavailable",
            _ => "StructuralTpUnavailable",
        });
        stage = NasdaqLiquidityResearchStage.StructuralReferences;
        return Stop("SessionLifecycleUnresolved");
    }
}
