using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqIntegratedOutcomeReport(DateTimeOffset AsOfUtc,
    IReadOnlyList<NasdaqIntegratedEntryReport> Entries, NasdaqResearchSessionReservation Reservation,
    IReadOnlyList<NasdaqObservedCandle> Evidence, NasdaqResearchSimulationOutcome? Outcome, string Reason)
{
    public string ConfigurationId => $"{NasdaqIntegratedTradeOutcome.Id}/{Entries[0].ConfigurationId}/" +
        $"{NasdaqResearchTradeSimulation.CandidateId}/{NasdaqResearchTradeSimulation.Version}";
    public IReadOnlyList<string> Blockers => Entries.SelectMany(e => e.Blockers)
        .Append("ExperimentalStructuralSelection").Distinct().ToArray();
    public bool CounterfactualOnly => true;
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool GrantsStrategicProgression => false;
}

public static class NasdaqIntegratedTradeOutcome
{
    public const string Id = "EXP-NQ-INTEGRATED-CAUSAL-TRADE-OUTCOME-V1";
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);

    // Replay the complete session prefix, including earlier rejected attempts, at every cutoff.
    public static NasdaqIntegratedOutcomeReport Evaluate(IReadOnlyList<NasdaqIntegratedEntryReport> entries,
        IEnumerable<NasdaqObservedCandle> observations, DateTimeOffset cutoff)
    {
        if (entries.Count == 0 || cutoff.Offset != TimeSpan.Zero)
            throw new ArgumentException("A bounded UTC session is required.");
        var day = entries[0].Downstream.Upstream.Day;
        if (entries.Any(e => e.AsOfUtc > cutoff || e.Downstream.Upstream.Day != day ||
            e.ConfigurationId != entries[0].ConfigurationId))
            throw new ArgumentException("Supply visible decisions from one session and configuration.");
        DateTimeOffset Boundary(TimeOnly time) => TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(time),
            NasdaqSupervisedSessionPolicy.Zone);
        var opening = Boundary(NasdaqTradingWindowAlignment.Opening);
        var end = Boundary(NasdaqTradingWindowAlignment.Closing);
        var groups = entries.Where(e => e.Geometry is not null && e.State == "DocumentaryGeometry")
            .GroupBy(e => FormattableString.Invariant($"{e.Geometry!.Direction}/{e.SignalCloseUtc:O}"))
            .OrderBy(g => g.Key, StringComparer.Ordinal).ToArray();
        var setups = groups.Select(group =>
        {
            var first = group.MinBy(e => e.EvidenceAvailableUtc)!;
            var geometry = first.Geometry!;
            return new NasdaqResearchSimulationOutcome(group.Key, first.EvidenceAvailableUtc!.Value,
                geometry.Direction, group.Select(e => e.Downstream.Source.CandidateId).Distinct().Count(),
                geometry.Stop, geometry.Target, NasdaqResearchTradeStatus.Rejected, "GeometryPrepared")
            {
                StopPivotId = first.ActiveStop!.Id,
                TargetReferenceIds = first.ProposedTarget!.SelectedIds
            };
        }).ToArray();
        var reservation = NasdaqResearchTradeSimulation.SessionReservation(setups, opening, end, cutoff);
        NasdaqObservedCandle[] evidence = [];
        NasdaqIntegratedOutcomeReport Finish(string reason, NasdaqResearchSimulationOutcome? outcome = null) =>
            new(cutoff, entries.ToArray(), reservation, evidence, outcome, reason);
        if (reservation.ReservedAtUtc is null)
            return Finish(entries.Count == 1 && entries[0].Geometry is null ? entries[0].State : reservation.Reason);
        if (reservation.FirstCandidateIds.Count != 1) return Finish("SimultaneousSetupCandidates");
        var id = reservation.FirstCandidateIds.Single();
        var setup = setups.Single(s => s.RealignmentId == id);
        var candidates = groups.Single(g => g.Key == id).Where(e => e.EvidenceAvailableUtc == setup.AvailableAtUtc).ToArray();
        var entry = candidates[0];
        if (candidates.Any(e => e.Geometry != entry.Geometry || e.ActiveStop != entry.ActiveStop ||
            e.Downstream.Source.CandidateId != entry.Downstream.Source.CandidateId ||
            !e.ProposedTarget!.SelectedIds.SequenceEqual(setup.TargetReferenceIds)))
            return Finish("ConflictingSetupEvidence");
        var signal = entry.Signal!.Candle;
        var at = signal.CloseTimeUtc;
        if (setup.AvailableAtUtc != at || entry.AsOfUtc != at)
            return Finish("NominalSignalAvailabilityUnverified");
        var entryAt = at.AddMinutes(1);
        if (entryAt >= end) return Finish("DelayedOpenOutsideEntryWindow");
        var horizon = Boundary(TimeOnly.MaxValue);
        var visible = cutoff < horizon ? cutoff : horizon;
        evidence = observations.Where(r => r.AvailableAtUtc.Offset == TimeSpan.Zero && r.AvailableAtUtc <= visible &&
            r.Candle.CloseTimeUtc <= r.AvailableAtUtc &&
            r.Candle.ProviderId == signal.ProviderId && r.Candle.Symbol == signal.Symbol &&
            !string.IsNullOrWhiteSpace(r.EvidenceId) &&
            (r.Candle.Timeframe == M1 && r.Candle.OpenTimeUtc >= at ||
             r.Candle.Timeframe == M5 && r.Candle.CloseTimeUtc > at && r.Candle.CloseTimeUtc <= entryAt))
            .OrderBy(r => r.Candle.OpenTimeUtc).ThenBy(r => r.EvidenceId, StringComparer.Ordinal).ToArray();
        var minutes = evidence.Where(r => r.Candle.Timeframe == M1).Select(r => r.Candle).ToArray();
        if (minutes.GroupBy(c => c.OpenTimeUtc).Any(g => g.Count() > 1)) return Finish("DuplicateMinuteEvidence");
        IReadOnlyDictionary<DateTimeOffset, Candle> closed = minutes.Length == 0
            ? new Dictionary<DateTimeOffset, Candle>()
            : NasdaqResearchTradeSimulation.ReadClosedMinutes(new(signal.ProviderId, signal.Symbol, M1, minutes), visible);
        if (closed.TryGetValue(at, out var waiting))
        {
            if (evidence.Any(r => r.Candle == waiting && r.AvailableAtUtc > entryAt))
                return Finish("WaitingEvidenceLate");
            var buy = setup.Direction == M5FvgDirection.Bullish;
            var objective = entry.Downstream.Source.Target!.Selected!;
            if (buy ? waiting.High >= objective.Price : waiting.Low <= objective.Price)
                return Finish("ActiveTargetReached");
            if (entry.Downstream.Upstream.Steps[^1].References.Any(r => r.Price is { } level &&
                (r.Category is "AH" or "LH") == buy &&
                AnalyzeLondonAsiaInteractionUseCase.ObserveSide(waiting, level, buy).StrictPenetration))
                return Finish("OppositeTakeObserved");
        }
        var result = NasdaqResearchTradeSimulation.EvaluateLane([setup], opening, end, visible, closed,
            rejectBeforeExit: modeled => CheckProtection(entry, modeled, evidence)).Single();
        return Finish(result.Reason, result);
    }

    private static string? CheckProtection(NasdaqIntegratedEntryReport entry, NasdaqResearchSimulationOutcome modeled,
        IReadOnlyList<NasdaqObservedCandle> evidence)
    {
        var at = modeled.EntryUtc!.Value;
        var branch = entry.Downstream.Branches.Single();
        var candles = branch.Cuts.SelectMany(c => c.Evidence).Concat(evidence)
            .Where(r => r.Candle.Timeframe == M5 && r.Candle.CloseTimeUtc <= at && r.AvailableAtUtc <= at)
            .Select(r => r.Candle).OrderBy(c => c.OpenTimeUtc).ToArray();
        if (candles.Length == 0 || candles.GroupBy(c => c.OpenTimeUtc).Any(g => g.Count() > 1))
            return "ProtectiveStopCoverageUnavailable";
        var series = new CandleSeries(candles[0].ProviderId, candles[0].Symbol, M5, candles);
        var stop = NasdaqSessionAttemptReservationV2.CheckStop(entry.ActiveStop,
            modeled.Direction == M5FvgDirection.Bullish, modeled.AvailableAtUtc, series, at);
        if (stop is not null) return stop;
        if (candles[^1].CloseTimeUtc == at)
        {
            var zones = new EvaluateM5FvgCandidateUseCase().Execute(new(series, candles[0].OpenTimeUtc, at,
                NasdaqCausalCrossingM5Binding.Configuration.Profile, entry.Decision!.Provenance)).Zones;
            if (branch.Trigger.OriginZone is { } origin)
            {
                var tracked = zones.SingleOrDefault(z => z.Formation.Id == origin.Formation.Id);
                if (tracked is null || tracked.InvalidationUtc <= at) return "TriggerContextUnavailableOrInvalidated";
            }
            var continuation = zones.SingleOrDefault(z => z.Formation.Id == entry.Decision.Continuation!.Formation.Id);
            if (continuation is null || continuation.InversionUtc <= at) return "ContinuationUnavailableOrInverted";
        }
        return NasdaqIntegratedEntry.Measure(modeled.Direction, modeled.EntryPrice!.Value,
            modeled.Stop!.Value, modeled.Target!.Value) is null ? "InvalidModeledGeometry" : null;
    }
}
