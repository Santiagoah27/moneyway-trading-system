namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqResearchFvgBranch(string EpisodeId, string ConfigurationId, M1RealignmentProfile M1Profile,
    string RealignmentId, DateTimeOffset RealignmentUtc, bool CompleteGeometry, string TriggerId, string TriggerMarketEventId,
    M5ConfirmationKind TriggerKind, string EvidenceStatus, IReadOnlyList<NasdaqDownstreamZone> EligibleZones);

public sealed record NasdaqResearchFvgArm(string Arm, int EligibleTriggers, int BaselineRealignments, int BaselineCompleteSetups,
    IReadOnlyDictionary<M5ConfirmationKind, int> EligibleTriggersByKind, IReadOnlyList<NasdaqResearchFvgBranch> Branches)
{
    public int ConfirmedZones => Branches.SelectMany(branch => branch.EligibleZones).Select(zone => zone.Formation.Id).Distinct().Count();
    public int ConfirmedTriggers => Branches.Where(branch => branch.EligibleZones.Count != 0).Select(branch => branch.TriggerMarketEventId).Distinct().Count();
    public int ConfirmedRealignments => Branches.Where(branch => branch.EligibleZones.Count != 0).Select(branch => branch.RealignmentId).Distinct().Count();
    public int ConfirmedCompleteSetups => ConfirmedSetupIds().Count;

    internal IReadOnlySet<string> ConfirmedSetupIds() => Branches
        .Where(branch => branch.CompleteGeometry && branch.EligibleZones.Count != 0)
        .Select(branch => branch.RealignmentId).ToHashSet(StringComparer.Ordinal);
}

/// <summary>Requires already eligible continuation evidence on the exact trigger-anchored branch.</summary>
public static class NasdaqResearchFvgConfirmation
{
    public const string CandidateId = "EXP-NQ-M5-CONTINUATION-BEFORE-REALIGNMENT-V1";
    public const string Version = "1.0.0";

    public static (IReadOnlyList<NasdaqResearchFvgArm> Evidence, IReadOnlyList<NasdaqResearchSimulationArm> Delayed,
        IReadOnlyList<NasdaqResearchSimulationArm> BoundaryOpen) CompareRequired(NasdaqH4ScenarioComparison comparison,
        MoneyWay.Domain.MarketData.CandleSeries m1)
    {
        var evidence = Inspect(comparison);
        return (evidence, NasdaqResearchTradeSimulation.ExecuteWithRequiredFvg(comparison, m1, evidence, nextBarOpen: false),
            NasdaqResearchTradeSimulation.ExecuteWithRequiredFvg(comparison, m1, evidence, nextBarOpen: true));
    }

    public static IReadOnlyList<NasdaqResearchFvgArm> Inspect(NasdaqH4ScenarioComparison comparison)
    {
        var baseline = comparison.Baseline;
        var paths = baseline.DocumentaryPaths.ToLookup(path => (path.EpisodeId, path.Configuration.Id, path.Profile));
        return baseline.Arms.Select(arm => Project(arm.Id, arm))
            .Concat(comparison.ScenarioArms.Select(arm => Project("ScenarioContext/" + arm.Progression.Id, arm.Progression))).ToArray();

        NasdaqResearchFvgArm Project(string id, NasdaqH4LiquidityArm arm)
        {
            var evidence = arm.Paths.SelectMany(progress =>
                paths[(progress.EpisodeId, progress.ConfigurationId, progress.M1Profile)]
                    .Where(path => progress.MarketRealignmentId is null || path.MarketRealignmentId == progress.MarketRealignmentId)
                    .SelectMany(path => path.Triggers)
                    .Where(trigger => progress.TriggerObservationIds.Contains(trigger.ConfirmationId))
                    .Select(trigger => (Progress: progress, Trigger: trigger))).ToArray();
            var branches = evidence.Where(row => row.Progress.RealignmentAtUtc is not null && row.Progress.MarketRealignmentId is not null)
                .Select(row =>
                {
                    var progress = row.Progress;
                    var trigger = row.Trigger;
                    var at = progress.RealignmentAtUtc!.Value;
                    return new NasdaqResearchFvgBranch(progress.EpisodeId, progress.ConfigurationId, progress.M1Profile,
                        progress.MarketRealignmentId!, at, progress.StructuralSl && progress.StructuralTp, trigger.ConfirmationId,
                        trigger.MarketEventId, trigger.Kind, trigger.OptionalFvgStatus, EligibleZones(trigger, at));
                }).ToArray();
            var kinds = evidence.Select(row => (row.Trigger.MarketEventId, row.Trigger.Kind)).Distinct()
                .GroupBy(row => row.Kind).OrderBy(group => group.Key).ToDictionary(group => group.Key, group => group.Count());
            return new(id, arm.Triggers, arm.Realignments, arm.BothReferences, kinds, branches);
        }
    }

    internal static IReadOnlyList<NasdaqDownstreamZone> EligibleZones(NasdaqDownstreamTrigger trigger, DateTimeOffset at) =>
        trigger.OptionalFvgs.Where(zone =>
            trigger.ValidityAtAssessment is "ScInvalidationUndefined" or "NotInvalidatedWithinObservableEvidence" &&
            trigger.ConfirmedAtUtc < zone.AvailableAtUtc && zone.AvailableAtUtc < at &&
            zone.Formation.FormationUtc == zone.AvailableAtUtc && zone.Formation.OriginalDirection == trigger.Direction &&
            zone.Formation.Id != trigger.OriginZone?.Formation.Id && zone.RelationToRealignment == "BeforeRealignment" &&
            zone.StateAtRealignment == "NotInvalidatedWithinObservableEvidence" &&
            !(zone.InversionUtc <= at || zone.InvalidationUtc <= at || zone.EvidenceLimitedAtUtc <= at))
        .Select(zone => zone with { InversionUtc = null, InvalidationUtc = null, EvidenceLimitedAtUtc = null }).ToArray();
}
