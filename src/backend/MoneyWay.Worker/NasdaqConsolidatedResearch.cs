using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

internal static class NasdaqConsolidatedResearch
{
    internal const string Id = "EXP-NQ-CONSOLIDATED-RESEARCH-V1";
    internal const string Version = "1.0.0";
    internal const string UnifiedDecision = "Abstain_UnresolvedScenarioArbitration";

    internal sealed record Simulation(string VariantId, IReadOnlyList<NasdaqResearchSimulationArm> Arms);
    internal sealed record Cut(DateOnly OperatingDate, DateTimeOffset CutoffUtc,
        NasdaqTradingWindowComparison Window, IReadOnlyList<string> UnavailableLiquidityReferences,
        IReadOnlyList<NasdaqH4LiquidityArm> Directional, IReadOnlyList<NasdaqH4ScenarioArm> Scenarios,
        IReadOnlyList<NasdaqResearchFvgArm> Fvg, IReadOnlyList<Simulation> Simulations)
    {
        public string UnifiedDecision => NasdaqConsolidatedResearch.UnifiedDecision;
    }

    internal static IReadOnlyList<string> DevelopmentPackets { get; } = Array.AsReadOnly(new[]
    {
        "1dbe9031fbb500957ed6b6e213be5f66f0f2159096ebdad81d855490a5ce9811",
        "f74feac2cc7e02c0d5cfd627c77dde7dab99cfc3ad54894d40e3f104d09f59c1",
        "6b1bd98440f1a7237905230b2cbafdcfcdc01ff3cb5d29321bc91cba7b24f34b"
    });

    internal sealed record Variant(string Id, string Fvg, string Entry, string Bracket,
        bool RequireFvg, bool NextOpen, bool ActiveStop, bool StructuralTarget, bool Untouched);

    internal static IReadOnlyList<Variant> Variants { get; } = Array.AsReadOnly((
        from required in new[] { false, true }
        from boundary in new[] { false, true }
        from bracket in new[] { "Frozen", "ActiveStop", "StructuralSources", "UntouchedStructural" }
        let fvg = required ? NasdaqResearchFvgConfirmation.CandidateId : "OptionalContinuation"
        let entry = boundary ? NasdaqResearchTradeSimulation.NextOpenCandidateId : NasdaqResearchTradeSimulation.CandidateId
        select new Variant($"{fvg}/{entry}/{bracket}", fvg, entry, bracket, required, boundary, bracket != "Frozen",
            bracket is "StructuralSources" or "UntouchedStructural", bracket == "UntouchedStructural")).ToArray());

    internal static object Manifest() => new
    {
        CandidateId = Id,
        Version,
        CompositionBaseline = "1477f37aef98ee69706305007cf1b33e9debb611",
        DevelopmentPackets,
        ClockOffsetsHours = new[] { 0, 3, 2 },
        Availability = "NominalBarCloseResearchOnly",
        Scope = "PinnedDevelopmentOnly",
        TimeZone = "America/Bogota",
        Preparation = NasdaqTradingWindowAlignment.Preparation,
        ReplayWindow = NasdaqTradingWindowAlignment.ConfigurationId,
        PublishedWindow = "DocumentaryComparisonOnly",
        ExistingSessionSource = "nasdaq-0.3.0-session-candidate",
        SessionAssumptions = "Existing session profiles; report actual reference windows and require original H1 coverage",
        Arbiter = UnifiedDecision,
        AttemptPolicy = "FirstGeometryEligibleRealignmentPerArmAndLane_ReserveBeforeRequiredFvg",
        Costs = "Unavailable_GrossOnly",
        Components = new[]
        {
            NasdaqH4PersistentPrefix.CandidateId, H4CausalContextObservation.ResearchId,
            NasdaqH4WickfillContextComparison.CandidateId, NasdaqH4FakeoutContextComparison.CandidateId,
            NasdaqH4LiquidityResearchReport.ResearchId, "EXP-NQ-M5-TO-M1-OPTIONAL-FVG-PATH-V2",
            "SC_OR_IFVG", M5ContextualSequenceReport.ResearchId, M1RealignmentReport.ResearchId,
            NasdaqActiveStructuralStop.CandidateId, NasdaqActiveStructuralTarget.CandidateId,
            NasdaqResearchTradeDiagnostics.CandidateId
        },
        H4Profiles = H4PivotProfile.InitialResearchProfiles,
        StopProfiles = M5StructuralPivotProfile.Initial,
        M1Profiles = Enum.GetNames<M1RealignmentProfile>(),
        FrozenTargets = Enum.GetNames<StructuralTargetPolicy>(),
        Variants
    };

    internal static Cut Execute(NasdaqH4ScenarioComparison comparison, CandleSeries m1, CandleSeries m5,
        NasdaqActiveStructuralTarget structural, NasdaqActiveStructuralTarget untouched)
    {
        var fvg = NasdaqResearchFvgConfirmation.Inspect(comparison);
        return new(comparison.Baseline.OperatingDate, comparison.Baseline.ReplayCutoff.RequestedUtc,
            comparison.Baseline.Window, comparison.Baseline.UnavailableLiquidityReferences,
            comparison.Baseline.Arms, comparison.ScenarioArms, fvg,
            Variants.Select(variant => new Simulation(variant.Id,
                NasdaqResearchTradeSimulation.ExecuteResearchComposition(comparison, m1, variant.NextOpen,
                    variant.RequireFvg ? fvg : null, variant.ActiveStop ? m5 : null,
                    variant.StructuralTarget ? variant.Untouched ? untouched : structural : null))).ToArray());
    }
}
