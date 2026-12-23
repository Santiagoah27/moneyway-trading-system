using MoneyWay.Application.Research.Nasdaq;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private static object ManagementSummary(IGrouping<(NasdaqV4Window Window, NasdaqV4Objective Objective,
        string Timing, ScOriginPolicy Sc), ManagementDay> group, BreakEvenArm arm)
    {
        var days = group.OrderBy(d => d.Day).ToArray();
        Assert.Equal(75, days.Length);
        Assert.Equal(152, days.Sum(d => d.Candidates));
        BreakEvenComparison? Comparison(ManagementDay d) => d.Study?.Comparisons.Single(x => x.Path.Arm == arm);
        BreakEvenPath? Control(ManagementDay d) => d.Study?.Comparisons.Single(x =>
            x.Path.Arm == Comparison(d)!.Control).Path;
        NasdaqResearchSimulationOutcome? Outcome(ManagementDay d) => Comparison(d)?.Path.Outcome;
        IntegratedEconomics Measure(IEnumerable<ManagementDay> rows) =>
            IntegratedEconomics.Measure(rows.Select(d => (d.Day, Outcome(d))));
        var opened = days.Where(d => d.Study != null).ToArray();
        var comparisons = opened.Select(d => Comparison(d)!).ToArray();
        var paths = comparisons.Select(c => c.Path).ToArray();
        var economics = Measure(days);
        var paired = opened.Where(d => Comparison(d)!.PairedDeltaR != null).ToArray();
        var delta = paired.Length > 0 ? paired.Sum(d => Comparison(d)!.PairedDeltaR) : null;
        var eligible = opened.Where(d => Comparison(d)!.Path.Level.Eligible).ToArray();
        var ambiguous = paths.Count(p => p.Outcome.Status == NasdaqResearchTradeStatus.Unresolved);
        var incomplete = paths.Count(p => p.Outcome.Status == NasdaqResearchTradeStatus.Incomplete);
        Assert.Equal(ambiguous + incomplete, economics.Incomplete);
        Assert.Equal(economics.Trades, opened.Length);
        Assert.Equal(economics.Trades, days.Count(d => d.Reservation.Outcome?.EntryUtc != null));
        var best = opened.Where(d => Outcome(d)!.GrossR > 0).OrderByDescending(d => Outcome(d)!.GrossR).ToArray();
        var controlWins = opened.Count(d => Control(d)!.Outcome.GrossR > 0);
        var leaveOneOut = days.Select(d =>
        {
            var subset = Measure(days.Where(x => x.Day != d.Day));
            return new { d.Day, subset.GrossR, subset.MeanR };
        });
        object Split(Func<ManagementDay, string> key) => opened.GroupBy(key).Select(g =>
        {
            var e = Measure(g);
            return new { key = g.Key, e.Trades, e.Wins, e.Losses, e.BreakEven, e.Incomplete, e.GrossR, e.MeanR };
        }).ToArray();
        if (group.Key.Objective == NasdaqV4Objective.B && group.Key.Timing == "P1T1" &&
            group.Key.Sc != ScOriginPolicy.Control)
        {
            Assert.Equal(9, economics.Trades);
            if (arm is BreakEvenArm.A1 or BreakEvenArm.A2 or BreakEvenArm.A3)
                Assert.Equal(arm == BreakEvenArm.A1 ? 3.003433m : arm == BreakEvenArm.A2 ? 6.698221m : -3.527397m,
                    Math.Round(economics.GrossR!.Value, 6));
        }
        return new
        {
            group.Key.Window, group.Key.Objective, group.Key.Timing, group.Key.Sc, arm,
            control = comparisons.Select(c => c.Control).Distinct().Single(),
            candidates = days.Sum(d => d.Candidates), reservations = days.Count(d => d.Reservation.Reserved != null),
            preserved = opened.Count(d => Outcome(d)!.EntryUtc == d.Reservation.Outcome!.EntryUtc),
            lost = days.Count(d => d.Reservation.Outcome?.EntryUtc != null && Outcome(d)?.EntryUtc == null),
            added = days.Count(d => d.Reservation.Outcome?.EntryUtc == null && Outcome(d)?.EntryUtc != null),
            reentry = opened.Sum(d => d.Study!.Comparisons.Count(c => c.Path.Arm == arm) - 1),
            economics, ambiguous, incomplete,
            initialRewardRisk = paths.Average(p => p.InitialRewardRisk),
            meanMinutes = paths.Average(p => p.Minutes), exposureChange = comparisons.Average(c => c.ExposureChange),
            eligible = eligible.Length, eligibleEconomics = Measure(eligible),
            notApplicable = paths.Count(p => !p.Level.Eligible),
            eligibility = paths.GroupBy(p => p.Level.State).ToDictionary(g => g.Key, g => g.Count()),
            contacted = paths.Count(p => p.Contact != null), activated = paths.Count(p => p.Activated),
            meanEntryToActivation = paths.Average(p => p.EntryToActivation),
            meanActivationToExit = paths.Average(p => p.ActivationToExit),
            tpAfterActivation = paths.Count(p => p.Activated && p.Outcome.Status == NasdaqResearchTradeStatus.TakeProfit),
            avoidedLosses = comparisons.Count(c => c.AvoidedR != null), avoidedR = comparisons.Sum(c => c.AvoidedR),
            prematureWins = comparisons.Count(c => c.SacrificedR != null),
            prematureRate = controlWins > 0
                ? (decimal?)comparisons.Count(c => c.SacrificedR != null) / controlWins : null,
            sacrificedR = comparisons.Sum(c => c.SacrificedR),
            retainedWinR = paired.Where(d => Control(d)!.Outcome.GrossR > 0 && Outcome(d)!.GrossR > 0)
                .Sum(d => Outcome(d)!.GrossR),
            laterTp = comparisons.Count(c => c.Path.Outcome.GrossR == 0 && c.AfterProtectedExit == "TakeProfit"),
            laterSl = comparisons.Count(c => c.Path.Outcome.GrossR == 0 && c.AfterProtectedExit == "StopLoss"),
            pairedResolved = paired.Length, delta, pairedEconomics = Measure(paired),
            pairedControl = IntegratedEconomics.Measure(paired.Select(d => (d.Day, Control(d)?.Outcome))),
            gainedResolution = opened.Count(d => Control(d)!.Outcome.GrossR == null && Outcome(d)!.GrossR != null),
            lostResolution = opened.Count(d => Control(d)!.Outcome.GrossR != null && Outcome(d)!.GrossR == null),
            reasons = paths.GroupBy(p => p.Outcome.Reason).ToDictionary(g => g.Key, g => g.Count()),
            monthly = days.GroupBy(d => d.Day.Month).Select(g => new { month = g.Key, economics = Measure(g) }),
            direction = Split(d => Outcome(d)!.Direction.ToString()), trigger = Split(d => d.Study!.Trigger),
            topTwo = best.Take(2).Select(d => new { d.Day, Outcome(d)!.GrossR }),
            withoutOctoberPair = Measure(days.Where(d => d.Day.Month != 10 || d.Day.Day is not (2 or 7))),
            leaveOneOut = leaveOneOut.GroupBy(s => (s.GrossR, s.MeanR)).Select(g => new
                { g.Key.GrossR, g.Key.MeanR, omitted = g.Select(x => x.Day) }),
            hypothetical05 = economics.GrossR - 0.05m * economics.Resolved,
            hypothetical10 = economics.GrossR - 0.10m * economics.Resolved
        };
    }
}
