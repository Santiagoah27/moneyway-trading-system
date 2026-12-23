using MoneyWay.Application.StrategyReplay;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqV5Configuration(NasdaqV4Window Window, NasdaqV4Objective Objective,
    ScOriginPolicy Sc, ProtectionPolicy Timing, QualityPolicy Target)
{
    public string Id => $"{NasdaqIntegratedV5.Id}/1/{Window}/Session-{Objective}/SC-{Sc}/{Timing}/SL-A/TP-{Target}";
    public bool PrincipalPair => Objective == NasdaqV4Objective.B && Sc == ScOriginPolicy.B1 && Timing == ProtectionPolicy.P1T1;
    public bool Primary => PrincipalPair && Window == NasdaqV4Window.AuditedWindow;
}

public sealed record NasdaqV5Run(NasdaqV5Configuration Configuration, ProtectionResult Timing,
    QualityInventory[] Signals, QualityArm Exit, V5Transition[] Timeline)
{
    public ContinuationSlot Slot => Exit.Slot;
    public bool EntryAuthorized => false;
    public bool BrokerExecution => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool HumanValidationRequired => true;
    public decimal? NetR => null;
}

public sealed record NasdaqV5Report(NasdaqV4Report Acquisition, NasdaqV5Run[] Runs);

// Closed-window research replay. The callback projects canonical frames, never a decision or an economic label.
public static class NasdaqIntegratedV5
{
    public const string Id = "EXP-NQ-INTEGRATED-V5-CAUSAL-LIFECYCLE";

    public static IReadOnlyList<NasdaqV5Configuration> Matrix(NasdaqV4Window window)
    {
        _ = NasdaqIntegratedV4.Closing(window);
        var list = new List<NasdaqV5Configuration>();
        void Pair(NasdaqV4Objective objective, ScOriginPolicy sc, ProtectionPolicy clock)
        {
            list.Add(new(window, objective, sc, clock, QualityPolicy.A));
            list.Add(new(window, objective, sc, clock, QualityPolicy.B));
        }
        Pair(NasdaqV4Objective.B, ScOriginPolicy.B1, ProtectionPolicy.P1T1);
        Pair(NasdaqV4Objective.A, ScOriginPolicy.B1, ProtectionPolicy.P1T1);
        Pair(NasdaqV4Objective.B, ScOriginPolicy.Control, ProtectionPolicy.P1T1);
        Pair(NasdaqV4Objective.B, ScOriginPolicy.B2, ProtectionPolicy.P1T1);
        Pair(NasdaqV4Objective.B, ScOriginPolicy.B1, ProtectionPolicy.P0T0);
        Pair(NasdaqV4Objective.B, ScOriginPolicy.B1, ProtectionPolicy.P1T0);
        return list.AsReadOnly();
    }

    public static NasdaqV5Report Replay(NasdaqV4Market market, NasdaqV4Window window, DateTimeOffset asOfUtc,
        Func<StrategyReplayContext, NasdaqIntegratedPrefix> project,
        IEnumerable<NasdaqV5Configuration>? configurations = null)
    {
        var matrix = Matrix(window);
        var selected = configurations?.ToArray() ?? matrix.ToArray();
        if (selected.Length == 0 || selected.Distinct().Count() != selected.Length || selected.Except(matrix).Any())
            throw new ArgumentException("Expected distinct frozen configurations for this window.");
        if (asOfUtc < NasdaqOptionalContinuation.Boundary(market.Day, NasdaqIntegratedV4.Closing(window)))
            throw new ArgumentException("A closed acquisition window is required for this retrospective replay.");

        var frames = new List<NasdaqIntegratedPrefix>();
        var report = NasdaqIntegratedV4.Replay(market, window, asOfUtc, context =>
        {
            var frame = project(context);
            frames.Add(frame);
            return frame;
        });
        var prefixes = frames.ToArray();
        var rows = prefixes[^1].Rows.ToArray();
        var results = new List<NasdaqV5Run>();
        foreach (var group in selected.GroupBy(c => c.Objective))
        {
            var run = report.Runs.Single(r => r.Objective == group.Key);
            var origins = run.Routes.Where(r => r.Decision.Entry?.Downstream.Branches.Single().Trigger.Kind ==
                M5ConfirmationKind.StructuralChange).ToDictionary(r => r.Key, r =>
                    Origin(report, report.Candidates.Single(c => c.Key == r.Key), rows));
            // Trail C records all attempts through its strict barrier. Timing selects its own first valid prefix.
            var trails = NasdaqSetupPersistence.Compare(market, report, run, prefixes, origins)
                .Where(t => t.Arm == PersistenceArm.C).ToDictionary(t => t.Policy);
            foreach (var policy in group.GroupBy(c => c.Sc))
            {
                var clocks = NasdaqProtectionTiming.Compare(market, report, run, prefixes, origins, trails[policy.Key]);
                foreach (var joint in policy.GroupBy(c => c.Timing))
                {
                    var timing = clocks.Single(t => t.Timing == joint.Key);
                    var comparison = NasdaqTargetLifecycle.Compare(market, report, run, prefixes, origins, timing);
                    // Only the published A/B choices are part of the lifecycle. No ranking or outcome feedback.
                    var signals = comparison.Inventory.Select(i => i with
                    {
                        Choices = i.Choices.Where(c => c.Policy is QualityPolicy.A or QualityPolicy.B).ToArray()
                    }).ToArray();
                    var baseline = comparison.Arms.Single(a => a.Policy == QualityPolicy.A);
                    foreach (var config in joint)
                    {
                        var exit = comparison.Arms.Single(a => a.Policy == config.Target);
                        RequireSameEntry(baseline.Slot, exit.Slot);
                        var history = NasdaqV5Timeline.Build(report, run, config, timing, signals, exit, origins, rows,
                            trails[policy.Key].Trails);
                        results.Add(new(config, timing, signals, exit, history));
                    }
                }
            }
        }
        return new(report, results.OrderBy(x => x.Configuration.Id, StringComparer.Ordinal).ToArray());
    }

    internal static void RequireSameEntry(ContinuationSlot a, ContinuationSlot b)
    {
        var x = a.Outcome;
        var y = b.Outcome;
        if (a.Reserved != b.Reserved || !a.Keys.SequenceEqual(b.Keys) || a.Convergence != b.Convergence ||
            x?.RealignmentId != y?.RealignmentId || x?.AvailableAtUtc != y?.AvailableAtUtc ||
            x?.Direction != y?.Direction || x?.EntryUtc != y?.EntryUtc || x?.EntryPrice != y?.EntryPrice ||
            x?.StopPivotId != y?.StopPivotId || x?.Stop != y?.Stop ||
            x?.EntryEvidenceCloseUtc != y?.EntryEvidenceCloseUtc)
            throw new InvalidOperationException("Target policy changed the paired reservation or entry.");
    }

    private static ScOriginBinding Origin(NasdaqV4Report report, NasdaqV4Candidate candidate, NasdaqObservedCandle[] rows)
    {
        var reference = candidate.Reference;
        var first = reference.OriginalAnchor!;
        var last = reference.Replacement!.Arbitration;
        var cuts = new List<NasdaqFollowUpCut>();
        for (var at = first.AvailableAtUtc; at <= last.AsOfUtc; at = at.AddMinutes(5))
            cuts.Add(NasdaqCrossingConfirmationFollowUp.Evaluate(report.Day, at, cuts.Count + 1, reference.Category,
                first.Candle.ProviderId, first.Candle.Symbol, rows.Where(r => r.AvailableAtUtc <= at), report.PacketSha256));
        var origin = NasdaqScOrigin.Bind(report.Day, candidate.Key, report.PacketSha256, cuts);
        if (origin.TriggerId != last.StructuralChanges.Single().MarketEventId ||
            origin.CrossingId != reference.Crossing!.EvidenceId || origin.Anchor != reference.Replacement.Anchor ||
            !origin.Anchors.Skip(1).SequenceEqual(candidate.Revisions) || origin.ObservedAtUtc != last.AsOfUtc)
            throw new InvalidOperationException("Changed SC origin, trigger or revision lineage.");
        return origin;
    }
}
