using MoneyWay.Application.MarketData.Replay;
using MoneyWay.Application.StrategyDefinitions.Nasdaq;
using MoneyWay.Application.StrategyReplay;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqOptionalContinuation;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record SweepTake(string Key, string Category, string ReferenceId, decimal Level,
    string Minute, DateTimeOffset Available, string Relation, bool PriorUncertainty,
    string TargetStatus, decimal? Target, string[] TargetIds);

public sealed record SweepReturn(DateTimeOffset At, string Evidence, decimal Close, decimal Stop,
    string[] ExtremeIds, DateTimeOffset? TargetContact);

public sealed record SweepDecision(string State, DateTimeOffset AsOfUtc, SweepTake? Take = null,
    SweepReturn? Return = null, DateTimeOffset? Opposite = null)
{
    public bool Geometry => State == "Reserved";
}

public sealed record SweepReport(DateOnly Day, string Dataset, string PacketSha256, DateTimeOffset Horizon,
    SweepDecision Decision, NasdaqResearchSimulationOutcome? Outcome, NasdaqResearchPriceExcursion? Excursion)
{
    public string CandidateId => NasdaqSweepRejection.Id;
    public bool BrokerExecution => false;
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public decimal? NetR => null;
}

// Independent Development experiment. No Standard trigger, WF2 fact or broker connection.
public static class NasdaqSweepRejection
{
    public const string Id = "EXP-NQ-LIQUIDITY-SWEEP-REJECTION-BASELINE-V1";
    private static readonly Timeframe Minute = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe Hour = new(1, TimeframeUnit.Hour);
    private static DateTimeOffset End(DateOnly day) => Boundary(day, new(11, 0));

    public static SweepReport Replay(NasdaqV4Market market, DateTimeOffset asOfUtc,
        Func<StrategyReplayContext, NasdaqIntegratedPrefix> project)
    {
        var day = market.Day;
        var prep = Boundary(day, new(8, 0));
        var start = prep.AddHours(-6);
        var limit = End(day).AddMinutes(-1);
        if (asOfUtc.Offset != TimeSpan.Zero || asOfUtc.Ticks % TimeSpan.TicksPerMinute != 0 ||
            asOfUtc < prep || asOfUtc > prep.AddHours(16) || market.PacketSha256.Length != 64 ||
            string.IsNullOrWhiteSpace(market.Dataset))
            throw new ArgumentException("Expected a bounded nominal Development replay.");
        var through = asOfUtc < limit ? asOfUtc : limit;
        CandleSeries Slice(CandleSeries s, Timeframe frame, DateTimeOffset from, DateTimeOffset until)
        {
            if (s.ProviderId.Value != "oanda-global-markets-mt5-demo" || s.Symbol.Value != "US100" || s.Timeframe != frame)
                throw new ArgumentException("Unbound Development series.");
            return new(s.ProviderId, s.Symbol, frame,
                s.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= until));
        }

        var hour = Slice(market.H1, Hour, prep.AddHours(-15), prep);
        var five = Slice(market.M5, Five, start, through);
        var one = Slice(market.M1, Minute, start, through);
        var four = Slice(market.H4, new(4, TimeframeUnit.Hour), DateTimeOffset.MinValue, through);
        var inventory = hour.Candles.Concat(five.Candles).Concat(one.Candles)
            .ToDictionary(c => (c.Timeframe, c.OpenTimeUtc));
        var cursor = new CanonicalMultiTimeframeReplayCursor([hour, five, one, four]);
        var contexts = new CreateStrategyReplayContextUseCase();
        SweepDecision? decision = null;
        ContextualLiquidityReference[]? levels = null;
        var expected = prep;
        while (cursor.TryAdvance(out var frame))
        {
            if (frame!.AsOfUtc < prep) continue;
            if (frame.AsOfUtc != expected) throw new ArgumentException("Missing replay minute.");
            expected = expected.AddMinutes(1);
            // Only closed M5 cuts can confirm. Also retain the precise partial/expiry cut.
            if (frame.AsOfUtc.Minute % 5 != 0 && frame.AsOfUtc != through) continue;
            var context = contexts.ExecuteCanonical(MoneyWayNasdaqStrategyDefinition.Instance, frame);
            var prefix = project(context);
            var at = context.AsOfUtc;
            var count = (int)(at - start).TotalMinutes;
            if (prefix.Day != day || prefix.AsOfUtc != at || prefix.Provenance != market.PacketSha256 ||
                prefix.Coverage != NasdaqIntegratedCoverage.StrictDevelopment || prefix.Inventory != null ||
                prefix.Blocker != null || prefix.Rows.Count != 15 + count + count / 5 ||
                prefix.Rows.DistinctBy(r => (r.Candle.Timeframe, r.Candle.OpenTimeUtc)).Count() != prefix.Rows.Count ||
                prefix.Rows.Any(r => r.AvailableAtUtc != r.Candle.CloseTimeUtc || r.AvailableAtUtc > at ||
                    inventory.GetValueOrDefault((r.Candle.Timeframe, r.Candle.OpenTimeUtc)) != r.Candle ||
                    string.IsNullOrWhiteSpace(r.EvidenceId)))
                throw new ArgumentException("Incomplete or foreign prefix.");
            levels ??= new TrackContextualLiquidityUseCase().Execute(hour,
                Slice(five, Five, start, prep), day, start, prep, M5ResearchDataOrigin.RetrospectiveDocumentary,
                market.PacketSha256).References.Select(t => t.Reference).ToArray();
            if (levels.Length != 4) throw new ArgumentException("Missing session references.");
            decision = Inspect(day, at, levels, prefix.Rows, market.PacketSha256);
            if (decision.State is not ("AwaitingCross" or "AwaitingReturn")) break;
        }
        if (decision == null || decision.AsOfUtc < through && decision.State is ("AwaitingCross" or "AwaitingReturn"))
            throw new ArgumentException("Missing decision prefix.");
        var closed = NasdaqResearchTradeSimulation.ReadClosedMinutes(market.M1, asOfUtc);
        var outcome = decision.Geometry ? Settle(day, decision, asOfUtc, closed) : null;
        var excursion = outcome?.EntryUtc == null ? null :
            NasdaqResearchTradeDiagnostics.MeasureExcursion(outcome, asOfUtc, closed);
        return new(day, market.Dataset, market.PacketSha256, asOfUtc, decision, outcome, excursion);
    }

    internal static SweepDecision Inspect(DateOnly day, DateTimeOffset at, ContextualLiquidityReference[] levels,
        IReadOnlyList<NasdaqObservedCandle> rows, string packet)
    {
        var opening = Boundary(day, new(8, 30));
        var end = End(day);
        if (at >= end || at.Offset != TimeSpan.Zero || at.Ticks % TimeSpan.TicksPerMinute != 0 ||
            levels.Length != 4 || levels.Select(r => r.Category).Distinct().Count() != 4 ||
            levels.Any(r => r.OperatingDate != day || !r.Provenance.StartsWith(packet + " | ", StringComparison.Ordinal) ||
                r.AvailableAtUtc > at || r.CoverageStatus != "Complete"))
            throw new ArgumentException("Invalid acquisition cut or reference.");
        if (at <= opening) return new("AwaitingCross", at);
        var visible = rows.Where(x => x.AvailableAtUtc <= at && x.Candle.CloseTimeUtc == x.AvailableAtUtc &&
            x.Candle.Timeframe.Unit == TimeframeUnit.Minute).ToArray();
        var report = NasdaqObservableLiquidityCrossingCandidate.Compare(new("oanda-global-markets-mt5-demo"),
            new("US100"), opening, end, at, levels.Where(l => l.Category is "LH" or "LL")
                .Select(l => new NasdaqLiquidityLevel(l.Id, l.Price, l.HighSide)).ToArray(), visible, []);
        if (!report.BaselineEvidence.CompleteWindowCoverage || !report.BaselineEvidence.M1M5AggregationMatches)
            throw new ArgumentException("Missing or inconsistent closed evidence.");
        var crosses = report.Contrasts.Where(c => c.FirstDemonstratedCrossing != null)
            .OrderBy(c => c.FirstDemonstratedCrossing!.Evidence.AvailableAtUtc).ToArray();
        var last = at == end.AddMinutes(-1);
        if (crosses.Length == 0)
            return new(last ? "NoDemonstratedCross" : "AwaitingCross", at);
        var first = crosses[0];
        var cross = first.FirstDemonstratedCrossing!;
        var bar = cross.Evidence;
        var since = bar.AvailableAtUtc;
        var opposite = crosses.ElementAtOrDefault(1)?.FirstDemonstratedCrossing?.Evidence.AvailableAtUtc;
        if (opposite == since) return new("AmbiguousFirstSweep", since, Opposite: since);
        var level = levels.Single(l => l.Id == first.Evidence.Level.Id);
        var buy = !level.HighSide;
        var inventory = NasdaqSessionObjective.Inventory(day, since, bar.Candle.Close, buy, levels,
            visible.Where(r => r.AvailableAtUtc <= since), packet);
        var choice = NasdaqSessionObjective.Select('B', inventory, bar.Candle.Close, since, opening);
        var target = choice.Selected?.Price;
        var take = new SweepTake(FormattableString.Invariant($"{day:yyyyMMdd}/{level.Category}/{bar.EvidenceId}"),
            level.Category, level.Id, level.Price, bar.EvidenceId, since, cross.Relation.ToString(),
            first.UnresolvedOrderBeforeFirstDemonstratedCrossing, choice.Status, target,
            choice.Selected?.References.Select(l => l.Id).ToArray() ?? []);
        var rejection = visible.Where(r => r.Candle.Timeframe == Five && r.AvailableAtUtc > since &&
            (buy ? r.Candle.Close > level.Price : r.Candle.Close < level.Price))
            .MinBy(r => r.AvailableAtUtc);
        if (opposite != null && (rejection == null || opposite <= rejection.AvailableAtUtc))
            return new(opposite == rejection?.AvailableAtUtc ? "OppositeAtReturn" : "OppositeBeforeReturn",
                opposite.Value, take, Opposite: opposite);
        if (rejection == null) return new(last ? "NoReturn" : "AwaitingReturn", at, take);
        var cut = rejection.AvailableAtUtc;
        var span = visible.Where(r => r.Candle.Timeframe == Minute &&
            r.AvailableAtUtc >= since && r.AvailableAtUtc <= cut).OrderBy(r => r.AvailableAtUtc).ToArray();
        decimal Extreme(NasdaqObservedCandle row) => buy ? row.Candle.Low : row.Candle.High;
        var stop = buy ? span.Min(Extreme) : span.Max(Extreme);
        var contact = span.FirstOrDefault(r => target.HasValue &&
            (buy ? r.Candle.High >= target.Value : r.Candle.Low <= target.Value));
        var price = rejection.Candle.Close;
        var signal = new SweepReturn(cut, rejection.EvidenceId, price, stop,
            span.Where(r => Extreme(r) == stop).Select(r => r.EvidenceId).ToArray(), contact?.AvailableAtUtc);
        var status = target == null ? choice.Status : contact != null ? "TargetConsumedThroughReturn" :
            (buy ? stop < price && price < target : stop > price && price > target) ? "Reserved" : "InvalidGeometry";
        return new(status, cut, take, signal);
    }

    internal static NasdaqResearchSimulationOutcome Settle(DateOnly day, SweepDecision decision, DateTimeOffset cutoff,
        IReadOnlyDictionary<DateTimeOffset, Candle> closed)
    {
        var take = decision.Take!;
        var signal = decision.Return!;
        if (!decision.Geometry || signal.At != decision.AsOfUtc || signal.At > cutoff ||
            take.Available >= signal.At || take.Target == null || signal.ExtremeIds.Length == 0)
            throw new ArgumentException("Expected a protected, reserved rejection.");
        var end = End(day);
        var setup = new NasdaqResearchSimulationOutcome(take.Key, signal.At,
            take.Category == "LH" ? M5FvgDirection.Bearish : M5FvgDirection.Bullish,
            1, signal.Stop, take.Target, NasdaqResearchTradeStatus.Rejected, "Reserved")
        {
            StopPivotId = "Sweep/" + string.Join("|", signal.ExtremeIds),
            TargetReferenceIds = take.TargetIds
        };
        var slot = NasdaqResearchTradeSimulation.SessionReservation([setup], Boundary(day, new(8, 30)), end, cutoff);
        if (slot.ReservedAtUtc != signal.At) throw new ArgumentException("Invalid reservation.");
        var entry = NasdaqResearchTradeSimulation.EvaluateEntry(setup, end, cutoff, closed, false);
        return entry.EntryUtc == null ? entry : NasdaqResearchTradeSimulation.ResolveOutcome(entry, cutoff, closed);
    }
}
