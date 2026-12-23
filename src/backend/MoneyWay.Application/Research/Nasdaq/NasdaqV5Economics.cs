using MoneyWay.Application.Research.Statistics;

namespace MoneyWay.Application.Research.Nasdaq;

internal sealed record V5EconomicRow(string Label, V4EconomicDay Source, string? Key,
    string? Trigger, QualityExcursion? Path, string? CostStatus)
{
    internal ResearchSession Session()
    {
        var day = Source;
        if (day.Opened != (Path != null) || Path is { } p &&
            (p.Through > day.Horizon || p.Through <= day.Slot.Outcome!.EntryUtc ||
             p.Minutes != (p.Through - day.Slot.Outcome.EntryUtc!.Value).TotalMinutes ||
             day.Slot.Outcome.ExitEvidenceCloseUtc is { } exit && exit != p.Through))
            throw new ArgumentException("Invalid observation or exposure horizon.");
        return day.Session();
    }
}

internal sealed record V5EconomicSeries(string Id, V5EconomicRow[] Rows, V4EconomicArm Summary,
    decimal?[] Returns, object Report);

internal sealed record V5PairedDay(DateOnly Date, bool LeftOpen, bool RightOpen, bool SameEntry,
    decimal? LeftR, decimal? RightR, double MinutesDifference)
{
    public decimal? Difference => LeftR - RightR;
}

internal static class NasdaqV5Economics
{
    internal static V5EconomicRow Observe(string id, V4EconomicDay basis, QualityArm arm)
    {
        var source = basis with { Slot = arm.Slot };
        var cost = arm.Slot.Outcome is { } trade
            ? NasdaqDemoExecutionCosts.Evaluate(trade, source.Horizon, null) : null;
        if (arm.EntryAuthorized || arm.CanonicalAdmissionPermitted || arm.Observation?.NetR != null ||
            cost?.Outcome.NetR != null || source.Opened && (arm.Key == null || !arm.Slot.Keys.Contains(arm.Key)))
            throw new ArgumentException("Unexpected cost, authority or opening.");
        return new(id, source, arm.Key, arm.Trigger, arm.Observation?.Path, cost?.Status);
    }

    internal static V5EconomicSeries Measure(ResearchSeriesIdentity identity, DateOnly[] dates,
        V5EconomicRow[] rows, ResearchBlockPlan[] plans)
    {
        var id = identity.ConfigurationId;
        if (rows.Length == 0 || rows.Any(r => r.Label != id) ||
            !dates.SequenceEqual(rows.Select(r => r.Source.Day)) || !dates.SequenceEqual(dates.Distinct().Order()) ||
            plans.Any(p => !dates.SequenceEqual(p.SessionDates)))
            throw new ArgumentException("Incomplete or mixed configuration calendar.");
        var sessions = rows.Select(r => r.Session()).ToArray();
        var returns = QuantitativeSessionMetrics.Prepare(sessions).Rows.Select(r => r.Gross).ToArray();
        // V4 supplies settlement validation, costs stress, denominators and descriptive statistics.
        // Its two-hypothesis planning and decision do not apply to this experiment.
        var summary = NasdaqV4Economics.Arm(identity, rows.Select(r => r.Source).ToArray(), []);
        var m = summary.Metrics;
        var open = rows.Where(r => r.Source.Opened).ToArray();
        var closed = open.Where(r => r.Source.Slot.Outcome!.GrossR.HasValue).ToArray();
        var top = summary.SortedClosedR.Where(x => x > 0).Reverse().Take(2).ToArray();
        var total = m.Gross.TotalR;
        var report = new
        {
            id, metrics = m, eligible = m.MarketSessions - m.DataUnavailable,
            excluded = m.ScheduledSessions - m.MarketSessions + m.DataUnavailable,
            summary.Candidates, summary.UniqueCrossings, summary.Positions, summary.Frequency,
            summary.Winners, summary.Losers, summary.Flat, summary.MedianR, summary.AverageGainR,
            summary.AverageLossR, summary.SortedClosedR, summary.LongestWins, summary.LongestLosses,
            summary.WithoutBestWinnerR, summary.Months, summary.Directions, summary.Sensitivity,
            years = Group(rows, r => FormattableString.Invariant($"{r.Source.Day:yyyy}")),
            triggers = Group(open, r => r.Trigger ?? "Unknown"),
            negativeMonths = summary.Months.Where(g => g.GrossR < 0).Select(g => g.Key),
            observedMinutes = open.Sum(r => r.Path!.Minutes),
            meanMaeR = open.Average(r => r.Path?.MaeR), meanMfeR = open.Average(r => r.Path?.MfeR),
            bestShare = total > 0 && top.Length > 0 ? top[0] / total : null,
            twoBestShare = total > 0 && top.Length == 2 ? top.Sum() / total : null,
            leaveOneOut = closed.Select(r => new { r.Source.Day, remainingR = closed.Length > 1
                ? total - r.Source.Slot.Outcome!.GrossR : null }),
            uncertainty = plans.Select(p => Bounds(returns, p)).ToArray(),
            ledger = rows.Select((r, i) => new
            {
                r.Source.Day, r.Source.Packet, r.Source.Horizon, r.Source.Candidates, r.Source.Unavailable,
                r.Source.Slot.Reason, sessionR = returns[i],
                position = !r.Source.Opened ? null : new
                {
                    r.Source.PositionId, r.Source.PriceRisk, r.Key, r.Trigger, r.Source.Slot.Outcome,
                    r.CostStatus, r.Path!.Through, r.Path.Minutes, r.Path.MaeR, r.Path.MfeR
                }
            })
        };
        return new(id, rows, summary, returns, report);
    }

    private static V4Group[] Group(V5EconomicRow[] rows, Func<V5EconomicRow, string> key) =>
        rows.GroupBy(key).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var sample = g.Select(r => r.Source.Slot.Outcome?.GrossR).OfType<decimal>().ToArray();
            return new V4Group(g.Key, g.Count(r => r.Source.Opened), sample.Length, sample.Length == 0 ? null : sample.Sum());
        }).ToArray();

    internal static V5PairedDay[] Match(V5EconomicSeries left, V5EconomicSeries right)
    {
        if (left.Id == right.Id || left.Rows.Length != right.Rows.Length ||
            left.Summary.Metrics.Identity.DatasetDigest != right.Summary.Metrics.Identity.DatasetDigest ||
            left.Summary.Metrics.Identity.ClockHypothesis != right.Summary.Metrics.Identity.ClockHypothesis ||
            left.Summary.Metrics.Identity.EvidenceDigest != right.Summary.Metrics.Identity.EvidenceDigest)
            throw new ArgumentException("Unpaired series.");
        return left.Rows.Zip(right.Rows).Select((pair, i) =>
        {
            var (a, b) = pair;
            var (x, y) = (a.Source, b.Source);
            if (x.Day != y.Day || x.Packet != y.Packet || x.Horizon != y.Horizon)
                throw new ArgumentException("Unpaired source, date or horizon.");
            var (l, r) = (x.Slot.Outcome, y.Slot.Outcome);
            var same = x.Opened && y.Opened && a.Key == b.Key && l!.RealignmentId == r!.RealignmentId &&
                l.Direction == r.Direction && l.EntryUtc == r.EntryUtc && l.EntryPrice == r.EntryPrice &&
                l.StopPivotId == r.StopPivotId && l.Stop == r.Stop && x.PriceRisk == y.PriceRisk;
            if (x.Opened && x.PositionId == y.PositionId &&
                (l!.Status, l.GrossR, l.ExitEvidenceCloseUtc) != (r!.Status, r.GrossR, r.ExitEvidenceCloseUtc))
                throw new ArgumentException("Contradictory settlement.");
            return new V5PairedDay(x.Day, x.Opened, y.Opened, same, left.Returns[i], right.Returns[i],
                (a.Path?.Minutes ?? 0) - (b.Path?.Minutes ?? 0));
        }).ToArray();
    }

    internal static object Pair(V5EconomicSeries left, V5EconomicSeries right, ResearchBlockPlan[] plans)
    {
        var pairs = Match(left, right);
        var common = pairs.Where(d => d.Difference.HasValue).ToArray();
        var both = common.Where(d => d.LeftOpen && d.RightOpen).ToArray();
        var strict = both.Where(d => d.SameEntry).ToArray();
        var delta = pairs.Select(d => d.Difference).ToArray();
        return new
        {
            left = left.Id, right = right.Id, observable = common.Length, missing = pairs.Length - common.Length,
            leftOnly = common.Count(d => d.LeftOpen && !d.RightOpen),
            rightOnly = common.Count(d => !d.LeftOpen && d.RightOpen),
            bothResolved = both.Length, sameEntryResolved = strict.Length,
            sameEntryDifferenceR = strict.Length > 0 ? strict.Sum(d => d.Difference) : null,
            frequencyDifference = left.Summary.Frequency - right.Summary.Frequency,
            resolvedDifference = left.Summary.Metrics.Resolved - right.Summary.Metrics.Resolved,
            observedMinutesDifference = pairs.Sum(d => d.MinutesDifference),
            exclusiveDifferenceR = common.Where(d => d.LeftOpen != d.RightOpen).Sum(d => d.Difference),
            sharedGainDifferenceR = both.Sum(d => Math.Max(0, d.LeftR!.Value) - Math.Max(0, d.RightR!.Value)),
            sharedLossDifferenceR = both.Sum(d => Math.Min(0, d.LeftR!.Value) - Math.Min(0, d.RightR!.Value)),
            totalDifferenceR = common.Length == 0 ? null : delta.Sum(), meanDifferenceR = delta.Average(),
            withoutBestDateR = common.Length > 1 ? delta.Sum() - delta.Max() : null,
            uncertainty = plans.Select(p => Bounds(delta, p)).ToArray(), pairs
        };
    }

    // Same non-circular starts and basic intervals as QuantitativeBlockBootstrap.
    // Work directly on nullable contrasts to avoid manufacturing synthetic trades.
    internal static ResearchBootstrapMetric Bounds(decimal?[] values, ResearchBlockPlan plan)
    {
        if (values.Length != plan.SessionCount) throw new ArgumentException("Calendar length mismatch.");
        var settings = plan.Settings;
        var sum = new decimal[values.Length + 1];
        var count = new int[sum.Length];
        for (var i = 0; i < values.Length; i++)
        {
            sum[i + 1] = sum[i] + (values[i] ?? 0);
            count[i + 1] = count[i] + (values[i].HasValue ? 1 : 0);
        }
        var means = new List<decimal>(settings.Replicates);
        for (var rep = 0; rep < settings.Replicates; rep++)
        {
            decimal total = 0;
            var n = 0;
            for (var draw = 0; draw < plan.DrawsPerReplicate; draw++)
            {
                var first = plan.Start(rep, draw);
                var end = first + Math.Min(settings.BlockLength, values.Length - draw * settings.BlockLength);
                total += sum[end] - sum[first];
                n += count[end] - count[first];
            }
            if (n > 0) means.Add(total / n);
        }
        means.Sort();
        var point = values.Average();
        var undefined = settings.Replicates - means.Count;
        var flat = means.Count > 0 && means[0] == means[^1];
        if (point is not { } estimate || flat || means.Count == 0)
            return new(point, null, null, means.Count, undefined, flat, null);
        decimal Quantile(decimal p) => means[(int)decimal.Ceiling(p * means.Count) - 1];
        ResearchInterval Basic(decimal tail) => new(2 * estimate - Quantile(1 - tail), 2 * estimate - Quantile(tail));
        return new(point, Basic(settings.Alpha / 2), Basic(settings.Alpha), means.Count, undefined, false,
            undefined == 0 ? (1m + means.Count(m => m - estimate >= estimate - settings.NullSessionR)) / (means.Count + 1m) : null);
    }
}
