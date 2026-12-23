using MoneyWay.Application.MarketData.PriceLevels;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum BreakEvenArm { A1, A2, A3, B0, B, C1, C2 }

public sealed record BreakEvenLevel(decimal? Price, string[] Ids, string State)
{
    public bool Eligible => State == "Eligible";
}

public sealed record BreakEvenContact(DateTimeOffset IntervalStartUtc, DateTimeOffset IntervalEndUtc,
    DateTimeOffset AvailableAtUtc, string EvidenceId, decimal Open, decimal High, decimal Low, decimal Close,
    bool InitialStopInside, bool FinalInside, bool EntryInside);

public sealed record BreakEvenPath(BreakEvenArm Arm, BreakEvenLevel Level, NasdaqResearchSimulationOutcome Outcome,
    BreakEvenContact? Contact, DateTimeOffset? DecisionAtUtc, DateTimeOffset? EffectiveFromUtc,
    DateTimeOffset ThroughUtc)
{
    public bool Activated => EffectiveFromUtc != null;
    public decimal InitialRisk => Math.Abs(Outcome.EntryPrice!.Value - Outcome.Stop!.Value);
    public decimal InitialRewardRisk => Math.Abs(Outcome.Target!.Value - Outcome.EntryPrice!.Value) / InitialRisk;
    public decimal ActiveStop => Activated ? Outcome.EntryPrice!.Value : Outcome.Stop!.Value;
    public double Minutes => (ThroughUtc - Outcome.EntryUtc!.Value).TotalMinutes;
    public double? EntryToActivation => (EffectiveFromUtc - Outcome.EntryUtc)?.TotalMinutes;
    public double? ActivationToExit => (Outcome.ExitEvidenceCloseUtc - EffectiveFromUtc)?.TotalMinutes;
    public decimal? NetR => null;
    public bool EntryAuthorized => false;
    public bool OperationalSignal => false;
    public bool CanonicalAdmissionPermitted => false;
}

public static class NasdaqStructuralBreakEven
{
    public const string Id = "EXP-NQ-STRUCTURAL-BREAK-EVEN-MULTI-OBJECTIVE-V1";
    private static readonly Timeframe One = new(1, TimeframeUnit.Minute);

    // The entry is a fact of the simulation. No static exit or future bar is an input to management.
    internal static NasdaqResearchSimulationOutcome Opening(NasdaqResearchSimulationOutcome trade) =>
        new(trade.RealignmentId, trade.AvailableAtUtc, trade.Direction, trade.SupportingPathCount,
            trade.Stop, trade.Target, NasdaqResearchTradeStatus.Incomplete, "Open", trade.EntryUtc, trade.EntryPrice)
        {
            EntryEvidenceCloseUtc = trade.EntryEvidenceCloseUtc, StopPivotId = trade.StopPivotId,
            TargetReferenceIds = trade.TargetReferenceIds
        };

    internal static BreakEvenLevel Intermediate(NasdaqResearchSimulationOutcome position,
        decimal price, string[] ids, Candle waiting)
    {
        var buy = position.Direction == M5FvgDirection.Bullish;
        var sign = buy ? 1 : -1;
        var state = ids.Length == 0 || ids.Distinct().Count() != ids.Length || ids.Any(string.IsNullOrWhiteSpace)
            ? "InvalidIdentity" : price == position.Target ? "CoincidentFinal" :
            sign * (price - position.Target) > 0 ? "BeyondFinal" :
            waiting.OpenTimeUtc != position.AvailableAtUtc || waiting.CloseTimeUtc != position.EntryUtc
                ? "WaitingCoverageUnavailable" :
            (buy ? waiting.High >= price : waiting.Low <= price) ? "ConsumedBeforeOpen" :
            sign * (price - position.EntryPrice) <= 0 ? "NotFavorableAtOpen" : "Eligible";
        return new(price, ids, state);
    }

    internal static BreakEvenPath Run(BreakEvenArm arm, NasdaqResearchSimulationOutcome trade,
        BreakEvenLevel level, IEnumerable<NasdaqObservedCandle> evidence, DateTimeOffset asOfUtc)
    {
        var open = Opening(trade);
        if (!Enum.IsDefined(arm) || !Enum.IsDefined(open.Direction) ||
            open.EntryUtc is not { } start || open.EntryPrice is not { } entry ||
            open.Stop is not { } stop || open.Target is not { } target ||
            open.EntryEvidenceCloseUtc != start.AddMinutes(1) || open.AvailableAtUtc.AddMinutes(1) != start ||
            asOfUtc.Offset != TimeSpan.Zero || start.Offset != TimeSpan.Zero || asOfUtc < open.EntryEvidenceCloseUtc ||
            NasdaqIntegratedEntry.Measure(open.Direction, entry, stop, target) == null)
            throw new ArgumentException("Verified delayed opening and positive geometry required.");
        var buy = open.Direction == M5FvgDirection.Bullish;
        var sign = buy ? 1 : -1;
        var active = arm is BreakEvenArm.B or BreakEvenArm.C1 or BreakEvenArm.C2 && level.Eligible;
        if (active && (level.Price is not { } mid || sign * (mid - entry) <= 0 ||
            sign * (target - mid) <= 0 || level.Ids.Length == 0))
            throw new ArgumentException("Invalid management geometry.");
        var favorable = buy ? PriceLevelDirection.Upper : PriceLevelDirection.Lower;
        var adverse = buy ? PriceLevelDirection.Lower : PriceLevelDirection.Upper;
        var minutes = evidence.Where(r => r.AvailableAtUtc <= asOfUtc && r.Candle.OpenTimeUtc >= start &&
            r.Candle.Timeframe == One && r.Candle.CloseTimeUtc <= r.AvailableAtUtc &&
            r.Candle.Symbol.Value == "US100" && r.Candle.ProviderId.Value == "oanda-global-markets-mt5-demo" &&
            !string.IsNullOrWhiteSpace(r.EvidenceId)).ToLookup(r => r.Candle.OpenTimeUtc);
        BreakEvenContact? contact = null;
        DateTimeOffset? modified = null;
        var through = start;
        BreakEvenPath Finish(NasdaqResearchTradeStatus state, string reason, decimal? fill = null)
        {
            var result = open with
            {
                Status = state, Reason = reason, ExitPrice = fill,
                ExitEvidenceCloseUtc = state == NasdaqResearchTradeStatus.Incomplete ? null : through,
                GrossR = sign * (fill - entry) / Math.Abs(entry - stop)
            };
            return new(arm, level, result, contact, modified, modified, through);
        }
        for (var t = start; t.AddMinutes(1) <= asOfUtc; t = t.AddMinutes(1))
        {
            var rows = minutes[t].ToArray();
            if (rows.Length != 1 || rows[0].AvailableAtUtc != t.AddMinutes(1) ||
                rows[0].Candle.CloseTimeUtc != t.AddMinutes(1))
                return Finish(NasdaqResearchTradeStatus.Incomplete, "MissingPostEntryMinute");
            var row = rows[0];
            var bar = row.Candle;
            if (t == start && bar.Open != entry) throw new ArgumentException("Changed opening.");
            through = row.AvailableAtUtc;
            var current = modified.HasValue ? entry : stop;
            if (PriceLevelTouchCalculator.Reaches(bar.Open, current, adverse))
                return Finish(NasdaqResearchTradeStatus.StopLoss,
                    modified.HasValue ? "ProtectedStopAtOpen" : "StopAtAdverseOpen", bar.Open);
            if (PriceLevelTouchCalculator.Reaches(bar.Open, target, favorable))
                return Finish(NasdaqResearchTradeStatus.TakeProfit, "TargetAtMarketableOpen", target);

            var hitStop = PriceLevelTouchCalculator.ReachesCandle(bar, current, adverse);
            var hitFinal = PriceLevelTouchCalculator.ReachesCandle(bar, target, favorable);
            var first = active && contact == null &&
                PriceLevelTouchCalculator.ReachesCandle(bar, level.Price!.Value, favorable);
            if (first)
            {
                var returns = PriceLevelTouchCalculator.ReachesCandle(bar, entry, adverse);
                contact = new(t, bar.CloseTimeUtc, through, row.EvidenceId, bar.Open, bar.High, bar.Low, bar.Close,
                    hitStop, hitFinal, returns);
                // An immediate adjustment could change this candle's exit. OHLC is not an ordered quote feed.
                if (arm == BreakEvenArm.C1 && returns)
                {
                    var orderedReturn = !hitFinal && (sign * (bar.Open - level.Price!.Value) >= 0 ||
                        !hitStop && sign * (bar.Close - entry) <= 0);
                    return Finish(NasdaqResearchTradeStatus.Unresolved,
                        orderedReturn ? "IntrabarExecutionUnavailable" : "ContactReturnOrderUnknown");
                }
            }
            if (hitStop && hitFinal)
                return Finish(NasdaqResearchTradeStatus.Unresolved, "BothLevelsSameMinuteOrderUnknown");
            if (hitStop)
                return Finish(NasdaqResearchTradeStatus.StopLoss,
                    modified.HasValue ? "ProtectedStopOnlyInMinute" : "StopOnlyInMinute", current);
            if (hitFinal) return Finish(NasdaqResearchTradeStatus.TakeProfit, "TargetOnlyInMinute", target);
            // Only a surviving position can be changed. The next interval starts at this nominal boundary.
            if (first) modified = through;
        }
        return Finish(NasdaqResearchTradeStatus.Incomplete, "NoExitBeforeDatasetCutoff");
    }
}
