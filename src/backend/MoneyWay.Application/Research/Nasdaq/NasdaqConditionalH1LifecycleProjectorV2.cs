using System.Security.Cryptography;
using System.Text.Json;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqConditionalLifecycleTakeMember(ContextualLiquidityReference Reference,
    ContextualLiquidityObservation Observation);

public sealed record NasdaqConditionalLifecycleTakeGroup(string Id, Candle Candle,
    IReadOnlyList<NasdaqConditionalLifecycleTakeMember> Members)
{
    internal static NasdaqConditionalLifecycleTakeGroup Create(Candle candle,
        IEnumerable<NasdaqConditionalLifecycleTakeMember> observations)
    {
        var members = observations.DistinctBy(member => member.Reference.Id)
            .OrderBy(member => member.Observation.Id, StringComparer.Ordinal).ToArray();
        var id = members.Length == 1 ? members[0].Observation.Id :
            NasdaqConditionalH1LifecycleProjectorV2.CandidateId + "/TAKE/" +
            Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(members.Select(member => member.Observation.Id))));
        return new(id, candle, Array.AsReadOnly(members));
    }
}

public sealed record NasdaqConditionalLifecycleConfirmationEvidence(string ConfirmationId, string MarketEventId,
    M5ConfirmationKind Kind, M5FvgDirection Direction, DateTimeOffset ConfirmedAtUtc, Candle Candle,
    ContextualStructuralSelection? FrozenStructuralReference, M5FvgFormation? Origin)
{
    internal static NasdaqConditionalLifecycleConfirmationEvidence From(M5SequenceConfirmation confirmation) =>
        new(confirmation.Id, CompareNasdaqOptionalFvgPathsUseCase.MarketTriggerId(confirmation),
            confirmation.Kind, confirmation.Direction, confirmation.ConfirmedAtUtc, confirmation.EvidenceCandle,
            confirmation.FrozenStructuralReference, confirmation.OriginZone?.Formation);
}

public sealed record NasdaqConditionalLifecycleConfirmationBranch(string ReferenceId, string ObservationId,
    IReadOnlyList<NasdaqConditionalLifecycleConfirmationEvidence> Confirmations);

public sealed record NasdaqConditionalLifecycleProjectionV2 : NasdaqConditionalLifecycleProjection
{
    internal NasdaqConditionalLifecycleProjectionV2(NasdaqConditionalLifecycleProjection projection,
        NasdaqConditionalLifecycleTakeGroup? takeGroup, IReadOnlyList<NasdaqConditionalLifecycleConfirmationBranch> branches)
        : base(projection)
    {
        InitiatingTakeGroup = takeGroup;
        ConfirmationBranches = branches;
    }

    public NasdaqConditionalLifecycleTakeGroup? InitiatingTakeGroup { get; }
    public IReadOnlyList<NasdaqConditionalLifecycleConfirmationBranch> ConfirmationBranches { get; }
    public override string CandidateId => NasdaqConditionalH1LifecycleProjectorV2.CandidateId;
    public override string Version => "2.0.0";
    public override string? SequenceId => InitiatingTakeGroup?.Id;
}

/// <summary>Isolated same-side take composition over the shared lifecycle, with no execution state.</summary>
public sealed class NasdaqConditionalH1LifecycleProjectorV2
{
    public const string CandidateId = "EXP-NQ-CONDITIONAL-H1-LIFECYCLE-V2";

    public NasdaqConditionalLifecycleProjectionV2 Project(NasdaqConditionalLifecycleRequest request) =>
        (NasdaqConditionalLifecycleProjectionV2)new NasdaqConditionalH1LifecycleProjector().Project(request, groupSameSideTakes: true);

    internal static bool EquivalentConfirmations(IReadOnlyList<NasdaqConditionalLifecycleConfirmationBranch> branches)
    {
        if (branches.Count <= 1) return true;
        var first = MaterialClaims(branches[0]);
        return branches.Skip(1).All(branch =>
        {
            var other = MaterialClaims(branch);
            return first.All(claim => other.Any(item => JsonElement.DeepEquals(claim, item))) &&
                other.All(claim => first.Any(item => JsonElement.DeepEquals(claim, item)));
        });

        static JsonElement[] MaterialClaims(NasdaqConditionalLifecycleConfirmationBranch branch) =>
            branch.Confirmations.Select(item => JsonSerializer.SerializeToElement(new
            {
                item.MarketEventId, item.Kind, item.Direction, item.ConfirmedAtUtc, item.Candle,
                item.FrozenStructuralReference, item.Origin
            })).ToArray();
    }
}
