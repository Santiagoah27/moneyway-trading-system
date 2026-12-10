using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqConditionalLifecycleProjectionV3 : NasdaqConditionalLifecycleProjectionV2
{
    internal NasdaqConditionalLifecycleProjectionV3(NasdaqConditionalLifecycleProjection projection,
        NasdaqConditionalLifecycleTakeGroup? takeGroup, IReadOnlyList<NasdaqConditionalLifecycleConfirmationBranch> branches,
        IReadOnlyList<NasdaqConditionalLifecycleTakeGroup> anchorHistory, IReadOnlyList<NasdaqConditionalLifecycleTakeMember> compatibleTakes)
        : base(projection, takeGroup, branches)
    {
        AnchorHistory = anchorHistory;
        CompatibleTakes = compatibleTakes;
    }

    public IReadOnlyList<NasdaqConditionalLifecycleTakeGroup> AnchorHistory { get; }
    public IReadOnlyList<NasdaqConditionalLifecycleTakeMember> CompatibleTakes { get; }
    public override string CandidateId => NasdaqConditionalH1LifecycleProjectorV3.CandidateId;
    public override string Version => "3.0.0";
}

/// <summary>Experimental sweep revisions within the first compatible lifecycle sequence.</summary>
public sealed class NasdaqConditionalH1LifecycleProjectorV3
{
    public const string CandidateId = "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V3";

    public NasdaqConditionalLifecycleProjectionV3 Project(NasdaqConditionalLifecycleRequest request) =>
        (NasdaqConditionalLifecycleProjectionV3)new NasdaqConditionalH1LifecycleProjector().Project(
            request, groupSameSideTakes: true, reviseSweepAnchor: true);

    internal static bool Extends(Candle candidate, Candle anchor, bool sell) =>
        sell ? candidate.High > anchor.High : candidate.Low < anchor.Low;

    internal static NasdaqConditionalLifecycleTakeMember[] AddReferences(
        IReadOnlyList<NasdaqConditionalLifecycleTakeMember> observations, HashSet<string> knownReferences) =>
        observations.Where(member => knownReferences.Add(member.Reference.Id)).ToArray();
}
