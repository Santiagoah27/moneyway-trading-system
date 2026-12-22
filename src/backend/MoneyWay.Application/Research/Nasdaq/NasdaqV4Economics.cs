using MoneyWay.Application.Research.Statistics;
using static MoneyWay.Application.Research.Nasdaq.NasdaqResearchTradeStatus;

namespace MoneyWay.Application.Research.Nasdaq;

internal sealed record V4EconomicDay(DateOnly Day, string Packet, DateTimeOffset Horizon,
    NasdaqV4Window Window, NasdaqV4Objective Objective, int Candidates, int UniqueCrossings,
    string? Unavailable, ContinuationSlot Slot, bool ScInvalidationUndefined, IntegratedH4Decision[] H4)
{
    public bool Opened => Slot.Outcome?.EntryUtc != null;
    public decimal? PriceRisk => Opened ? Math.Abs(Slot.Outcome!.EntryPrice!.Value - Slot.Outcome.Stop!.Value) : null;
    public string? PositionId => Slot.Outcome is { EntryUtc: { } at } o
        ? FormattableString.Invariant($"{Day:yyyy-MM-dd}/{o.Direction}/{o.RealignmentId}/{at:O}/{o.EntryPrice:G29}/{o.Stop:G29}/{o.Target:G29}")
        : null;

    internal ResearchSession Session()
    {
        if (Unavailable != null)
        {
            if (Slot.Outcome != null || Slot.Reserved != null) throw new ArgumentException("Unavailable row has a setup.");
            return new(Day, ResearchSessionState.DataUnavailable, []);
        }
        if (Slot.Outcome is not { } o)
            return Slot.Reserved == null ? new(Day, ResearchSessionState.Abstained, []) :
                new(Day, ResearchSessionState.Evaluated, [new(Slot.Reason, ResearchOutcomeState.Rejected)]);

        var end = new DateTimeOffset(Day.ToDateTime(NasdaqIntegratedV4.Closing(Window)), TimeSpan.FromHours(-5)).ToUniversalTime();
        if (Slot.Reserved == null || Slot.Reserved >= end || o.EntryUtc >= end ||
            o.AvailableAtUtc > Horizon || o.EntryEvidenceCloseUtc > Horizon || o.ExitEvidenceCloseUtc > Horizon ||
            Opened && (o.EntryUtc != Slot.Reserved.Value.AddMinutes(1) || o.EntryEvidenceCloseUtc != o.EntryUtc!.Value.AddMinutes(1) ||
                o.EntryPrice == null || o.Stop == null || o.Target == null || PriceRisk == 0 || o.ExitEvidenceCloseUtc <= o.EntryUtc))
            throw new ArgumentException("Unbound position or evidence beyond the causal horizon.");
        if (!Opened && o.Status is Unresolved or Incomplete)
            return new(Day, ResearchSessionState.DataUnavailable, []);
        var state = o.Status switch
        {
            Rejected when !Opened => ResearchOutcomeState.Rejected,
            Incomplete when Opened => ResearchOutcomeState.Incomplete,
            Unresolved when Opened => ResearchOutcomeState.Ambiguous,
            TakeProfit or StopLoss when Opened => ResearchOutcomeState.Resolved,
            _ => throw new ArgumentException("Incompatible outcome and position.")
        };
        // Assign a settlement at the exclusive midnight boundary to its closing session.
        // The slot retains the unmodified evidence timestamp.
        var exit = state == ResearchOutcomeState.Resolved ? o.ExitEvidenceCloseUtc : null;
        if (exit == new DateTimeOffset(Day.AddDays(1).ToDateTime(new(5, 0)), TimeSpan.Zero)) exit = exit.Value.AddTicks(-1);
        return new(Day, ResearchSessionState.Evaluated, [new(PositionId ?? o.RealignmentId, state, exit, o.GrossR)]);
    }
}

internal sealed record V4Group(string Key, int Positions, int Resolved, decimal? GrossR);
internal sealed record V4Stress(decimal HypotheticalCostPerCloseR, decimal? AdjustedSumR, decimal? AdjustedMeanR);
internal sealed record V4PairedDifference(string Left, string Right, int ObservablePairs, int SamePosition,
    int DifferentPositions, int LeftOnly, int RightOnly, decimal? MeanSessionDifferenceR);
internal sealed record V4EconomicArm(QuantitativeSessionReport Metrics, V4EconomicDay[] Ledger, int Candidates,
    int UniqueCrossings, int Positions, int UndefinedScPositions, decimal? Frequency, int Winners, int Losers,
    int Flat, decimal? MedianR, decimal? AverageGainR, decimal? AverageLossR, decimal[] SortedClosedR,
    int LongestWins, int LongestLosses, decimal? WithoutBestWinnerR, V4Group[] Months, V4Group[] Directions,
    V4Stress[] Sensitivity, ResearchPowerReport[] Planning, ResearchBootstrapReport[] Uncertainty,
    string GrossDiagnostic);
internal sealed record V4EconomicReport(string EngineCommit, string ConfigurationSha256,
    V4EconomicArm[] Arms, V4PairedDifference[] Pairs)
{
    public string Population => "Development";
    public string Verdict => "Inconclusive";
    public string[] Limitations => ["ExposedDevelopment", "ScInvalidationUndefined", "ContextualH4Unapproved",
        "UnauthenticatedAvailability", "MissingExecutionCosts", "IndependentCustodyUnverified"];
    public bool IndependentEvaluationAuthorized => false;
    public bool IndependentEvaluationExecuted => false;
    public bool EconomicEvidenceSufficient => false;
    public bool? CounterfactualEdgeObserved => null;
    public bool NetProfitabilitySupported => false;
    public bool StrategicEligibilityEstablished => false;
    public bool OperationalPromotionAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool BrokerExecutionEnabled => false;
}

internal static class NasdaqV4Economics
{
    internal static V4EconomicDay Observe(NasdaqV4Report report, NasdaqV4Run run)
    {
        var reserved = run.Slot.Keys.Select(key => report.Candidates.Single(c => c.Key == key)).ToArray();
        if (!report.AcquisitionClosed || report.OperationalSignal || report.CanonicalAdmissionPermitted ||
            report.Trace.Steps.Any(s => s.AsOfUtc > report.AsOfUtc || s.AsOfUtc >= report.ExclusiveEndUtc) ||
            report.Candidates.Select(c => c.Key).Distinct().Count() != report.Candidates.Length ||
            run.Slot.Outcome?.EntryUtc != null && reserved.Length == 0)
            throw new ArgumentException("Incompatible V4 session.");
        return new(report.Day, report.PacketSha256, report.AsOfUtc, report.Window, run.Objective, report.Candidates.Length,
            report.Candidates.DistinctBy(c => (c.Gate.Side, c.Gate.Cross.AsOfUtc)).Count(), null, run.Slot,
            reserved.Any(c => c.Order == "StructuralChange"), reserved.Select(c => c.Gate.Decision).ToArray());
    }

    internal static V4EconomicReport Measure(string commit, string config, DateOnly[] calendar, IEnumerable<V4EconomicDay> rows)
    {
        var groups = rows.GroupBy(r => (r.Window, r.Objective)).OrderByDescending(g => g.Key.Window)
            .ThenBy(g => g.Key.Objective).ToArray();
        if (groups.Length != 4 || groups.Any(g => !Enum.IsDefined(g.Key.Window) || !Enum.IsDefined(g.Key.Objective)) ||
            calendar.Length == 0 || !calendar.SequenceEqual(calendar.Distinct().Order()))
            throw new ArgumentException("Require four arms and a unique ordered calendar.");
        var plans = new[] { 5, 10 }.Where(size => size <= calendar.Length)
            .Select(size => ResearchBlockPlan.Generate(new(size, 49999, 20261203, 0.025m, 0), calendar)).ToArray();
        var arms = groups.Select(group =>
        {
            var ledger = group.OrderBy(r => r.Day).ToArray();
            if (!ledger.Select(r => r.Day).SequenceEqual(calendar)) throw new ArgumentException("Calendar mismatch.");
            return Arm(new(config, NasdaqIntegratedV4.Id, "NominalPlusThree", group.Key.Window.ToString(),
                group.Key.Objective.ToString(), commit), ledger, plans);
        }).ToArray();
        return new(commit, config, arms, arms.SelectMany((a, i) => arms.Skip(i + 1).Select(b => Pair(a, b))).ToArray());
    }

    internal static V4EconomicArm Arm(ResearchSeriesIdentity id, V4EconomicDay[] rows, ResearchBlockPlan[] plans)
    {
        if (rows.Any(r => r.Window.ToString() != id.ArmId || r.Objective.ToString() != id.LaneId) ||
            !rows.Select(r => r.Day).SequenceEqual(rows.Select(r => r.Day).Order()))
            throw new ArgumentException("Mixed or unordered ledger.");
        var sessions = rows.Select(r => r.Session()).ToArray();
        var metrics = QuantitativeSessionMetrics.Evaluate(id, sessions);
        var positions = rows.Where(r => r.Opened).ToArray();
        var sample = positions.Select(r => r.Slot.Outcome!.GrossR).OfType<decimal>().Order().ToArray();
        var n = sample.Length;
        var gains = sample.Where(x => x > 0).ToArray();
        var losses = sample.Where(x => x < 0).ToArray();
        var covered = metrics.MarketSessions - metrics.DataUnavailable;
        var planning = new[] { 0.20, 0.475 }.Select(sd => QuantitativeInference.Power(id, sessions,
            new(0.02, sd, 1.25, 0.95, 0.05, 2, 0.80), new(60, 30, 5, 0.95m, 0.90m), net: false)).ToArray();
        var uncertainty = plans.Select(p => QuantitativeBlockBootstrap.Evaluate(id, sessions, p)).ToArray();
        decimal? withoutBest = gains.Length > 0 && n > 1 ? sample.Sum() - gains[^1] : null;
        var bounds = uncertainty.Select(u => u.Gross.SessionExpectancy).ToArray();
        var sufficient = planning[0].Insufficiencies.Count == 0 && covered == rows.Length && n == positions.Length &&
            bounds.Length == 2 && bounds.All(b => b.OneSidedBounds != null && b.UndefinedReplicates == 0);
        var diagnostic = !sufficient ? "Inconclusive" :
            bounds.All(b => b.OneSidedBounds!.Lower > 0) && withoutBest > 0 ? "PositiveGrossBounds" :
            bounds.All(b => b.OneSidedBounds!.Upper <= 0) ? "NonPositiveGrossBounds" : "Inconclusive";
        return new(metrics, rows, rows.Sum(r => r.Candidates), rows.Sum(r => r.UniqueCrossings), positions.Length,
            positions.Count(r => r.ScInvalidationUndefined), covered == 0 ? null : (decimal)positions.Length / covered,
            gains.Length, losses.Length, n - gains.Length - losses.Length,
            n == 0 ? null : (sample[(n - 1) / 2] + sample[n / 2]) / 2,
            gains.Length == 0 ? null : gains.Average(), losses.Length == 0 ? null : losses.Average(), sample,
            Streak(1), Streak(-1), withoutBest, Group(rows, r => FormattableString.Invariant($"{r.Day:yyyy-MM}")),
            Group(positions, r => r.Slot.Outcome!.Direction == M5FvgDirection.Bullish ? "BUY" : "SELL"),
            new[] { 0.05m, 0.10m }.Select(cost => new V4Stress(cost, n == 0 ? null : sample.Sum() - cost * n,
                n == 0 ? null : sample.Average() - cost)).ToArray(), planning, uncertainty, diagnostic);

        int Streak(int sign)
        {
            int longest = 0, current = 0;
            foreach (var row in QuantitativeSessionMetrics.Prepare(sessions).Rows)
            {
                if (row.Gross == null) current = 0;
                else if (row.Resolved.Length != 0) current = Math.Sign(row.Gross.Value) == sign ? current + 1 : 0;
                longest = Math.Max(longest, current);
            }
            return longest;
        }

        static V4Group[] Group(V4EconomicDay[] dates, Func<V4EconomicDay, string> key) =>
            dates.GroupBy(key).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
            {
                var settled = g.Select(d => d.Slot.Outcome?.GrossR).OfType<decimal>().ToArray();
                return new V4Group(g.Key, g.Count(d => d.Opened), settled.Length, settled.Length == 0 ? null : settled.Sum());
            }).ToArray();
    }

    internal static V4PairedDifference Pair(V4EconomicArm left, V4EconomicArm right)
    {
        static string Label(V4EconomicArm arm) => arm.Metrics.Identity.ArmId + "/" + arm.Metrics.Identity.LaneId;
        if (left.Ledger.Length != right.Ledger.Length ||
            (left.Metrics.Identity with { ArmId = "", LaneId = "" }) != (right.Metrics.Identity with { ArmId = "", LaneId = "" }))
            throw new ArgumentException("Incompatible populations.");
        var differences = new List<decimal>();
        int shared = 0, changed = 0, onlyLeft = 0, onlyRight = 0;
        foreach (var (a, b) in left.Ledger.Zip(right.Ledger))
        {
            if (a.Day != b.Day || a.Packet != b.Packet || a.Horizon != b.Horizon)
                throw new ArgumentException("Unpaired source or horizon.");
            if (a.PositionId != null && a.PositionId == b.PositionId &&
                (a.Slot.Outcome!.GrossR, a.Slot.Outcome.Status, a.Slot.Outcome.ExitEvidenceCloseUtc) !=
                (b.Slot.Outcome!.GrossR, b.Slot.Outcome.Status, b.Slot.Outcome.ExitEvidenceCloseUtc))
                throw new ArgumentException("Contradictory settlement for one position.");
            if (Return(a) is not { } x || Return(b) is not { } y) continue;
            differences.Add(x - y);
            if (a.Opened && b.Opened)
            {
                if (a.PositionId == b.PositionId) shared++;
                else changed++;
            }
            else if (a.Opened) onlyLeft++;
            else if (b.Opened) onlyRight++;
        }
        return new(Label(left), Label(right), differences.Count, shared, changed, onlyLeft, onlyRight,
            differences.Count == 0 ? null : differences.Average());

        static decimal? Return(V4EconomicDay d) =>
            QuantitativeSessionMetrics.Prepare([d.Session()]).Rows.Single().Gross;
    }
}
