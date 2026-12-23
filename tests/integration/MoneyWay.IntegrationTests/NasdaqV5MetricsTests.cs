using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private sealed record V5Count(string Label, string Unit, string Stage, string Status);

    private static void V5Funnel(List<V5Count> counts, NasdaqV4Report report, NasdaqV4Run route,
        NasdaqV5Run? run, string label, QualityArm arm)
    {
        const string pass = "Passed", na = "NotApplicable", human = "HumanValidationRequired",
            wait = "Waiting", failed = "Failed", missing = "DataUnavailable";
        void Mark(string stage, string status, string unit = "Candidate") => counts.Add(new(label, unit, stage, status));
        Mark("Preparation", pass, "Session");
        Mark("StrictCoverage", pass, "Session");
        var slot = arm.Slot;
        var outcome = slot.Outcome;
        Mark("Reservation", slot.Reserved != null ? pass : na, "Session");
        Mark("Opening", outcome?.EntryUtc != null ? pass : slot.Reserved == null ? na :
            slot.Reason is "ConflictingSetupEvidence" or "OrderUnresolved" ? human : failed, "Session");
        Mark("Resolution", outcome?.EntryUtc == null ? na : outcome.GrossR != null ? pass :
            outcome.Status == NasdaqResearchTradeStatus.Unresolved ? human : wait, "Session");
        foreach (var lane in route.Routes)
        {
            var candidate = report.Candidates.Single(c => c.Key == lane.Key);
            var path = run?.Timing.Paths.SingleOrDefault(p => p.Key == lane.Key);
            var signal = run?.Signals.SingleOrDefault(p => p.Source.Key == lane.Key);
            var decision = lane.Decision;
            var cuts = decision.Cuts;
            var first = decision.Entry;
            var active = candidate.Reference.Replacement?.Arbitration;
            Mark("Crossing", pass);
            Mark("H4DirectionalSupport", candidate.Gate.Decision switch
            {
                IntegratedH4Decision.Passed => pass,
                IntegratedH4Decision.MissingCoverage or IntegratedH4Decision.NoVisibleProbe => missing,
                IntegratedH4Decision.Contrary => failed,
                _ => human
            });
            Mark("Memory", candidate.Memory.Complete ? pass : missing);
            Mark("StructuralReference", candidate.Structural ? pass :
                candidate.Reference.OriginalAnchor == null ? wait : missing);
            Mark("AnchorReplacement", candidate.Revisions.Length > 0 ? pass : na);
            Mark("SessionObjective", lane.Objective.Selected != null ? pass :
                lane.Objective.Status == "NotEvaluated" ? na : failed);
            Mark("SC", active?.StructuralChanges.Count > 0 ? pass : !candidate.Structural ? na : wait);
            Mark("IndependentIFVG", candidate.Independent == null ? na : !candidate.Independent.Evaluable ?
                missing : candidate.Independent.Inversions.Length > 0 ? pass : wait);
            Mark("Arbitration", candidate.Resolved ? pass :
                candidate.Confirmed || candidate.Order.Contains("Unresolved", StringComparison.Ordinal) ||
                candidate.Order == "MaterialEventsAtSameCut" ? human :
                candidate.Independent?.State == "InversionWithoutScOrder" ? human :
                !candidate.Structural ? na : candidate.Order == "OppositeTakeObserved" ? failed : wait);
            Mark("UniqueSC", !candidate.Resolved ? na : candidate.Order == "StructuralChange" ? pass : na);
            Mark("UniqueIFVG", !candidate.Resolved ? na : candidate.Order == "IFVG" ? pass : na);
            Mark("ContinuationPresent", cuts.Length == 0 ? na :
                cuts.Any(c => c.Continuation != null) || path?.Events.Any(e => e.Support != null) == true ? pass : na);
            Mark("Pullback", cuts.Length == 0 ? na :
                cuts.Any(c => c.Scan?.Attempts.Count > 0) ? pass : decision.State == "WaitingForPullback" ? wait : failed);
            Mark("FirstRealignment", cuts.Length == 0 ? na : first != null ? pass :
                decision.State.StartsWith("Waiting", StringComparison.Ordinal) ? wait :
                decision.State.Contains("Unresolved", StringComparison.Ordinal) ? human : failed);
            Mark("InitialProtection", first == null ? na : first.ActiveStop != null ? pass : wait);
            Mark("Persistence", path == null ? na : path.GeometryAvailableAtUtc != null ? pass :
                path.Terminal is "MaterialEventsAtSameCut" or "ValidityUnresolved" ? human :
                path.Terminal is "Expired" or "SessionReserved" ? wait : failed);
            var geometry = run == null ? first?.Geometry :
                signal?.Choices.Single(c => c.Policy == arm.Policy).Selection.Geometry;
            Mark("Geometry", first == null ? na : geometry != null ? pass : failed);
        }
    }

    private static object V5Metrics(List<QualityDay> results, List<V5Count> stages, string digest)
    {
        var reference = JsonSerializer.Deserialize<JsonElement>(Read(Document(QualityName + "-metrics.json"), TargetMetrics));
        var summaries = results.GroupBy(r => (r.Window, r.Objective, r.Timing, r.Sc, r.Arm.Policy)).Select(g =>
        {
            var key = g.Key;
            var target = reference.GetProperty("summaries").EnumerateArray().Single(s =>
                s.GetProperty("window").GetString() == key.Window.ToString() &&
                s.GetProperty("objective").GetString() == key.Objective.ToString() &&
                s.GetProperty("timing").GetString() == key.Timing &&
                s.GetProperty("sc").GetString() == key.Sc.ToString() &&
                s.GetProperty("policy").GetString() == key.Policy.ToString());
            var summary = QualitySummary(g);
            MatchV5(target, summary, key.ToString());
            var rows = g.OrderBy(d => d.Day).ToArray();
            var dates = rows.Where(r => r.Arm.Slot.Outcome?.EntryUtc != null).ToArray();
            var withoutOctoberPair = IntegratedEconomics.Measure(rows.Where(r =>
                r.Day.Month != 10 || r.Day.Day is not (2 or 7)).Select(r => (r.Day, r.Arm.Slot.Outcome)));
            var top = dates.Where(x => x.Arm.Slot.Outcome!.GrossR > 0)
                .OrderByDescending(x => x.Arm.Slot.Outcome!.GrossR).Select(x => new { x.Day, x.Arm.Slot.Outcome!.GrossR });
            var paired = dates.Where(x => x.Arm.Pair?.DeltaR != null).ToArray();
            var gained = dates.Count(x => x.Arm.Slot.Outcome!.GrossR != null && x.Arm.Pair?.DeltaR == null);
            var control = results.Where(x => x.Window == key.Window && x.Objective == key.Objective &&
                x.Timing == key.Timing && x.Sc == key.Sc && x.Arm.Policy == QualityPolicy.A).ToDictionary(x => x.Day);
            var lost = dates.Count(x => x.Arm.Slot.Outcome!.GrossR == null && control[x.Day].Arm.Slot.Outcome?.GrossR != null);
            var pairs = dates.Select(x => new { x.Day, a = control[x.Day].Arm.Slot.Outcome?.GrossR,
                b = x.Arm.Slot.Outcome!.GrossR, delta = x.Arm.Pair?.DeltaR }).ToArray();
            Assert.All(pairs, x => Assert.Equal(x.b - x.a, x.delta));
            if (key.Objective == NasdaqV4Objective.B && key.Timing == "P1T1" && key.Sc == ScOriginPolicy.B1)
            {
                Assert.Equal(new[] { "07-22", "08-11", "08-12", "08-25", "08-31", "09-18", "10-02", "10-07", "10-21" },
                    dates.Select(x => x.Day.ToString("MM-dd", System.Globalization.CultureInfo.InvariantCulture)));
                if (key.Policy == QualityPolicy.B)
                {
                    Assert.Equal(8, paired.Length);
                    Assert.Equal(1, lost);
                    Assert.Equal(4.161058m, Math.Round(paired.Sum(x => x.Arm.Pair!.DeltaR!.Value), 6));
                }
            }
            return new { summary, top, withoutOctoberPair, gained, lost, pairs };
        }).ToArray();
        Assert.Equal(28, summaries.Length);
        var funnel = stages.GroupBy(x => x.Label).Select(g => new
        {
            label = g.Key, stages = g.GroupBy(x => (x.Unit, x.Stage)).Select(s =>
            {
                Assert.Equal(s.Key.Unit == "Session" ? 75 : 152, s.Count());
                return new { s.Key.Unit, s.Key.Stage, evaluated = s.Count(x => x.Status != "NotApplicable"),
                    statuses = s.GroupBy(x => x.Status).ToDictionary(x => x.Key, x => x.Count()) };
            })
        });
        return new { NasdaqIntegratedV5.Id, V5Manifest, digest, V4Result, TimingTrace, QualityTrace, TargetMetrics,
            configurations = Enum.GetValues<NasdaqV4Window>().SelectMany(w => NasdaqIntegratedV5.Matrix(w)),
            summaries, funnel };
    }
}
