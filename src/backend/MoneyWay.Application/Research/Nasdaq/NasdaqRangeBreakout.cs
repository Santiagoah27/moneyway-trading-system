using MoneyWay.Application.MarketData.Candles;
using MoneyWay.Application.MarketData.Replay;
using MoneyWay.Application.StrategyDefinitions.Nasdaq;
using MoneyWay.Application.StrategyReplay;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqOptionalContinuation;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record BreakoutRange(string HighId, decimal High, string LowId, decimal Low,
    DateTimeOffset Available, DateTimeOffset ExclusiveEnd)
{
    public decimal Width => High - Low;
}

public sealed record BreakoutEvent(string Key, string Category, string Reference, string Minute,
    DateTimeOffset CrossAvailable, NasdaqLiquidityPriceRelation Relation, string Five,
    DateTimeOffset At, decimal Close, decimal BarRange, string[] CounterBodies, string[] FvgIds)
{
    public bool Buy => Category == "LH";
}

public sealed record BreakoutProtection(string Status, M5StructuralPivot? Pivot,
    M5StructuralPivot? Previous, M5StructuralRelation? LatestRelation);
public sealed record BreakoutTarget(string Status, decimal? Price, string[] Ids,
    string[] Categories, DateTimeOffset[] Available);
public sealed record BreakoutDecision(DateTimeOffset AsOfUtc, string State, BreakoutRange Range,
    string[] PreWindow, int Crossings, BreakoutEvent? Signal = null, BreakoutProtection? Protection = null,
    BreakoutTarget? Target = null, IntegratedH4Gate? Context = null)
{
    public bool Reserved => State == "Reserved";
}

public sealed record BreakoutReport(DateOnly Day, string Dataset, string PacketSha256, DateTimeOffset Horizon,
    BreakoutDecision Decision, NasdaqResearchSimulationOutcome? Outcome, NasdaqResearchPriceExcursion? Excursion)
{
    public string CandidateId => NasdaqRangeBreakout.Id;
    public bool BrokerExecution => false;
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public decimal? NetR => null;
}

// Independent Development experiment. No Standard trigger, WF2 fact or broker connection.
public static class NasdaqRangeBreakout
{
    public const string Id = "EXP-NQ-RANGE-BREAKOUT-CONTINUATION-V1";
    private static readonly Timeframe Minute = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe Hour = new(1, TimeframeUnit.Hour);
    private static DateTimeOffset End(DateOnly day) => Boundary(day, new(11, 0));

    public static BreakoutReport Replay(NasdaqV4Market market, DateTimeOffset asOfUtc,
        Func<StrategyReplayContext, NasdaqIntegratedPrefix> project)
    {
        var day = market.Day;
        var prep = Boundary(day, new(8, 0));
        var start = prep.AddHours(-6);
        var limit = End(day).AddMinutes(-1);
        if (asOfUtc.Offset != TimeSpan.Zero || asOfUtc.Ticks % TimeSpan.TicksPerMinute != 0 ||
            asOfUtc < prep || asOfUtc > prep.AddHours(16) || market.PacketSha256.Length != 64 ||
            !market.PacketSha256.All(char.IsAsciiHexDigit) ||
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
        if (hour.Candles.Count != 15 || one.Candles.Count != (through - start).TotalMinutes ||
            five.Candles.Count != one.Candles.Count / 5) throw new ArgumentException("Missing closed bars.");
        var inventory = hour.Candles.Concat(five.Candles).Concat(one.Candles)
            .ToDictionary(c => (c.Timeframe, c.OpenTimeUtc));
        var cursor = new CanonicalMultiTimeframeReplayCursor([hour, five, one, four]);
        var contexts = new CreateStrategyReplayContextUseCase();
        BreakoutDecision? decision = null;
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
            if (decision.Signal is { } signal)
            {
                var cut = NasdaqIntegratedComparisonV3.Observe(market.Dataset, day, at, prefix.Episode,
                    new(signal.Buy ? H4ResearchDirection.Buy : H4ResearchDirection.Sell, at, signal.Key));
                var gate = new IntegratedH4Gate(signal.Key, signal.Buy ? H4ResearchDirection.Buy : H4ResearchDirection.Sell,
                    cut, NasdaqIntegratedComparisonV3.Decide(cut));
                var higher = four.Candles.Where(c => c.CloseTimeUtc <= at).Select(c =>
                    new NasdaqObservedCandle(c, c.CloseTimeUtc, FormattableString.Invariant($"H4/{c.OpenTimeUtc:O}")));
                var inventoryAtClose = NasdaqSessionObjective.Inventory(day, at, signal.Close, signal.Buy,
                    levels, prefix.Rows.Concat(higher), market.PacketSha256);
                var choice = NasdaqSessionObjective.Select('D', inventoryAtClose, signal.Close, at, Boundary(day, new(8, 30)));
                decision = Bind(decision, choice) with { Context = gate };
                break;
            }
            if (decision.State == "AmbiguousBreakout") break;
        }
        if (decision == null || decision.AsOfUtc < through && decision.State == "Waiting")
            throw new ArgumentException("Missing decision prefix.");
        var closed = NasdaqResearchTradeSimulation.ReadClosedMinutes(market.M1, asOfUtc);
        var outcome = decision.Reserved ? Settle(day, decision, asOfUtc, closed) : null;
        var excursion = outcome?.EntryUtc == null ? null :
            NasdaqResearchTradeDiagnostics.MeasureExcursion(outcome, asOfUtc, closed);
        return new(day, market.Dataset, market.PacketSha256, asOfUtc, decision, outcome, excursion);
    }

    // Called in chronological order. Only the current closed M5 can create a signal.
    internal static BreakoutDecision Inspect(DateOnly day, DateTimeOffset at, ContextualLiquidityReference[] levels,
        IReadOnlyList<NasdaqObservedCandle> rows, string packet)
    {
        var opening = Boundary(day, new(8, 30));
        var end = End(day);
        if (at >= end || at.Offset != TimeSpan.Zero || at.Ticks % TimeSpan.TicksPerMinute != 0 ||
            levels.Length != 4 || !levels.Select(x => x.Category).ToHashSet().SetEquals(["AH", "AL", "LH", "LL"]) ||
            levels.Select(x => x.Id).Distinct().Count() != 4 ||
            levels.Any(r => r.OperatingDate != day || !r.Provenance.StartsWith(packet + " | ", StringComparison.Ordinal) ||
                r.AvailableAtUtc > at || r.CoverageStatus != "Complete"))
            throw new ArgumentException("Invalid acquisition cut or reference.");
        var high = levels.Single(x => x.Category == "LH");
        var low = levels.Single(x => x.Category == "LL");
        if (high.Price <= low.Price || !high.HighSide || low.HighSide || high.AvailableAtUtc != low.AvailableAtUtc)
            throw new ArgumentException("Invalid London range.");
        var range = new BreakoutRange(high.Id, high.Price, low.Id, low.Price, high.AvailableAtUtc, end);
        if (at <= opening) return new(at, "Waiting", range, [], 0);
        var visible = rows.Where(x => x.AvailableAtUtc <= at && x.Candle.CloseTimeUtc == x.AvailableAtUtc &&
            x.Candle.Timeframe.Unit == TimeframeUnit.Minute).ToArray();
        var report = NasdaqObservableLiquidityCrossingCandidate.Compare(new("oanda-global-markets-mt5-demo"),
            new("US100"), opening, end, at, levels.Where(l => l.Category is "LH" or "LL")
                .Select(l => new NasdaqLiquidityLevel(l.Id, l.Price, l.HighSide)).ToArray(), visible, []);
        if (!report.BaselineEvidence.CompleteWindowCoverage || !report.BaselineEvidence.M1M5AggregationMatches)
            throw new ArgumentException("Missing or inconsistent closed evidence.");
        var observations = report.Contrasts.SelectMany(x => x.Evidence.Observations.Select(o =>
            (Level: x.Evidence.Level, Row: o))).ToArray();
        var prior = observations.Where(x => x.Row.Relation == NasdaqLiquidityPriceRelation.PreWindowExceedance)
            .Select(x => x.Level.Id).Order(StringComparer.Ordinal).ToArray();
        var crosses = observations.Where(x => x.Row.Relation is NasdaqLiquidityPriceRelation.NewCrossing
            or NasdaqLiquidityPriceRelation.ReturnAndNewCrossing).OrderBy(x => x.Row.Evidence.AvailableAtUtc).ToArray();
        var waiting = new BreakoutDecision(at, at == end.AddMinutes(-1) ? "NoConfirmedBreakout" : "Waiting",
            range, prior, crosses.Length);
        if (at.Minute % 5 != 0) return waiting;
        var bar = visible.Single(x => x.Candle.Timeframe == Five && x.AvailableAtUtc == at);
        var close = bar.Candle.Close;
        if (low.Price <= close && close <= high.Price) return waiting;
        var buy = close > high.Price;
        var current = crosses.Where(x => x.Row.Evidence.Candle.OpenTimeUtc >= bar.Candle.OpenTimeUtc).ToArray();
        var match = current.FirstOrDefault(x => x.Level.IsHigh == buy);
        if (match.Row == null) return waiting;
        if (current.Any(x => x.Level.IsHigh != buy)) return waiting with { State = "AmbiguousBreakout" };
        var take = match.Row.Evidence;
        var key = FormattableString.Invariant($"{day:yyyyMMdd}/{match.Level.Id}/{take.EvidenceId}/{bar.EvidenceId}");
        var five = new CandleSeries(bar.Candle.ProviderId, bar.Candle.Symbol, Five,
            visible.Where(x => x.Candle.Timeframe == Five).Select(x => x.Candle).OrderBy(c => c.OpenTimeUtc));
        var zones = new EvaluateM5FvgCandidateUseCase().Execute(new(five, five.Candles[0].OpenTimeUtc, at,
            M5FvgProfile.GeometryOnly, packet));
        if (zones.SourceGaps.Count > 0) throw new ArgumentException("Gap in M5 structure.");
        var direction = buy ? M5FvgDirection.Bullish : M5FvgDirection.Bearish;
        var opposite = buy ? CandleBodyDirection.Bearish : CandleBodyDirection.Bullish;
        var classifier = new CandleBodyDirectionCalculator();
        var counter = visible.Where(r => r.Candle.Timeframe == Minute && r.AvailableAtUtc > take.AvailableAtUtc &&
            classifier.Evaluate(r.Candle) == opposite).OrderBy(r => r.AvailableAtUtc).Select(r => r.EvidenceId).ToArray();
        var signal = new BreakoutEvent(key, buy ? "LH" : "LL", match.Level.Id, take.EvidenceId,
            take.AvailableAtUtc, match.Row.Relation, bar.EvidenceId, at, close, bar.Candle.High - bar.Candle.Low,
            counter, zones.Zones.Where(z => z.Formation.FormationUtc == at && z.Formation.OriginalDirection == direction)
                .Select(z => z.Formation.Id).ToArray());
        return waiting with { State = "Confirmed", Signal = signal, Protection = Protect(five, buy) };
    }

    // Reuse SL-A below its M1 realignment adapter. The observed reference is the M5 close itself.
    internal static BreakoutProtection Protect(CandleSeries five, bool buy)
    {
        var profile = NasdaqConditionalH1TradeSimulation.StopProfile;
        var kind = buy ? M5StructuralPivotKind.Low : M5StructuralPivotKind.High;
        var required = buy ? M5StructuralRelation.HigherLow : M5StructuralRelation.LowerHigh;
        var bars = five.Candles;
        var pivots = StrictConfirmedPivots.Find(bars, profile.LeftBars, profile.RightBars)
            .Where(p => buy ? p.Low : p.High).Select(p => new M5StructuralPivot(
                FormattableString.Invariant($"{five.ProviderId.Value}/{five.Symbol.Value}/{profile.Id}/{kind}/{p.Extreme.OpenTimeUtc:O}"),
                kind, buy ? p.Extreme.Low : p.Extreme.High, p.Extreme.OpenTimeUtc, p.Extreme.CloseTimeUtc,
                p.ConfirmedAtUtc, profile.Id, p.High && p.Low));
        var swings = EvaluateM5StructuralStopLossCandidateUseCase.Classify(pivots);
        var relation = swings.LastOrDefault()?.Relation;
        var latest = EvaluateM5StructuralStopLossCandidateUseCase.Latest(swings.Where(s =>
            NasdaqActiveStructuralStop.FirstAdverseClose(bars, s.Pivot, buy) == null), required);
        if (latest.Count == 0)
            return new(swings.Any(s => s.Relation == required) ? "AllBroken" : "MissingRelation", null, null, relation);
        if (latest.Count != 1 || latest[0].Relation != required || latest[0].Previous.Count != 1)
            return new("Ambiguous", null, null, relation);
        var pivot = latest[0].Pivot;
        var valid = buy ? pivot.Price < bars[^1].Close : pivot.Price > bars[^1].Close;
        return new(valid ? "Active" : "WrongSide", pivot, latest[0].Previous.Single(), relation);
    }

    internal static BreakoutDecision Bind(BreakoutDecision decision, ObjectiveChoice choice)
    {
        var signal = decision.Signal!;
        var protection = decision.Protection!;
        var selected = choice.Selected;
        var refs = selected?.References ?? [];
        if (selected != null && (selected.SelectedAtUtc != signal.At || refs.Count == 0 ||
            refs.Any(r => r.Price != selected.Price || r.AvailableAtUtc > signal.At || r.HighSide != signal.Buy)))
            throw new ArgumentException("Invalid target identity or availability.");
        var target = new BreakoutTarget(choice.Status, selected?.Price, refs.Select(r => r.Id).ToArray(),
            refs.Select(r => r.Category).ToArray(), refs.Select(r => r.AvailableAtUtc).ToArray());
        var state = protection.Status != "Active" ? "NoProtection" : target.Price == null ? "NoTarget" :
            (signal.Buy ? protection.Pivot!.Price < signal.Close && signal.Close < target.Price :
                protection.Pivot!.Price > signal.Close && signal.Close > target.Price) ? "Reserved" : "InvalidGeometry";
        return decision with { State = state, Target = target };
    }

    internal static NasdaqResearchSimulationOutcome Settle(DateOnly day, BreakoutDecision decision, DateTimeOffset cutoff,
        IReadOnlyDictionary<DateTimeOffset, Candle> closed)
    {
        var signal = decision.Signal!;
        var pivot = decision.Protection!.Pivot!;
        if (!decision.Reserved || signal.At != decision.AsOfUtc || signal.At > cutoff ||
            pivot.ConfirmedAtUtc > signal.At || decision.Target?.Price == null || decision.Target.Ids.Length == 0)
            throw new ArgumentException("Expected a protected, reserved breakout.");
        var end = End(day);
        var setup = new NasdaqResearchSimulationOutcome(signal.Key, signal.At,
            signal.Buy ? M5FvgDirection.Bullish : M5FvgDirection.Bearish, 1, pivot.Price,
            decision.Target.Price, NasdaqResearchTradeStatus.Rejected, "Reserved")
        {
            StopPivotId = pivot.Id,
            TargetReferenceIds = decision.Target.Ids
        };
        var slot = NasdaqResearchTradeSimulation.SessionReservation([setup], Boundary(day, new(8, 30)), end, cutoff);
        if (slot.ReservedAtUtc != signal.At) throw new ArgumentException("Invalid reservation.");
        var entry = NasdaqResearchTradeSimulation.EvaluateEntry(setup, end, cutoff, closed, false);
        return entry.EntryUtc == null ? entry : NasdaqResearchTradeSimulation.ResolveOutcome(entry, cutoff, closed);
    }
}
