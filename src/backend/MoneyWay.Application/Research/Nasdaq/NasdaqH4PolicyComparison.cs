using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqH4Policy { Mandatory, Contextual, ContradictionOnly }

public sealed record NasdaqH4PolicyCut(IntegratedH4Gate Gate, H4TurnEvidence[] Membership)
{
    public DateTimeOffset? MandatoryDivergenceUtc => Gate.FirstDivergenceUtc;
    public DateTimeOffset? VetoDivergenceUtc =>
        Gate.Decision == IntegratedH4Decision.Contrary ? Gate.Cross.AsOfUtc : null;
}

public sealed record NasdaqH4PolicyRun(NasdaqH4Policy Policy, NasdaqReservationComparison Reservation,
    string[] FirstOrigins, IntegratedH4Decision[] Contexts)
{
    public NasdaqIntegratedOutcomeReport? Result => Reservation.Experimental;
    public bool EntryAuthorized => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool GrantsStrategicProgression => false;
    public bool HumanValidationRequired => true;
}

public sealed record NasdaqH4PolicyReport(NasdaqH4PolicyCut[] Cuts, NasdaqH4PolicyRun[] Runs);

// Compare roles of the existing F classification. Do not recode uncertainty as directional support.
public static class NasdaqH4PolicyComparison
{
    public const string Id = "EXP-NQ-H4-CONTEXTUAL-VS-MANDATORY-FILTER-V1";

    internal static bool Include(NasdaqH4Policy policy, IntegratedH4Gate gate)
    {
        var cut = gate.Cross;
        if (cut.AsOfUtc.Offset != TimeSpan.Zero || cut.CloseUtc > cut.AsOfUtc || cut.AvailableByUtc > cut.AsOfUtc ||
            gate.Decision == IntegratedH4Decision.NoVisibleProbe ||
            gate.Decision != NasdaqIntegratedComparisonV3.Decide(cut) ||
            gate.Decision != IntegratedH4Decision.MissingCoverage && cut.AvailableByUtc == null ||
            gate.Decision is IntegratedH4Decision.Passed or IntegratedH4Decision.Contrary && cut.LiveLinks.Length == 0)
            throw new ArgumentException("Unbound, late or unsupported crossing context.");
        return policy switch
        {
            NasdaqH4Policy.Mandatory => gate.Passed,
            NasdaqH4Policy.Contextual => true,
            NasdaqH4Policy.ContradictionOnly => gate.Decision != IntegratedH4Decision.Contrary,
            _ => throw new ArgumentOutOfRangeException(nameof(policy))
        };
    }

    private static NasdaqH4PolicyCut Bind(string dataset, NasdaqIntegratedTrace trace, IntegratedH4Gate gate)
    {
        var at = gate.Cross.AsOfUtc;
        var step = trace.Steps.Single(s => s.AsOfUtc == at);
        var turns = NasdaqH4CausalStructuralTurnMembership.Evaluate(dataset, trace.Day, step.Episode, at,
            new(gate.Side, at, gate.Key));
        if (turns.ProbeE != gate.Cross.E || turns.ProbeF != gate.Cross.F ||
            !turns.Turns.Where(t => t.Live).Select(t => t.Link).SequenceEqual(gate.Cross.LiveLinks) ||
            !NasdaqIntegratedComparisonV3.Alternatives(turns.F, turns.Turns).SequenceEqual(gate.Cross.OppositeAlternatives))
            throw new InvalidOperationException("Membership does not reproduce the V3 gate.");
        return new(gate, turns.Turns);
    }

    public static NasdaqH4PolicyReport Run(string dataset, NasdaqIntegratedArm configuration,
        NasdaqIntegratedTrace trace, IReadOnlyList<NasdaqIntegratedPrefix> prefixes,
        NasdaqObservedCandle[] observations, DateTimeOffset horizon, string packet)
    {
        var baseline = NasdaqIntegratedComparisonV3.Run(dataset, configuration, trace, prefixes, observations, horizon, packet);
        var cuts = baseline.Gates.Select(g => Bind(dataset, trace, g)).ToArray();
        var gates = baseline.Gates.ToDictionary(g => g.Key, StringComparer.Ordinal);

        NasdaqH4PolicyRun Compare(NasdaqH4Policy policy)
        {
            var selected = baseline.Gates.Where(g => Include(policy, g)).ToArray();
            var keys = selected.Select(g => g.Key).ToHashSet(StringComparer.Ordinal);
            var input = baseline;
            if (policy == NasdaqH4Policy.ContradictionOnly)
            {
                // Keep the actual gates and immutable individual lanes. Recompute the first slot from scratch.
                var lanes = baseline.Diagnostic.Lanes.Where(l => keys.Contains(l.Key)).ToArray();
                var entries = lanes.Select(l => l.Entry).OfType<NasdaqIntegratedEntryReport>().ToArray();
                var simulation = entries.Length == 0 ? null : NasdaqIntegratedTradeOutcome.Evaluate(entries, observations, horizon);
                input = baseline with { Gates = selected, Diagnostic = new(configuration, lanes, simulation) };
            }
            var report = NasdaqConvergentSetupReservation.Run(input, policy == NasdaqH4Policy.Mandatory, observations, horizon);
            var control = report.Control;
            if (!keys.SetEquals(control.Lanes.Select(l => l.Key)))
                throw new InvalidOperationException("Unpaired policy paths.");

            var first = control.Simulation?.Reservation.ReservedAtUtc;
            var origins = control.Lanes.Where(l => first != null &&
                l.Entry is { State: "DocumentaryGeometry", Geometry: not null } e && e.EvidenceAvailableUtc == first)
                .Select(l => l.Key).Order(StringComparer.Ordinal).ToArray();
            if (first != null && origins.Length == 0)
                throw new InvalidOperationException("Reservation lacks causal provenance.");
            return new(policy, report, origins, origins.Select(k => gates[k].Decision).Distinct().Order().ToArray());
        }

        return new(cuts, Enum.GetValues<NasdaqH4Policy>().Select(Compare).ToArray());
    }
}
