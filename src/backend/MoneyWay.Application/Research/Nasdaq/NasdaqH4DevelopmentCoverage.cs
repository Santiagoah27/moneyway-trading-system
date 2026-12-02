using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqDevelopmentH4Profile(H4PivotProfile Profile, int NeighborhoodMinimum, int ClosedCandles,
    int ConfirmedHighs, int ConfirmedLows, int? MissingHighsForPair, int? MissingLowsForPair, string FirstH4Block,
    H4ResearchStatus? StructureStatus, H4ResearchDirection? FreshContextDirection, string? FreshContextReason,
    IReadOnlyList<H4CausalReference> ProvisionalReferences, NasdaqPersistentH4Decision? Persistence,
    DateTimeOffset? PairConfirmedAtUtc, DateTimeOffset? PersistenceObservedThroughUtc)
{
    public TimeSpan? ObservedPersistence => PersistenceObservedThroughUtc - PairConfirmedAtUtc;
    public bool PersistentDirectionWithoutFreshContext => Persistence?.Direction is not null && FreshContextDirection is null;
}

public sealed record NasdaqDevelopmentChainCounts(string ArmId, int References, int Takes, int Triggers, int Pullbacks,
    int Realignments, int StructuralSl, int StructuralTp, int BothReferences,
    NasdaqLiquidityResearchStage LongestChain, IReadOnlyList<NasdaqLiquidityResearchBlock> FirstBlocks);

public sealed record NasdaqDevelopmentH4Cut(NasdaqEvidenceSession Session, IReadOnlyList<NasdaqEvidenceFrame> Coverage,
    IReadOnlyList<string> CoverageBlockers, IReadOnlyList<NasdaqDevelopmentH4Profile> Profiles,
    bool ChainEvaluated, IReadOnlyList<NasdaqDevelopmentChainCounts> Chains, NasdaqDownstreamSummary? FrozenControl);

/// <summary>Diagnoses the existing H4 profiles on coverage-checked Development cuts.</summary>
public sealed class NasdaqH4DevelopmentCoverage
{
    public NasdaqDevelopmentH4Cut Execute(NasdaqEvidenceSessionReadiness readiness,
        IReadOnlyDictionary<string, CandleSeries> sources, IReadOnlyList<NasdaqEvidenceClosure> closures, string datasetId, string provenance)
    {
        ArgumentNullException.ThrowIfNull(readiness);
        if (readiness.Session.Exposure != NasdaqEvidenceExposure.Development)
            throw new ArgumentException("Only registered Development cuts can enter this comparison.", nameof(readiness));

        var session = readiness.Session;
        var preparation = NasdaqTradingWindowAlignment.Evaluate(session.CutoffUtc, session.CutoffUtc).PreparationUtc!.Value;
        var frame = readiness.Frames.Single(item => item.Timeframe == "H4");
        var h4Closures = closures.Where(item => item.Timeframe == "H4" && item.EndUtc <= preparation)
            .Select(item => new H4DocumentedClosure(item.StartUtc, item.EndUtc, item.EvidenceSha256)).ToArray();
        var profiles = readiness.H4Profiles.Select(profile => Diagnose(profile, frame,
            sources["H4"], preparation, provenance, h4Closures)).ToArray();

        if (!readiness.ResearchReplayPermitted)
            return new(session, readiness.Frames, readiness.Blockers, profiles, false, [], null);

        var prefix = readiness.Frames.Select(item =>
        {
            var source = sources[item.Timeframe];
            return new CandleSeries(source.ProviderId, source.Symbol, source.Timeframe, source.Candles.Where(candle =>
                candle.OpenTimeUtc >= item.RequestedStartUtc && candle.CloseTimeUtc <= item.RequestedEndUtc));
        }).ToArray();
        var research = new CompareNasdaqH4LiquidityUseCase().Execute(new(datasetId, session.OperatingDate, session.CutoffUtc,
            prefix, frame.RequestedStartUtc, provenance, h4Closures));
        var chains = research.Arms.Select(arm => new NasdaqDevelopmentChainCounts(arm.Id, arm.References, arm.Setups,
            arm.Triggers, arm.Pullbacks, arm.Realignments, arm.StructuralSl, arm.StructuralTp, arm.BothReferences,
            arm.LongestChain, arm.FirstBlocks)).ToArray();
        return new(session, readiness.Frames, readiness.Blockers, profiles, true, chains, research.FrozenControl);
    }

    private static NasdaqDevelopmentH4Profile Diagnose(NasdaqH4EvidenceReadiness profile, NasdaqEvidenceFrame frame,
        CandleSeries source, DateTimeOffset preparation, string provenance, IReadOnlyList<H4DocumentedClosure> closures)
    {
        H4CausalContextObservation? context = null;
        NasdaqPersistentH4Decision? persistence = null;
        DateTimeOffset? confirmedAt = null;
        DateTimeOffset? observedThrough = null;

        string Reason()
        {
            if (!profile.ContextEvaluationCompleted) return profile.ReasonCode;
            if (!frame.CoverageSufficient) return "IncompleteRequestedH4Coverage";
            if (!profile.EnoughObservableCandles) return "InsufficientPivotNeighborhood";
            context = new EvaluateH4CausalContextResearchUseCase().Execute(
                new(source, frame.RequestedStartUtc, preparation, profile.Profile, provenance, closures),
                EvaluateNasdaqEndToEndResearchUseCase.H4ContextHorizons[0]);
            persistence = CompareNasdaqH4LiquidityUseCase.AssessPreparation(context);
            if (persistence.Status == "H4PreparationSourceUnavailable") return persistence.Status;
            if (!profile.SufficientConfirmedPivots) return "InsufficientConfirmedPivots";
            if (context.StructureEvidence.CurrentHigh is { } high && context.StructureEvidence.CurrentLow is { } low &&
                (persistence.Direction is not null || persistence.InvalidatingClose is not null))
            {
                confirmedAt = high.ConfirmedAtUtc > low.ConfirmedAtUtc ? high.ConfirmedAtUtc : low.ConfirmedAtUtc;
                observedThrough = persistence.InvalidatingClose?.CloseTimeUtc ?? preparation;
            }
            return persistence.Direction is not null ? "None" : persistence.Status;
        }

        var reason = Reason();
        return new(profile.Profile, profile.Profile.LeftBars + profile.Profile.RightBars + 1, frame.ClosedCount,
            profile.ConfirmedHighs, profile.ConfirmedLows,
            profile.ContextEvaluationCompleted ? Math.Max(0, 2 - profile.ConfirmedHighs) : null,
            profile.ContextEvaluationCompleted ? Math.Max(0, 2 - profile.ConfirmedLows) : null,
            reason, context?.StructureEvidence.Status, context?.ContextAlignedDirection, context?.ContextReason,
            context?.ProvisionalReferences ?? [], persistence, confirmedAt, observedThrough);
    }
}
