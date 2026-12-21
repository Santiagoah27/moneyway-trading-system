namespace MoneyWay.Application.Research.Nasdaq;

// Keys are scoped to one provider, instrument, dataset, H4 window and source pin.
public sealed record H4LineagePivot(string Key, int Profile, H4PivotKind Side, decimal Price,
    DateTimeOffset FormedUtc, DateTimeOffset? ConfirmedUtc, DateTimeOffset? KnownUtc, string EvidenceId)
{
    public decimal? StructuralPrice => null;
    public string Coordinate => "ExperimentalPivotExtreme";
}

public enum H4LinkState { Excluded, NoMember, MultipleMembers, Unordered, PreviouslyLost, Live, Broken }

public sealed record H4ProtectionLink(int Profile, string BrokenKey, string BreakId, H4ResearchDirection Direction,
    DateTimeOffset OpenUtc, DateTimeOffset CloseUtc, DateTimeOffset AvailableUtc, string[] Candidates,
    bool BoundaryEquality, H4LinkState State, string? Exclusion, string? ProtectionKey,
    DateTimeOffset? LostCloseUtc, DateTimeOffset? LossKnownUtc, string? LossId)
{
    public DateTimeOffset? ProtectedFromUtc => State is H4LinkState.Live or H4LinkState.Broken ? AvailableUtc : null;
}

public sealed record H4LinkRelation(int Left, int Right, string[] Shared, bool SameBreak,
    bool Duplicate, int? Outer, bool Independent);

public sealed record H4LineageReport(H4ScenarioValidityReport Control, H4LineagePivot[] Pivots,
    H4ProtectionLink[] Links, H4LinkRelation[] Relations)
{
    public const string Id = "EXP-NQ-H4-STRUCTURAL-REFERENCE-LINEAGE-V1";
    public H4ResearchDirection[] A => Control.DirectionsC;
    public H4ResearchDirection[] B => Links.Where(l => l.State == H4LinkState.Live)
        .Select(l => l.Direction).Distinct().ToArray();
    public H4ResearchDirection[] C => A.Union(B).ToArray();
    public H4Compatibility ProbeA => Control.ProbeC;
    public H4Compatibility ProbeB => Compare(B);
    public H4Compatibility ProbeC => Compare(C);
    public bool IndependentOpposition => Relations.Any(r => r.Independent &&
        Links[r.Left].Direction != Links[r.Right].Direction);
    public H4ConflictOrigin Conflict => Control.HistoryUnavailable ? H4ConflictOrigin.Unresolved :
        C.Length > 1 ? IndependentOpposition || Control.Conflict == H4ConflictOrigin.Concurrent
            ? H4ConflictOrigin.Concurrent : H4ConflictOrigin.Unresolved :
        Control.Conflict == H4ConflictOrigin.RemovedByStructuralInvalidation
            ? H4ConflictOrigin.RemovedByStructuralInvalidation : H4ConflictOrigin.None;
    public bool OperationalSignal => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool GrantsStrategicProgression => false;
    public bool HumanValidationRequired => true;

    private H4Compatibility Compare(H4ResearchDirection[] sides) => Control.HistoryUnavailable
        ? H4Compatibility.InsufficientCoverage
        : NasdaqH4DirectionalCompatibility.Compare(sides, Control.VisibleProbe?.Direction);
}

public static class NasdaqH4StructuralReferenceLineage
{
    public static H4LineageReport Evaluate(string dataset, DateOnly day, NasdaqH4DirectionReport source,
        DateTimeOffset queryUtc, NasdaqH4DirectionProbe? probe = null)
    {
        var control = NasdaqH4ScenarioValidity.Evaluate(dataset, day, source, queryUtc, probe);
        if (control.HistoryUnavailable) return new(control, [], [], []);
        var rows = source.Sources.Select(s => s.Observation).OrderBy(s => s.Candle.OpenTimeUtc).ToArray();
        var byOpen = rows.ToDictionary(r => r.Candle.OpenTimeUtc);
        var through = new Dictionary<DateTimeOffset, DateTimeOffset>();
        var known = DateTimeOffset.MinValue;
        foreach (var row in rows)
        {
            if (row.AvailableAtUtc > known) known = row.AvailableAtUtc;
            through.Add(row.Candle.CloseTimeUtc, known);
        }

        var pivots = new List<H4LineagePivot>();
        var links = new List<H4ProtectionLink>();
        foreach (var profile in control.Profiles)
        {
            var evidence = profile.Control.Evidence;
            var n = profile.HistoricalStructure.Profile.LeftBars;
            var members = evidence.ConfirmedReferences.Concat(evidence.ProvisionalReferences).Select(p =>
            {
                var id = byOpen[p.ExtremeOpenUtc].EvidenceId;
                return new H4LineagePivot($"{id}/{p.Side}", n, p.Side, p.Price, p.ExtremeOpenUtc,
                    p.ConfirmedAtUtc, p.ConfirmedAtUtc is { } t ? through[t] : null, id);
            }).ToArray();
            pivots.AddRange(members);
            foreach (var trace in profile.Scenarios.Where(e => e.Event.Kind == H4CausalContextKind.Breakout))
            {
                var move = trace.Event;
                var bar = move.ObservationCandle;
                var reference = members.Single(p => p.FormedUtc == move.Reference.ExtremeOpenUtc &&
                    p.Side == move.Reference.Kind && p.Price == move.Reference.Price);
                var candidates = members.Where(p => p.Side != reference.Side &&
                    p.FormedUtc > reference.FormedUtc && p.FormedUtc < bar.OpenTimeUtc &&
                    p.KnownUtc <= bar.OpenTimeUtc).ToArray();
                var simultaneous = profile.Scenarios.Count(e => e.Event.ObservedAtUtc == move.ObservedAtUtc) > 1 ||
                    candidates.Append(reference).Any(p => members.Any(other => other.FormedUtc == p.FormedUtc &&
                        other.Side != p.Side && other.KnownUtc <= bar.OpenTimeUtc));
                var state = trace.Exclusion != null ? H4LinkState.Excluded :
                    candidates.Length == 0 ? H4LinkState.NoMember :
                    candidates.Length > 1 ? H4LinkState.MultipleMembers :
                    simultaneous ? H4LinkState.Unordered : H4LinkState.Live;
                var protection = state == H4LinkState.Live ? candidates[0] : null;
                NasdaqObservedCandle? loss = null;
                if (protection != null)
                {
                    loss = rows.FirstOrDefault(r => r.Candle.OpenTimeUtc > protection.FormedUtc &&
                        (move.Direction == H4ResearchDirection.Buy
                            ? r.Candle.Close < protection.Price : r.Candle.Close > protection.Price));
                    if (loss != null)
                        state = loss.Candle.CloseTimeUtc <= bar.CloseTimeUtc
                            ? H4LinkState.PreviouslyLost : H4LinkState.Broken;
                }
                links.Add(new(n, reference.Key, trace.CandleId, move.Direction, bar.OpenTimeUtc,
                    bar.CloseTimeUtc, trace.AvailableUtc, candidates.Select(p => p.Key).ToArray(),
                    candidates.Append(reference).Any(p => p.KnownUtc == bar.OpenTimeUtc), state,
                    trace.Exclusion, protection?.Key, loss?.Candle.CloseTimeUtc,
                    loss == null ? null : through[loss.Candle.CloseTimeUtc], loss?.EvidenceId));
            }
        }
        return new(control, pivots.ToArray(), links.ToArray(), Relate(pivots, links));
    }

    internal static H4LinkRelation[] Relate(IReadOnlyList<H4LineagePivot> pivots,
        IReadOnlyList<H4ProtectionLink> links)
    {
        var lookup = pivots.ToDictionary(p => (p.Profile, p.Key));
        var result = new List<H4LinkRelation>();
        for (var i = 0; i < links.Count; i++)
        for (var j = i + 1; j < links.Count; j++)
        {
            var a = links[i];
            var b = links[j];
            var shared = a.Candidates.Append(a.BrokenKey).Intersect(b.Candidates.Append(b.BrokenKey)).ToArray();
            var same = a.BreakId == b.BreakId && a.BrokenKey == b.BrokenKey && a.Direction == b.Direction;
            var duplicate = same && a.ProtectedFromUtc != null && a.ProtectionKey == b.ProtectionKey &&
                b.ProtectedFromUtc != null;
            int? outer = null;
            var independent = false;
            if (a.ProtectedFromUtc != null && b.ProtectedFromUtc != null)
            {
                var x = lookup[(a.Profile, a.BrokenKey)];
                var y = lookup[(b.Profile, b.BrokenKey)];
                var u = lookup[(a.Profile, a.ProtectionKey!)];
                var v = lookup[(b.Profile, b.ProtectionKey!)];
                if (Contains(x, u, a, y, v, b)) outer = i;
                if (Contains(y, v, b, x, u, a)) outer = j;
                independent = shared.Length == 0 && a.State == H4LinkState.Live && b.State == H4LinkState.Live &&
                    (a.CloseUtc < y.FormedUtc.AddHours(-4 * b.Profile) ||
                     b.CloseUtc < x.FormedUtc.AddHours(-4 * a.Profile));
            }
            if (shared.Length > 0 || outer != null || independent || a.BreakId == b.BreakId)
                result.Add(new(i, j, shared, same, duplicate, outer, independent));
        }
        return result.ToArray();
    }

    private static bool Contains(H4LineagePivot x, H4LineagePivot u, H4ProtectionLink a,
        H4LineagePivot y, H4LineagePivot v, H4ProtectionLink b) =>
        x.FormedUtc < y.FormedUtc && a.CloseUtc > b.CloseUtc &&
        Math.Min(x.Price, u.Price) < Math.Min(y.Price, v.Price) &&
        Math.Max(x.Price, u.Price) > Math.Max(y.Price, v.Price);
}
