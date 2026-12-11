using MoneyWay.Application.Strategies.Nasdaq.Liquidity;
using MoneyWay.Application.Strategies.Nasdaq.ReplayInputs;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqCoverageInterval(DateTimeOffset StartUtc, DateTimeOffset EndUtc);
public sealed record NasdaqClosureAwareSlot(string Session, DateTimeOffset OpenUtc, DateTimeOffset CloseUtc,
    string Coverage, string Status, Candle? Candle);

/// <summary>Frozen research inventory for one effective preparation cut.</summary>
public sealed class NasdaqClosureAwareInventory
{
    public const string PolicyId = "EXP-NQ-PROVIDER-CLOSURE-AWARE-COVERAGE-V1";
    public const string ProfileId = "EXP-NQ-SUPERVISED-SIM-H1-CLOSURE-AWARE-V2";
    public string Policy => PolicyId;
    public string CandidateProfile => ProfileId;
    public string ProfileSelection => "OwnerApprovedSupervisedProspectiveResearchOnly";
    public DateTimeOffset EffectiveAsOfUtc => Data.EffectiveAsOfUtc;
    public IReadOnlyList<NasdaqSessionReference> Sessions => Data.Sessions;
    public IReadOnlyList<NasdaqClosureAwareSlot> Slots => Data.Slots;
    internal NasdaqPreparedH1Inventory Data { get; }

    private NasdaqClosureAwareInventory(NasdaqPreparedH1Inventory data) => Data = data;

    public static NasdaqClosureAwareInventory Evaluate(CandleSeries hourly, DateOnly date, DateTimeOffset effective,
        IReadOnlyList<NasdaqCoverageInterval> quoted, IReadOnlySet<DateTimeOffset> conflictingSlots) =>
        new(NasdaqPreparedH1Inventory.Build(hourly, date, effective, quoted, conflictingSlots, PolicyId, ProfileId));

    internal void VerifyReplay(CandleSeries source, DateOnly date, DateTimeOffset cutoff) => Data.VerifyReplay(source, date, cutoff);
}

/// <summary>Internal research inputs, with no admission or simulation interface.</summary>
internal sealed record NasdaqPreparedH1Inventory(DateTimeOffset EffectiveAsOfUtc, IReadOnlyList<NasdaqSessionReference> Sessions,
    IReadOnlyList<NasdaqClosureAwareSlot> Slots)
{
    internal const string ConditionalClosureId = "EXP-NQ-CONDITIONAL-PROVIDER-CLOSURE-RESEARCH-ADMISSION-V1";

    internal static NasdaqPreparedH1Inventory Build(CandleSeries hourly, DateOnly date, DateTimeOffset effective,
        IReadOnlyList<NasdaqCoverageInterval> quoted, IReadOnlySet<DateTimeOffset> conflictingSlots, string policyId, string profileId)
    {
        if (hourly.Timeframe != new Timeframe(1, TimeframeUnit.Hour)) throw new ArgumentException("Exact H1 required.", nameof(hourly));
        var windows = new NasdaqSessionLiquidityCalculator().CalculateExplicitSessions(hourly, date, effective);
        if (quoted.Any(interval => interval.StartUtc.Offset != TimeSpan.Zero || interval.EndUtc.Offset != TimeSpan.Zero ||
                interval.StartUtc >= interval.EndUtc || interval.StartUtc < windows[0].StartUtc || interval.EndUtc > windows[1].EndUtc) ||
            quoted.Zip(quoted.Skip(1)).Any(pair => pair.First.EndUtc > pair.Second.StartUtc))
            throw new ArgumentException("Ordered, disjoint UTC quote coverage within the preparation scope is required.", nameof(quoted));
        var slots = new List<NasdaqClosureAwareSlot>(15);
        var sessions = windows.Select(Window).ToArray();
        return new(effective, Array.AsReadOnly(sessions), slots.AsReadOnly());

        NasdaqSessionReference Window(NasdaqSessionReference window)
        {
            var windowSlots = new List<NasdaqClosureAwareSlot>();
            for (var open = window.StartUtc; open < window.EndUtc; open = open.AddHours(1))
            {
                var close = open.AddHours(1);
                var duration = quoted.Sum(interval => Math.Max(0, (Min(close, interval.EndUtc) - Max(open, interval.StartUtc)).Ticks));
                var candle = window.SourceCandles.SingleOrDefault(row => row.OpenTimeUtc == open);
                var coverage = policyId == ConditionalClosureId
                    ? duration == 0 ? "HypothesizedClosed" : "StrictH1Required"
                    : duration == 0 ? "ConfirmedClosed" : duration == TimeSpan.TicksPerHour ? "FullyQuoted" : "PartiallyQuoted";
                var conflict = conflictingSlots.Contains(open) || (duration == 0 && candle is not null);
                var eligible = !conflict && duration > 0 && candle is not null;
                windowSlots.Add(new(window.Session, open, close, conflict ? "Unresolved" : coverage,
                    conflict ? "ConflictingEvidence" : duration == 0 ? "OmittedClosure" : eligible ? "Eligible" : "MissingQuotedCandle",
                    eligible ? candle : null));
            }
            slots.AddRange(windowSlots);
            var eligibleCandles = windowSlots.Select(slot => slot.Candle).OfType<Candle>().ToArray();
            var missing = windowSlots.Where(slot => slot.Status == "MissingQuotedCandle").Select(slot => slot.OpenUtc).ToArray();
            var status = effective < window.EndUtc ? "SessionNotCompleted" : window.CoverageStatus == "InvalidSourceIntervals" ||
                windowSlots.Any(slot => slot.Status == "ConflictingEvidence") ? "ConflictingCoverageEvidence" : missing.Length > 0 ?
                "IncompleteCoverage" : eligibleCandles.Length == 0 ? "NoQuotedCandles" : "Complete";
            var (high, low, highs, lows) = NasdaqSessionLiquidityCalculator.Extremes(eligibleCandles, status == "Complete");
            return window with { StrategyVersion = profileId, ResearchCoveragePolicy = policyId, CoverageStatus = status,
                ExpectedCount = windowSlots.Count(slot => slot.Status != "OmittedClosure"), SourceCandles = Array.AsReadOnly(eligibleCandles),
                MissingOpensUtc = Array.AsReadOnly(missing), High = high, Low = low, HighCandles = highs, LowCandles = lows };
        }
    }

    internal void VerifyReplay(CandleSeries source, DateOnly date, DateTimeOffset cutoff)
    {
        var byOpen = source.Candles.ToDictionary(candle => candle.OpenTimeUtc);
        if (EffectiveAsOfUtc > cutoff || Sessions.Any(session => session.OperatingDate != date ||
            session.Provider != source.ProviderId.Value || session.Instrument != source.Symbol.Value || !session.IsComplete ||
            session.SourceCandles.Any(candle => !byOpen.TryGetValue(candle.OpenTimeUtc, out var current) ||
                !NasdaqStructuralLiquidityReference.SameCandle(candle, current))))
            throw new ArgumentException("Frozen closure-aware inventory does not match this observable research replay.");
    }

    private static DateTimeOffset Min(DateTimeOffset left, DateTimeOffset right) => left < right ? left : right;
    private static DateTimeOffset Max(DateTimeOffset left, DateTimeOffset right) => left > right ? left : right;
}
