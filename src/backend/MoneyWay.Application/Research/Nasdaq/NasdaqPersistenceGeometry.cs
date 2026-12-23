using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

// Non-directional closes can document protection, never an entry signal.
internal static class NasdaqPersistenceGeometry
{
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);
    private static readonly Timeframe One = new(1, TimeframeUnit.Minute);

    internal static M5StructuralStopObservation Observe(CandleSeries five, Candle mark,
        M5FvgDirection direction, string packet)
    {
        var at = mark.CloseTimeUtc;
        var bars = five.Candles.TakeWhile(c => c.CloseTimeUtc <= at).ToArray();
        if (five.Timeframe != Five || mark.Timeframe != One || mark.ProviderId != five.ProviderId ||
            mark.Symbol != five.Symbol || at.Offset != TimeSpan.Zero || bars.Length < 3 ||
            bars[^1].CloseTimeUtc.AddMinutes(5) <= at || bars.Where((c, i) =>
                c.OpenTimeUtc != bars[0].OpenTimeUtc.AddMinutes(i * 5) ||
                c.CloseTimeUtc != c.OpenTimeUtc.AddMinutes(5)).Any())
            throw new ArgumentException("Incomplete closed M5 prefix.");
        var profile = NasdaqConditionalH1TradeSimulation.StopProfile;
        var pivots = new List<M5StructuralPivot>();
        foreach (var (bar, confirmed, high, low) in StrictConfirmedPivots.Find(bars, profile.LeftBars, profile.RightBars))
        {
            if (high) Add(M5StructuralPivotKind.High, bar.High);
            if (low) Add(M5StructuralPivotKind.Low, bar.Low);
            void Add(M5StructuralPivotKind kind, decimal price) => pivots.Add(new(
                FormattableString.Invariant($"{five.ProviderId.Value}/{five.Symbol.Value}/{profile.Id}/{kind}/{bar.OpenTimeUtc:O}"),
                kind, price, bar.OpenTimeUtc, bar.CloseTimeUtc, confirmed, profile.Id, high && low));
        }
        return new(direction, new(mark), profile, packet, bars.Length, bars[0].OpenTimeUtc, [],
            EvaluateM5StructuralStopLossCandidateUseCase.Classify(pivots), [], null, null, null,
            M5StructuralStopOutcome.WaitingForM1Realignment, "DiagnosticMarkOnly");
    }

    internal static ExitChoice Diagnostic(M5StructuralStopObservation observation, CandleSeries five,
        CandleSeries one, M5StructuralPivot pivot)
    {
        var at = observation.AsOfUtc;
        var buy = observation.Direction == M5FvgDirection.Bullish;
        var levels = NasdaqStructuralTakeProfitCandidate.Swings(observation, five, []).Candidates.Select(x =>
        {
            var p = x.Pivot!;
            var status = NasdaqActiveStructuralTarget.ObserveContact(five, one, p.ExtremeCloseUtc, at, p.Price, buy);
            var hit = one.Candles.FirstOrDefault(c => c.OpenTimeUtc >= p.ExtremeCloseUtc && c.CloseTimeUtc <= at &&
                (buy ? c.High >= p.Price : c.Low <= p.Price));
            return new ExitLevel(p.Id, "M5", p.Price, p.ExtremeOpenUtc, p.ConfirmedAtUtc,
                x.FavorableDirection == true, status, hit?.CloseTimeUtc, false, []);
        });
        return NasdaqStructuralExit.Choose('B', levels, at, observation.CloseReference.Price, buy, pivot.Price, null);
    }

    internal static NasdaqIntegratedEntryReport Reprice(NasdaqIntegratedEntryReport first,
        IReadOnlyList<NasdaqDownstreamCut> timeline, NasdaqObservedCandle signal, M5StructuralPivot expected)
    {
        var path = first.Downstream;
        var branch = path.Branches.Single();
        var cut = timeline[^1];
        var direction = branch.Trigger.Direction;
        var at = cut.AsOfUtc;
        if (signal.AvailableAtUtc != at || signal.Candle.CloseTimeUtc != at || first.AsOfUtc >= at ||
            cut.Scan!.Attempts.Count(a => a.WindowEligible && a.ConfirmedAtUtc == at) != 1 ||
            timeline.Any(c => c.AsOfUtc > at || c.Evidence.Any(r => r.AvailableAtUtc > c.AsOfUtc)))
            throw new ArgumentException("A distinct, closed M1 signal is required.");
        var rows = timeline.SelectMany(c => c.Evidence).ToArray();
        var study = NasdaqStructuralExit.Inspect(path.Upstream.Day, signal.Candle, direction,
            path.Source.Target!.Selected, [], rows, cut.Provenance);
        var tp = study.Choices.Single(c => c.Arm == 'B');
        var five = new CandleSeries(signal.Candle.ProviderId, signal.Candle.Symbol, Five,
            rows.Where(r => r.Candle.Timeframe == Five).Select(r => r.Candle));
        var structure = new EvaluateM5StructuralStopLossCandidateUseCase().Execute(five, signal.Candle, direction,
            NasdaqConditionalH1TradeSimulation.StopProfile, cut.Provenance);
        var active = NasdaqActiveStructuralStop.Select(structure, five);
        var contacts = study.Levels.Where(l => tp.Ids.Contains(l.Id)).ToDictionary(l => l.Id, l => l.Status);
        if (active != expected || study.StopId != expected.Id || expected.ConfirmedAtUtc > at ||
            structure.SourceGaps.Count != 0 || contacts.Count != tp.Ids.Length ||
            contacts.Values.Any(v => v != "Untouched"))
            throw new InvalidOperationException("SL-A / TP-B disagreement.");
        var target = NasdaqStructuralTakeProfitCandidate.Swings(structure, five, []) with
        {
            TargetPrice = tp.Price, SelectedIds = tp.Ids, RewardDistancePoints = tp.Geometry?.RewardPoints,
            Outcome = tp.Ids.Length switch
            {
                0 => StructuralTargetOutcome.ReferencesUnavailable,
                1 => StructuralTargetOutcome.TargetIdentified,
                _ => StructuralTargetOutcome.TiedTargetsIdentified
            },
            ReasonCode = NasdaqStructuralExit.Id + "/B/" + tp.State
        };
        var bounded = path with { Branches = [branch with { Cuts = timeline.ToArray() }] };
        var blockers = first.Blockers.Where(b => b != first.State).ToList();
        if (tp.Geometry == null) blockers.Add(tp.State);
        return new(bounded, at, tp.State, blockers, cut, signal, structure, active, target, contacts, tp.Geometry);
    }

    // Independent audit of a possible last corrective swing. Never feeds the reclaim scan.
    internal static decimal? SwingOnly(M1CountertrendAttempt? attempt, Candle[] minutes, bool buy)
    {
        if (attempt == null || minutes.Length < 4) return null;
        var latest = minutes[^1];
        if (buy ? latest.Close <= latest.Open || latest.Close > attempt.High :
            latest.Close >= latest.Open || latest.Close < attempt.Low) return null;
        var pivot = StrictConfirmedPivots.Find(minutes[..^1], 1, 1).LastOrDefault(p =>
            (buy ? p.High : p.Low) && p.Extreme.OpenTimeUtc >= attempt.StartUtc &&
            p.Extreme.CloseTimeUtc <= attempt.EndUtc);
        if (pivot.Extreme == null || pivot.High && pivot.Low) return null;
        var price = buy ? pivot.Extreme.High : pivot.Extreme.Low;
        return (buy ? latest.Close > price : latest.Close < price) ? price : null;
    }
}
