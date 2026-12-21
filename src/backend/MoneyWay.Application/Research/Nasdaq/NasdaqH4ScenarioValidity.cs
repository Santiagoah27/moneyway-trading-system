namespace MoneyWay.Application.Research.Nasdaq;

public enum H4StructuralValidity { Unavailable, Unconfirmed, Ambiguous, Intact, Broken }
public enum H4SupportFamily { HistoricalStructure, AlignedContext, Persistence, Wickfill, RetainedScenario }
public enum H4ConflictOrigin { None, Unresolved, Concurrent, RemovedByStructuralInvalidation }

public sealed record H4ScenarioTrace(H4CausalContextEvent Event, string CandleId,
    DateTimeOffset ReferenceAvailableUtc, DateTimeOffset AvailableUtc, TimeSpan Age,
    bool AtLatestClose, bool OrderingUnresolved, string? Exclusion)
{
    public bool ObservedBreakout => Event.Kind == H4CausalContextKind.Breakout && Exclusion is null;
}

public sealed record H4GeometricProtection(H4ConfirmedPivot Pivot, DateTimeOffset PairAvailableUtc,
    H4StructuralValidity Validity, string? InvalidatingCandleId, DateTimeOffset? InvalidatedByUtc)
{
    public string Coordinate => "ExperimentalPivotExtreme";
    public string StructuralPriceAssessment => "human_validation_required";
}

public sealed record H4SupportContribution(H4SupportFamily Family, H4ResearchDirection Direction,
    bool RemovedInC, bool IndependenceUnresolved);

public sealed record H4ProfileValidity(NasdaqH4DirectionProfile Control, string? ScenarioGate,
    IReadOnlyList<H4ScenarioTrace> Scenarios, H4StructuralValidity Validity,
    H4GeometricProtection? Protection, IReadOnlyList<H4SupportContribution> Contributions)
{
    public H4MarketStructureObservation HistoricalStructure => Control.Evidence.StructureEvidence;
    public bool BreakoutWithoutCompletePairs =>
        HistoricalStructure.Status == H4ResearchStatus.InsufficientConfirmedPivots &&
        Scenarios.Any(e => e.ObservedBreakout && e.AtLatestClose);
}

public sealed record H4ScenarioValidityReport(string DatasetId, DateOnly Day, DateTimeOffset QueryUtc,
    NasdaqH4DirectionReport Control, IReadOnlyList<DateTimeOffset> MissingOpensUtc,
    IReadOnlyList<DateTimeOffset> DuplicateOpensUtc, IReadOnlyList<H4ProfileValidity> Profiles,
    NasdaqH4DirectionProbe? VisibleProbe)
{
    public string CandidateId => "EXP-NQ-H4-SCENARIO-STRUCTURAL-VALIDITY-V1";
    public DateTimeOffset EvidenceCutUtc => Control.AsOfUtc;
    public bool HistoryUnavailable => Control.Blocker is not null;
    public bool AuthenticatedAvailability => false;
    public bool ScenarioPrecedenceResolved => false;
    public H4Compatibility StrategicEligibility => H4Compatibility.InsufficientSpecification;
    public H4ResearchDirection[] DirectionsB => Control.Directions;
    public H4ResearchDirection[] DirectionsC => Profiles.SelectMany(p => p.Contributions)
        .Where(c => !c.RemovedInC).Select(c => c.Direction).Distinct().ToArray();
    public H4Compatibility ProbeB => Compare(DirectionsB);
    public H4Compatibility ProbeC => Compare(DirectionsC);
    public H4ConflictOrigin Conflict => Control.Blocker is not null ? H4ConflictOrigin.Unresolved :
        NasdaqH4ScenarioValidity.Attribute(Profiles.SelectMany(p => p.Contributions));
    public bool HumanValidationRequired => true;
    public bool GrantsStrategicProgression => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;

    private H4Compatibility Compare(H4ResearchDirection[] directions) => Control.Blocker is not null
        ? H4Compatibility.InsufficientCoverage
        : NasdaqH4DirectionalCompatibility.Compare(directions, VisibleProbe?.Direction);
}

/// <summary>Two separate projections of one frozen, outcome-free H4 control at one evidence cut.</summary>
public static class NasdaqH4ScenarioValidity
{
    public static H4ScenarioValidityReport Evaluate(string datasetId, DateOnly day,
        NasdaqH4DirectionReport control, DateTimeOffset queryUtc, NasdaqH4DirectionProbe? probe = null)
    {
        ArgumentNullException.ThrowIfNull(control);
        ArgumentException.ThrowIfNullOrWhiteSpace(datasetId);
        if (day == default || queryUtc.Offset != TimeSpan.Zero || control.AsOfUtc.Offset != TimeSpan.Zero ||
            control.ExpectedCloseUtc > control.AsOfUtc ||
            queryUtc < control.AsOfUtc || control.Probe is not null ||
            control.Sources.Any(s => s.Observation.AvailableAtUtc > control.AsOfUtc ||
                s.Observation.Candle.CloseTimeUtc > control.AsOfUtc))
            throw new ArgumentException("A visible, unprobed control and an ordered UTC query are required.");

        var groups = control.Sources.GroupBy(s => s.Observation.Candle.OpenTimeUtc).ToArray();
        var duplicates = groups.Where(g => g.Count() > 1).Select(g => g.Key).ToArray();
        var missing = Enumerable.Range(1, control.RequiredBars)
            .Select(i => control.ExpectedCloseUtc.AddHours(-4 * i))
            .Except(groups.Select(g => g.Key)).Order().ToArray();
        H4ProfileValidity[] profiles = [];
        if (control.Blocker is null)
        {
            if (missing.Length != 0 || duplicates.Length != 0 || control.Sources.Count != control.RequiredBars ||
                control.Sources.Select(s => s.Observation.EvidenceId).Distinct().Count() != control.RequiredBars)
                throw new ArgumentException("Inconsistent H4 control identity or grid.");
            if (!control.Profiles.Select(p => p.Evidence.StructureEvidence.Profile)
                .SequenceEqual(H4PivotProfile.InitialResearchProfiles))
                throw new ArgumentException("Expected the complete frozen profile set.");
            var rows = control.Sources.ToDictionary(s => s.Observation.Candle.OpenTimeUtc, s => s.Observation);
            profiles = control.Profiles.Select(p => Project(control, p, rows)).ToArray();
        }

        // A later probe can query frozen evidence, but never selects a profile, event or reference.
        var visible = probe is not null && probe.AvailableAtUtc.Offset == TimeSpan.Zero &&
            probe.AvailableAtUtc <= queryUtc && Enum.IsDefined(probe.Direction) &&
            !string.IsNullOrWhiteSpace(probe.EvidenceId) ? probe : null;
        return new(datasetId, day, queryUtc, control, missing, duplicates, profiles, visible);
    }

    internal static H4ConflictOrigin Attribute(IEnumerable<H4SupportContribution> contributions)
    {
        var all = contributions.ToArray();
        if (all.Select(c => c.Direction).Distinct().Count() < 2) return H4ConflictOrigin.None;
        var live = all.Where(c => !c.RemovedInC).ToArray();
        if (live.Where(c => !c.IndependenceUnresolved).Select(c => c.Direction).Distinct().Count() == 2)
            return H4ConflictOrigin.Concurrent;
        if (live.Length == 0 || live.Any(c => c.IndependenceUnresolved))
            return H4ConflictOrigin.Unresolved;
        return H4ConflictOrigin.RemovedByStructuralInvalidation;
    }

    private static H4ProfileValidity Project(NasdaqH4DirectionReport control, NasdaqH4DirectionProfile profile,
        IReadOnlyDictionary<DateTimeOffset, NasdaqObservedCandle> rows)
    {
        var evidence = profile.Evidence;
        var structure = evidence.StructureEvidence;
        var persistence = profile.Persistent;
        var pair = persistence.Structure;
        if (structure.SourceProvenance != control.Provenance || evidence.AsOfUtc != control.ExpectedCloseUtc ||
            structure.RequestedStartUtc != rows.Keys.Min() || structure.AsOfUtc != evidence.AsOfUtc ||
            persistence.PreparationUtc != evidence.AsOfUtc || persistence.ProfileId != structure.Profile.Id ||
            pair is null || pair.SourceProvenance != structure.SourceProvenance || pair.Profile != structure.Profile ||
            pair.RequestedStartUtc != structure.RequestedStartUtc || pair.AsOfUtc != structure.AsOfUtc ||
            pair.CurrentHigh != structure.CurrentHigh || pair.CurrentLow != structure.CurrentLow ||
            pair.PreviousHigh != structure.PreviousHigh || pair.PreviousLow != structure.PreviousLow ||
            pair.Classification != structure.Classification ||
            !evidence.ClosedSourceCandles.SequenceEqual(control.Sources.Select(s => s.Observation.Candle)))
            throw new ArgumentException("The two frozen assessments must describe the same pivot pair and window.");

        // An out-of-order receipt can postpone knowledge of the prefix beyond its nominal close.
        var knownByClose = new Dictionary<DateTimeOffset, DateTimeOffset>();
        var latest = DateTimeOffset.MinValue;
        foreach (var source in control.Sources)
        {
            var row = source.Observation;
            if (row.AvailableAtUtc > latest) latest = row.AvailableAtUtc;
            knownByClose.Add(row.Candle.CloseTimeUtc, latest);
        }

        DateTimeOffset KnownThrough(DateTimeOffset close) => knownByClose[close];

        H4ScenarioTrace Trace(H4CausalContextEvent item)
        {
            var candle = item.ObservationCandle;
            var origin = item.OriginalBreakoutOpenUtc ?? candle.OpenTimeUtc;
            var reference = item.Reference;
            var known = KnownThrough(reference.ConfirmedAtUtc);
            var atOpen = KnownThrough(origin);
            var available = KnownThrough(candle.CloseTimeUtc);
            var simultaneous = evidence.ContextEvents.Count(e => e.ObservedAtUtc == item.ObservedAtUtc) > 1 ||
                evidence.SimultaneousExtremeOpensUtc.Contains(reference.ExtremeOpenUtc) ||
                item.ObservedAtUtc == evidence.AsOfUtc && evidence.ContextState == H4CausalContextState.Ambiguous;
            var exclusion = !structure.ConfirmedPivots.Contains(reference) ? "ReferenceOutsideProfile" :
                reference.ConfirmedAtUtc > origin || known > origin ? "ReferenceUnavailableAtOpen" :
                atOpen > origin ? "IncompletePrefixAtOpen" : null;
            return new(item, rows[candle.OpenTimeUtc].EvidenceId, known, available,
                control.AsOfUtc - item.ObservedAtUtc, item.ObservedAtUtc == evidence.AsOfUtc, simultaneous, exclusion);
        }

        var events = evidence.ContextEvents.Select(Trace).ToArray();
        var side = evidence.ConfirmedStructureDirection;
        var validity = persistence.Status switch
        {
            "PersistentConfirmedH4Structure" => H4StructuralValidity.Intact,
            "H4ProtectivePivotBroken" => H4StructuralValidity.Broken,
            "AmbiguousH4Preparation" or "AmbiguousH4Pair" => H4StructuralValidity.Ambiguous,
            "UnconfirmedH4Structure" => H4StructuralValidity.Unconfirmed,
            _ => H4StructuralValidity.Unavailable
        };
        H4GeometricProtection? protection = null;
        if (side is not null && structure.CurrentHigh is { } high && structure.CurrentLow is { } low)
        {
            var pivot = side == H4ResearchDirection.Buy ? low : high;
            var activation = KnownThrough(high.ConfirmedAtUtc > low.ConfirmedAtUtc ? high.ConfirmedAtUtc : low.ConfirmedAtUtc);
            var loss = persistence.InvalidatingClose;
            if (validity == H4StructuralValidity.Broken && (loss is null ||
                !rows.TryGetValue(loss.OpenTimeUtc, out var witness) || witness.Candle != loss))
                throw new ArgumentException("Missing or mismatched protective loss evidence.");
            protection = new(pivot, activation, validity, loss is null ? null : rows[loss.OpenTimeUtc].EvidenceId,
                loss is null ? null : KnownThrough(loss.CloseTimeUtc));
        }

        // Only the historical structure contribution depends exclusively on this exact pair.
        var contributions = new List<H4SupportContribution>();
        if (side is { } historical)
            contributions.Add(new(H4SupportFamily.HistoricalStructure, historical,
                protection?.Validity == H4StructuralValidity.Broken, validity != H4StructuralValidity.Intact));
        if (evidence.ContextAlignedDirection is { } aligned)
            contributions.Add(new(H4SupportFamily.AlignedContext, aligned, false, true));
        if (persistence.Direction is { } persistent)
            contributions.Add(new(H4SupportFamily.Persistence, persistent, false, validity != H4StructuralValidity.Intact));
        AddScenario(H4SupportFamily.Wickfill, profile.Wickfill.Scenario);
        AddScenario(H4SupportFamily.RetainedScenario, profile.Retained);

        void AddScenario(H4SupportFamily family, NasdaqH4ScenarioAssessment scenario)
        {
            if (scenario.Decision.Direction is not { } direction) return;
            var selected = events.FirstOrDefault(e => e.Event == scenario.SelectedScenario);
            var uncertain = selected is null || selected.OrderingUnresolved || selected.Exclusion is not null ||
                selected.Event.Reference == protection?.Pivot;
            contributions.Add(new(family, direction, false, uncertain));
        }

        return new(profile, NasdaqH4ScenarioResearch.PreparationBlock(evidence), events, validity,
            protection, contributions.AsReadOnly());
    }
}
