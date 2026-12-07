using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

/// <summary>A branch from the conditional strategy review, with its first unresolved gate, if any.</summary>
public sealed record NasdaqConditionalTradeBranch(string? RealignmentId, string? Blocker);

public sealed record NasdaqConditionalTradeSimulationResult(
    IReadOnlyList<NasdaqResearchSimulationOutcome> Outcomes, DateTimeOffset? ReservedAtUtc,
    IReadOnlyList<string> ReservedCandidateIds);

/// <summary>Composes the approved retrospective policies after conditional strategy eligibility.</summary>
public static class NasdaqConditionalH1TradeSimulation
{
    public const string Id = "EXP-NQ-CONDITIONAL-H1-TRADE-SIMULATION-V1";
    public const string Version = "1.0.0";
    public static M5StructuralPivotProfile StopProfile => M5StructuralPivotProfile.Initial[0];
    public const StructuralTargetPolicy TargetPolicy = StructuralTargetPolicy.NearestAuditedSessionExtreme;

    public static NasdaqConditionalTradeSimulationResult Evaluate(
        IReadOnlyList<NasdaqConditionalTradeBranch> branches,
        IReadOnlyDictionary<string, NasdaqDownstreamGeometry> geometry, CandleSeries m1, CandleSeries m5,
        DateTimeOffset windowStart, DateTimeOffset windowEnd, DateTimeOffset cutoff)
    {
        if (m1.Timeframe != new Timeframe(1, TimeframeUnit.Minute) || m5.Timeframe != new Timeframe(5, TimeframeUnit.Minute)
            || m1.ProviderId != m5.ProviderId || m1.Symbol != m5.Symbol)
            throw new ArgumentException("Use the synchronized M1 and M5 research series.");

        var eligible = branches.Where(branch => branch.Blocker is null).ToArray();
        if (eligible.Any(branch => branch.RealignmentId is null || !geometry.ContainsKey(branch.RealignmentId)))
            throw new ArgumentException("An eligible conditional branch requires its original realignment and geometry.", nameof(branches));
        if (eligible.Length == 0) return new([], null, []);

        var closed = NasdaqResearchTradeSimulation.ReadClosedMinutes(m1, cutoff);
        var prepared = eligible.GroupBy(branch => branch.RealignmentId!, StringComparer.Ordinal)
            .Select(group => Prepare(group.Key, geometry[group.Key], group.Count()))
            .Where(setup => setup.Outcome.AvailableAtUtc <= cutoff)
            .OrderBy(setup => setup.Outcome.AvailableAtUtc).ThenBy(setup => setup.Outcome.RealignmentId, StringComparer.Ordinal)
            .ToArray();
        var byId = prepared.ToDictionary(setup => setup.Outcome.RealignmentId, StringComparer.Ordinal);
        var setups = prepared.Select(setup => setup.Outcome).ToArray();
        var reservation = NasdaqResearchTradeSimulation.SessionReservation(setups, windowStart, windowEnd, cutoff);
        var outcomes = NasdaqResearchTradeSimulation.EvaluateLane(setups, windowStart, windowEnd, cutoff, closed,
            rejectBeforeExit: entry => NasdaqSessionAttemptReservationV2.CheckStop(byId[entry.RealignmentId].SelectedStop,
                entry.Direction == M5FvgDirection.Bullish, entry.AvailableAtUtc, m5, entry.EntryUtc!.Value));
        return new(outcomes, reservation.ReservedAtUtc, reservation.FirstCandidateIds);

        NasdaqResearchTradeSimulation.Setup Prepare(string id, NasdaqDownstreamGeometry source, int support)
        {
            var stop = source.Stops.Single(item => item.Profile == StopProfile);
            var target = source.Targets.Single(item => item.Profile.Policy == TargetPolicy);
            var signal = stop.CloseReference.Candle;
            var buy = stop.Direction == M5FvgDirection.Bullish;
            var setup = new NasdaqResearchSimulationOutcome(id, stop.AsOfUtc, stop.Direction, support,
                null, null, NasdaqResearchTradeStatus.Rejected, "SignalEvidenceUnavailable");
            if (!closed.TryGetValue(signal.OpenTimeUtc, out var observed) || observed.CloseTimeUtc != stop.AsOfUtc ||
                observed.Close != signal.Close || signal.ProviderId != m1.ProviderId || signal.Symbol != m1.Symbol)
                return new(setup, null);

            var selected = NasdaqActiveStructuralStop.Select(stop, m5);
            if (selected is null || selected.Price <= 0m)
                return new(setup with { Reason = "ActiveProtectiveStopUnavailable" }, null);
            if (target.AsOfUtc != stop.AsOfUtc || target.Direction != stop.Direction ||
                target.TargetPrice is not > 0m || target.SelectedIds.Count == 0 ||
                (buy ? target.TargetPrice <= signal.Close : target.TargetPrice >= signal.Close))
                return new(setup with { Reason = "SessionTargetUnavailableOrInvalid", Stop = selected.Price,
                    StopPivotId = selected.Id }, selected);

            return new(setup with { Reason = "GeometryPrepared", Stop = selected.Price, StopPivotId = selected.Id,
                Target = target.TargetPrice, TargetReferenceIds = target.SelectedIds }, selected);
        }
    }
}
