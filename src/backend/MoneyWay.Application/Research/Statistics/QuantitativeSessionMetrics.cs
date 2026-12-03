namespace MoneyWay.Application.Research.Statistics;

public enum ResearchSessionState { Evaluated, Abstained, DataUnavailable, MarketClosed }
public enum ResearchOutcomeState { Rejected, Resolved, Incomplete, Ambiguous }

public sealed record ResearchSeriesIdentity(string DatasetDigest, string ConfigurationId, string ClockHypothesis,
    string ArmId, string LaneId, string EvidenceDigest);

public sealed record ResearchOutcome(string MarketEventId, ResearchOutcomeState State,
    DateTimeOffset? ExitUtc = null, decimal? GrossR = null, decimal? NetR = null, string? CostEvidenceId = null);

public sealed record ResearchSession(DateOnly Date, ResearchSessionState State, IReadOnlyList<ResearchOutcome> Outcomes);

public sealed record ResearchReturnMetrics(int ObservableSessions, int ResolvedOutcomes, decimal? TotalR,
    decimal? SessionExpectancyR, decimal? OutcomeExpectancyR, decimal? ProfitFactor, decimal? MaximumDrawdownR,
    decimal? WinRate);

public sealed record QuantitativeSessionReport(ResearchSeriesIdentity Identity, int ScheduledSessions,
    int MarketSessions, int DataUnavailable, int Abstained, int ObservableNoTrade, int Rejected, int Resolved,
    int Incomplete, int Ambiguous, int DuplicatedOutcomes, int ResolvedWithoutCostEvidence,
    decimal? CoverageRate, decimal? AbstentionRate, ResearchReturnMetrics Gross, ResearchReturnMetrics? Net)
{
    public bool IndependentDatasetQualified => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

public static class QuantitativeSessionMetrics
{
    internal sealed record Row(ResearchSession Session, decimal? Gross, decimal? Net, ResearchOutcome[] Resolved);
    internal sealed record Prepared(Row[] Rows, int DuplicateCount)
    {
        internal bool NetUnavailable => !Rows.Any(row => row.Resolved.Length != 0) ||
            Rows.Any(row => row.Resolved.Any(outcome => outcome.NetR is null));
    }

    public static QuantitativeSessionReport Evaluate(ResearchSeriesIdentity identity, IEnumerable<ResearchSession> sessions)
    {
        ValidateIdentity(identity);
        var prepared = Prepare(sessions);
        var rows = prepared.Rows;
        var outcomes = rows.SelectMany(row => row.Session.Outcomes).ToArray();
        var resolved = rows.SelectMany(row => row.Resolved).ToArray();
        var market = rows.Count(row => row.Session.State != ResearchSessionState.MarketClosed);
        var unavailable = rows.Count(row => row.Session.State == ResearchSessionState.DataUnavailable);
        var abstained = rows.Count(row => row.Session.State == ResearchSessionState.Abstained);
        var noTrade = rows.Count(row => row.Gross == 0m && row.Resolved.Length == 0);
        return new(identity, rows.Length, market, unavailable, abstained, noTrade, Count(ResearchOutcomeState.Rejected),
            resolved.Length, Count(ResearchOutcomeState.Incomplete), Count(ResearchOutcomeState.Ambiguous),
            prepared.DuplicateCount, resolved.Count(outcome => outcome.NetR is null), Divide(market - unavailable, market),
            Divide(abstained, market - unavailable), Metrics(rows, net: false),
            prepared.NetUnavailable ? null : Metrics(rows, net: true));

        int Count(ResearchOutcomeState state) => outcomes.Count(o => o.State == state);
    }

    internal static void ValidateIdentity(ResearchSeriesIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        if (new[] { identity.DatasetDigest, identity.ConfigurationId, identity.ClockHypothesis, identity.ArmId,
                identity.LaneId, identity.EvidenceDigest }.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Provide complete dataset, configuration, clock, arm, lane and evidence provenance.", nameof(identity));
    }

    internal static Prepared Prepare(IEnumerable<ResearchSession> sessions)
    {
        ArgumentNullException.ThrowIfNull(sessions);
        var dates = new HashSet<DateOnly>();
        var duplicates = 0;
        var rows = new List<Row>();
        foreach (var session in sessions.OrderBy(s => s.Date))
        {
            if (!dates.Add(session.Date) || !Enum.IsDefined(session.State) ||
                session.State != ResearchSessionState.Evaluated && session.Outcomes.Count != 0)
                throw new ArgumentException("Provide one ledger row per date and outcomes only for evaluated sessions.", nameof(sessions));

            var unique = new Dictionary<string, ResearchOutcome>(StringComparer.Ordinal);
            foreach (var outcome in session.Outcomes)
            {
                Validate(outcome, session.Date);
                if (unique.TryAdd(outcome.MarketEventId, outcome)) continue;
                if (unique[outcome.MarketEventId] != outcome)
                    throw new ArgumentException("Conflicting outcomes for the same market event in one lane.", nameof(sessions));
                duplicates++;
            }
            var selected = unique.Values.OrderBy(o => o.ExitUtc).ThenBy(o => o.MarketEventId, StringComparer.Ordinal).ToArray();
            var resolved = selected.Where(o => o.State == ResearchOutcomeState.Resolved).ToArray();
            var known = session.State is ResearchSessionState.Evaluated or ResearchSessionState.Abstained &&
                selected.All(o => o.State is ResearchOutcomeState.Resolved or ResearchOutcomeState.Rejected);
            rows.Add(new(session with { Outcomes = selected }, known ? resolved.Sum(o => o.GrossR!.Value) : null,
                known && resolved.All(o => o.NetR.HasValue) ? resolved.Sum(o => o.NetR!.Value) : null, resolved));
        }
        return new(rows.ToArray(), duplicates);
    }

    private static void Validate(ResearchOutcome outcome, DateOnly date)
    {
        var resolved = outcome.State == ResearchOutcomeState.Resolved;
        if (string.IsNullOrWhiteSpace(outcome.MarketEventId) || !Enum.IsDefined(outcome.State) ||
            (resolved ? !outcome.GrossR.HasValue || !outcome.ExitUtc.HasValue
                : outcome.GrossR.HasValue || outcome.NetR.HasValue || outcome.ExitUtc.HasValue) ||
            outcome.NetR.HasValue != !string.IsNullOrWhiteSpace(outcome.CostEvidenceId) ||
            outcome.ExitUtc is { } exit && (exit.Offset != TimeSpan.Zero ||
                DateOnly.FromDateTime(exit.ToOffset(TimeSpan.FromHours(-5)).DateTime) != date))
            throw new ArgumentException("Outcome, settlement chronology or cost provenance is invalid.", nameof(outcome));
    }

    internal static ResearchReturnMetrics Metrics(IEnumerable<Row> rows, bool net)
    {
        var observed = 0;
        decimal sessionR = 0, peak = 0, equity = 0, drawdown = 0, gains = 0, losses = 0;
        var trades = 0;
        var winners = 0;
        foreach (var row in rows)
        {
            var value = net ? row.Net : row.Gross;
            if (value is { } sessionRValue)
            {
                observed++;
                sessionR += sessionRValue;
            }
            // Simultaneous settlements are applied atomically to the realized equity curve.
            for (var i = 0; i < row.Resolved.Length; i++)
            {
                var outcome = row.Resolved[i];
                var r = (net ? outcome.NetR : outcome.GrossR)!.Value;
                equity += r;
                gains += Math.Max(0m, r);
                losses += Math.Max(0m, -r);
                trades++;
                if (r > 0) winners++;
                if (i == row.Resolved.Length - 1 || outcome.ExitUtc != row.Resolved[i + 1].ExitUtc)
                {
                    peak = Math.Max(peak, equity);
                    drawdown = Math.Max(drawdown, peak - equity);
                }
            }
        }
        return new(observed, trades, trades == 0 && observed == 0 ? null : equity, Divide(sessionR, observed),
            Divide(equity, trades), Divide(gains, losses), trades == 0 ? null : drawdown, Divide(winners, trades));
    }

    private static decimal? Divide(decimal amount, decimal count) => count == 0 ? null : amount / count;
}
