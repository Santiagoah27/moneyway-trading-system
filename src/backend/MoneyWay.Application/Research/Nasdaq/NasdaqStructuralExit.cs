using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record ExitLevel(string Id, string Frame, decimal Price, DateTimeOffset Origin,
    DateTimeOffset Known, bool Favorable, string Status, DateTimeOffset? FirstContact, bool Extension,
    DateTimeOffset[] Sources);
public sealed record StopAudit(string Id, decimal Price, M5StructuralRelation Relation, DateTimeOffset Known,
    DateTimeOffset? Lost, bool Protective);
public sealed record ExitChoice(char Arm, decimal? Price, string[] Ids, string State, NasdaqEntryGeometry? Geometry);
public sealed record ExitStudy(DateTimeOffset At, decimal Signal, bool Buy, string? StopId, decimal? Stop,
    string StopReason, StopAudit[] Stops, decimal? PendingExtreme, ExitLevel[] Levels, ExitChoice[] Choices)
{
    public bool CanonicalAdmissionPermitted => false;
    public bool EntryAuthorized => false;
}

public static class NasdaqStructuralExit
{
    public const string Id = "EXP-NQ-STRUCTURAL-EXIT-V1";
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    private static readonly Timeframe M5 = new(5, TimeframeUnit.Minute);

    // Inputs are closed canonical Development rows. The original decision and horizon are immutable.
    public static ExitStudy Inspect(DateOnly day, Candle signal, M5FvgDirection direction,
        NasdaqConditionalLifecycleTarget? objective, IEnumerable<ContextualLiquidityReference> sessions,
        IEnumerable<NasdaqObservedCandle> input, string packet)
    {
        var at = signal.CloseTimeUtc;
        var buy = direction == M5FvgDirection.Bullish;
        if (signal.Timeframe != M1 || signal.Symbol.Value != "US100" || !Enum.IsDefined(direction) ||
            signal.ProviderId.Value != "oanda-global-markets-mt5-demo" || at.Offset != TimeSpan.Zero)
            throw new ArgumentException("Expected a nominal US100 M1 decision.");
        var rows = input.Where(r => r.AvailableAtUtc <= at && r.Candle.CloseTimeUtc <= r.AvailableAtUtc &&
            r.Candle.ProviderId == signal.ProviderId && r.Candle.Symbol == signal.Symbol &&
            !string.IsNullOrWhiteSpace(r.EvidenceId)).ToArray();
        var start = NasdaqStart(day);
        CandleSeries Series(Timeframe frame, int interval)
        {
            var bars = rows.Where(r => r.Candle.Timeframe == frame && r.Candle.OpenTimeUtc >= start)
                .OrderBy(r => r.Candle.OpenTimeUtc).ToArray();
            if (bars.Length != (int)(at - start).TotalMinutes / interval || bars.Where((r, i) =>
                r.Candle.OpenTimeUtc != start.AddMinutes(i * interval) ||
                r.Candle.CloseTimeUtc != start.AddMinutes((i + 1) * interval) ||
                r.AvailableAtUtc != r.Candle.CloseTimeUtc).Any())
                throw new ArgumentException("Incomplete or delayed Development evidence.");
            return new(signal.ProviderId, signal.Symbol, frame, bars.Select(r => r.Candle));
        }
        var one = Series(M1, 1);
        var five = Series(M5, 5);
        if (one.Candles.LastOrDefault() != signal || five.Candles.Count < 3)
            throw new ArgumentException("Unverified decision signal.");
        var structure = new EvaluateM5StructuralStopLossCandidateUseCase().Execute(five, signal, direction,
            NasdaqConditionalH1TradeSimulation.StopProfile, packet);
        var stop = NasdaqActiveStructuralStop.Select(structure, five);
        var proposal = NasdaqStructuralTakeProfitCandidate.Swings(structure, five, []);
        var classification = structure.ConfirmedSwings.ToDictionary(s => s.Pivot.Id);
        var levels = proposal.Candidates.Select(r =>
        {
            var pivot = r.Pivot!;
            var level = pivot.Price;
            var contact = NasdaqActiveStructuralTarget.ObserveContact(five, one, pivot.ExtremeCloseUtc, at, level, buy);
            var first = one.Candles.FirstOrDefault(c => c.OpenTimeUtc >= pivot.ExtremeCloseUtc &&
                (buy ? c.High >= level : c.Low <= level));
            var extension = classification[r.Id].Relation == (buy ? M5StructuralRelation.HigherHigh :
                M5StructuralRelation.LowerLow) && !pivot.SimultaneousHighAndLow;
            return new ExitLevel(r.Id, "M5", level, pivot.ExtremeOpenUtc, pivot.ConfirmedAtUtc,
                r.FavorableDirection == true, contact, first?.CloseTimeUtc, extension,
                [pivot.ExtremeOpenUtc.AddMinutes(-5), pivot.ExtremeOpenUtc, pivot.ExtremeCloseUtc]);
        }).ToList();
        foreach (var item in NasdaqSessionObjective.Inventory(day, at, signal.Close, buy, sessions, rows, packet))
        {
            var r = item.Reference;
            var frame = r.SourceTimeframe == "1h" ? "Session" : r.SourceTimeframe;
            levels.Add(new(r.Id, frame, r.Price, r.FormationAtUtc!.Value, r.AvailableAtUtc, item.Favorable,
                item.Status == "Intact" ? "Untouched" : item.Status, item.Contact?.AvailableAtUtc, false,
                r.SourceCandles.Select(c => c.OpenTimeUtc).ToArray()));
        }
        var kind = buy ? M5StructuralPivotKind.Low : M5StructuralPivotKind.High;
        var audits = structure.ConfirmedSwings.Where(s => s.Pivot.Kind == kind).Select(s =>
            new StopAudit(s.Pivot.Id, s.Pivot.Price, s.Relation, s.Pivot.ConfirmedAtUtc,
                NasdaqActiveStructuralStop.FirstAdverseClose(five.Candles, s.Pivot, buy)?.CloseTimeUtc,
                buy ? s.Pivot.Price < signal.Close : s.Pivot.Price > signal.Close)).ToArray();
        var relevant = audits.Where(s => s.Relation == (buy ? M5StructuralRelation.HigherLow :
            M5StructuralRelation.LowerHigh)).ToArray();
        var reason = stop != null ? "Active" : structure.SourceGaps.Count > 0 ? "Gap" :
            relevant.Length == 0 ? "NoConfirmedRelation" : relevant.All(s => s.Lost != null) ? "AllBroken" :
            !relevant.Last(s => s.Lost == null).Protective ? "WrongSide" : "Ambiguous";
        var last = five.Candles[^1];
        var prior = five.Candles[^2];
        decimal? pending = buy ? last.Low < prior.Low ? last.Low : null : last.High > prior.High ? last.High : null;
        var choices = "ABCDEF".Select(arm => Choose(arm, levels, at, signal.Close, buy, stop?.Price, objective)).ToArray();
        if (choices[0].Price != proposal.TargetPrice || !choices[0].Ids.SequenceEqual(proposal.SelectedIds))
            throw new InvalidOperationException("Original TP identity changed.");
        return new(at, signal.Close, buy, stop?.Id, stop?.Price, reason, audits, pending, levels.ToArray(), choices);
    }

    private static DateTimeOffset NasdaqStart(DateOnly day) =>
        new(day.Year, day.Month, day.Day, 7, 0, 0, TimeSpan.Zero); // 02:00 America/Bogota in Development

    public static ExitChoice Choose(char arm, IEnumerable<ExitLevel> inventory, DateTimeOffset at, decimal signal,
        bool buy, decimal? stop, NasdaqConditionalLifecycleTarget? objective)
    {
        var visible = inventory.Where(r => r.Known <= at && r.Favorable &&
            (buy ? r.Price > signal : r.Price < signal)).ToArray();
        var intact = visible.Where(r => r.Status == "Untouched" && r.FirstContact == null).ToArray();
        var local = intact.Where(r => r.Frame == "M5").ToArray();
        var selected = arm switch
        {
            'A' => visible.Where(r => r.Frame == "M5"),
            'B' => local,
            'C' => local.Any(r => r.Extension) ? local.Where(r => r.Extension) : local,
            'D' => local.Length > 0 ? local : intact.Where(r => r.Frame is "H1" or "H4"),
            'E' => intact.Where(r => r.Frame == "Session" && objective != null && objective.SelectedAtUtc <= at &&
                r.Price == objective.Price && objective.References.Any(x => x.Id == r.Id && x.HighSide == buy)),
            'F' => Array.Empty<ExitLevel>(),
            _ => throw new ArgumentOutOfRangeException(nameof(arm))
        };
        var group = selected.GroupBy(r => r.Price).MinBy(g => Math.Abs(g.Key - signal));
        var ids = group?.Select(r => r.Id).Order(StringComparer.Ordinal).ToArray() ?? [];
        var price = group?.Key;
        if (arm == 'E' && objective != null && ids.Length != objective.References.Count)
            return new(arm, null, [], "SessionIdentityUnavailable", null);
        if (arm == 'F' && stop.HasValue)
        {
            price = 2 * signal - stop.Value;
            ids = [Id + "/SymmetricSignalRisk"];
        }
        var state = stop == null ? "ActiveStructuralStopUnavailable" :
            price == null ? "StructuralTargetUnavailable" :
            group?.Any(r => r.Status == "Unknown") == true ? "TargetContactUnknown" :
            group?.Any(r => r.Status != "Untouched") == true ? "StructuralTargetConsumed" : "DocumentaryGeometry";
        var geometry = state == "DocumentaryGeometry" ? NasdaqIntegratedEntry.Measure(
            buy ? M5FvgDirection.Bullish : M5FvgDirection.Bearish, signal, stop!.Value, price!.Value) : null;
        if (state == "DocumentaryGeometry" && geometry == null) state = "InvalidGeometry";
        return new(arm, price, ids, state, geometry);
    }
}
