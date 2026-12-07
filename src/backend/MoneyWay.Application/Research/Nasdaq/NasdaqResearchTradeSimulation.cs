using MoneyWay.Application.MarketData.PriceLevels;
using MoneyWay.Application.MarketData.Replay;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqResearchTradeStatus { Rejected, Unresolved, Incomplete, TakeProfit, StopLoss }

public sealed record NasdaqResearchSimulationOutcome(string RealignmentId, DateTimeOffset AvailableAtUtc,
    M5FvgDirection Direction, int SupportingPathCount, decimal? Stop, decimal? Target, NasdaqResearchTradeStatus Status,
    string Reason, DateTimeOffset? EntryUtc = null, decimal? EntryPrice = null,
    DateTimeOffset? ExitEvidenceCloseUtc = null, decimal? ExitPrice = null, decimal? GrossR = null)
{
    public DateTimeOffset? EntryEvidenceCloseUtc { get; init; }
    public string? StopPivotId { get; init; }
    public IReadOnlyList<string> TargetReferenceIds { get; init; } = [];
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<NasdaqTargetEvidence>? TargetEvidence { get; init; }
}

public sealed record NasdaqResearchSimulationLane(string StopProfile, StructuralTargetPolicy TargetPolicy,
    IReadOnlyList<NasdaqResearchSimulationOutcome> Outcomes);

public sealed record NasdaqResearchSimulationArm(string Arm, int RealignmentCandidates, int CompleteReferenceSetups, int DuplicatePathAssociations,
    IReadOnlyList<NasdaqResearchSimulationLane> Lanes);

public sealed record NasdaqResearchSimulationMetrics(int Setups, int Executable, int Rejected, int Unresolved,
    int Incomplete, int TakeProfit, int StopLoss, decimal? SettledGrossR, decimal? SettledExpectancyR,
    decimal? SettledWinRate, decimal? SettledProfitFactor, decimal? SettledMaxDrawdownR);

/// <summary>Applies a bounded fill hypothesis to the existing research geometry and closed M1 evidence.</summary>
public static class NasdaqResearchTradeSimulation
{
    public const string CandidateId = "EXP-NQ-M1-DELAYED-OPEN-BRACKET-V1";
    public const string Version = "1.0.0";
    public const string NextOpenCandidateId = "EXP-NQ-M1-BOUNDARY-OPEN-BRACKET-V1";
    public const string NextOpenVersion = "1.0.0";
    private static readonly Timeframe M1 = new(1, TimeframeUnit.Minute);
    internal static readonly TimeSpan Minute = TimeSpan.FromMinutes(1);

    internal sealed record Setup(NasdaqResearchSimulationOutcome Outcome, M5StructuralPivot? SelectedStop, bool InFrozenSetupSet = true);
    internal sealed record Lane(string StopProfile, StructuralTargetPolicy TargetPolicy, IReadOnlyList<Setup> Setups);
    internal sealed record Arm(string Id, int Realignments, int DuplicatePaths, IReadOnlyList<Lane> Lanes);

    public static IReadOnlyList<NasdaqResearchSimulationArm> Execute(NasdaqH4ScenarioComparison comparison, CandleSeries m1) =>
        Execute(comparison, m1, nextBarOpen: false);

    public static IReadOnlyList<NasdaqResearchSimulationArm> ExecuteNextBarOpen(NasdaqH4ScenarioComparison comparison, CandleSeries m1) =>
        Execute(comparison, m1, nextBarOpen: true);

    internal static IReadOnlyList<NasdaqResearchSimulationArm> ExecuteWithRequiredFvg(NasdaqH4ScenarioComparison comparison,
        CandleSeries m1, IReadOnlyList<NasdaqResearchFvgArm> evidence, bool nextBarOpen,
        CandleSeries? activeStopSource = null, NasdaqActiveStructuralTarget? activeTarget = null)
    {
        var qualified = evidence.ToDictionary(arm => arm.Arm, arm => arm.ConfirmedSetupIds(), StringComparer.Ordinal);
        return Execute(comparison, m1, nextBarOpen, qualified, activeStopSource, activeTarget);
    }

    public static IReadOnlyList<NasdaqResearchSimulationArm> ExecuteResearchComposition(
        NasdaqH4ScenarioComparison comparison, CandleSeries m1, bool nextBarOpen,
        IReadOnlyList<NasdaqResearchFvgArm>? requiredFvg, CandleSeries? activeStopSource,
        NasdaqActiveStructuralTarget? activeTarget)
    {
        if (activeTarget is not null && activeStopSource is null)
            throw new ArgumentException("The structural target comparison requires the active stop component.", nameof(activeStopSource));
        return requiredFvg is null
            ? Execute(comparison, m1, nextBarOpen, activeStopSource: activeStopSource, activeTarget: activeTarget)
            : ExecuteWithRequiredFvg(comparison, m1, requiredFvg, nextBarOpen, activeStopSource, activeTarget);
    }

    public static IReadOnlyList<NasdaqResearchSimulationArm> ExecuteWithActiveStop(NasdaqH4ScenarioComparison comparison,
        CandleSeries m1, CandleSeries m5, bool nextBarOpen) => Execute(comparison, m1, nextBarOpen, activeStopSource: m5);

    public static IReadOnlyList<NasdaqResearchSimulationArm> ExecuteWithActiveTarget(NasdaqH4ScenarioComparison comparison,
        CandleSeries m1, CandleSeries m5, bool nextBarOpen, NasdaqActiveStructuralTarget target) =>
        Execute(comparison, m1, nextBarOpen, activeStopSource: m5, activeTarget: target);

    private static IReadOnlyList<NasdaqResearchSimulationArm> Execute(NasdaqH4ScenarioComparison comparison, CandleSeries m1,
        bool nextBarOpen, IReadOnlyDictionary<string, IReadOnlySet<string>>? requiredFvg = null, CandleSeries? activeStopSource = null,
        NasdaqActiveStructuralTarget? activeTarget = null)
    {
        var report = comparison.Baseline;
        if (m1.Timeframe != M1 || m1.ProviderId.Value != report.Provider || m1.Symbol.Value != report.Instrument)
            throw new ArgumentException("Execution evidence must match the original M1 research series.", nameof(m1));
        var cutoff = report.ReplayCutoff.RequestedUtc;
        var window = report.Window.Candidate!;
        var closed = ReadClosedMinutes(m1, cutoff);

        return Project(comparison, activeStopSource, activeTarget).Select(arm =>
            new NasdaqResearchSimulationArm(arm.Id, arm.Realignments, arm.Lanes[0].Setups.Count, arm.DuplicatePaths,
                arm.Lanes.Select(lane => new NasdaqResearchSimulationLane(lane.StopProfile, lane.TargetPolicy,
                    EvaluateLane(lane.Setups.Select(setup => setup.Outcome).ToArray(), window.StartUtc, window.EndUtc,
                        cutoff, closed, nextBarOpen, requiredFvg?[arm.Id]))).ToArray())).ToArray();
    }

    internal static IReadOnlyList<Arm> Project(NasdaqH4ScenarioComparison comparison,
        CandleSeries? activeStopSource, NasdaqActiveStructuralTarget? activeTarget, bool includeIncompleteGeometry = false)
    {
        var report = comparison.Baseline;
        return report.Arms.Select(arm => ProjectArm(arm.Id, arm))
            .Concat(comparison.ScenarioArms.Select(arm => ProjectArm("ScenarioContext/" + arm.Progression.Id, arm.Progression))).ToArray();

        Arm ProjectArm(string id, NasdaqH4LiquidityArm arm)
        {
            var setups = arm.Paths.Where(path => path.StructuralSl && path.StructuralTp ||
                    includeIncompleteGeometry && path.MarketRealignmentId is not null)
                .GroupBy(path => path.MarketRealignmentId!, StringComparer.Ordinal)
                .Select(group => (Id: group.Key, Geometry: report.GeometryByMarketRealignmentId[group.Key],
                    Paths: group.Count(), CompletePaths: group.Count(path => path.StructuralSl && path.StructuralTp)))
                .OrderBy(item => item.Geometry.Stops[0].AsOfUtc).ThenBy(item => item.Id, StringComparer.Ordinal).ToArray();
            var lanes = from stopProfile in M5StructuralPivotProfile.Initial
                        from targetPolicy in activeTarget is null ? Enum.GetValues<StructuralTargetPolicy>() : [StructuralTargetPolicy.NearestAuditedSessionExtreme]
                        select new Lane(stopProfile.Id, targetPolicy, setups.Select(setup =>
                        {
                            var stop = setup.Geometry.Stops.Single(item => item.Profile == stopProfile);
                            var target = setup.Geometry.Targets.Single(item => item.Profile.Policy == targetPolicy &&
                                (item.Profile.PivotProfile is null || item.Profile.PivotProfile == stopProfile));
                            var selected = activeStopSource is null
                                ? stop.OnProtectiveSide == true ? stop.Selected?.Pivot : null
                                : NasdaqActiveStructuralStop.Select(stop, activeStopSource);
                            var targetSelection = activeTarget?.Select(setup.Geometry, stop);
                            var outcome = new NasdaqResearchSimulationOutcome(setup.Id, stop.AsOfUtc, stop.Direction,
                                setup.CompletePaths > 0 ? setup.CompletePaths : setup.Paths,
                                selected?.Price, targetSelection is null ? target.TargetPrice : targetSelection.Price,
                                NasdaqResearchTradeStatus.Rejected, activeStopSource is not null && selected is null
                                    ? "ActiveProtectiveStopUnavailable" : targetSelection is { Price: null }
                                        ? "ActiveStructuralTargetUnavailable" : "GeometryUnavailableForProfile")
                            {
                                StopPivotId = selected?.Id,
                                TargetReferenceIds = targetSelection?.Ids ?? target.SelectedIds,
                                TargetEvidence = targetSelection?.Evidence
                            };
                            return new Setup(outcome, selected, setup.CompletePaths > 0);
                        }).ToArray());
            return new(id, arm.Realignments, setups.Sum(setup => Math.Max(0, setup.CompletePaths - 1)), lanes.ToArray());
        }
    }

    internal static IReadOnlyDictionary<DateTimeOffset, Candle> ReadClosedMinutes(CandleSeries m1, DateTimeOffset cutoff)
    {
        var closed = new Dictionary<DateTimeOffset, Candle>();
        var cursor = new CanonicalMultiTimeframeReplayCursor([m1]);
        while (cursor.TryAdvance(out var frame) && frame!.AsOfUtc <= cutoff)
        {
            var candle = frame.FramesByTimeframe[M1].CurrentCandle;
            if (candle.CloseTimeUtc - candle.OpenTimeUtc != Minute)
                throw new ArgumentException("Execution requires exact M1 intervals.", nameof(m1));
            closed.Add(candle.OpenTimeUtc, candle);
        }
        return closed;
    }

    internal static NasdaqResearchSimulationOutcome[] EvaluateLane(IReadOnlyList<NasdaqResearchSimulationOutcome> setups,
        DateTimeOffset windowStart, DateTimeOffset windowEnd, DateTimeOffset cutoff,
        IReadOnlyDictionary<DateTimeOffset, Candle> closed, bool nextBarOpen = false, IReadOnlySet<string>? requiredFvg = null,
        Func<NasdaqResearchSimulationOutcome, string?>? rejectBeforeExit = null)
    {
        var reservation = SessionReservation(setups, windowStart, windowEnd, cutoff);
        var first = reservation.ReservedAtUtc;
        var tied = reservation.FirstCandidateIds.Count > 1;
        return setups.Select(setup =>
        {
            if (setup.Stop is null || setup.Target is null) return setup;
            if (!InEntryWindow(setup, windowStart, windowEnd, cutoff))
                return setup with { Reason = "SetupOutsideVisibleEntryWindow" };
            if (setup.AvailableAtUtc != first) return setup with { Reason = "SessionSlotReservedByEarlierSetup" };
            if (tied) return setup with { Status = NasdaqResearchTradeStatus.Unresolved, Reason = "SimultaneousSetupCandidates" };
            if (!FvgConfirmed(setup, requiredFvg))
                return setup with { Reason = "RequiredContinuationFvgUnavailableAtRealignment" };
            var entry = EvaluateEntry(setup, windowEnd, cutoff, closed, nextBarOpen);
            if (!entry.EntryUtc.HasValue) return entry;
            var rejection = rejectBeforeExit?.Invoke(entry);
            return rejection is null ? ResolveOutcome(entry, cutoff, closed) : setup with { Reason = rejection };
        }).ToArray();
    }

    internal static NasdaqResearchSessionReservation SessionReservation(
        IReadOnlyList<NasdaqResearchSimulationOutcome> setups, DateTimeOffset windowStart, DateTimeOffset windowEnd, DateTimeOffset cutoff)
    {
        var eligible = setups.Where(setup => setup.Stop is not null && setup.Target is not null &&
            InEntryWindow(setup, windowStart, windowEnd, cutoff)).ToArray();
        var first = eligible.Select(setup => (DateTimeOffset?)setup.AvailableAtUtc).Min();
        return new(first, eligible.Where(setup => setup.AvailableAtUtc == first).Select(setup => setup.RealignmentId).ToArray());
    }

    internal static bool InEntryWindow(NasdaqResearchSimulationOutcome setup, DateTimeOffset start, DateTimeOffset end, DateTimeOffset cutoff) =>
        setup.AvailableAtUtc >= start && setup.AvailableAtUtc < end && setup.AvailableAtUtc <= cutoff;

    internal static bool FvgConfirmed(NasdaqResearchSimulationOutcome setup, IReadOnlySet<string>? requiredFvg) =>
        requiredFvg is null || requiredFvg.Contains(setup.RealignmentId);

    internal static NasdaqResearchSimulationOutcome EvaluateEntry(NasdaqResearchSimulationOutcome setup,
        DateTimeOffset windowEnd, DateTimeOffset cutoff, IReadOnlyDictionary<DateTimeOffset, Candle> closed, bool nextBarOpen)
    {
        var stop = setup.Stop!.Value;
        var target = setup.Target!.Value;
        var buy = setup.Direction == M5FvgDirection.Bullish;
        var stopSide = buy ? PriceLevelDirection.Lower : PriceLevelDirection.Upper;
        var targetSide = buy ? PriceLevelDirection.Upper : PriceLevelDirection.Lower;
        // The alternate model processes the signal close before the succeeding bar's open
        // at the same nominal boundary. Neither that ordering nor a fill is observed in OHLC.
        var entryAt = nextBarOpen ? setup.AvailableAtUtc : setup.AvailableAtUtc + Minute;
        if (entryAt >= windowEnd)
            return setup with { Reason = "DelayedOpenOutsideEntryWindow" };
        if (!nextBarOpen)
        {
            if (entryAt > cutoff || !closed.TryGetValue(setup.AvailableAtUtc, out var waiting))
                return setup with { Status = NasdaqResearchTradeStatus.Incomplete, Reason = "WaitingMinuteUnavailable" };
            if (PriceLevelTouchCalculator.ReachesCandle(waiting, target, targetSide))
                return setup with { Reason = "TargetTouchedBeforeModeledEntry" };
            if (PriceLevelTouchCalculator.ReachesCandle(waiting, stop, stopSide))
                return setup with { Reason = "StopTouchedBeforeModeledEntry" };
        }
        if (entryAt + Minute > cutoff || !closed.TryGetValue(entryAt, out var entry))
            return setup with { Status = NasdaqResearchTradeStatus.Incomplete, Reason = "EntryMinuteUnavailable" };
        if (PriceLevelTouchCalculator.Reaches(entry.Open, target, targetSide) ||
            PriceLevelTouchCalculator.Reaches(entry.Open, stop, stopSide))
            return setup with { Reason = "ModeledOpenOutsideBracket" };

        return setup with { EntryUtc = entryAt, EntryPrice = entry.Open, EntryEvidenceCloseUtc = entry.CloseTimeUtc };
    }

    internal static NasdaqResearchSimulationOutcome ResolveOutcome(NasdaqResearchSimulationOutcome active,
        DateTimeOffset cutoff, IReadOnlyDictionary<DateTimeOffset, Candle> closed)
    {
        var entry = active.EntryPrice!.Value;
        var stop = active.Stop!.Value;
        var target = active.Target!.Value;
        var buy = active.Direction == M5FvgDirection.Bullish;
        var stopSide = buy ? PriceLevelDirection.Lower : PriceLevelDirection.Upper;
        var targetSide = buy ? PriceLevelDirection.Upper : PriceLevelDirection.Lower;
        var risk = Math.Abs(entry - stop);
        for (var time = active.EntryUtc!.Value; time + Minute <= cutoff; time += Minute)
        {
            if (!closed.TryGetValue(time, out var candle))
                return active with { Status = NasdaqResearchTradeStatus.Incomplete, Reason = "MissingPostEntryMinute" };
            if (PriceLevelTouchCalculator.Reaches(candle.Open, stop, stopSide))
                return Exit(NasdaqResearchTradeStatus.StopLoss, "StopAtAdverseOpen", candle.Open, candle);
            if (PriceLevelTouchCalculator.Reaches(candle.Open, target, targetSide))
                return Exit(NasdaqResearchTradeStatus.TakeProfit, "TargetAtMarketableOpen", target, candle);
            var hitStop = PriceLevelTouchCalculator.ReachesCandle(candle, stop, stopSide);
            var hitTarget = PriceLevelTouchCalculator.ReachesCandle(candle, target, targetSide);
            if (hitStop && hitTarget)
                return active with { Status = NasdaqResearchTradeStatus.Unresolved, Reason = "BothLevelsSameMinuteOrderUnknown",
                    ExitEvidenceCloseUtc = candle.CloseTimeUtc };
            if (hitStop) return Exit(NasdaqResearchTradeStatus.StopLoss, "StopOnlyInMinute", stop, candle);
            if (hitTarget) return Exit(NasdaqResearchTradeStatus.TakeProfit, "TargetOnlyInMinute", target, candle);
        }
        return active with { Status = NasdaqResearchTradeStatus.Incomplete, Reason = "NoExitBeforeDatasetCutoff" };

        NasdaqResearchSimulationOutcome Exit(NasdaqResearchTradeStatus status, string reason, decimal price, Candle candle)
            => active with { Status = status, Reason = reason, ExitEvidenceCloseUtc = candle.CloseTimeUtc, ExitPrice = price,
                GrossR = (buy ? price - entry : entry - price) / risk };
    }

    public static NasdaqResearchSimulationMetrics Summarize(IEnumerable<NasdaqResearchSimulationOutcome> outcomes)
    {
        var rows = outcomes.ToArray();
        var settled = rows.Where(row => row.GrossR is not null).OrderBy(row => row.EntryUtc).ToArray();
        decimal equity = 0, peak = 0, drawdown = 0, gains = 0, losses = 0;
        foreach (var row in settled)
        {
            var value = row.GrossR!.Value;
            gains += Math.Max(0, value);
            losses += Math.Max(0, -value);
            equity += value;
            peak = Math.Max(peak, equity);
            drawdown = Math.Max(drawdown, peak - equity);
        }
        var winners = rows.Count(row => row.Status == NasdaqResearchTradeStatus.TakeProfit);
        return new(rows.Length, rows.Count(row => row.EntryUtc is not null),
            rows.Count(row => row.Status == NasdaqResearchTradeStatus.Rejected),
            rows.Count(row => row.Status == NasdaqResearchTradeStatus.Unresolved),
            rows.Count(row => row.Status == NasdaqResearchTradeStatus.Incomplete), winners,
            rows.Count(row => row.Status == NasdaqResearchTradeStatus.StopLoss), settled.Length == 0 ? null : equity,
            settled.Length == 0 ? null : equity / settled.Length, settled.Length == 0 ? null : (decimal)winners / settled.Length,
            losses == 0 ? null : gains / losses, settled.Length == 0 ? null : drawdown);
    }
}
