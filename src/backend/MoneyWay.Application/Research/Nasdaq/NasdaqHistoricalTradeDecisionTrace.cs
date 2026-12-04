using MoneyWay.Application.MarketData.PriceLevels;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqResearchSessionReservation(DateTimeOffset? ReservedAtUtc, IReadOnlyList<string> FirstCandidateIds)
{
    public string Reason => FirstCandidateIds.Count switch
    {
        0 => "NoGeometryEligibleSetupInWindow",
        1 => "FirstGeometryEligibleSetupBeforeFvgGate",
        _ => "SimultaneousFirstGeometryEligibleSetupsBeforeFvgGate"
    };
}

public sealed record NasdaqHistoricalStopInteraction(M5StructuralPivot Pivot, M5StructuralRelation Relation,
    DateTimeOffset ObservedThroughUtc, Candle? FirstTouchAfterConfirmation, Candle? FirstAdverseCloseAfterConfirmation);

public sealed record NasdaqHistoricalTradeTraceRow(NasdaqResearchSimulationOutcome Simulation,
    bool ReservedByThisEvent, Candle Signal, Candle? EntryMinuteEvidence, Candle? ExitMinuteEvidence,
    NasdaqResearchBracket PlannedBracket, NasdaqResearchBracket? ModeledBracket,
    decimal? DirectionalMovePoints, decimal? RecomputedGrossR,
    string FrozenStopDecision, IReadOnlyList<M5StructuralSourceGap> StopSourceGaps,
    NasdaqHistoricalStopInteraction? FrozenStop, NasdaqHistoricalStopInteraction? SelectedStop,
    string FrozenTargetDecision, IReadOnlyList<StructuralTargetReference> FrozenTargets);

public static class NasdaqHistoricalTradeDecisionTrace
{
    public static NasdaqResearchSessionReservation Reservation(NasdaqResearchSimulationLane lane,
        DateTimeOffset windowStart, DateTimeOffset windowEnd, DateTimeOffset cutoff) =>
        NasdaqResearchTradeSimulation.SessionReservation(lane.Outcomes, windowStart, windowEnd, cutoff);

    public static NasdaqHistoricalTradeTraceRow ForOutcome(NasdaqResearchSimulationOutcome outcome,
        M5StructuralStopObservation stop, StructuralTargetEvaluation target, CandleSeries m5,
        IReadOnlyDictionary<DateTimeOffset, Candle> closedM1, NasdaqResearchSessionReservation reservation) =>
        ForOutcome(outcome, stop, target, m5, closedM1, reservation.ReservedAtUtc == outcome.AvailableAtUtc &&
            reservation.FirstCandidateIds.Contains(outcome.RealignmentId, StringComparer.Ordinal));

    public static NasdaqHistoricalTradeTraceRow ForOutcome(NasdaqResearchSimulationOutcome outcome,
        M5StructuralStopObservation stop, StructuralTargetEvaluation target, CandleSeries m5,
        IReadOnlyDictionary<DateTimeOffset, Candle> closedM1, bool reservedByThisEvent)
    {
        var planned = NasdaqResearchTradeDiagnostics.Bracket(stop.CloseReference.Price, outcome);
        var modeled = outcome.EntryPrice is { } price ? NasdaqResearchTradeDiagnostics.Bracket(price, outcome) : null;
        var move = outcome.Direction == M5FvgDirection.Bullish
            ? outcome.ExitPrice - outcome.EntryPrice
            : outcome.EntryPrice - outcome.ExitPrice;
        var settled = outcome.ExitEvidenceCloseUtc is { } exit ? MinuteAt(exit.AddMinutes(-1)) : null;
        var frozenTargets = target.Candidates.Where(c => target.SelectedIds.Contains(c.Id, StringComparer.Ordinal)).ToArray();
        return new(outcome, reservedByThisEvent,
            stop.CloseReference.Candle, outcome.EntryUtc is { } entry ? MinuteAt(entry) : null, settled,
            planned, modeled, move, modeled?.StopDistancePoints is > 0 and var risk ? move / risk : null,
            stop.ReasonCode, stop.SourceGaps, Interaction(stop.Selected),
            Interaction(stop.ConfirmedSwings.SingleOrDefault(s => s.Pivot.Id == outcome.StopPivotId)),
            target.ReasonCode, frozenTargets);

        Candle? MinuteAt(DateTimeOffset open) => closedM1.TryGetValue(open, out var candle) ? candle : null;

        NasdaqHistoricalStopInteraction? Interaction(M5StructuralClassification? classification)
        {
            if (classification is null) return null;
            var pivot = classification.Pivot;
            var buy = outcome.Direction == M5FvgDirection.Bullish;
            var observed = m5.Candles.Where(c => c.OpenTimeUtc >= pivot.ConfirmedAtUtc && c.CloseTimeUtc <= stop.AsOfUtc);
            return new(pivot, classification.Relation, stop.AsOfUtc,
                observed.FirstOrDefault(c => PriceLevelTouchCalculator.ReachesCandle(c, pivot.Price,
                    buy ? PriceLevelDirection.Lower : PriceLevelDirection.Upper)),
                NasdaqActiveStructuralStop.FirstAdverseClose(observed, pivot, buy));
        }
    }
}
