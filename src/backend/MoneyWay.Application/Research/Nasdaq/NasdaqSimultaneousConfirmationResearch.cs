using System.Text.Json;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqConfirmationScope { SharedClose, TriggerDependentLifecycle }

public sealed record NasdaqConfirmationContext(string ReferenceId, NasdaqObservedCandle Crossing,
    NasdaqObservedCandle Anchor, M5FvgDirection Direction, string Provenance, DateTimeOffset CrossingSupportedUtc);

public sealed record NasdaqConfirmationAssertion(NasdaqConditionalLifecycleConfirmationEvidence Evidence,
    DateTimeOffset AvailableAtUtc, string Provenance, NasdaqConfirmationContext? Context);

public sealed record NasdaqConfirmationEvent(string MarketEventId, string ReferenceKey,
    IReadOnlyList<NasdaqConfirmationAssertion> Assertions);

public sealed record NasdaqJointConfirmation(NasdaqConfirmationContext Context, DateTimeOffset ConfirmedAtUtc,
    DateTimeOffset SupportedAtUtc, IReadOnlyList<NasdaqConfirmationEvent> Events);

public sealed record NasdaqConfirmationComparison(DateTimeOffset AsOfUtc, NasdaqConfirmationScope Scope,
    bool? BaselineArbitrationUnresolved, IReadOnlyList<NasdaqConfirmationEvent> StructuralChanges,
    IReadOnlyList<NasdaqConfirmationEvent> Inversions, int DuplicateCount, string Reason,
    NasdaqJointConfirmation? JointConfirmation)
{
    public string CandidateId => NasdaqSimultaneousConfirmationResearch.CandidateId;
    public bool HumanValidationRequired => true;
    public bool GrantsStrategicProgression => false;
    public bool CanonicalAdmissionPermitted => false;
    public DateTimeOffset? TriggerFormationUtc => null;
    public bool FormationPrecedenceEstablished => false;
    public bool ArbitrationUnresolved => StructuralChanges.Count > 0 && Inversions.Count > 0;
}

public static class NasdaqSimultaneousConfirmationResearch
{
    public const string CandidateId = "EXP-NQ-SIMULTANEOUS-SC-IFVG-ARBITRATION-V1";

    public static NasdaqConfirmationComparison Compare(CrossingM5Report report, string category,
        NasdaqConfirmationScope scope = NasdaqConfirmationScope.SharedClose)
    {
        var binding = report.Bindings.Single(b => b.Category == category);
        var context = binding is { Reference: { } reference, Anchor: { } anchor, FirstSupportingCutUtc: { } cut,
            Contrast.FirstDemonstratedCrossing: { } crossing } &&
            binding.Contrast.RequireCrossing == NasdaqObservableCrossingStatus.DemonstratedCrossing
            ? new NasdaqConfirmationContext(reference.Id, crossing.Evidence, anchor,
                reference.HighSide ? M5FvgDirection.Bearish : M5FvgDirection.Bullish, report.Provenance, cut)
            : null;
        var assertions = (binding.Claims ?? []).Where(c => c.Verified && binding.ConfirmationSupportingCutUtc.HasValue)
            .Select(c => new NasdaqConfirmationAssertion(NasdaqConditionalLifecycleConfirmationEvidence.From(c),
                binding.ConfirmationSupportingCutUtc!.Value, c.SourceReference, context));
        return Evaluate(report.AsOfUtc, assertions, scope, binding.Order);
    }

    // Retained E2 publications have no demonstrated B binding. They can document identities only.
    public static NasdaqConfirmationComparison InspectPublication(DateTimeOffset asOfUtc, string provenance,
        IEnumerable<NasdaqConditionalLifecycleConfirmationEvidence> evidence) =>
        Evaluate(asOfUtc, evidence.Select(e => new NasdaqConfirmationAssertion(e, asOfUtc, provenance, null)),
            NasdaqConfirmationScope.SharedClose, null);

    internal static NasdaqConfirmationComparison Evaluate(DateTimeOffset asOfUtc,
        IEnumerable<NasdaqConfirmationAssertion> assertions, NasdaqConfirmationScope scope, CrossingM5Order? order,
        NasdaqObservedCandle? revision = null)
    {
        if (asOfUtc.Offset != TimeSpan.Zero || !Enum.IsDefined(scope))
            throw new ArgumentException("An explicit UTC cutoff and confirmation scope are required.");

        var visible = assertions.Where(a => Visible(a, asOfUtc))
            .OrderBy(a => a.Evidence.ConfirmationId, StringComparer.Ordinal).ToArray();

        NasdaqConfirmationEvent[] Events(M5ConfirmationKind kind) => visible.Where(a => a.Evidence.Kind == kind)
            .GroupBy(a => (a.Evidence.MarketEventId, Key: ReferenceKey(a.Evidence)))
            .OrderBy(g => g.Key.MarketEventId, StringComparer.Ordinal).ThenBy(g => g.Key.Key, StringComparer.Ordinal)
            .Select(g => new NasdaqConfirmationEvent(g.Key.MarketEventId, g.Key.Key, g.ToArray())).ToArray();

        var sc = Events(M5ConfirmationKind.StructuralChange);
        var inversions = Events(M5ConfirmationKind.IFVG);
        var simultaneous = sc.Length > 0 && inversions.Length > 0;
        var distinct = visible.DistinctBy(a => JsonSerializer.Serialize(a)).ToArray();
        NasdaqConfirmationComparison Result(string reason, NasdaqJointConfirmation? joint = null) =>
            new(asOfUtc, scope, order is null ? null : simultaneous, sc, inversions,
                visible.Length - distinct.Length, reason, joint);

        if (distinct.GroupBy(a => a.Evidence.ConfirmationId).Any(g => g.Count() > 1) ||
            visible.GroupBy(a => a.Evidence.MarketEventId).Any(g => g.Select(a =>
                JsonSerializer.Serialize(a.Evidence.Candle)).Distinct().Count() > 1))
            return Result("ConflictingEvidence");
        if (order is null) return Result("MissingCrossingBinding");
        if (order != CrossingM5Order.CrossingBeforeConfirmation) return Result(order.Value.ToString());
        if (visible.Length == 0) return Result("ConfirmationUnavailable");
        if (visible[0].Context is not { } context || visible.Any(a => a.Context is null))
            return Result("MissingContext");
        var first = visible[0].Evidence;
        if (visible.Any(a => a.Evidence.Direction != context.Direction)) return Result("DirectionConflict");
        if (string.IsNullOrWhiteSpace(context.ReferenceId) || string.IsNullOrWhiteSpace(context.Provenance) ||
            visible.Any(a => JsonSerializer.Serialize(a.Context) != JsonSerializer.Serialize(context) ||
            a.Provenance != context.Provenance))
            return Result("BindingConflict");
        if (visible.Any(a => a.Evidence.ConfirmedAtUtc != first.ConfirmedAtUtc ||
            JsonSerializer.Serialize(a.Evidence.Candle) != JsonSerializer.Serialize(first.Candle)))
            return Result("ConfirmationConflict");
        if (visible.Any(a => a.AvailableAtUtc != visible[0].AvailableAtUtc ||
            a.AvailableAtUtc < first.ConfirmedAtUtc || a.AvailableAtUtc < context.Anchor.AvailableAtUtc ||
            a.AvailableAtUtc < context.CrossingSupportedUtc)) return Result("AvailabilityConflict");

        var anchor = context.Anchor.Candle;
        var interval = context.Crossing.Candle;
        if (interval.ProviderId != anchor.ProviderId || interval.Symbol != anchor.Symbol ||
            interval.OpenTimeUtc < anchor.OpenTimeUtc || interval.CloseTimeUtc > anchor.CloseTimeUtc ||
            anchor.CloseTimeUtc > first.ConfirmedAtUtc || first.Candle.CloseTimeUtc != first.ConfirmedAtUtc ||
            anchor.CloseTimeUtc == first.ConfirmedAtUtc &&
                JsonSerializer.Serialize(anchor) != JsonSerializer.Serialize(first.Candle) ||
            interval.CloseTimeUtc >= first.ConfirmedAtUtc || context.CrossingSupportedUtc < context.Crossing.AvailableAtUtc ||
            first.Candle.ProviderId != anchor.ProviderId || first.Candle.Symbol != anchor.Symbol)
            return Result("OrderingUnresolved");
        // A revised structural snapshot never moves the initiating crossing to another candle.
        if (revision is not null && (revision.Candle.OpenTimeUtc < anchor.CloseTimeUtc ||
            revision.Candle.ProviderId != anchor.ProviderId || revision.Candle.Symbol != anchor.Symbol ||
            revision.Candle.Timeframe != anchor.Timeframe || revision.AvailableAtUtc < revision.Candle.CloseTimeUtc ||
            revision.AvailableAtUtc >= first.ConfirmedAtUtc || revision.AvailableAtUtc > visible[0].AvailableAtUtc))
            return Result("OrderingUnresolved");
        if (visible.Any(a => !HasContext(a.Evidence, revision?.Candle ?? anchor)))
            return Result("StructuralOrZoneContextUnresolved");
        if (!simultaneous) return Result("SingleBranch");
        if (sc.Length > 1) return Result("DistinctStructuralReferences");
        if (scope == NasdaqConfirmationScope.TriggerDependentLifecycle)
            return Result("BranchSpecificRequirements");
        return Result("SharedConfirmationClose", new(context, first.ConfirmedAtUtc, visible[0].AvailableAtUtc,
            [.. sc, .. inversions]));
    }

    private static bool Visible(NasdaqConfirmationAssertion assertion, DateTimeOffset cutoff)
    {
        var evidence = assertion.Evidence;
        if (assertion.AvailableAtUtc > cutoff || evidence.ConfirmedAtUtc > cutoff ||
            evidence.Candle.CloseTimeUtc > cutoff || evidence.Origin?.FormationUtc > cutoff ||
            evidence.FrozenStructuralReference?.AvailableAtUtc > cutoff ||
            evidence.FrozenStructuralReference?.Sources.Any(c => c.CloseTimeUtc > cutoff) == true)
            return false;
        return assertion.Context is not { } context || (context.CrossingSupportedUtc <= cutoff &&
            context.Crossing.AvailableAtUtc <= cutoff && context.Anchor.AvailableAtUtc <= cutoff &&
            context.Anchor.Candle.CloseTimeUtc <= cutoff && context.Crossing.Candle.CloseTimeUtc <= cutoff);
    }

    private static string ReferenceKey(NasdaqConditionalLifecycleConfirmationEvidence evidence) =>
        evidence.FrozenStructuralReference is { } reference
            ? FormattableString.Invariant($"{reference.Side}/{reference.Price:G29}/{reference.SelectedAtUtc:O}")
            : evidence.Origin?.Id ?? "Missing";

    private static bool HasContext(NasdaqConditionalLifecycleConfirmationEvidence evidence, Candle anchor) =>
        evidence.Kind switch
        {
            M5ConfirmationKind.StructuralChange => evidence.Origin is null &&
                evidence.FrozenStructuralReference is { } reference && reference.SelectedAtUtc == anchor.OpenTimeUtc &&
                reference.AvailableAtUtc <= anchor.OpenTimeUtc && reference.Sources.Count > 0 &&
                reference.Sources.All(c => c.CloseTimeUtc <= reference.AvailableAtUtc),
            M5ConfirmationKind.IFVG => evidence.FrozenStructuralReference is null && evidence.Origin is { } zone &&
                zone.FormationUtc <= evidence.Candle.OpenTimeUtc && zone.OppositeDirection == evidence.Direction,
            _ => false
        };
}
