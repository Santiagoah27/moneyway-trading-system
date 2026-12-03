using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqTargetEvidence(string Id, string Source, decimal? Price, DateTimeOffset OriginUtc,
    DateTimeOffset? ConfirmedAtUtc, string Context, string Contact, string Eligibility);

public sealed record NasdaqTargetSelection(decimal? Price, IReadOnlyList<string> Ids,
    IReadOnlyList<NasdaqTargetEvidence> Evidence);

public sealed class NasdaqActiveStructuralTarget(CandleSeries h1, CandleSeries h4, CandleSeries m5, CandleSeries m1,
    string provenance, bool untouchedOnly)
{
    public const string CandidateId = "EXP-NQ-ACTIVE-STRUCTURAL-TP-V2";

    internal NasdaqTargetSelection Select(NasdaqDownstreamGeometry geometry, M5StructuralStopObservation stop)
    {
        var buy = stop.Direction == M5FvgDirection.Bullish;
        var cut = stop.AsOfUtc;
        var profile = stop.Profile;
        var session = geometry.Targets.Single(t => t.Profile.Policy == StructuralTargetPolicy.NearestAuditedSessionExtreme);
        var evidence = session.Candidates.Select(c => Create(c.Id, "Session", c.Price, c.SourceTimestampUtc,
                c.SourceTimestampUtc, c.AvailableAtUtc, c.Category, c.Reason.ToString()))
            .Concat(Structural(h1, "H1")).Concat(Structural(h4, "H4")).ToArray();
        return Rank(evidence, buy);

        IEnumerable<NasdaqTargetEvidence> Structural(CandleSeries series, string source)
        {
            var visible = series.Candles.TakeWhile(c => c.CloseTimeUtc <= cut).ToArray();
            var first = visible.Length - 1;
            while (first > 0 && visible[first - 1].CloseTimeUtc == visible[first].OpenTimeUtc)
                first--;
            if (first < 0) yield break;
            var episode = visible[first..];
            var pivots = StrictConfirmedPivots.Find(episode, profile.LeftBars, profile.RightBars).ToArray();
            foreach (var (extreme, pivotConfirmed, high, low) in pivots)
            {
                if (high == low || !(buy ? high : low)) continue;
                var opposite = pivots.LastOrDefault(p => p.Extreme.OpenTimeUtc < extreme.OpenTimeUtc &&
                    p.ConfirmedAtUtc <= extreme.CloseTimeUtc && (buy ? p.Low && !p.High : p.High && !p.Low));
                var anchor = opposite.Extreme;
                var broken = anchor is null ? null : episode.FirstOrDefault(c => c.CloseTimeUtc >= pivotConfirmed &&
                    (buy ? c.Close < Math.Min(anchor.Open, anchor.Close) : c.Close > Math.Max(anchor.Open, anchor.Close)));
                var price = buy ? Math.Max(extreme.Open, extreme.Close) : Math.Min(extreme.Open, extreme.Close);
                var id = FormattableString.Invariant($"{provenance}/{series.ProviderId.Value}/{series.Symbol.Value}/{source}/{profile.Id}/{stop.Direction}/{extreme.OpenTimeUtc:O}");
                var context = FormattableString.Invariant($"BodyExtreme;PivotConfirmed={pivotConfirmed:O};PriorOpposite={anchor?.OpenTimeUtc:O}");
                yield return Create(id, source, price, extreme.OpenTimeUtc, extreme.CloseTimeUtc,
                    broken?.CloseTimeUtc, context, broken is null ? "NoConfirmedBodyBreak" : "Eligible");
            }
        }

        NasdaqTargetEvidence Create(string id, string source, decimal? price, DateTimeOffset origin,
            DateTimeOffset interactionStart, DateTimeOffset? confirmed, string context, string reason)
        {
            var contact = "Unknown";
            if (price is { } level && confirmed is { } available && available <= cut)
            {
                contact = ObserveContact(m5, m1, interactionStart, cut, level, buy);
                if (reason == "Eligible" && (buy ? level <= stop.CloseReference.Price : level >= stop.CloseReference.Price))
                    reason = "NotFavorable";
                if (reason == "Eligible" && untouchedOnly && contact != "Untouched")
                    reason = "UntouchedRequired";
            }
            else if (reason == "Eligible") reason = "NotYetObservable";
            return new(id, source, price, origin, confirmed, context, contact, reason);
        }
    }

    internal static NasdaqTargetSelection Rank(IReadOnlyList<NasdaqTargetEvidence> evidence, bool buy)
    {
        var eligible = evidence.Where(row => row.Eligibility == "Eligible" && row.Price.HasValue).ToArray();
        var winner = eligible.OrderBy(row => row.Source switch { "Session" => 0, "H1" => 1, _ => 2 })
            .ThenBy(row => buy ? row.Price : -row.Price).FirstOrDefault();
        return new(winner?.Price, winner is null ? [] : eligible.Where(row => row.Price == winner.Price)
            .Select(row => row.Id).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(), evidence);
    }

    internal static string ObserveContact(CandleSeries m5, CandleSeries m1, DateTimeOffset start,
        DateTimeOffset cut, decimal level, bool buy)
    {
        var boundary = cut.AddTicks(-(cut.Ticks % TimeSpan.FromMinutes(5).Ticks));
        var cursor = start;
        var gap = false;
        var reached = false;
        foreach (var bar in m5.Candles.Where(c => c.OpenTimeUtc >= start && c.CloseTimeUtc <= boundary)
            .Concat(m1.Candles.Where(c => c.OpenTimeUtc >= boundary && c.OpenTimeUtc >= start && c.CloseTimeUtc <= cut)))
        {
            gap |= bar.OpenTimeUtc != cursor;
            cursor = bar.CloseTimeUtc;
            var extreme = buy ? bar.High : bar.Low;
            if (buy ? extreme > level : extreme < level) return "Exceeded";
            reached |= extreme == level;
        }
        if (reached) return "Reached";
        return gap || cursor != cut ? "Unknown" : "Untouched";
    }
}
