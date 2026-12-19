using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqIntegratedArm { A, B, C }

public sealed record IntegratedExperimentLane(string Key, ObjectiveChoice Objective, DateTimeOffset? SelectedAt,
    DateTimeOffset? Contact, NasdaqDownstreamReport? Path, NasdaqIntegratedEntryReport? Entry, ExitChoice? Tp,
    string Terminal);

public sealed record IntegratedExperimentResult(NasdaqIntegratedArm Arm, IntegratedExperimentLane[] Lanes,
    NasdaqIntegratedOutcomeReport? Simulation)
{
    public string ConfigurationId => NasdaqIntegratedExperimentV2.Configuration(Arm);
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

public static class NasdaqIntegratedExperimentV2
{
    public const string Id = "EXP-NQ-INTEGRATED-CAUSAL-V2/1.0.0";
    private static readonly Timeframe Minute = new(1, TimeframeUnit.Minute);

    public static string Configuration(NasdaqIntegratedArm arm) => arm switch
    {
        NasdaqIntegratedArm.A => "EXP-NQ-INTEGRATED-CAUSAL-LIFECYCLE-V1/Session-A/TP-A/SL-A",
        NasdaqIntegratedArm.B => Id + "/Session-A/TP-B/SL-A",
        NasdaqIntegratedArm.C => Id + "/Session-B/TP-B/SL-A",
        _ => throw new ArgumentOutOfRangeException(nameof(arm))
    };

    // The common trace supplies immutable anchor lineage and original arbitration only.
    // Never consume decisions, reservations or exits from another arm.
    public static IntegratedExperimentResult Run(NasdaqIntegratedArm arm, NasdaqIntegratedTrace trace,
        IReadOnlyList<NasdaqIntegratedPrefix> prefixes, NasdaqObservedCandle[] observations,
        DateTimeOffset horizon, string packet)
    {
        _ = Configuration(arm);
        var day = trace.Day;
        var prep = new DateTimeOffset(day.ToDateTime(new TimeOnly(13, 0)), TimeSpan.Zero);
        var opening = prep.AddMinutes(30);
        var end = prep.AddMinutes(210);
        if (trace.Configuration.Coverage != NasdaqIntegratedCoverage.StrictDevelopment ||
            trace.Stop != "ExclusiveWindowEnd" || trace.Steps.Count != 209 || prefixes.Count != 210 ||
            horizon < end || horizon.Offset != TimeSpan.Zero || prefixes.Where((p, i) =>
                p.Day != day || p.AsOfUtc != prep.AddMinutes(i) || p.Blocker != null ||
                p.Coverage != trace.Configuration.Coverage).Any())
            throw new ArgumentException("Incomplete or incompatible Development replay.");
        var initial = prefixes.Single(p => p.AsOfUtc == opening.AddMinutes(1));
        var sessions = new[] { "AH", "AL", "LH", "LL" }.Select(category =>
            NasdaqCrossingConfirmationFollowUp.Evaluate(day, initial.AsOfUtc, initial.Sequence, category,
                new("oanda-global-markets-mt5-demo"), new("US100"), initial.Rows, initial.Provenance)
                .Binding.Reference ?? throw new ArgumentException("Missing preparation level.")).ToArray();
        var lanes = new List<IntegratedExperimentLane>();
        var entries = new List<NasdaqIntegratedEntryReport>();
        foreach (var group in trace.Steps.SelectMany(s => s.References.Where(r => r.CandidateId != null)
                     .Select(r => (Step: s, Lane: r))).GroupBy(x => x.Lane.CandidateId))
        {
            var original = group.First().Lane;
            var key = group.Key!;
            var crossing = original.Crossing!;
            var at = crossing.AvailableAtUtc;
            var buy = original.Category is "AL" or "LL";
            var first = group.FirstOrDefault(x => x.Lane.DocumentaryReady);
            var selected = group.FirstOrDefault(x => x.Lane.Target != null);
            var target = selected.Lane?.Target;
            var choice = new ObjectiveChoice(target?.Status ?? "NotEvaluated", target?.Selected);
            DateTimeOffset? selectedAt = selected.Step?.AsOfUtc;
            if (arm == NasdaqIntegratedArm.C)
            {
                var levels = NasdaqSessionObjective.Inventory(day, at, crossing.Candle.Close, buy, sessions,
                    observations.Where(x => x.AvailableAtUtc <= at), packet);
                choice = NasdaqSessionObjective.Select('B', levels, crossing.Candle.Close, at, opening);
                selectedAt = at;
            }
            var objective = choice.Selected;
            var contact = objective == null ? null : FirstContact(observations, objective, buy, end);
            var terminal = group.Last().Lane.Progress;
            NasdaqDownstreamReport? path = null;
            NasdaqIntegratedEntryReport? entry = null;
            ExitChoice? tp = null;
            if (first.Step != null)
            {
                var step = first.Step;
                var lane = first.Lane!;
                if (arm == NasdaqIntegratedArm.C && contact <= step.AsOfUtc)
                    terminal = "TargetReachedByConfirmation";
                else
                {
                    if (arm == NasdaqIntegratedArm.C)
                    {
                        var replacement = new NasdaqIntegratedTarget(choice.Status, objective, null,
                            objective?.References ?? [], []);
                        var blockers = lane.Blockers.Where(b => b != lane.Target?.Status && b != "TargetNotEstablished")
                            .Concat(objective == null ? [choice.Status] : Array.Empty<string>()).ToArray();
                        step = step with { References = step.References.Select(r => r.CandidateId == key
                            ? r with { Target = replacement, Blockers = blockers } : r).ToArray() };
                    }
                    var upstream = trace with { Steps = trace.Steps.TakeWhile(s => s.Sequence < step.Sequence)
                        .Append(step).ToArray(), Stop = "AsOfUtc" };
                    path = NasdaqIntegratedDownstream.Run(upstream, lane.Category,
                        prefixes.Where(p => p.Sequence >= step.Sequence), end.AddMinutes(-1));
                    if (path.Stop != "AsOfUtc") throw new ArgumentException(path.Stop);
                    var branch = path.Branches.Single();
                    terminal = branch.Cuts.Last().State;
                    if (branch.FirstComplete is { } decision)
                    {
                        var bounded = path with { Branches = [branch with
                            { Cuts = branch.Cuts.TakeWhile(c => c.Sequence <= decision.Sequence).ToArray() }] };
                        entry = NasdaqIntegratedEntry.Evaluate(bounded, decision.AsOfUtc);
                        if (entry.Signal != null && entry.ProposedTarget != null)
                        {
                            var study = NasdaqStructuralExit.Inspect(day, entry.Signal.Candle, branch.Trigger.Direction,
                                objective, sessions, observations.Where(r => r.AvailableAtUtc <= decision.AsOfUtc), packet);
                            if (study.StopId != entry.ActiveStop?.Id || study.Choices[0].Geometry != entry.Geometry)
                                throw new InvalidOperationException("Protection control mismatch.");
                            tp = study.Choices[arm == NasdaqIntegratedArm.A ? 0 : 1];
                            if (arm != NasdaqIntegratedArm.A) entry = Apply(entry, tp, study.Levels);
                        }
                        entries.Add(entry);
                        terminal = entry.State;
                    }
                }
            }
            lanes.Add(new(key, choice, selectedAt, contact, path, entry, tp, terminal));
        }
        var simulation = entries.Count == 0 ? null :
            NasdaqIntegratedTradeOutcome.Evaluate(entries, observations, horizon);
        return new(arm, lanes.ToArray(), simulation);
    }

    internal static DateTimeOffset? FirstContact(IEnumerable<NasdaqObservedCandle> rows,
        NasdaqConditionalLifecycleTarget target, bool buy, DateTimeOffset exclusive) =>
        rows.Where(r => r.Candle.Timeframe == Minute && r.Candle.OpenTimeUtc >= target.SelectedAtUtc &&
            r.Candle.CloseTimeUtc <= r.AvailableAtUtc && r.AvailableAtUtc < exclusive &&
            (buy ? r.Candle.High >= target.Price : r.Candle.Low <= target.Price))
            .Min(r => (DateTimeOffset?)r.AvailableAtUtc);

    private static NasdaqIntegratedEntryReport Apply(NasdaqIntegratedEntryReport original, ExitChoice choice,
        ExitLevel[] levels)
    {
        if (original.State is not ("StructuralTargetConsumed" or "StructuralTargetUnavailable" or
            "ActiveStructuralStopUnavailable" or "DocumentaryGeometry")) return original;
        var contacts = levels.Where(l => choice.Ids.Contains(l.Id)).ToDictionary(l => l.Id, l => l.Status);
        if (choice.Geometry != null && (original.ActiveStop == null || contacts.Count == 0 ||
            contacts.Values.Any(x => x != "Untouched"))) throw new InvalidOperationException("Invalid bracket.");
        return original with
        {
            State = choice.State, Geometry = choice.Geometry, TargetContacts = contacts,
            Blockers = original.Blockers.Where(b => b != original.State)
                .Concat(choice.Geometry == null ? [choice.State] : Array.Empty<string>()).ToArray(),
            ProposedTarget = original.ProposedTarget! with
            {
                TargetPrice = choice.Price, SelectedIds = choice.Ids, RewardDistancePoints = choice.Geometry?.RewardPoints,
                Outcome = choice.Ids.Length switch
                {
                    0 => StructuralTargetOutcome.ReferencesUnavailable,
                    1 => StructuralTargetOutcome.TargetIdentified,
                    _ => StructuralTargetOutcome.TiedTargetsIdentified
                },
                ReasonCode = NasdaqStructuralExit.Id + "/B/" + choice.State
            }
        };
    }
}
