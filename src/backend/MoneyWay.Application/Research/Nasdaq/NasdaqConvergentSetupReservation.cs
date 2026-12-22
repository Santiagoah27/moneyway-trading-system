using System.Security.Cryptography;
using System.Text.Json;
using MoneyWay.Domain.MarketData;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;

namespace MoneyWay.Application.Research.Nasdaq;

public enum ConvergenceStatus { Unresolved, MaterialConflict, Equivalent }

// Each field is a condition on the same opportunity. Origin-specific evidence stays on each member.
public sealed record NasdaqOpportunityIdentity(string Packet, string Configuration, string AnchorHistory,
    string ActiveAnchor, DateTimeOffset FreezeUtc, string StructuralDependencies,
    string MarketEvent, string TriggerReference, DateTimeOffset ConfirmationUtc,
    string Continuation, DateTimeOffset FormationUtc, string Pullback, DateTimeOffset PullbackUtc,
    string Signal, DateTimeOffset SignalCloseUtc, string Continuity, string ObjectiveIds,
    decimal ObjectivePrice, string StopId, string TargetIds, NasdaqEntryGeometry Geometry);

public sealed record NasdaqSetupOrigin(string CandidateId, string Category, string LiquidityId, decimal Level,
    string Sweep, DateTimeOffset SweepOpenUtc, DateTimeOffset AvailableUtc, int CrossingIntervals,
    string InitialAnchor, string[] Replacements, DateTimeOffset ObjectiveSelectedUtc,
    IntegratedH4Decision H4, string Invalidation, string[] Blockers, string[] Vetoes,
    NasdaqOpportunityIdentity Identity);

public sealed record NasdaqConvergence(DateTimeOffset AsOfUtc, ConvergenceStatus Status, string[] Reasons,
    NasdaqSetupOrigin[] Members, string? OpportunityId, string? ReservationId);

public sealed record NasdaqReservationComparison(IntegratedExperimentResult Control,
    NasdaqIntegratedOutcomeReport? Diagnostic, NasdaqConvergence? Group, NasdaqIntegratedOutcomeReport? Experimental)
{
    public bool EntryAuthorized => false;
    public bool OperationalSignal => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool GrantsStrategicProgression => false;
    public DateTimeOffset? FirstDivergenceUtc => Group?.Status == ConvergenceStatus.Equivalent ? Group.AsOfUtc : null;
}

public static class NasdaqConvergentSetupReservation
{
    public const string Id = "EXP-NQ-CAUSAL-CONVERGENT-SETUP-IDENTITY-RESERVATION-V1";
    private static string Digest<T>(T value) =>
        Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(value)));

    // A single use of the first slot, including rejection. Never partition a conflict into preferred subsets.
    internal static NasdaqConvergence Assess(DateTimeOffset at, IEnumerable<NasdaqSetupOrigin> members, bool filtered)
    {
        var group = members.OrderBy(m => m.AvailableUtc).ThenBy(m => m.CandidateId, StringComparer.Ordinal).ToArray();
        if (group.Length < 2) throw new ArgumentException("Expected competing origins.");
        var vetoes = new SortedSet<string>(group.SelectMany(m => m.Vetoes), StringComparer.Ordinal);
        var differences = new SortedSet<string>(StringComparer.Ordinal);
        var first = group[0].Identity;
        var buy = first.Geometry.Direction == M5FvgDirection.Bullish;
        if (group.DistinctBy(m => m.CandidateId).Count() != group.Length ||
            group.DistinctBy(m => m.LiquidityId).Count() != group.Length)
            vetoes.Add("DuplicateOrigin");
        for (var i = 0; i < group.Length; i++)
        {
            var member = group[i];
            var identity = member.Identity;
            if (member.H4 == IntegratedH4Decision.MissingCoverage) vetoes.Add("InsufficientCoverage");
            if (member.Invalidation != "NoEstablishedInvalidation") vetoes.Add("InvalidatedOrUncertain");
            if (member.Blockers.Contains("PriorOrderingUnresolved")) vetoes.Add("OrderingUnresolved");
            if (filtered && member.H4 != IntegratedH4Decision.Passed) vetoes.Add("H4NotPassed");
            if (identity.SignalCloseUtc != at || member.AvailableUtc > member.ObjectiveSelectedUtc ||
                member.ObjectiveSelectedUtc >= identity.ConfirmationUtc || member.SweepOpenUtc >= member.AvailableUtc ||
                identity.ConfirmationUtc >= identity.FormationUtc || identity.FormationUtc > identity.PullbackUtc ||
                identity.PullbackUtc >= at) vetoes.Add("TemporalDependencyUnresolved");
            if (i > 0)
            {
                var prior = group[i - 1];
                if (member.SweepOpenUtc < prior.AvailableUtc || member.Level == prior.Level)
                    vetoes.Add("SweepOrderUnresolved");
                else if (buy ? member.Level > prior.Level : member.Level < prior.Level)
                    differences.Add("NotSameSideExtension");
            }
            if (identity.Geometry != first.Geometry) differences.Add("DifferentGeometryOrDirection");
            if (identity.MarketEvent != first.MarketEvent || identity.TriggerReference != first.TriggerReference)
                differences.Add("DifferentTrigger");
            if (identity.ActiveAnchor != first.ActiveAnchor || identity.AnchorHistory != first.AnchorHistory ||
                identity.StructuralDependencies != first.StructuralDependencies) differences.Add("DifferentAnchor");
            if (identity.ObjectiveIds != first.ObjectiveIds || identity.ObjectivePrice != first.ObjectivePrice)
                differences.Add("DifferentObjective");
            if (identity != first) differences.Add("DifferentCausalIdentity");
        }
        var status = differences.Count != 0 ? ConvergenceStatus.MaterialConflict :
            vetoes.Count != 0 ? ConvergenceStatus.Unresolved : ConvergenceStatus.Equivalent;
        var opportunity = status == ConvergenceStatus.Equivalent ? Digest(first) : null;
        var reservation = opportunity == null ? null : Digest(new { Id, at, filtered, opportunity,
            origins = group.Select(m => m.CandidateId) });
        return new(at, status, differences.Concat(vetoes).ToArray(), group, opportunity, reservation);
    }

    // Only bounded entry evidence is admitted here. Neither the full lane nor its eventual contact is an input.
    private static NasdaqSetupOrigin Inspect(NasdaqIntegratedEntryReport entry, IntegratedH4Gate gate,
        DateTimeOffset at, string configuration)
    {
        var path = entry.Downstream;
        var source = path.Source;
        var active = source.Replacement!;
        var crossing = source.Crossing!;
        var branch = path.Branches.Single();
        var trigger = branch.Trigger;
        var decision = entry.Decision!;
        var continuation = decision.Continuation!.Formation;
        var signal = entry.Signal!;
        var scan = decision.Scan!;
        var attempt = scan.Attempts.Single(a => a.WindowEligible && a.ConfirmedAtUtc == entry.SignalCloseUtc);
        var objective = source.Target!.Selected!;
        var geometry = entry.Geometry!;
        var buy = geometry.Direction == M5FvgDirection.Bullish;
        var steps = path.Upstream.Steps;
        var reference = branch.MarketEvent.Assertions.Single().Context!;
        var replacements = steps.SelectMany(s => s.References.Where(r => r.CandidateId == gate.Key && r.Replaced)
            .Select(r => r.Replacement!.Anchor)).ToArray();
        var vetoes = new List<string>();
        void Require(bool ok, string reason)
        {
            if (!ok) vetoes.Add(reason);
        }

        Require(entry.State == "DocumentaryGeometry" && source.DocumentaryReady && active.Compatible &&
            active.Order == CrossingM5Order.CrossingBeforeConfirmation && active.Claims.Count == 1 &&
            !active.Arbitration.ArbitrationUnresolved && source.CandidateId == gate.Key &&
            gate.Cross.AsOfUtc == crossing.AvailableAtUtc && source.Direction == gate.Side &&
            (gate.Side == H4ResearchDirection.Buy) == buy && (source.Category is "AL" or "LL") == buy &&
            reference.ReferenceId.Length > 0 && reference.Crossing.EvidenceId == crossing.EvidenceId &&
            (buy ? crossing.Candle.Low < source.Price : crossing.Candle.High > source.Price),
            "EligibilityUnresolved");
        Require(!source.Blockers.Contains("PriorOrderingUnresolved") &&
            crossing.AvailableAtUtc <= active.Anchor.AvailableAtUtc &&
            active.Anchor.AvailableAtUtc <= trigger.EvidenceCandle.OpenTimeUtc &&
            active.FreezeUtc <= trigger.ConfirmedAtUtc, "OrderingUnresolved");
        Require(entry.AsOfUtc == at && entry.EvidenceAvailableUtc == at && signal.AvailableAtUtc == at &&
            trigger.Verified && trigger.Direction == geometry.Direction &&
            branch.MarketEvent.Assertions.All(a => a.AvailableAtUtc <= trigger.ConfirmedAtUtc) &&
            entry.ActiveStop!.ConfirmedAtUtc <= at && entry.ProposedTarget!.SelectedIds.Count > 0 &&
            entry.ProposedTarget.SelectedIds.All(id => entry.TargetContacts?.GetValueOrDefault(id) == "Untouched"),
            "LateOrUnverifiedDependency");
        Require(source.Invalidation is { Reason: "NoEstablishedInvalidation", Evidence: null } &&
            source.Target.Status == "Tracking" && source.Target.Contact == null &&
            branch.Cuts.All(c => c.TargetContact == null && c.OppositeTake == null &&
                c.Origin?.InvalidationUtc is null && c.Continuation?.InversionUtc is null &&
                c.Origin?.EvidenceLimitedAtUtc is null && c.Continuation?.EvidenceLimitedAtUtc is null),
            "InvalidatedOrUncertain");
        Require(trigger.Kind == M5ConfirmationKind.IFVG && trigger.OriginZone != null &&
            decision.Origin?.Formation.Id == trigger.OriginZone.Formation.Id &&
            decision.Origin.InversionUtc == trigger.ConfirmedAtUtc, "TriggerValidityUnresolved");
        Require(objective.References.Count > 0 && objective.References.All(r =>
            r.AvailableAtUtc <= objective.SelectedAtUtc && r.HighSide == buy && r.Price == objective.Price) &&
            (buy ? objective.Price > geometry.EntryReference : objective.Price < geometry.EntryReference),
            "ObjectiveUnavailable");

        var rows = branch.Cuts.SelectMany(c => c.Evidence).ToArray();
        var minutes = rows.Where(r => r.Candle.Timeframe == new Timeframe(1, TimeframeUnit.Minute) &&
            r.Candle.OpenTimeUtc >= crossing.Candle.OpenTimeUtc).OrderBy(r => r.Candle.OpenTimeUtc).ToArray();
        Require(scan.SourceGaps.Count == 0 && path.Stop == "AsOfUtc" && decision.AsOfUtc == at &&
            steps.All(s => s.AsOfUtc <= at && s.Provenance == decision.Provenance) &&
            branch.Cuts.All(c => c.AsOfUtc <= at && c.Provenance == decision.Provenance &&
                c.Evidence.All(r => r.Candle.CloseTimeUtc <= r.AvailableAtUtc && r.AvailableAtUtc <= c.AsOfUtc)) &&
            minutes.Length > 0 && minutes[^1].Candle.CloseTimeUtc == at &&
            minutes.Select((r, i) => r.Candle.OpenTimeUtc == crossing.Candle.OpenTimeUtc.AddMinutes(i)).All(x => x),
            "InsufficientCoverage");
        Require(!minutes.Any(r => r.Candle.OpenTimeUtc >= objective.SelectedAtUtc &&
            (buy ? r.Candle.High >= objective.Price : r.Candle.Low <= objective.Price)), "ObjectiveConsumed");
        var opposite = steps[^1].References.Where(r => (r.Category is "AH" or "LH") == buy).ToArray();
        Require(opposite.Length == 2 && opposite.All(r => r.Price != null && !minutes.Any(m =>
            buy ? m.Candle.High > r.Price : m.Candle.Low < r.Price)), "OppositeTakeOrMissingReference");

        var history = Digest(new { source.OriginalAnchor, replacements });
        var continuity = Digest(branch.Cuts.Select(c => new { c.AsOfUtc, c.Sequence, c.State, c.Evidence,
            c.Origin, c.Continuation, c.Scan, c.TargetContact, c.OppositeTake }));
        var identity = new NasdaqOpportunityIdentity(decision.Provenance, configuration, history,
            active.Anchor.EvidenceId, active.FreezeUtc, Digest(active.References), branch.MarketEvent.MarketEventId,
            branch.MarketEvent.ReferenceKey, trigger.ConfirmedAtUtc, continuation.Id, continuation.FormationUtc,
            attempt.Id, attempt.StartUtc, signal.EvidenceId, signal.Candle.CloseTimeUtc, continuity,
            JsonSerializer.Serialize(objective.References.Select(r => r.Id).Order(StringComparer.Ordinal)),
            objective.Price, entry.ActiveStop!.Id,
            JsonSerializer.Serialize(entry.ProposedTarget!.SelectedIds.Order(StringComparer.Ordinal)), geometry);
        return new(gate.Key, source.Category, reference.ReferenceId, source.Price!.Value, crossing.EvidenceId,
            crossing.Candle.OpenTimeUtc, crossing.AvailableAtUtc, source.DemonstratedIntervals,
            source.OriginalAnchor!.EvidenceId, replacements.Select(x => x.EvidenceId).ToArray(),
            objective.SelectedAtUtc, gate.Decision, source.Invalidation?.Reason ?? "Unknown",
            entry.Blockers.ToArray(), vetoes.ToArray(), identity);
    }

    private static bool HasSetup(NasdaqIntegratedEntryReport e) =>
        e.Geometry != null && e.State == "DocumentaryGeometry";

    public static NasdaqConvergence? Identify(IntegratedComparisonResult comparison, bool filtered, DateTimeOffset horizon)
    {
        if (horizon.Offset != TimeSpan.Zero) throw new ArgumentException("UTC cutoff required.");
        var control = filtered ? comparison.Filtered : comparison.Diagnostic;
        var entries = control.Lanes.Select(l => l.Entry).OfType<NasdaqIntegratedEntryReport>();
        var opening = TimeZoneInfo.ConvertTimeToUtc(comparison.Day.ToDateTime(NasdaqTradingWindowAlignment.Opening),
            NasdaqSupervisedSessionPolicy.Zone);
        var end = TimeZoneInfo.ConvertTimeToUtc(comparison.Day.ToDateTime(NasdaqTradingWindowAlignment.Closing),
            NasdaqSupervisedSessionPolicy.Zone);
        var visible = entries.Where(e => HasSetup(e) && e.AsOfUtc <= horizon &&
            e.EvidenceAvailableUtc >= opening && e.EvidenceAvailableUtc < end && e.EvidenceAvailableUtc <= horizon).ToArray();
        var first = visible.Min(e => e.EvidenceAvailableUtc);
        if (first is not { } at) return null;
        var competitors = visible.Where(e => e.EvidenceAvailableUtc == at).ToArray();
        if (competitors.Length < 2) return null;
        var configuration = comparison.Diagnostic.ConfigurationId;
        var gates = comparison.Gates.ToDictionary(g => g.Key, StringComparer.Ordinal);
        return Assess(at, competitors.Select(e => Inspect(e, gates[e.Downstream.Source.CandidateId!], at, configuration)),
            filtered);
    }

    public static NasdaqReservationComparison Run(IntegratedComparisonResult comparison, bool filtered,
        NasdaqObservedCandle[] observations, DateTimeOffset horizon)
    {
        var control = filtered ? comparison.Filtered : comparison.Diagnostic;
        if (control.Arm != comparison.Diagnostic.Arm || horizon.Offset != TimeSpan.Zero ||
            control.Simulation is { } existing && existing.AsOfUtc != horizon)
            throw new ArgumentException("Mismatched control.");
        var admitted = comparison.Gates.Where(g => !filtered || g.Passed).Select(g => g.Key).Order(StringComparer.Ordinal);
        if (!admitted.SequenceEqual(control.Lanes.Select(l => l.Key).Order(StringComparer.Ordinal)))
            throw new ArgumentException("Mismatched eligibility.");
        var entries = control.Lanes.Select(l => l.Entry).OfType<NasdaqIntegratedEntryReport>().ToArray();
        var group = Identify(comparison, filtered, horizon);
        var diagnostic = entries.Length == 0 ? null : NasdaqIntegratedTradeOutcome.Evaluate(entries, observations, horizon);
        if (group?.Status != ConvergenceStatus.Equivalent)
            return new(control, diagnostic, group, diagnostic);

        // First prove the rejection at the exact cut with no later observations in scope.
        var prefix = entries.Where(e => e.AsOfUtc <= group.AsOfUtc).ToArray();
        var original = NasdaqIntegratedTradeOutcome.Evaluate(prefix, [], group.AsOfUtc);
        if (original.Reason != "ConflictingSetupEvidence" || original.Reservation.ReservedAtUtc != group.AsOfUtc)
            throw new InvalidOperationException("The proposed consolidation does not match the original reservation.");

        // The opportunity owns all origins. The legacy simulator accepts only one technical path.
        var aliases = group.Members.Skip(1).Select(m => m.CandidateId).ToHashSet(StringComparer.Ordinal);
        var projected = entries.Where(e => !aliases.Contains(e.Downstream.Source.CandidateId!)).ToArray();
        var result = NasdaqIntegratedTradeOutcome.Evaluate(projected, observations, horizon);
        if (result.Reservation.ReservedAtUtc != group.AsOfUtc ||
            !result.Reservation.FirstCandidateIds.SequenceEqual(original.Reservation.FirstCandidateIds))
            throw new InvalidOperationException("The first slot must not change.");
        return new(control, diagnostic, group, result);
    }
}
