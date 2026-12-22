using MoneyWay.Application.MarketData.Replay;
using MoneyWay.Application.StrategyDefinitions.Nasdaq;
using MoneyWay.Application.StrategyReplay;
using MoneyWay.Domain.MarketData;
using static MoneyWay.Application.Research.Nasdaq.NasdaqOptionalContinuation;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqV4Window { Research, AuditedWindow }
public enum NasdaqV4Objective { A, B }

// The authorized loader supplies one operating day with its warm-up and bounded outcome inventory.
public sealed record NasdaqV4Market(string Dataset, DateOnly Day, string PacketSha256,
    CandleSeries H4, CandleSeries H1, CandleSeries M5, CandleSeries M1);

public sealed record NasdaqV4Candidate(IntegratedH4Gate Gate, H4TurnReport Context,
    NasdaqIntegratedReference Reference, M5MemorySnapshot Memory, M5BranchEvidence? Independent,
    string Order, NasdaqObservedCandle[] Revisions)
{
    public string Key => Gate.Key;
    public bool Structural => Reference.Replacement != null && Reference.Progress != "StructuralAvailabilityUnavailable";
    public bool Confirmed => Reference.Replacement is { Compatible: true, Claims.Count: > 0 };
    public bool Resolved => Reference.DocumentaryReady;
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
}

public sealed record NasdaqV4Route(string Key, ObjectiveChoice Objective, DateTimeOffset? SelectedAt,
    ContinuationDecision Decision, string? FirstBlocker);

public sealed record NasdaqV4Run(NasdaqV4Objective Objective, NasdaqV4Route[] Routes, ContinuationSlot Slot)
{
    public bool CounterfactualOnly => true;
    public decimal? NetR => null;
    public bool EntryAuthorized => false;
    public bool OperationalSignal => false;
    public bool CanonicalAdmissionPermitted => false;
}

public sealed record NasdaqV4Report(string Dataset, DateOnly Day, string PacketSha256, NasdaqV4Window Window,
    DateTimeOffset AsOfUtc, DateTimeOffset ExclusiveEndUtc, IntegratedH4Cut Preparation,
    NasdaqIntegratedTrace Trace, ContextualLiquidityReference[] Levels, NasdaqV4Candidate[] Candidates,
    NasdaqV4Run[] Runs)
{
    public string ConfigurationId => $"{NasdaqIntegratedV4.Id}/{Window}/Contextual/TriggerAnchored/Optional/SL-A/TP-B";
    public bool AcquisitionClosed => AsOfUtc >= ExclusiveEndUtc;

    // Preserve the last observable reason on the route while expiring all unfinished searches.
    public string[] Expired(NasdaqV4Objective objective) => !AcquisitionClosed ? [] :
        Runs.Single(r => r.Objective == objective).Routes.Where(r => r.Decision.State is
            "AwaitingClosedAnchor" or "AwaitingConfirmation" or "AnchorReplaced" or
            "WaitingForPullback" or "WaitingForRealignment").Select(r => r.Key).ToArray();

    public bool AuthenticatedAvailability => false;
    public bool HumanValidationRequired => true;
    public bool EntryAuthorized => false;
    public bool GrantsStrategicProgression => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

// Research-only composition. No comparator output or saved terminal state is an input.
public static class NasdaqIntegratedV4
{
    public const string Id = "EXP-NQ-INTEGRATED-V4-CAUSAL-LIFECYCLE-V1";

    public static TimeOnly Closing(NasdaqV4Window window) => window switch
    {
        NasdaqV4Window.Research => NasdaqTradingWindowAlignment.Closing,
        NasdaqV4Window.AuditedWindow => new(11, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(window))
    };

    public static NasdaqV4Report Replay(NasdaqV4Market market, NasdaqV4Window window, DateTimeOffset asOfUtc,
        Func<StrategyReplayContext, NasdaqIntegratedPrefix> project)
    {
        var day = market.Day;
        var prep = Boundary(day, NasdaqTradingWindowAlignment.Preparation);
        var opening = Boundary(day, NasdaqTradingWindowAlignment.Opening);
        var end = Boundary(day, Closing(window));
        if (asOfUtc.Offset != TimeSpan.Zero || asOfUtc < prep || asOfUtc.Ticks % TimeSpan.TicksPerMinute != 0 ||
            asOfUtc > Boundary(day.AddDays(1), TimeOnly.MinValue) || string.IsNullOrWhiteSpace(market.Dataset) ||
            market.PacketSha256.Length != 64 || !market.PacketSha256.All(char.IsAsciiHexDigit))
            throw new ArgumentException("Expected a bound Development packet and nominal UTC minute.");
        var through = asOfUtc < end ? asOfUtc : end.AddMinutes(-1);
        CandleSeries Slice(CandleSeries source, Timeframe expected, DateTimeOffset from, DateTimeOffset until)
        {
            if (source.Timeframe != expected || source.ProviderId.Value != "oanda-global-markets-mt5-demo" ||
                source.Symbol.Value != "US100") throw new ArgumentException("Unexpected Development series.");
            return new(source.ProviderId, source.Symbol, expected,
                source.Candles.Where(c => c.OpenTimeUtc >= from && c.CloseTimeUtc <= until));
        }

        var one = Slice(market.M1, new(1, TimeframeUnit.Minute), prep.AddHours(-6), through);
        var five = Slice(market.M5, new(5, TimeframeUnit.Minute), prep.AddHours(-6), through);
        var hour = Slice(market.H1, new(1, TimeframeUnit.Hour), prep.AddHours(-15), prep);
        var four = Slice(market.H4, new(4, TimeframeUnit.Hour), DateTimeOffset.MinValue, through);
        if (hour.Candles.Count != 15 || one.Candles.Count != (through - prep.AddHours(-6)).TotalMinutes ||
            five.Candles.Count != one.Candles.Count / 5)
            throw new ArgumentException("Incomplete strict H1/M5/M1 acquisition prefix.");

        var inventory = hour.Candles.Concat(five.Candles).Concat(one.Candles)
            .ToDictionary(c => (c.Timeframe, c.OpenTimeUtc));
        var cursor = new CanonicalMultiTimeframeReplayCursor([hour, five, one, four]);
        var contexts = new CreateStrategyReplayContextUseCase();
        var prefixes = new List<NasdaqIntegratedPrefix>();
        while (cursor.TryAdvance(out var frame))
        {
            if (frame!.AsOfUtc < prep) continue;
            var context = contexts.ExecuteCanonical(MoneyWayNasdaqStrategyDefinition.Instance, frame);
            var prefix = project(context);
            var requiredMinutes = (int)(frame.AsOfUtc - prep.AddHours(-6)).TotalMinutes;
            if (prefix.AsOfUtc != frame.AsOfUtc || prefix.AsOfUtc != prep.AddMinutes(prefixes.Count) ||
                prefix.Provenance != market.PacketSha256 || prefix.Day != day || prefix.Blocker != null ||
                prefix.Coverage != NasdaqIntegratedCoverage.StrictDevelopment || prefix.Inventory != null ||
                prefix.Rows.Count != 15 + requiredMinutes + requiredMinutes / 5 ||
                prefix.Rows.DistinctBy(r => (r.Candle.Timeframe, r.Candle.OpenTimeUtc)).Count() != prefix.Rows.Count ||
                prefix.Rows.Any(r => r.AvailableAtUtc != r.Candle.CloseTimeUtc || r.AvailableAtUtc > prefix.AsOfUtc ||
                    inventory.GetValueOrDefault((r.Candle.Timeframe, r.Candle.OpenTimeUtc)) != r.Candle ||
                    string.IsNullOrWhiteSpace(r.EvidenceId)))
                throw new ArgumentException("Unbound, missing or delayed Development evidence.");
            prefixes.Add(prefix);
        }
        if (prefixes.Count == 0 || prefixes[^1].AsOfUtc != through)
            throw new ArgumentException("Missing final acquisition prefix.");
        // 08:30 closes a pre-window candle. The first observable in-window M1 closes at 08:31.
        var trace = NasdaqIntegratedCausalLifecycle.Run(day, new(NasdaqIntegratedCoverage.StrictDevelopment),
            through, prefixes.Where(p => p.AsOfUtc != opening));
        if (trace.Stop != "AsOfUtc") throw new ArgumentException(trace.Stop);
        var preparation = NasdaqIntegratedComparisonV3.Observe(market.Dataset, day, prep, prefixes[0].Episode, null);
        var gates = NasdaqIntegratedComparisonV3.Freeze(market.Dataset, trace, market.PacketSha256);
        var rows = prefixes[^1].Rows.ToArray();
        var levels = through <= opening ? [] : Levels(prefixes.First(p => p.AsOfUtc > opening));
        var candidates = gates.Select(g => Inspect(g, trace, rows, market.Dataset, market.PacketSha256)).ToArray();

        // Only outcome management can see post-window minutes. It never supplies acquisition decisions.
        var management = market.M1.Candles.Where(c => c.OpenTimeUtc >= prep.AddHours(-6) && c.CloseTimeUtc <= asOfUtc)
            .Concat(five.Candles).Select(c => new NasdaqObservedCandle(c, c.CloseTimeUtc,
                FormattableString.Invariant($"{c.Timeframe}/{c.OpenTimeUtc:O}"))).ToArray();
        var runs = Enum.GetValues<NasdaqV4Objective>().Select(objective =>
        {
            var lanes = candidates.Select(c => Bind(c, objective, levels, trace, prefixes, opening, through)).ToArray();
            var decisions = lanes.Select(l => Follow(l, through, Closing(window))).ToArray();
            var arm = objective == NasdaqV4Objective.A ? NasdaqIntegratedArm.B : NasdaqIntegratedArm.C;
            var slot = Reserve(day, preparation, gates, new(arm, lanes, null), decisions, management,
                asOfUtc, false, Closing(window));
            if (slot.Reserved >= end || slot.Outcome?.EntryUtc >= end)
                throw new InvalidOperationException("Exclusive entry window violated.");
            var routes = lanes.Zip(decisions, (lane, d) =>
            {
                var reason = d.State != "DocumentaryGeometry" ? d.State :
                    !slot.Keys.Contains(d.Key) ? "SessionSlotReservedByEarlierSetup" :
                    slot.Outcome?.EntryUtc == null ? slot.Reason : null;
                return new NasdaqV4Route(lane.Key, lane.Objective, lane.SelectedAt, d, reason);
            }).ToArray();
            return new NasdaqV4Run(objective, routes, slot);
        }).ToArray();
        return new(market.Dataset, day, market.PacketSha256, window, asOfUtc, end, preparation, trace,
            levels, candidates, runs);
    }

    private static ContextualLiquidityReference[] Levels(NasdaqIntegratedPrefix prefix) =>
        new[] { "AH", "AL", "LH", "LL" }.Select(category =>
            NasdaqCrossingConfirmationFollowUp.Evaluate(prefix.Day, prefix.AsOfUtc, prefix.Sequence, category,
                new("oanda-global-markets-mt5-demo"), new("US100"), prefix.Rows, prefix.Provenance)
                .Binding.Reference ?? throw new ArgumentException("Missing preparation level.")).ToArray();

    private static NasdaqV4Candidate Inspect(IntegratedH4Gate gate, NasdaqIntegratedTrace trace,
        NasdaqObservedCandle[] rows, string dataset, string packet)
    {
        var step = trace.Steps.Single(s => s.AsOfUtc == gate.Cross.AsOfUtc);
        var context = NasdaqH4CausalStructuralTurnMembership.Evaluate(dataset, trace.Day, step.Episode,
            step.AsOfUtc, new(gate.Side, step.AsOfUtc, gate.Key));
        if (context.ProbeF != gate.Cross.F || !NasdaqH4PolicyComparison.Include(NasdaqH4Policy.Contextual, gate))
            throw new InvalidOperationException("Unbound H4 context.");
        var history = trace.Steps.SelectMany(s => s.References.Where(r => r.CandidateId == gate.Key)).ToArray();
        var reference = history.FirstOrDefault(r => r.Replacement is { Compatible: true, Claims.Count: > 0 }) ?? history[^1];
        var cross = reference.Crossing!;
        var memory = NasdaqM5CausalMemory.Remember(trace.Day, cross, gate.Side == H4ResearchDirection.Sell, rows, packet);
        var revisions = history.Where(r => r.Replaced).Select(r => r.Replacement!.Anchor).ToArray();
        if (reference.OriginalAnchor == null)
            return new(gate, context, reference, memory, null, reference.Progress, revisions);
        var limit = reference.Replacement?.Arbitration.AsOfUtc ?? trace.Steps[^1].AsOfUtc;
        var independent = NasdaqM5CausalMemory.Inspect(trace.Day, reference.Category, cross, rows,
            limit, packet, reference.Replacement?.Anchor);
        // A documentary inversion never supplies a missing SC prefix or a tie-break.
        var order = reference.Replacement is { Compatible: true, Claims.Count: > 0 }
            ? NasdaqArbitrationResolution.Resolve(reference, limit).Ordering : reference.Progress;
        if (reference.DocumentaryReady != (order is "StructuralChange" or "IFVG") ||
            reference.DocumentaryReady && (!memory.Complete || !independent.Evaluable ||
                !reference.Replacement!.Arbitration.Inversions.Select(e => e.ReferenceKey).Order(StringComparer.Ordinal)
                    .SequenceEqual(independent.Inversions.Select(i => i.Origin).Order(StringComparer.Ordinal))))
            throw new InvalidOperationException("Unverified first trigger or changed inversion identity.");
        return new(gate, context, reference, memory, independent, order, revisions);
    }

    private static IntegratedExperimentLane Bind(NasdaqV4Candidate candidate, NasdaqV4Objective objective,
        ContextualLiquidityReference[] levels, NasdaqIntegratedTrace trace, List<NasdaqIntegratedPrefix> prefixes,
        DateTimeOffset opening, DateTimeOffset through)
    {
        var reference = candidate.Reference;
        var key = candidate.Key;
        var cross = reference.Crossing!;
        var buy = candidate.Gate.Side == H4ResearchDirection.Buy;
        var history = trace.Steps.SelectMany(step => step.References.Where(r => r.CandidateId == key)
            .Select(r => (Step: step, Reference: r))).ToArray();
        var selected = history.FirstOrDefault(x => x.Reference.Target != null);
        var target = selected.Reference?.Target;
        var choice = new ObjectiveChoice(target?.Status ?? "NotEvaluated", target?.Selected);
        DateTimeOffset? selectedAt = selected.Step?.AsOfUtc;
        if (objective == NasdaqV4Objective.B)
        {
            var prefix = prefixes.Single(p => p.AsOfUtc == cross.AvailableAtUtc);
            // The frozen selector sees session levels and the available M1/M5 history only.
            var inventory = NasdaqSessionObjective.Inventory(trace.Day, prefix.AsOfUtc, cross.Candle.Close, buy,
                levels, prefix.Rows.Where(r => r.Candle.Timeframe.Unit == TimeframeUnit.Minute), prefix.Provenance);
            choice = NasdaqSessionObjective.Select('B', inventory, cross.Candle.Close, prefix.AsOfUtc, opening);
            selectedAt = prefix.AsOfUtc;
        }
        IntegratedExperimentLane Stop(string state) => new(key, choice, selectedAt, null, null, null, null, state);
        if (!candidate.Resolved) return Stop(candidate.Order);

        var first = history.First(x => x.Reference.DocumentaryReady);
        var step = first.Step;
        if (objective == NasdaqV4Objective.B)
        {
            if (choice.Selected is { } level && NasdaqIntegratedExperimentV2.FirstContact(
                prefixes.Single(p => p.Sequence == step.Sequence).Rows, level, buy, step.AsOfUtc.AddTicks(1)) != null)
                return Stop("TargetReachedByConfirmation");
            var tracked = new NasdaqIntegratedTarget(choice.Status, choice.Selected, null,
                choice.Selected?.References ?? [], []);
            var blockers = first.Reference.Blockers.Where(b => b != first.Reference.Target?.Status && b != "TargetNotEstablished")
                .Concat(choice.Selected == null ? [choice.Status] : Array.Empty<string>()).ToArray();
            step = step with { References = step.References.Select(r => r.CandidateId == key
                ? r with { Target = tracked, Blockers = blockers } : r).ToArray() };
        }
        var upstream = trace with { Steps = trace.Steps.TakeWhile(s => s.Sequence < step.Sequence).Append(step).ToArray() };
        var path = NasdaqIntegratedDownstream.Run(upstream, reference.Category,
            prefixes.Where(p => p.Sequence >= step.Sequence), through);
        if (path.Stop != "AsOfUtc") throw new ArgumentException(path.Stop);
        return new(key, choice, selectedAt, null, path, null, null, "AwaitingFirstRealignment");
    }
}
