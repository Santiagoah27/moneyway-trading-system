using MoneyWay.Application.MarketData.Replay;
using MoneyWay.Application.StrategyReplay;
using MoneyWay.Domain.MarketData;
using MoneyWay.Domain.Strategies;
using static MoneyWay.Application.Research.Nasdaq.NasdaqStructuralResumption;

namespace MoneyWay.Application.Research.Nasdaq;

/// <summary>Private Development research only. No operational evaluator or broker binding.</summary>
public static class NasdaqInternalPivotReclaim
{
    public const string Id = "EXP-NQ-INTERNAL-PIVOT-RECLAIM-V1";
    private static readonly Timeframe Five = new(5, TimeframeUnit.Minute);

    // Keep the frozen control file and its compiled trace contract untouched.
    // The only decision delta is the fallback in Advance, after the original full-range test.
    private sealed class Pattern
    {
        public readonly List<Pivot> References = [];
        public readonly List<Step> Events = [];
        public bool Found { get; private set; }
        public DateTimeOffset? Signal { get; private set; }
        public InternalEvidence? Internal { get; private set; }
        private decimal? edge;
        private bool frozen;

        // The decision layer receives one bounded canonical frame. It cannot see the session mask.
        public string? Advance(StrategyReplayContext context, DateTimeOffset start, DateTimeOffset end)
        {
            var now = context.AsOfUtc;
            if (!context.TryGetFrame(Minute, out var m1) || m1!.CurrentCandle.CloseTimeUtc != now)
                throw new InvalidDataException("M1 evidence boundary");
            var bar = m1.CurrentCandle;
            if (!Found)
            {
                if (!context.WasUpdated(Five) || !context.TryGetFrame(Five, out var m5)) return null;
                foreach (var p in StrictConfirmedPivots.Find(m5!.AvailableCandles.TakeLast(3).ToArray(), 1, 1))
                {
                    if (p.ConfirmedAtUtc != now) throw new InvalidDataException("Pivot availability");
                    if (p.High && p.Low)
                    {
                        References.Clear();
                        Events.Add(new(now, "DualReset", "passed"));
                        return null;
                    }
                    var value = p.High ? p.Extreme.High : p.Extreme.Low;
                    Events.Add(new(now, p.High ? "High" : "Low", "passed", value));
                    References.Add(new(p.High, value, p.Extreme.OpenTimeUtc, now));
                    if (References.Count > 4) References.RemoveAt(0);
                    if (References.Count != 4 || now < start) return null;
                    var a = References[0];
                    var b = References[1];
                    var c = References[2];
                    var d = References[3];
                    var sign = c.High ? 1 : -1;
                    if (a.High != c.High || b.High != d.High || a.High == b.High ||
                        sign * (c.Price - a.Price) <= 0 || sign * (d.Price - b.Price) <= 0) return null;
                    Found = true;
                    Events.Add(new(now, c.High ? "BuyFourth" : "SellFourth", "passed"));
                    foreach (var level in new[] { c, d })
                        if (m1.AvailableCandles.Any(x => x.OpenTimeUtc >= level.OpenUtc.AddMinutes(5) && Touch(x, level)))
                            return "TerminalReferenceContact";
                    if (sign * (bar.Close - d.Price) <= 0 || sign * (c.Price - bar.Close) <= 0)
                        return "TerminalGeometry";
                }
                return null;
            }

            if (Touch(bar, References[2]) || Touch(bar, References[3])) return "TerminalReferenceContact";
            var buy = References[2].High;
            var body = (buy ? 1 : -1) * (bar.Close - bar.Open);
            if (body < 0 && frozen) return "TerminalReclaimInterrupted";
            if (body < 0 || (body == 0 && edge.HasValue && !frozen))
            {
                var first = !edge.HasValue;
                edge = buy ? Math.Max(edge ?? bar.High, bar.High) : Math.Min(edge ?? bar.Low, bar.Low);
                Events.Add(new(now, first ? "Pullback" : "Extend", "waiting", edge));
            }
            if (body > 0 && edge.HasValue)
            {
                if (!frozen) Events.Add(new(now, "Freeze", "passed", edge));
                frozen = true;
                var full = buy ? bar.Close > edge : bar.Close < edge;
                if (!full)
                {
                    // Reclaim scans from the M5 confirmation, never from a truncated pullback.
                    // The control has already vetoed contact and any restart after freezing.
                    var anchorAt = References[3].ConfirmedUtc;
                    var anchor = new M1ResearchAnchor(DateOnly.FromDateTime(start.UtcDateTime), anchorAt,
                        buy ? M5FvgDirection.Bullish : M5FvgDirection.Bearish, start, end);
                    var post = m1.AvailableCandles.Where(c => c.OpenTimeUtc >= anchorAt).ToArray();
                    if (NasdaqEntryRisk.Reclaim(anchor, post) is not { } turn) return null;
                    if (turn.Known >= now || turn.Attempt.ObservedAtUtc != Events.Single(x => x.Rule == "Pullback").KnownUtc ||
                        (buy ? turn.Attempt.High : turn.Attempt.Low) != edge)
                        throw new InvalidDataException("Internal pivot lineage");
                    Internal = new(turn.Pivot.OpenTimeUtc, turn.Known, turn.Price, now);
                }
                Signal = now;
                Events.Add(new(now, "Reserve", "passed", bar.Close));
            }
            return null;
        }

        private static bool Touch(Candle bar, Pivot p) => p.High ? bar.High >= p.Price : bar.Low <= p.Price;
    }

    public sealed record InternalEvidence(DateTimeOffset ExtremeOpenUtc, DateTimeOffset ConfirmedUtc,
        decimal Price, DateTimeOffset BrokenUtc);
    public sealed record Trial(Assessment Result, InternalEvidence? Internal);

    public static Trial Replay(DateOnly day, IEnumerable<Pair> feed, DateTimeOffset asOfUtc)
    {
        // UTC-5 for the frozen Bogotá calendar. Cut off before any discontinuity, including on Ask.
        var from = new DateTimeOffset(day.ToDateTime(new(7, 0)), TimeSpan.Zero);
        var start = from.AddMinutes(390);
        var end = from.AddHours(9);
        var horizon = from.AddHours(22);
        if (asOfUtc < from) throw new ArgumentOutOfRangeException(nameof(asOfUtc));
        var quotes = new Dictionary<DateTimeOffset, Pair>();
        var through = from;
        using var reader = feed.GetEnumerator();
        while (through < horizon && through.AddMinutes(1) <= asOfUtc)
        {
            if (!reader.MoveNext()) break;
            var q = reader.Current;
            foreach (var bar in new[] { q.Bid, q.Ask })
                if (bar.OpenTimeUtc != through || bar.CloseTimeUtc != through.AddMinutes(1) ||
                    bar.ProviderId != Source || bar.Symbol != Instrument || bar.Timeframe != Minute)
                    throw new InvalidDataException("Unpaired or out-of-order M1");
            if (!(q.Bid.Volume > 0 && q.Ask.Volume > 0)) break;
            quotes.Add(through, q);
            through = through.AddMinutes(1);
        }
        var interrupted = through < horizon && through.AddMinutes(1) <= asOfUtc;
        var pattern = new Pattern();
        var bid = quotes.ToDictionary(x => x.Key, x => x.Value.Bid);
        var m1 = bid.Values.Where(x => x.CloseTimeUtc < end).ToArray();
        var m5 = m1.Chunk(5).Where(g => g.Length == 5).Select(g => new Candle(Source, Instrument, Five,
            g[0].OpenTimeUtc, g[^1].CloseTimeUtc, g[0].Open, g.Max(x => x.High), g.Min(x => x.Low), g[^1].Close, null));
        var cursor = new CanonicalMultiTimeframeReplayCursor(
            [new(Source, Instrument, Minute, m1), new(Source, Instrument, Five, m5)]);
        while (cursor.TryAdvance(out var frame))
        {
            var context = new StrategyReplayContext(new StrategyId(Id), new StrategyVersion(NasdaqStructuralResumption.Version), frame!);
            var cancel = pattern.Advance(context, start, end);
            if (cancel != null) return Done("NoTrade", cancel, context.AsOfUtc);
            if (pattern.Signal.HasValue) break;
        }
        if (pattern.Signal is not { } signal)
        {
            if (through >= end.AddMinutes(-1) && asOfUtc >= end)
                return Done("NoTrade", pattern.Found ? "ReclaimExpired" : "NoStructure", end);
            return Pending(pattern.Found ? "ReclaimPending" : "StructurePending");
        }

        var refs = pattern.References;
        var direction = refs[2].High ? M5FvgDirection.Bullish : M5FvgDirection.Bearish;
        var signalId = pattern.Internal is null ? NasdaqStructuralResumption.Id : Id;
        var key = $"{signalId}/{day:yyyy-MM-dd}/{direction}/" +
            string.Join("/", refs.Select(x => $"{x.OpenUtc:HHmm}-{x.ConfirmedUtc:HHmm}"));
        var setup = new NasdaqResearchSimulationOutcome(key, signal, direction, 1, refs[3].Price, refs[2].Price,
            NasdaqResearchTradeStatus.Rejected, "Reserved");
        var entryCut = signal.AddMinutes(2);
        var entry = NasdaqResearchTradeSimulation.EvaluateEntry(setup, end, through < entryCut ? through : entryCut, bid, false);
        if (entry.Status == NasdaqResearchTradeStatus.Incomplete) return Pending(entry.Reason);
        if (entry.EntryUtc is null)
        {
            var at = entry.Reason switch
            {
                "DelayedOpenOutsideEntryWindow" => signal,
                "ModeledOpenOutsideBracket" => entryCut,
                _ => signal.AddMinutes(1)
            };
            return Done("NoTrade", entry.Reason, at, entry);
        }
        pattern.Events.Add(new(entryCut, "ModeledOpen", "passed", entry.EntryPrice));
        var result = NasdaqResearchTradeSimulation.ResolveOutcome(entry, through, bid);
        if (result.ExitEvidenceCloseUtc is { } close)
            return Done(result.GrossR.HasValue ? "Resolved" : "Censored", result.Reason, close, result);
        if (through == horizon) return Done("Censored", "Midnight", through, result);
        return interrupted ? Done("Censored", "PositionInterrupted", through.AddMinutes(1), result)
            : Done("Waiting", "Open", through, result);

        Trial Pending(string reason) => interrupted
            ? Done("NotEvaluable", reason, through.AddMinutes(1)) : Done("Waiting", reason, through);

        Trial Done(string state, string reason, DateTimeOffset known, NasdaqResearchSimulationOutcome? trade = null)
        {
            var evidence = known < through ? known : through;
            if (reason is "NoStructure" or "ReclaimExpired") evidence = end.AddMinutes(-1);
            pattern.Events.Add(new(known, reason, state switch
            {
                "Resolved" => "passed", "NoTrade" => "failed", "Waiting" => "waiting", _ => "data_unavailable"
            }));
            decimal? mfe = null, mae = null, upperF = null, upperA = null, opening = null, exit = null;
            if (trade?.EntryUtc is { } at)
            {
                opening = quotes[at].Ask.Open - quotes[at].Bid.Open;
                var price = trade.EntryPrice!.Value;
                var risk = Math.Abs(price - trade.Stop!.Value);
                var buy = trade.Direction == M5FvgDirection.Bullish;
                decimal R(decimal x) => (buy ? x - price : price - x) / risk;
                decimal f = 0, a = 0;
                for (var t = at; t < evidence; t = t.AddMinutes(1))
                {
                    var bar = bid[t];
                    if (bar.CloseTimeUtc == trade.ExitEvidenceCloseUtc)
                    {
                        exit = quotes[t].Ask.Close - bar.Close;
                        // Only the open and a resolved touch are ordered. Never use a post-exit extreme as realized.
                        f = Math.Max(f, Math.Max(R(bar.Open), trade.GrossR ?? 0));
                        a = Math.Max(a, Math.Max(-R(bar.Open), -trade.GrossR ?? 0));
                        if (trade.GrossR.HasValue)
                        {
                            var gap = trade.Reason is "StopAtAdverseOpen" or "TargetAtMarketableOpen";
                            upperF = gap || trade.GrossR > 0 ? f : Math.Max(f, R(buy ? bar.High : bar.Low));
                            upperA = gap || trade.GrossR < 0 ? a : Math.Max(a, -R(buy ? bar.Low : bar.High));
                        }
                        break;
                    }
                    f = Math.Max(f, R(buy ? bar.High : bar.Low));
                    a = Math.Max(a, -R(buy ? bar.Low : bar.High));
                }
                mfe = f;
                mae = a;
            }
            return new(new(state, reason, known, evidence, pattern.References, pattern.Events, trade,
                mfe, mae, upperF, upperA, opening, exit), pattern.Internal);
        }
    }
}
