using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

internal static class NasdaqControlledTradeTrace
{
    internal static object Project(string eventId, NasdaqH4ScenarioComparison comparison,
        NasdaqConsolidatedResearch.Cut simulation, CandleSeries m1, CandleSeries m5, IReadOnlySet<string> evaluatedArms)
    {
        var closedM1 = m1.Candles.ToDictionary(c => c.OpenTimeUtc);
        var window = comparison.Baseline.Window.Candidate!;
        var arms = comparison.Baseline.Arms.Select(a => (Id: a.Id, Arm: a))
            .Concat(comparison.ScenarioArms.Select(a => (Id: "ScenarioContext/" + a.Progression.Id, Arm: a.Progression)));
        var geometry = comparison.Baseline.GeometryByMarketRealignmentId.GetValueOrDefault(eventId);
        return arms.Select(item =>
        {
            var paths = item.Arm.Paths.Where(p => p.MarketRealignmentId == eventId).ToArray();
            var fvg = simulation.Fvg.Single(a => a.Arm == item.Id).Branches.Where(b => b.RealignmentId == eventId).ToArray();
            var lanes = geometry is null ? [] : (from variant in simulation.Simulations
                        from arm in variant.Arms
                        where arm.Arm == item.Id && evaluatedArms.Contains(item.Id)
                        from lane in arm.Lanes
                        let outcomes = lane.Outcomes.Where(o => o.RealignmentId == eventId).ToArray()
                        where outcomes.Length != 0
                        let reservation = NasdaqHistoricalTradeDecisionTrace.Reservation(lane, window.StartUtc, window.EndUtc, simulation.CutoffUtc)
                        let stop = geometry.Stops.Single(s => s.Profile.Id == lane.StopProfile)
                        let target = geometry.Targets.Single(t => t.Profile.Policy == lane.TargetPolicy &&
                            (t.Profile.PivotProfile is null || t.Profile.PivotProfile == stop.Profile))
                        select new
                        {
                            variant.VariantId, lane.StopProfile, lane.TargetPolicy, Reservation = reservation,
                            Outcomes = outcomes.Select(o => NasdaqHistoricalTradeDecisionTrace.ForOutcome(
                                o, stop, target, m5, closedM1, reservation)).ToArray()
                        }).ToArray();
            return new
            {
                Arm = item.Id, H4Status = item.Arm.H4?.Status, item.Arm.FirstBlocks,
                item.Arm.Realignments, item.Arm.StructuralSl, item.Arm.StructuralTp, item.Arm.BothReferences,
                InventoryStatuses = item.Arm.Inventory.GroupBy(i => i.Status).OrderBy(g => g.Key, StringComparer.Ordinal)
                    .Select(g => new { Status = g.Key, References = g.Count() }).ToArray(),
                EventFoundInArm = paths.Length > 0, EventPaths = paths,
                EventReferences = item.Arm.Inventory.Where(i => paths.Any(p => p.ReferenceId == i.Reference.Id)).ToArray(),
                FvgBranches = fvg,
                Lanes = lanes
            };
        }).ToArray();
    }
}
