using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Worker.NasdaqControlledRetrospectiveManifest;

namespace MoneyWay.Worker;

internal sealed record ControlledLane(string Variant, string Arm, string Profile, string Target,
    ResearchSession Session, string Reason);
internal sealed record ControlledClockCut(int ClockOffset, DateTimeOffset Cutoff, ControlledLane[] Lanes);

internal sealed class NasdaqControlledRetrospectiveReplay(string root, ControlledCohort cohort)
{
    private readonly Dictionary<int, CandleSeries[]> series = Load(root, cohort);

    internal ControlledClockCut[] Execute(DateOnly date) => Offsets.Select(offset => Execute(date, offset)).ToArray();

    internal object Trace(ControlledTraceScope scope)
    {
        object? evidence = null;
        var result = Execute(scope.Date, scope.ClockOffset, (comparison, simulation, m1, m5, evaluatedArms) =>
            evidence = NasdaqControlledTradeTrace.Project(scope.EventId, comparison, simulation, m1, m5, evaluatedArms));
        return new
        {
            Scope = scope, result.Cutoff, Availability = "NominalBarCloseResearchOnly",
            Provider = NasdaqEvidenceSources.Provider.Value, Instrument = NasdaqEvidenceSources.Instrument.Value,
            MarketEvidence = "ProjectedClosedOhlc", ExecutionEvidence = "ModeledFillsAndUnresolvedIntrabarOrdering",
            Arms = result.Lanes.Select(l => new { l.Arm, l.Session.State, l.Reason }).Distinct().ToArray(),
            DecisionEvidence = evidence
        };
    }

    private ControlledClockCut Execute(DateOnly date, int offset,
        Action<NasdaqH4ScenarioComparison, NasdaqConsolidatedResearch.Cut, CandleSeries, CandleSeries, IReadOnlySet<string>>? trace = null)
    {
        var prep = NasdaqRetrospectiveScope.Preparation(date);
        var cutoff = prep.AddMinutes(210);
        var all = series[offset];
        CandleSeries Frame(string name) => all.Single(s => s.Timeframe == NasdaqEvidenceCoverage.Timeframes[name]);
        CandleSeries Prefix(string name, DateTimeOffset start, DateTimeOffset end)
        {
            var source = Frame(name);
            return new(source.ProviderId, source.Symbol, source.Timeframe,
                source.Candles.Where(c => c.OpenTimeUtc >= start && c.CloseTimeUtc <= end));
        }

        var h4 = Prefix("H4", prep.AddHours(-40), prep);
        var h1 = Prefix("H1", prep.AddHours(-15), cutoff);
        var m5 = Prefix("M5", prep.AddHours(-6), cutoff);
        var m1 = Prefix("M1", prep.AddHours(-6), cutoff);
        var lowerMissing = new[] { (h1, prep.AddHours(-15)), (m5, prep.AddHours(-6)), (m1, prep.AddHours(-6)) }
            .Any(p => !Complete(p.Item1, p.Item2, cutoff));
        var exactH4 = h4.Candles.LastOrDefault()?.CloseTimeUtc == prep;
        var h4Missing = !Complete(h4, prep.AddHours(-40), prep);
        if (lowerMissing)
            return new(offset, cutoff, EmptyLanes(date, "RequiredLowerTimeframeCoverageMissing"));

        var provenance = FormattableString.Invariant($"ControlledRetrospective/NominalBarClose/UTC+{offset}");
        var request = NasdaqH4PersistentPrefix.Extend(new($"{cohort.Id}/UTC+{offset}", date, cutoff,
            [h4, h1, m5, m1], prep.AddHours(-40), provenance), Frame("H4"), prep);
        var comparison = new CompareNasdaqH4LiquidityUseCase().CompareFakeoutContext(request).ToSimulationComparison();
        var episode = request.OriginalSources.Single(s => s.Timeframe == h4.Timeframe);
        var simulation = NasdaqConsolidatedResearch.Execute(comparison, m1, m5,
            new(h1, episode, Frame("M5"), Frame("M1"), provenance, false),
            new(h1, episode, Frame("M5"), Frame("M1"), provenance, true));
        var lanes = simulation.Simulations.SelectMany(v => v.Arms.SelectMany(arm =>
        {
            var decision = arm.Arm.StartsWith("ScenarioContext/", StringComparison.Ordinal)
                ? comparison.ScenarioArms.Single(s => "ScenarioContext/" + s.Progression.Id == arm.Arm).Progression.H4
                : comparison.Baseline.Arms.Single(a => a.Id == arm.Arm).H4;
            var missing = decision is not null && h4Missing && (exactH4 || h4.Candles.Count == 0);
            var state = missing ? ResearchSessionState.DataUnavailable :
                decision is { Direction: null } ? ResearchSessionState.Abstained : ResearchSessionState.Evaluated;
            var reason = missing ? "H4WarmupIncomplete" : decision?.Status ?? "H1Control";
            return arm.Lanes.Select(l => new ControlledLane(v.VariantId, arm.Arm, l.StopProfile, l.TargetPolicy.ToString(),
                new(date, state, state == ResearchSessionState.Evaluated ? l.Outcomes.Select(Outcome).ToArray() : []), reason));
        })).ToArray();
        if (trace is not null)
            trace(comparison, simulation, m1, m5, lanes.Where(l => l.Session.State == ResearchSessionState.Evaluated)
                .Select(l => l.Arm).ToHashSet(StringComparer.Ordinal));
        return new(offset, cutoff, lanes);
    }

    internal static ResearchOutcome Outcome(NasdaqResearchSimulationOutcome outcome) => outcome.Status switch
    {
        NasdaqResearchTradeStatus.TakeProfit or NasdaqResearchTradeStatus.StopLoss =>
            new(outcome.RealignmentId, ResearchOutcomeState.Resolved, outcome.ExitEvidenceCloseUtc, outcome.GrossR),
        NasdaqResearchTradeStatus.Incomplete => new(outcome.RealignmentId, ResearchOutcomeState.Incomplete),
        NasdaqResearchTradeStatus.Unresolved => new(outcome.RealignmentId, ResearchOutcomeState.Ambiguous),
        _ => new(outcome.RealignmentId, ResearchOutcomeState.Rejected)
    };

    private static ControlledLane[] EmptyLanes(DateOnly date, string reason) =>
        (from variant in NasdaqConsolidatedResearch.Variants
         from arm in new[] { "CompleteH1Inventory" }.Concat(H4PivotProfile.InitialResearchProfiles.Select(p => p.Id))
             .Concat(H4PivotProfile.InitialResearchProfiles.Select(p => "ScenarioContext/" + p.Id))
         from stop in M5StructuralPivotProfile.Initial
         from target in variant.StructuralTarget ? [StructuralTargetPolicy.NearestAuditedSessionExtreme] : Enum.GetValues<StructuralTargetPolicy>()
         select new ControlledLane(variant.Id, arm, stop.Id, target.ToString(),
             new(date, ResearchSessionState.DataUnavailable, []), reason)).ToArray();

    internal static bool Complete(CandleSeries series, DateTimeOffset start, DateTimeOffset end)
    {
        var width = NasdaqEvidenceCoverage.Duration(series.Timeframe);
        // The required opening boundary anchors the projected grid. For H4 the
        // 40-hour window ends exactly at preparation; H1 may end partway through a bar.
        var lastClosedBoundary = end.AddTicks(-((end - start).Ticks % width.Ticks));
        var next = start;
        foreach (var candle in series.Candles)
        {
            if (candle.OpenTimeUtc != next || candle.CloseTimeUtc - next != width)
                return false;
            next = candle.CloseTimeUtc;
        }
        return next == lastClosedBoundary;
    }

    private static Dictionary<int, CandleSeries[]> Load(string root, ControlledCohort cohort)
    {
        var sources = Offsets.ToDictionary(offset => offset, _ => new List<CandleSeries>());
        foreach (var shard in cohort.Shards.OrderBy(s => s.RawStart))
        {
            foreach (var source in shard.Frames)
            {
                Verify(root, source.Original);
                Verify(root, source.Metadata);
            }
            var packet = System.Text.Json.JsonSerializer.Deserialize<ControlledPacket>(Read(root, shard.Packet), Json)
                ?? throw new ArgumentException("Missing controlled packet.");
            if (packet.Schema != "moneyway.controlled-retrospective-raw.v1" || packet.Exposure != Mode ||
                packet.Provider != "OANDA Global Markets Limited" || packet.Server != "OANDA_Global-Demo-1" ||
                packet.Symbol != "US100" || !packet.Demo || packet.ClockRepresentation != "UnshiftedCopyRatesRangeIntegers" ||
                packet.Frames.Length != 4 || !shard.Frames.Select(f => f.Timeframe).ToHashSet().SetEquals(packet.Frames.Select(f => f.Timeframe)))
                throw new ArgumentException("Controlled packet identity or timeframes rejected.");
            foreach (var frame in packet.Frames)
            {
                var pin = shard.Frames.Single(f => f.Timeframe == frame.Timeframe);
                if (frame.OriginalSha256 != pin.Original.Sha256 || frame.MetadataSha256 != pin.Metadata.Sha256 ||
                    frame.Bars.Zip(frame.Bars.Skip(1)).Any(p => p.First.OriginalTime >= p.Second.OriginalTime))
                    throw new ArgumentException("Frame provenance or native ordering rejected.");
                var scope = new NasdaqRetrospectiveScope(cohort.Id, shard.RawStart, shard.RawEnd, cohort.Sessions, null, null);
                foreach (var offset in Offsets)
                    sources[offset].Add(NasdaqRetrospectiveDevelopmentCommand.Project(frame, offset, scope));
            }
        }
        return sources.ToDictionary(pair => pair.Key, pair => pair.Value.GroupBy(s => s.Timeframe)
            .Select(g => new CandleSeries(g.First().ProviderId, g.First().Symbol, g.Key, g.SelectMany(s => s.Candles))).ToArray());
    }
}
