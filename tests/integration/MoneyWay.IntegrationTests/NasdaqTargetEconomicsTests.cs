using MoneyWay.Application.Research.Nasdaq;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private static object QualitySummary(IGrouping<(NasdaqV4Window Window, NasdaqV4Objective Objective,
        string Timing, ScOriginPolicy Sc, QualityPolicy Policy), QualityDay> group)
    {
        var days = group.OrderBy(d => d.Day).ToArray();
        Assert.Equal(75, days.Length);
        Assert.Equal(152, days.Sum(d => d.Candidates));
        static NasdaqResearchSimulationOutcome? Position(QualityDay row) => row.Arm.Slot.Outcome;
        static IntegratedEconomics Measure(IEnumerable<QualityDay> rows) =>
            IntegratedEconomics.Measure(rows.Select(d => (d.Day, Position(d))));
        static decimal? Median(IEnumerable<decimal> input)
        {
            var xs = input.Order().ToArray();
            return xs.Length == 0 ? null : (xs[(xs.Length - 1) / 2] + xs[xs.Length / 2]) / 2;
        }
        var economics = Measure(days);
        var entries = days.Where(d => d.Arm.Observation != null).ToArray();
        var observations = entries.Select(d => d.Arm.Observation!).ToArray();
        Assert.Equal(entries.Length, economics.Trades);
        var best = entries.Where(d => Position(d)?.GrossR > 0).OrderByDescending(d => Position(d)!.GrossR)
            .Select(d => (DateOnly?)d.Day).FirstOrDefault();
        var loo = days.Select(day =>
        {
            var subset = Measure(days.Where(d => d.Day != day.Day));
            return new { omitted = day.Day, subset.GrossR, subset.MeanR };
        }).ToArray();
        var pairs = days.Where(d => d.Arm.Pair != null).ToArray();
        var settled = pairs.Where(d => d.Arm.Pair!.DeltaR != null).ToArray();
        var comparable = pairs.Where(d => d.Arm.Pair!.Status == "Comparable").ToArray();
        var paired = IntegratedEconomics.Measure(pairs.Select(d => (d.Day, d.Arm.Pair!.Outcome)));
        var eligible = IntegratedEconomics.Measure(comparable.Select(d => (d.Day, d.Arm.Pair!.Outcome)));
        var gross = economics.GrossR;
        var n = economics.Resolved;
        if (group.Key.Policy == QualityPolicy.A)
        {
            Assert.Equal(entries.Length, pairs.Length);
            Assert.All(entries, d =>
            {
                Assert.Equal("Preserved", d.Arm.Change);
                Assert.Equal(0m, d.Arm.Pair!.DeltaR);
            });
            if (group.Key.Objective == NasdaqV4Objective.B && group.Key.Sc == ScOriginPolicy.B1 &&
                group.Key.Timing == "P1T1")
            {
                Assert.Equal(9, entries.Length);
                Assert.Equal(3.003433m, Math.Round(gross!.Value, 6));
                Assert.Equal(7, observations.Count(x => x.Effective.RewardToRisk < 1));
                Assert.Equal(6, entries.Count(d => d.Arm.Observation!.Effective.RewardToRisk < 1 &&
                    Position(d)!.GrossR > 0));
                foreach (var day in new[] { new DateOnly(2026, 7, 22), new DateOnly(2026, 9, 18) })
                    Assert.Equal(-1m, Position(entries.Single(d => d.Day == day))!.GrossR);
            }
        }

        object Split(Func<QualityDay, string> classify) => entries.GroupBy(classify).Select(g =>
        {
            var e = Measure(g);
            return new { key = g.Key, e.Trades, e.Resolved, e.Wins, e.Losses, e.Incomplete, e.GrossR, e.MeanR };
        }).ToArray();
        return new
        {
            group.Key.Window, group.Key.Objective, group.Key.Timing, group.Key.Sc, group.Key.Policy,
            candidates = days.Sum(d => d.Candidates), geometries = days.Sum(d => d.Arm.Geometries),
            reservations = days.Count(d => d.Arm.Slot.Reserved != null),
            changes = days.GroupBy(d => d.Arm.Change).ToDictionary(g => g.Key, g => g.Count()),
            reasons = days.GroupBy(d => d.Arm.Slot.Reason).ToDictionary(g => g.Key, g => g.Count()),
            economics, ambiguous = entries.Count(d => Position(d)!.Status == NasdaqResearchTradeStatus.Unresolved),
            unfinished = entries.Count(d => Position(d)!.Status == NasdaqResearchTradeStatus.Incomplete),
            medianWin = Median(entries.Select(d => Position(d)!.GrossR).Where(r => r > 0).Select(r => r!.Value)),
            planned = Median(observations.Select(o => o.Planned.RewardToRisk)),
            effective = Median(observations.Select(o => o.Effective.RewardToRisk)),
            adverseOpens = observations.Count(o => o.AdverseDisplacement > 0),
            meanShift = observations.Average(o => (decimal?)o.AdverseDisplacement),
            risk = Median(observations.Select(o => o.Effective.RiskPoints)),
            reward = Median(observations.Select(o => o.Effective.RewardPoints)),
            meanMfeR = observations.Average(o => (decimal?)o.Path.MfeR),
            meanMaeR = observations.Average(o => (decimal?)o.Path.MaeR),
            meanMinutes = observations.Average(o => (double?)o.Path.Minutes),
            meanCapture = observations.Average(o => o.Path.Capture),
            meanCaptureLower = observations.Average(o => o.Path.CaptureLower),
            best, withoutBest = best == null ? null : Measure(days.Where(d => d.Day != best)),
            withoutOctober7 = Measure(days.Where(d => d.Day != OctoberSeventh)),
            leaveOneOut = loo.GroupBy(x => (x.GrossR, x.MeanR)).Select(g => new
                { g.Key.GrossR, g.Key.MeanR, omitted = g.Select(x => x.omitted) }),
            paired, eligible, comparison = pairs.GroupBy(d => d.Arm.Pair!.Status).ToDictionary(g => g.Key, g => g.Count()),
            resolvedPairs = settled.Length,
            pairedDeltaR = settled.Length == 0 ? (decimal?)null : settled.Sum(d => d.Arm.Pair!.DeltaR),
            monthly = days.GroupBy(d => d.Day.Month).Select(m => new { month = m.Key, economics = Measure(m) }),
            direction = Split(d => Position(d)!.Direction.ToString()), trigger = Split(d => d.Arm.Trigger!),
            persistence = Split(d => d.Arm.Persistent == true ? "Recovered" : "Original"),
            basis = Split(d => d.Arm.Basis!),
            exhaustionR = economics.MeanR > 0 ? economics.MeanR : null,
            hypothetical05 = gross - 0.05m * n, hypothetical10 = gross - 0.10m * n
        };
    }
}
