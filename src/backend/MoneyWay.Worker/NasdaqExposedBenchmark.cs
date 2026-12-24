using System.Text;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Worker;

internal sealed record BenchmarkCut(DateOnly Day, NasdaqV4Window Window, DateTimeOffset Horizon,
    string? Missing, int MinutesAfterPreparation)
{
    internal string Line => FormattableString.Invariant($"{Day:yyyy-MM-dd}|{Missing ?? "Covered"}|{MinutesAfterPreparation}\n");
}

internal static class NasdaqExposedBenchmark
{
    internal const string Classification = "ExposedHistoricalRetrospectiveBenchmark";
    internal static readonly NasdaqV4Window[] Windows = [NasdaqV4Window.AuditedWindow, NasdaqV4Window.Research];

    internal static string[] Labels(NasdaqV4Window window) =>
        [$"{NasdaqIntegratedV4.Id}/{window}/Contextual/TriggerAnchored/Optional/SL-A/TP-B/Session-B",
         .. NasdaqIntegratedV5.Matrix(window).Where(c => c.PrincipalPair).OrderBy(c => c.Target).Select(c => c.Id)];

    // Only strictly closed nominal prefixes. Each day is re-created without a previous position.
    internal static BenchmarkCut Inspect(NasdaqV4Market market, DateTimeOffset firstAuthorizedUtc,
        NasdaqV4Window window)
    {
        var prep = NasdaqRetrospectiveScope.Preparation(market.Day);
        var end = prep.AddMinutes(window == NasdaqV4Window.AuditedWindow ? 180 : 210);
        var through = end.AddMinutes(-1);
        var start = prep.AddHours(-6);
        static bool Complete(CandleSeries source, DateTimeOffset from, DateTimeOffset to)
        {
            var clipped = new CandleSeries(source.ProviderId, source.Symbol, source.Timeframe,
                source.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= to));
            return NasdaqControlledRetrospectiveReplay.Complete(clipped, from, to);
        }
        var reason = prep.AddHours(-40) < firstAuthorizedUtc ? "H4Scope" :
            !Complete(market.H1, prep.AddHours(-15), prep) ? "MissingH1" :
            !Complete(market.M5, start, through) ? "MissingM5" :
            !Complete(market.M1, start, through) ? "MissingM1" : null;
        if (reason != null) return new(market.Day, window, end, reason, 0);
        var cursor = start;
        foreach (var bar in market.M1.Candles.Where(c => c.OpenTimeUtc >= start && c.CloseTimeUtc <= prep.AddHours(16)))
        {
            if (bar.OpenTimeUtc != cursor || bar.CloseTimeUtc != cursor.AddMinutes(1)) break;
            cursor = bar.CloseTimeUtc;
        }
        return new(market.Day, window, cursor < end ? end : cursor, null, (int)(cursor - prep).TotalMinutes);
    }

    internal static string CalendarHash(IEnumerable<BenchmarkCut> cuts) =>
        NasdaqEvidenceSources.Hash(Encoding.ASCII.GetBytes(string.Concat(cuts.Select(c => c.Line))));

    internal static V5EconomicRow[] Unavailable(DateOnly day, string packet, NasdaqV4Window window,
        DateTimeOffset horizon, string reason) => Labels(window).Select(label =>
            new V5EconomicRow(label, new(day, packet, horizon, window, NasdaqV4Objective.B, 0, 0, reason,
                new(null, [], reason, null), false, []), null, null, null, null)).ToArray();

    internal static V5EconomicRow[] Replay(NasdaqV4Market input, DateTimeOffset firstAuthorizedUtc, NasdaqV4Window window,
        List<TargetDivergence> divergences)
    {
        var cut = Inspect(input, firstAuthorizedUtc, window);
        if (cut.Missing is { } missing)
            return Unavailable(cut.Day, input.PacketSha256, window, cut.Horizon, missing);
        var one = input.M1;
        var last = NasdaqRetrospectiveScope.Preparation(cut.Day).AddMinutes(cut.MinutesAfterPreparation);
        var market = input with { M1 = new(one.ProviderId, one.Symbol, one.Timeframe,
            one.Candles.Where(c => c.CloseTimeUtc <= last)) };
        var configurations = NasdaqIntegratedV5.Matrix(window).Where(c => c.PrincipalPair).OrderBy(c => c.Target).ToArray();
        var prefixes = new List<NasdaqIntegratedPrefix>();
        NasdaqV5Report Run(NasdaqV5Configuration[] pair) => NasdaqIntegratedV5.Replay(market, window, cut.Horizon, context =>
        {
            // Reuse the strict nominal +3 coordinate adapter only. No registry entry is created.
            var prefix = NasdaqIntegratedLifecycleEvidence.FromDevelopment(cut.Day, context, market.PacketSha256);
            prefixes.Add(prefix);
            return prefix;
        }, pair);
        NasdaqV5Report replay;
        QualityArm? standalone = null;
        try
        {
            replay = Run(configurations);
        }
        catch (InvalidOperationException ex) when (ex.Message == NasdaqExposedDivergence.Rejection)
        {
            // Re-enter only the intact A branch. Do not relabel an unpaired arm as an accepted V5 pair.
            prefixes.Clear();
            replay = Run([configurations[0]]);
            var diagnostic = NasdaqExposedDivergence.Diagnose(market, replay, prefixes.ToArray(), configurations[1]);
            standalone = diagnostic.Arm;
            divergences.Add(diagnostic.Diagnostic);
        }
        var report = replay.Acquisition;
        if (report.Day != cut.Day || report.Window != window || report.AsOfUtc != cut.Horizon ||
            report.PacketSha256 != market.PacketSha256 || report.AuthenticatedAvailability ||
            !replay.Runs.Select(r => r.Configuration).SequenceEqual(standalone == null ? configurations : [configurations[0]]) ||
            replay.Runs.Any(r => r.EntryAuthorized || r.BrokerExecution || r.CanonicalAdmissionPermitted ||
                r.OperationalSignal || r.Timeline.Any(step => step.AvailableAtUtc > cut.Horizon)))
            throw new InvalidDataException("Frozen replay identity or time mismatch.");
        var route = report.Runs.Single(r => r.Objective == NasdaqV4Objective.B);
        var control = NasdaqTargetLifecycle.Compare(market, report, route, prefixes.ToArray(),
            new Dictionary<string, ScOriginBinding>(), null).Arms.Single(a => a.Policy == QualityPolicy.A);
        if (NasdaqExposedBenchmarkCommand.Digest(control.Slot) != NasdaqExposedBenchmarkCommand.Digest(route.Slot))
            throw new InvalidDataException("V4 control changed.");
        var basis = NasdaqV4Economics.Observe(report, route) with { H4 = [] };
        var observed = replay.Runs.Select(r => r.Exit).Prepend(control);
        if (standalone != null) observed = observed.Append(standalone);
        var rows = Labels(window).Zip(observed,
            (label, arm) => NasdaqV5Economics.Observe(label, basis, arm)).ToArray();
        foreach (var row in rows) _ = row.Session();
        return rows;
    }

    internal static object Summarize(DateOnly[] days, V5EconomicRow[] rows, string scope, ResearchBlockPlan[] plans,
        TargetDivergence[] divergences)
    {
        if (rows.Length != days.Length * 6) throw new InvalidDataException("Incomplete matrix.");
        var reports = new List<object>();
        foreach (var window in Windows)
        {
            var arms = Labels(window).Select(label =>
                NasdaqV5Economics.Measure(new(scope, label, "ConditionalNominalPlusThree", window.ToString(), "B", scope),
                    days, rows.Where(r => r.Label == label).ToArray(), plans)).ToArray();
            var incidents = divergences.Where(d => d.Window == window).ToDictionary(d => d.Day);
            var covered = arms[0].Rows.Count(r => r.Source.Unavailable == null);
            var comparable = arms.Select(arm =>
            {
                var masked = arm.Rows.Select(row => !incidents.ContainsKey(row.Source.Day) ? row :
                    Unavailable(row.Source.Day, row.Source.Packet, window, row.Source.Horizon, "UnpairedTarget")
                        .Single(r => r.Label == row.Label)).ToArray();
                return NasdaqV5Economics.Measure(arm.Summary.Metrics.Identity, days, masked, []);
            }).ToArray();
            reports.Add(new
            {
                classification = Classification, window,
                divergences = incidents.Values.ToArray(), covered,
                divergenceFrequency = covered == 0 ? (decimal?)null : (decimal)incidents.Count / covered,
                arms = arms.Select((a, i) =>
                {
                    var affected = a.Rows.Where(r => incidents.ContainsKey(r.Source.Day)).ToArray();
                    var settled = affected.Select(r => r.Source.Slot.Outcome?.GrossR).OfType<decimal>().ToArray();
                    return new
                    {
                        a.Report, breakdown = Breakdown(a),
                        standaloneBeforePairCheck = i == 2 ? incidents.Keys.ToArray() : [],
                        affectedPositions = affected.Count(r => r.Source.Opened),
                        affectedResolved = settled.Length,
                        affectedGrossR = settled.Length == 0 ? (decimal?)null : settled.Sum(),
                        withoutAffectedGrossR = comparable[i].Summary.Metrics.Gross.TotalR
                    };
                }).ToArray(),
                // Only the standalone B arm loses paired attribution. Use the same mask on both legs.
                comparisons = new[]
                {
                    NasdaqV5Economics.Pair(arms[1], arms[0], plans),
                    NasdaqV5Economics.Pair(comparable[2], comparable[0], plans),
                    NasdaqV5Economics.Pair(comparable[2], comparable[1], plans)
                }
            });
        }
        return new
        {
            classification = Classification, scope, plans = plans.Select(p => new { p.Settings, p.StartsSha256 }),
            reports, independent = false, independentProfitabilityEstablished = false,
            authenticatedAvailability = false, canonicalAdmissionPermitted = false,
            brokerExecution = false, deploymentAuthorized = false, netR = (decimal?)null
        };
    }

    private static object Breakdown(V5EconomicSeries arm)
    {
        var a = arm.Summary;
        var closed = a.Ledger.Where(d => d.Opened && d.Slot.Outcome!.GrossR.HasValue).ToArray();
        decimal equity = 0, peak = 0;
        var curve = closed.Select(d =>
        {
            equity += d.Slot.Outcome!.GrossR!.Value;
            peak = Math.Max(peak, equity);
            return new { d.Day, equity, drawdown = peak - equity };
        }).ToArray();
        return new
        {
            arm.Id, curve, breakEvenCostPerCloseR = a.Metrics.Gross.OutcomeExpectancyR,
            positiveMonths = a.Months.Count(m => m.GrossR > 0), negativeMonths = a.Months.Count(m => m.GrossR < 0),
            flatMonths = a.Months.Count(m => m.GrossR == 0), noCloseMonths = a.Months.Count(m => m.GrossR == null),
            withoutTwoBestR = a.Winners >= 2 && closed.Length > 2
                ? a.Metrics.Gross.TotalR - a.SortedClosedR.TakeLast(2).Sum() : null,
            byPeriod = new[] { "yyyy", "yyyy-MM" }.SelectMany(format => a.Ledger
                .GroupBy(r => r.Day.ToString(format, System.Globalization.CultureInfo.InvariantCulture))
                .Select(g => new { period = g.Key, metrics = QuantitativeSessionMetrics.Evaluate(a.Metrics.Identity,
                    g.Select(r => r.Session())) })).ToArray()
        };
    }
}
