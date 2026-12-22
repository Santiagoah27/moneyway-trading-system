namespace MoneyWay.Application.Research.Nasdaq;

public enum IntegratedH4Decision
{
    Passed, OppositeAlternative, Contrary, Indeterminate, Conflict, MissingCoverage, NoVisibleProbe
}

public sealed record IntegratedH4Cut(DateTimeOffset AsOfUtc, DateTimeOffset CloseUtc, DateTimeOffset? AvailableByUtc,
    H4Compatibility E, H4Compatibility F, int[] OppositeAlternatives, int[] LiveLinks, string? Blocker);

public sealed record IntegratedH4Gate(string Key, H4ResearchDirection Side, IntegratedH4Cut Cross,
    IntegratedH4Decision Decision)
{
    public bool Passed => Decision == IntegratedH4Decision.Passed;
    public DateTimeOffset? FirstDivergenceUtc => Passed ? null : Cross.AsOfUtc;
}

public sealed record IntegratedComparisonResult(DateOnly Day, IntegratedH4Cut Preparation, IntegratedH4Gate[] Gates,
    IntegratedExperimentResult Diagnostic, IntegratedExperimentResult Filtered)
{
    public bool EntryAuthorized => false;
    public bool OperationalSignal => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool GrantsStrategicProgression => false;
}

public sealed record IntegratedEconomics(int Sessions, int Trades, int Resolved, int Incomplete,
    int Wins, int Losses, int BreakEven, decimal? Frequency, decimal? WinRate,
    decimal? GrossR, decimal? MeanR, decimal? MedianR, decimal? MeanWin, decimal? MeanLoss,
    decimal? ProfitFactor, decimal? MaxDrawdownR, decimal? GrossPerSession)
{
    public decimal? NetR => null;

    // One reservation per date. Unknown closes never contribute a synthetic zero.
    public static IntegratedEconomics Measure(IEnumerable<(DateOnly Day, NasdaqResearchSimulationOutcome? Outcome)> sessions)
    {
        var days = sessions.OrderBy(s => s.Day).ToArray();
        if (days.DistinctBy(s => s.Day).Count() != days.Length)
            throw new ArgumentException("Separate configurations and report each session once.");
        var trades = days.Select(d => d.Outcome).OfType<NasdaqResearchSimulationOutcome>()
            .Where(o => o.EntryUtc != null).ToArray();
        var closes = trades.Where(o => o.ExitEvidenceCloseUtc != null && o.GrossR != null &&
                o.Status is NasdaqResearchTradeStatus.TakeProfit or NasdaqResearchTradeStatus.StopLoss)
            .OrderBy(o => o.ExitEvidenceCloseUtc).Select(o => o.GrossR!.Value).ToArray();
        var n = closes.Length;
        var sorted = closes.Order().ToArray();
        var wins = closes.Where(r => r > 0).ToArray();
        var losses = closes.Where(r => r < 0).ToArray();
        decimal equity = 0, peak = 0, drawdown = 0;
        foreach (var r in closes)
        {
            equity += r;
            peak = Math.Max(peak, equity);
            drawdown = Math.Max(drawdown, peak - equity);
        }
        return new(days.Length, trades.Length, n, trades.Length - n, wins.Length, losses.Length,
            n - wins.Length - losses.Length, days.Length == 0 ? null : (decimal)trades.Length / days.Length,
            n == 0 ? null : (decimal)wins.Length / n, n == 0 ? null : equity,
            n == 0 ? null : equity / n, n == 0 ? null : (sorted[(n - 1) / 2] + sorted[n / 2]) / 2,
            wins.Length == 0 ? null : wins.Average(), losses.Length == 0 ? null : losses.Average(),
            losses.Length == 0 ? null : wins.Sum() / -losses.Sum(), n == 0 ? null : drawdown,
            n == 0 ? null : equity / days.Length);
    }
}

public static class NasdaqIntegratedComparisonV3
{
    public const string Id = "EXP-NQ-INTEGRATED-V3-CAUSAL-COMPARISON-V1";

    internal static int[] Alternatives(H4ResearchDirection[] sides, IEnumerable<H4TurnEvidence> turns) =>
        sides.Length != 1 ? [] : turns.Where(t => t.Direction != sides[0] &&
            t.Membership is H4Membership.Multiple or H4Membership.Insufficient &&
            t.Routes.Any(r => r.BodyLoss is null)).Select(t => t.Link).ToArray();

    public static IntegratedH4Cut Observe(string dataset, DateOnly day, DateTimeOffset at,
        NasdaqH4DirectionReport episode, NasdaqH4DirectionProbe? probe)
    {
        if (episode.AsOfUtc != at || episode.Clock != H4ClockBasis.DevelopmentNominalPlusThree ||
            episode.History == H4DiagnosticHistory.LatestClosedPreparation ||
            (episode.Blocker == null && episode.History != H4DiagnosticHistory.ContinuousEpisode))
            throw new ArgumentException("Expected the Development episode at this exact cut.");
        var report = NasdaqH4CausalStructuralTurnMembership.Evaluate(dataset, day, episode, at, probe);
        return new(at, episode.ExpectedCloseUtc, episode.AvailableByUtc, report.ProbeE, report.ProbeF,
            Alternatives(report.F, report.Turns), report.Turns.Where(t => t.Live).Select(t => t.Link).ToArray(),
            episode.Blocker);
    }

    internal static IntegratedH4Decision Decide(IntegratedH4Cut cut) => cut switch
    {
        { Blocker: not null } or { F: H4Compatibility.InsufficientCoverage } => IntegratedH4Decision.MissingCoverage,
        { F: H4Compatibility.ConflictingEvidence } => IntegratedH4Decision.Conflict,
        { F: H4Compatibility.DirectionIndeterminate } => IntegratedH4Decision.Indeterminate,
        { F: H4Compatibility.InsufficientSpecification } => IntegratedH4Decision.NoVisibleProbe,
        { OppositeAlternatives.Length: > 0 } => IntegratedH4Decision.OppositeAlternative,
        { F: H4Compatibility.DirectionSupported } => IntegratedH4Decision.Passed,
        { F: H4Compatibility.DirectionContradicted } => IntegratedH4Decision.Contrary,
        _ => throw new ArgumentException("Unknown H4 state.")
    };

    public static string Pair(NasdaqResearchSimulationOutcome? control, NasdaqResearchSimulationOutcome? filtered)
    {
        if (control?.EntryUtc == null) return filtered?.EntryUtc == null ? "NoPosition" : "New";
        if (filtered?.EntryUtc == null) return "Discarded";
        return control.RealignmentId == filtered.RealignmentId && control.EntryUtc == filtered.EntryUtc &&
            control.EntryPrice == filtered.EntryPrice && control.Stop == filtered.Stop && control.Target == filtered.Target
            ? "Retained" : "Changed";
    }

    // Freeze at the first visible crossing, before looking at any downstream result.
    internal static IntegratedH4Gate[] Freeze(string dataset, NasdaqIntegratedTrace trace, string packet)
    {
        var gates = new Dictionary<string, IntegratedH4Gate>(StringComparer.Ordinal);
        foreach (var step in trace.Steps)
        foreach (var row in step.References)
        {
            if (row.CandidateId is not { } key || gates.ContainsKey(key)) continue;
            if (row.Crossing is not { } cross || cross.AvailableAtUtc != step.AsOfUtc ||
                cross.Candle.CloseTimeUtc > step.AsOfUtc || row.Direction is not { } side ||
                step.Episode.Provenance != packet)
                throw new ArgumentException("Unbound crossing or late evidence.");
            var cut = Observe(dataset, trace.Day, step.AsOfUtc, step.Episode, new(side, cross.AvailableAtUtc, key));
            gates.Add(key, new(key, side, cut, Decide(cut)));
        }
        return gates.Values.ToArray();
    }

    // V2 paths have no cross-candidate decision dependency until the session reservation.
    // C inherits market events and terminal decisions, never another arm's reservation.
    internal static IntegratedExperimentResult Select(IntegratedExperimentResult diagnostic,
        IntegratedH4Gate[] gates, NasdaqObservedCandle[] observations, DateTimeOffset horizon)
    {
        var index = gates.ToDictionary(g => g.Key, StringComparer.Ordinal);
        if (diagnostic.Lanes.Length != index.Count ||
            !diagnostic.Lanes.Select(l => l.Key).ToHashSet(StringComparer.Ordinal).SetEquals(index.Keys))
            throw new ArgumentException("Unpaired candidate identities.");
        var survivors = diagnostic.Lanes.Where(l => index[l.Key].Passed).ToArray();
        var entries = survivors.Select(l => l.Entry).OfType<NasdaqIntegratedEntryReport>().ToArray();
        var simulation = entries.Length == 0 ? null : NasdaqIntegratedTradeOutcome.Evaluate(entries, observations, horizon);
        return new(diagnostic.Arm, survivors, simulation);
    }

    public static IntegratedComparisonResult Run(string dataset, NasdaqIntegratedArm configuration,
        NasdaqIntegratedTrace trace, IReadOnlyList<NasdaqIntegratedPrefix> prefixes,
        NasdaqObservedCandle[] observations, DateTimeOffset horizon, string packet)
    {
        if (configuration is not (NasdaqIntegratedArm.B or NasdaqIntegratedArm.C) ||
            prefixes.Count != 210 || prefixes.Any(p => p.Provenance != packet) ||
            !trace.Steps.Select(s => (s.Sequence, s.AsOfUtc, s.Episode)).SequenceEqual(
                prefixes.Where((_, i) => i != 30).Select(p => (p.Sequence, p.AsOfUtc, p.Episode))))
            throw new ArgumentException("Expected a bound V2 configuration and canonical Development trace.");
        var prep = prefixes[0];
        var preparation = Observe(dataset, trace.Day, prep.AsOfUtc, prep.Episode, null);
        var gates = Freeze(dataset, trace, packet);
        var diagnostic = NasdaqIntegratedExperimentV2.Run(configuration, trace, prefixes, observations, horizon, packet);
        return new(trace.Day, preparation, gates, diagnostic, Select(diagnostic, gates, observations, horizon));
    }
}
