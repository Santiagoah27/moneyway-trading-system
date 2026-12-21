using MoneyWay.Application.MarketData.Candles;
using MoneyWay.Application.MarketData.StructuralBreaks;
using MoneyWay.Application.Strategies.Nasdaq.ReplayInputs;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum H4Membership { NotAvailable, Insufficient, Multiple, Unique }
public enum H4TurnRelation { Equivalent, Inclusion, Partial, SharedDependency, Independent, Unresolved }

// All indices refer to the ordered H4 sources in this exact lineage window.
public sealed record H4TurnVertex(int[] Members, decimal StructuralPrice, int[] BodyOwners,
    decimal ProtectionAnchor, int[] AnchorOwners, DateTimeOffset KnownUtc);

public sealed record H4TurnRoute(H4TurnVertex Origin, H4TurnVertex Turn, string Route,
    int? Terminal, int[] Migrations, int? FirstTurn, int EvidenceStart, int? BodyLoss, int? WickLoss);

public sealed record H4TurnRejection(int[] Origin, string Reason, int? Witness);

public sealed record H4TurnEvidence(int Link, H4ResearchDirection Direction, int Pivot, int? CorrectionStart,
    int Break, DateTimeOffset PivotConfirmedUtc, DateTimeOffset PivotKnownUtc, DateTimeOffset AvailableUtc,
    H4Membership Membership, string? Uncertainty, H4TurnRoute[] Routes, H4TurnRejection[] Rejections)
{
    public H4TurnRoute? Selected => Membership == H4Membership.Unique ? Routes.Single() : null;
    public bool Live => Selected is { BodyLoss: null };
}

public sealed record H4TurnEdge(int Left, int Right, H4TurnRelation Relation, int[] SharedMembers,
    int[] SharedAnchors, bool SameOrigin, bool SameBreak, int? Outer, bool LiveOpposition);

public sealed record H4TurnReport(H4LineageReport Baseline, H4TurnEvidence[] Turns, H4TurnEdge[] Edges)
{
    public const string Id = "EXP-NQ-H4-CAUSAL-STRUCTURAL-TURN-MEMBERSHIP-V1";
    public H4ResearchDirection[] E => Turns.Where(t => t.Live).Select(t => t.Direction).Distinct().ToArray();
    public bool PriorOpposition => Baseline.Control.Conflict == H4ConflictOrigin.Concurrent ||
        Baseline.IndependentOpposition;
    public bool IndependentOpposition => Edges.Any(e => e.LiveOpposition && e.Relation == H4TurnRelation.Independent);
    public H4ResearchDirection[] F => PriorOpposition ? [H4ResearchDirection.Buy, H4ResearchDirection.Sell] :
        Turns.Where(t => t.Live && !Edges.Any(e => e.Relation == H4TurnRelation.Equivalent &&
            e.Right == t.Link && Turns[e.Left].Live)).Select(t => t.Direction).Distinct().ToArray();
    public H4Compatibility ProbeE => Compare(E);
    public H4Compatibility ProbeF => Compare(F);
    public bool GrantsStrategicProgression => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
    public bool HumanValidationRequired => true;
    public bool AuthenticatedAvailability => false;

    private H4Compatibility Compare(H4ResearchDirection[] sides) => Baseline.Control.HistoryUnavailable
        ? H4Compatibility.InsufficientCoverage
        : NasdaqH4DirectionalCompatibility.Compare(sides, Baseline.Control.VisibleProbe?.Direction);
}

/// <summary>Event-local hypotheses only. No synthetic completed pair or canonical replay input.</summary>
public static class NasdaqH4CausalStructuralTurnMembership
{
    public static H4TurnReport Evaluate(string dataset, DateOnly day, NasdaqH4DirectionReport source,
        DateTimeOffset queryUtc, NasdaqH4DirectionProbe? probe = null)
    {
        var baseline = NasdaqH4StructuralReferenceLineage.Evaluate(dataset, day, source, queryUtc, probe);
        if (baseline.Control.HistoryUnavailable) return new(baseline, [], []);
        var window = new Window(source.Sources.Select(s => s.Observation).ToArray());
        var turns = baseline.Links.Select((link, index) =>
        {
            var pivot = baseline.Pivots.Single(p => p.Profile == link.Profile && p.Key == link.BrokenKey);
            var profile = baseline.Control.Profiles.Single(p => p.HistoricalStructure.Profile.LeftBars == link.Profile);
            var simultaneous = profile.Scenarios.Count(e => e.Event.ObservedAtUtc == link.CloseUtc) > 1 ||
                baseline.Pivots.Any(p => p.Profile == pivot.Profile && p.FormedUtc == pivot.FormedUtc &&
                    p.Side != pivot.Side && p.KnownUtc <= link.OpenUtc);
            return window.Resolve(index, link, pivot, simultaneous);
        }).ToArray();
        return new(baseline, turns, Relate(turns));
    }

    // Every inclusion-maximal contiguous intersection containing the seed.
    // Enumerating left boundaries preserves alternatives on either side of a wide body.
    internal static IEnumerable<int[]> Clusters(Candle[] bars, int start, int seed, int end,
        StructuralTurnBodyCoordinateSide side, decimal anchor)
    {
        bool Within(int i) => side == StructuralTurnBodyCoordinateSide.Upper
            ? bars[i].High <= anchor : bars[i].Low >= anchor;
        decimal Low(int i) => Math.Min(bars[i].Open, bars[i].Close);
        decimal High(int i) => Math.Max(bars[i].Open, bars[i].Close);
        var floor = decimal.MinValue;
        var ceiling = decimal.MaxValue;
        for (var left = seed; left >= start && Within(left); left--)
        {
            floor = Math.Max(floor, Low(left));
            ceiling = Math.Min(ceiling, High(left));
            if (floor > ceiling) break;
            var lo = floor;
            var hi = ceiling;
            var right = seed;
            while (right < end && Within(right + 1) && Low(right + 1) <= hi && High(right + 1) >= lo)
            {
                right++;
                lo = Math.Max(lo, Low(right));
                hi = Math.Min(hi, High(right));
            }
            if (left > start && Within(left - 1) && Low(left - 1) <= hi && High(left - 1) >= lo) continue;
            yield return Enumerable.Range(left, right - left + 1).ToArray();
        }
    }

    internal sealed class Window
    {
        private readonly Candle[] bars;
        private readonly DateTimeOffset[] known;
        private readonly StructuralTurnGeometryCalculator geometry = new();
        private readonly StructuralBodyCloseBreakCalculator breaks = new();
        private readonly CandleBodyDirectionCalculator body = new();
        private readonly CorrectionBodyDirectionCalculator correction = new();

        internal Window(NasdaqObservedCandle[] rows)
        {
            bars = rows.Select(r => r.Candle).ToArray();
            known = new DateTimeOffset[rows.Length];
            for (var i = 0; i < rows.Length; i++)
                known[i] = i > 0 && known[i - 1] > rows[i].AvailableAtUtc ? known[i - 1] : rows[i].AvailableAtUtc;
        }

        private H4TurnVertex Vertex(int[] members, StructuralTurnGeometryResult value,
            DateTimeOffset available, int? extraWick = null)
        {
            var upper = value.Side == StructuralTurnBodyCoordinateSide.Upper;
            var bodies = members.Where(i => (upper ? Math.Max(bars[i].Open, bars[i].Close) :
                Math.Min(bars[i].Open, bars[i].Close)) == value.StructuralPrice).ToArray();
            var owners = extraWick is { } wick ? members.Append(wick) : members;
            var anchors = owners.Where(i => (upper ? bars[i].High : bars[i].Low) == value.ProtectionAnchor).ToArray();
            if (bodies.Length == 0 || anchors.Length == 0) throw new InvalidOperationException("Unbound coordinate.");
            return new(members, value.StructuralPrice, bodies, value.ProtectionAnchor, anchors, available);
        }

        internal H4TurnEvidence Resolve(int index, H4ProtectionLink link, H4LineagePivot pivot, bool simultaneous)
        {
            var seed = Array.FindIndex(bars, b => b.OpenTimeUtc == pivot.FormedUtc);
            var end = Array.FindIndex(bars, b => b.OpenTimeUtc == link.OpenUtc);
            var buy = link.Direction == H4ResearchDirection.Buy;
            var impulse = buy ? CandleBodyDirection.Bullish : CandleBodyDirection.Bearish;
            var active = buy ? StructuralTurnBodyCoordinateSide.Upper : StructuralTurnBodyCoordinateSide.Lower;
            var side = buy ? StructuralTurnBodyCoordinateSide.Lower : StructuralTurnBodyCoordinateSide.Upper;
            var candidate = buy ? StructuralCandidateExtremeSide.Lower : StructuralCandidateExtremeSide.Upper;
            var direction = buy ? StructuralBreakDirection.Upper : StructuralBreakDirection.Lower;
            var adverse = buy ? StructuralBreakDirection.Lower : StructuralBreakDirection.Upper;
            var routes = new List<H4TurnRoute>();
            var rejects = new List<H4TurnRejection>();
            int? start = null;
            H4TurnEvidence Result(H4Membership state, string? reason) => new(index, link.Direction, seed, start,
                end, pivot.ConfirmedUtc!.Value, pivot.KnownUtc!.Value, link.AvailableUtc, state, reason,
                routes.ToArray(), rejects.ToArray());

            if (link.Exclusion != null || pivot.KnownUtc > link.OpenUtc || known[end - 1] > link.OpenUtc)
                return Result(H4Membership.NotAvailable, link.Exclusion ?? "LatePrefix");
            for (var i = seed; i < end; i++)
            {
                if (!correction.Evaluate(buy ? CorrectionOriginExtremeSide.Ceiling : CorrectionOriginExtremeSide.Floor,
                    body.Evaluate(bars[i]))) continue;
                start = i;
                break;
            }
            if (start is not { } first) return Result(H4Membership.NotAvailable, "NoCorrectiveCloseBeforeBreak");

            foreach (var ids in Clusters(bars, 0, seed, first, active, pivot.Price))
            {
                var origin = geometry.Evaluate(ids.Select(i => bars[i]).ToArray(), active);
                var frozen = Vertex(ids, origin, known[Math.Max(first, seed + link.Profile)]);
                var prior = Array.FindIndex(bars, seed + 1, end - seed - 1, b =>
                    breaks.Evaluate(b, origin.StructuralPrice, direction).IsConfirmed ||
                    (buy ? b.High > pivot.Price : b.Low < pivot.Price));
                if (prior >= 0)
                {
                    rejects.Add(new(ids, breaks.Evaluate(bars[prior], origin.StructuralPrice, direction).IsConfirmed
                        ? "EarlierBodyBreak" : "OriginReset", prior));
                    continue;
                }
                if (!breaks.Evaluate(bars[end], origin.StructuralPrice, direction).IsConfirmed)
                {
                    rejects.Add(new(ids, "UnconfirmedBreak", end));
                    continue;
                }
                var terminal = Array.FindIndex(bars, first + 1, end - first, b => body.Evaluate(b) == impulse);
                if (terminal < 0)
                {
                    rejects.Add(new(ids, "MissingImpulseBody", end));
                    continue;
                }

                // Reuse the correction primitive: the terminal wick can own the anchor without owning the body.
                var members = Enumerable.Range(first, terminal - first).ToArray();
                var candles = bars[first..terminal];
                var provisional = new CorrectionCandidateTurnCalculator().Evaluate(candles,
                    geometry.Evaluate(candles, side), candidate, bars[terminal], impulse);
                var migrations = new List<int>();
                int? firstTurn = null;
                var anchor = provisional.Geometry.ProtectionAnchor;
                for (var k = terminal + 1; k <= end; k++)
                {
                    var migration = new StructuralCandidateExtremeCalculator().Evaluate(anchor,
                        buy ? bars[k].Low : bars[k].High, candidate);
                    if (migration.WasReplaced)
                    {
                        migrations.Add(k);
                        anchor = migration.ResultingExtreme;
                        firstTurn = null;
                    }
                    if (k < end && migrations.Count > 0 && firstTurn == null && body.Evaluate(bars[k]) == impulse)
                        firstTurn = k;
                }

                void Add(H4TurnVertex turn, string route)
                {
                    if (buy ? turn.StructuralPrice >= frozen.StructuralPrice : turn.StructuralPrice <= frozen.StructuralPrice)
                    {
                        rejects.Add(new(ids, "UnorderedCoordinates", end));
                        return;
                    }
                    int? Loss(decimal price)
                    {
                        var k = Array.FindIndex(bars, end + 1, b => breaks.Evaluate(b, price, adverse).IsConfirmed);
                        return k < 0 ? null : k;
                    }
                    var dependency = Math.Min(seed - link.Profile, Math.Max(0, ids[0] - 1));
                    routes.Add(new(frozen, turn, route, terminal, migrations.ToArray(), firstTurn,
                        dependency, Loss(turn.StructuralPrice), Loss(turn.ProtectionAnchor)));
                }

                if (migrations.Count == 0)
                {
                    Add(Vertex(members, provisional.Geometry, known[Math.Max(terminal, seed + link.Profile)], terminal),
                        "Direct");
                }
                else if (migrations[^1] == end)
                {
                    if (body.Evaluate(bars[end]) != impulse)
                        rejects.Add(new(ids, "008HumanPriceRequired", end));
                    else
                        Add(Vertex([end], geometry.Evaluate([bars[end]], side), known[end]), "007Directional");
                }
                else
                {
                    foreach (var rebuilt in Clusters(bars, first, migrations[^1], end - 1, side, anchor))
                        Add(Vertex(rebuilt, geometry.Evaluate(rebuilt.Select(i => bars[i]).ToArray(), side),
                            known[end]), "009RebuiltCandidate");
                }
            }

            if (routes.Count > 1) return Result(H4Membership.Multiple, "MultipleCompatibleSequences");
            if (routes.Count == 0) return Result(H4Membership.Insufficient, "NoCompatibleSequence");
            if (simultaneous || link.State == H4LinkState.Unordered)
                return Result(H4Membership.Insufficient, "OrderingUnresolved");
            return Result(H4Membership.Unique, null);
        }
    }

    internal static H4TurnEdge[] Relate(H4TurnEvidence[] turns)
    {
        var edges = new List<H4TurnEdge>();
        for (var i = 0; i < turns.Length; i++)
        for (var j = i + 1; j < turns.Length; j++)
        {
            var x = turns[i];
            var y = turns[j];
            if (x.Selected is not { } a || y.Selected is not { } b) continue;
            var common = a.Turn.Members.Intersect(b.Turn.Members).ToArray();
            var anchors = a.Turn.AnchorOwners.Intersect(b.Turn.AnchorOwners).ToArray();
            var sameOrigin = a.Origin.Members.SequenceEqual(b.Origin.Members);
            var sameBreak = x.Break == y.Break;
            var equivalent = x.Direction == y.Direction && sameBreak && sameOrigin &&
                a.Turn.Members.SequenceEqual(b.Turn.Members) &&
                a.Turn.AnchorOwners.SequenceEqual(b.Turn.AnchorOwners);
            int? outer = common.Length == a.Turn.Members.Length && common.Length < b.Turn.Members.Length ? j :
                common.Length == b.Turn.Members.Length && common.Length < a.Turn.Members.Length ? i : null;
            var shared = sameBreak || anchors.Length > 0 ||
                a.Origin.Members.Concat(a.Turn.Members).Append(x.Break)
                    .Intersect(b.Origin.Members.Concat(b.Turn.Members).Append(y.Break)).Any();
            var relation = equivalent ? H4TurnRelation.Equivalent :
                outer != null ? H4TurnRelation.Inclusion :
                common.Length > 0 ? H4TurnRelation.Partial :
                shared ? H4TurnRelation.SharedDependency :
                x.Break + 1 < b.EvidenceStart || y.Break + 1 < a.EvidenceStart
                    ? H4TurnRelation.Independent : H4TurnRelation.Unresolved;
            edges.Add(new(i, j, relation, common, anchors, sameOrigin, sameBreak, outer,
                x.Live && y.Live && x.Direction != y.Direction));
        }
        return edges.ToArray();
    }
}
