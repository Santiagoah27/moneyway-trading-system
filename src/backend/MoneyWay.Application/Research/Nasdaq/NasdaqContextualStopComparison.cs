using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record StopDelay(DateTimeOffset Open, decimal Wick, DateTimeOffset At, bool SameSeed);
public sealed record ContextualStopWait(StopDelay? First, int? Minutes, DateTimeOffset Through,
    DateTimeOffset? Target, DateTimeOffset? Opposite, DateTimeOffset? TriggerLoss,
    DateTimeOffset? SupportLoss, DateTimeOffset? B1Loss, DateTimeOffset? B2Loss)
{
    public bool ProtectionUnavailableAtFirstRealignment => true;
    public bool ProtectionBecomesAvailableLater => First != null;
    public bool EntryAuthorized => false;
}

// Adapter for the sealed Development replay. Route and management evidence stay separate.
public static class NasdaqContextualStopComparison
{
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);

    public static StopResolution Inspect(NasdaqV4Candidate candidate, NasdaqIntegratedEntryReport entry)
    {
        var source = entry.Downstream.Source;
        var branch = entry.Downstream.Branches.Single();
        var signal = entry.Signal!;
        var at = entry.AsOfUtc;
        var rows = branch.Cuts.SelectMany(c => c.Evidence).ToArray();
        var active = source.Replacement!.Anchor;
        if (candidate.Key != source.CandidateId || !candidate.Resolved ||
            source.Crossing != candidate.Reference.Crossing || active != candidate.Reference.Replacement!.Anchor ||
            candidate.Memory.CrossingStart != source.Crossing!.Candle.OpenTimeUtc ||
            !branch.Trigger.Verified || branch.Trigger.ConfirmedAtUtc > at ||
            !source.Replacement.Claims.Any(c => c.Id == branch.Trigger.Id) ||
            entry.Decision?.Scan?.FirstRealignmentUtc != at || signal.AvailableAtUtc != at ||
            entry.SignalCloseUtc != at || !rows.Contains(signal) || !rows.Contains(source.Crossing) ||
            branch.Cuts.Any(c => c.AsOfUtc > at || c.Evidence.Any(e => e.AvailableAtUtc > c.AsOfUtc)))
            throw new ArgumentException("First realignment lineage mismatch.");
        var check = NasdaqStructuralExit.Inspect(entry.Downstream.Upstream.Day, signal.Candle,
            branch.Trigger.Direction, source.Target!.Selected, [], rows, entry.Decision.Provenance);
        var tp = check.Choices.Single(x => x.Arm == 'B');
        var result = NasdaqContextualStop.Resolve(rows, signal, branch.Trigger.Direction,
            entry.Decision.Provenance, active, candidate.Memory);
        if (result.Profiles[0].Active != entry.ActiveStop || check.StopId != entry.ActiveStop?.Id ||
            tp.Price != entry.ProposedTarget!.TargetPrice || !tp.Ids.SequenceEqual(entry.ProposedTarget.SelectedIds) ||
            tp.Geometry != entry.Geometry || tp.State != entry.State)
            throw new InvalidOperationException("V4 stop or TP-B drift.");
        return result;
    }

    internal static NasdaqIntegratedEntryReport Apply(NasdaqIntegratedEntryReport entry, ContextualStopChoice choice)
    {
        var pivot = choice.Pivot;
        if (pivot == entry.ActiveStop) return entry;
        var tp = entry.ProposedTarget!;
        if (pivot?.ConfirmedAtUtc > entry.AsOfUtc || tp.SelectedIds.Any(id =>
            entry.TargetContacts?.GetValueOrDefault(id) != "Untouched"))
            throw new ArgumentException("Late stop or unavailable TP.");
        var geometry = pivot != null && tp.TargetPrice is { } price
            ? NasdaqIntegratedEntry.Measure(entry.Structure!.Direction, entry.Signal!.Candle.Close, pivot.Price, price)
            : null;
        var state = pivot == null ? "ActiveStructuralStopUnavailable" : tp.TargetPrice == null ?
            "StructuralTargetUnavailable" : geometry == null ? "InvalidGeometry" : "DocumentaryGeometry";
        var blockers = entry.Blockers.Where(b => b != entry.State).ToList();
        if (geometry == null) blockers.Add(state);
        return entry with { ActiveStop = pivot, Geometry = geometry, State = state, Blockers = blockers,
            ProposedTarget = tp with { RewardDistancePoints = geometry?.RewardPoints,
                ReasonCode = NasdaqStructuralExit.Id + "/B/" + state } };
    }

    public static ContinuationSlot Reserve(NasdaqV4Report report, NasdaqV4Run run, NasdaqV4Market market,
        IReadOnlyDictionary<string, StopResolution> resolved, StopArm arm)
    {
        if (market.Day != report.Day || market.PacketSha256 != report.PacketSha256 ||
            !report.Runs.Contains(run)) throw new ArgumentException("Different session.");
        var decisions = run.Routes.Select(route =>
        {
            var d = route.Decision;
            if (d.Entry == null) return d;
            var result = resolved[d.Key];
            if (result.AsOfUtc != d.Entry.AsOfUtc) throw new ArgumentException("Different decision cut.");
            var entry = Apply(d.Entry, result.Choices.Single(c => c.Arm == arm));
            return d with { State = entry.State, Entry = entry };
        }).ToArray();
        var lanes = run.Routes.Zip(decisions, (r, d) => new IntegratedExperimentLane(
            r.Key, r.Objective, r.SelectedAt, null, d.Entry?.Downstream, d.Entry, null, d.State)).ToArray();
        var control = run.Objective == NasdaqV4Objective.A ? NasdaqIntegratedArm.B : NasdaqIntegratedArm.C;
        var from = report.Preparation.AsOfUtc.AddHours(-6);
        var management = market.M1.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= report.AsOfUtc)
            .Concat(market.M5.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc < report.ExclusiveEndUtc &&
                c.CloseTimeUtc <= report.AsOfUtc)).Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc,
                FormattableString.Invariant($"{c.Timeframe}/{c.OpenTimeUtc:O}"))).ToArray();
        return NasdaqOptionalContinuation.Reserve(report.Day, report.Preparation,
            report.Candidates.Select(c => c.Gate).ToArray(), new(control, lanes, null), decisions, management,
            report.AsOfUtc, false, NasdaqIntegratedV4.Closing(report.Window));
    }

    // Confirmation of the next 1/1 swing relative to its immediate predecessor.
    // No synthetic M1 signal, no relabeling of the original prefix.
    internal static StopDelay? Later(Candle[] bars, bool buy, decimal signal, DateTimeOffset at, DateTimeOffset end)
    {
        var visible = bars.TakeWhile(c => c.CloseTimeUtc < end).ToArray();
        decimal Wick(Candle c) => buy ? c.Low : c.High;
        decimal? previous = null;
        foreach (var (bar, confirmed, high, low) in StrictConfirmedPivots.Find(visible, 1, 1))
        {
            if (!(buy ? low : high)) continue;
            var price = Wick(bar);
            if (confirmed > at && previous is { } p &&
                (buy ? p < price && price < signal : p > price && price > signal))
                return new(bar.OpenTimeUtc, price, confirmed, bar.CloseTimeUtc <= at);
            previous = price;
        }
        return null;
    }

    public static ContextualStopWait Diagnose(NasdaqIntegratedEntryReport entry, NasdaqIntegratedPrefix[] prefixes,
        DateTimeOffset end, ScOriginBinding? origin)
    {
        if (entry.ActiveStop != null || entry.State != "ActiveStructuralStopUnavailable")
            throw new ArgumentException("Expected a blocked control.");
        var at = entry.AsOfUtc;
        var branch = entry.Downstream.Branches.Single();
        var source = entry.Downstream.Source;
        var upstream = entry.Downstream.Upstream;
        var start = upstream.Steps[^1];
        var scope = prefixes.Where(p => p.Sequence >= start.Sequence && p.AsOfUtc < end).ToArray();
        var rows = scope[^1].Rows;
        if (scope[^1].AsOfUtc != end.AddMinutes(-1) || scope.Where((p, i) =>
            p.AsOfUtc != start.AsOfUtc.AddMinutes(i) || p.Provenance != start.Provenance).Any() ||
            rows.Any(r => r.AvailableAtUtc != r.Candle.CloseTimeUtc))
            throw new ArgumentException("Incomplete diagnostics.");
        var first = Later(rows.Where(r => r.Candle.Timeframe == Five).Select(r => r.Candle)
            .OrderBy(c => c.OpenTimeUtc).ToArray(), branch.Trigger.Direction == M5FvgDirection.Bullish,
            entry.Signal!.Candle.Close, at, end);
        var through = first?.At ?? scope[^1].AsOfUtc;
        var follow = NasdaqIntegratedDownstream.Run(upstream, source.Category, scope, through);
        if (follow.Stop != "AsOfUtc") throw new InvalidOperationException(follow.Stop);
        var cuts = follow.Branches.Single().Cuts.Where(c => c.AsOfUtc > at).ToArray();
        var support = entry.Decision!.Continuation?.Formation.Id;
        DateTimeOffset? Lost(ScOriginPolicy policy) => origin == null ? null :
            NasdaqScOrigin.Evaluate(origin, policy, rows, through, alignment: at).Lost;
        return new(first, first == null ? null : (int)(first.At - at).TotalMinutes, through,
            cuts.FirstOrDefault(c => c.TargetContact != null)?.AsOfUtc,
            cuts.FirstOrDefault(c => c.OppositeTake != null)?.AsOfUtc,
            cuts.FirstOrDefault(c => c.Origin?.InvalidationUtc <= c.AsOfUtc ||
                c.Origin?.EvidenceLimitedAtUtc <= c.AsOfUtc)?.AsOfUtc,
            support == null ? null : cuts.FirstOrDefault(c =>
                NasdaqOptionalContinuation.SupportBlocker(c, support, false) != null)?.AsOfUtc,
            Lost(ScOriginPolicy.B1), Lost(ScOriginPolicy.B2));
    }
}
