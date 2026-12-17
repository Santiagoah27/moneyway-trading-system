using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.Research.Nasdaq;

public enum StructuralAvailabilityCut { AnchorOpen, BeforeCrossing, Confirmation }
public enum StructuralSupportOrder { Unavailable, BeforeInterval, BoundaryOrOverlap, AfterInterval }

public sealed record StructuralAvailabilityArm(StructuralAvailabilityCut Cut, CrossingM5Binding Binding,
    DateTimeOffset? EvaluationBoundaryUtc, NasdaqObservedCandle? ConfirmationEvidence,
    NasdaqConfirmationComparison Arbitration)
{
    public bool ContextEvaluated => Binding.StructuralEvidence is not null;
    public bool DiagnosticUpperBound => Cut == StructuralAvailabilityCut.Confirmation;
    public bool GrantsStrategicProgression => false;
}

public sealed record StructuralAvailabilityComparison(string Category, NasdaqObservedCandle? Crossing, DateTimeOffset? AnchorOpenUtc,
    NasdaqObservedCandle? LastStructuralDependency, StructuralAvailabilityArm A,
    StructuralAvailabilityArm B, StructuralAvailabilityArm C)
{
    public DateTimeOffset? EarliestPossibleCrossingUtc => Crossing?.Candle.OpenTimeUtc;
    public DateTimeOffset? LatestPossibleCrossingUtc => Crossing?.Candle.CloseTimeUtc;
    public DateTimeOffset? AnchorCloseUtc => AnchorOpenUtc?.AddMinutes(5);
    public StructuralSupportOrder SupportOrder => LastStructuralDependency is null || Crossing is null
        ? StructuralSupportOrder.Unavailable
        : LastStructuralDependency.AvailableAtUtc < EarliestPossibleCrossingUtc ? StructuralSupportOrder.BeforeInterval
        : LastStructuralDependency.AvailableAtUtc > LatestPossibleCrossingUtc ? StructuralSupportOrder.AfterInterval
        : StructuralSupportOrder.BoundaryOrOverlap;
    public DateTimeOffset? TriggerFormationUtc => null;
    public bool HumanValidationRequired => true;
}

public sealed record StructuralAvailabilityReport(DateOnly Day, DateTimeOffset AsOfUtc, string Provenance,
    string AvailabilityBasis, IReadOnlyList<StructuralAvailabilityComparison> References)
{
    public string CandidateId => NasdaqM5StructuralAvailabilityResearch.CandidateId;
    public bool AuthenticatedTemporalAvailability => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool GrantsStrategicProgression => false;
}

public static class NasdaqM5StructuralAvailabilityResearch
{
    public const string CandidateId = "EXP-NQ-CAUSAL-M5-STRUCTURAL-REFERENCE-AVAILABILITY-V1";

    public static StructuralAvailabilityReport Compare(DateOnly day, DateTimeOffset asOfUtc,
        MarketDataProviderId provider, MarketSymbol symbol, IEnumerable<NasdaqObservedCandle> observations,
        string provenance) => ComparePrepared(day, asOfUtc, provider, symbol, observations, provenance, null);

    internal static StructuralAvailabilityReport ComparePrepared(DateOnly day, DateTimeOffset asOfUtc,
        MarketDataProviderId provider, MarketSymbol symbol, IEnumerable<NasdaqObservedCandle> observations,
        string provenance, NasdaqPreparedH1Inventory? inventory)
    {
        var rows = observations.Where(r => r.Candle.ProviderId == provider && r.Candle.Symbol == symbol &&
            r.AvailableAtUtc.Offset == TimeSpan.Zero && r.AvailableAtUtc <= asOfUtc &&
            r.Candle.CloseTimeUtc <= r.AvailableAtUtc && !string.IsNullOrWhiteSpace(r.EvidenceId)).ToArray();
        CrossingM5Report Evaluate(StructuralAvailabilityCut cut) =>
            NasdaqCausalCrossingM5Binding.EvaluatePrepared(day, asOfUtc, provider, symbol, rows, provenance, inventory, cut);

        var baseline = Evaluate(StructuralAvailabilityCut.AnchorOpen);
        var before = Evaluate(StructuralAvailabilityCut.BeforeCrossing);
        var diagnostic = Evaluate(StructuralAvailabilityCut.Confirmation);
        var frame = new Timeframe(5, TimeframeUnit.Minute);
        DateTimeOffset london = TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(NasdaqTradingWindowAlignment.Preparation),
            NasdaqSupervisedSessionPolicy.Zone).AddHours(-6);
        var five = rows.Where(r => r.Candle.Timeframe == frame && r.Candle.OpenTimeUtc >= london)
            .OrderBy(r => r.Candle.OpenTimeUtc).ToArray();

        StructuralAvailabilityComparison CompareReference(CrossingM5Binding original)
        {
            var crossing = original.Contrast?.FirstDemonstratedCrossing?.Evidence;
            var anchor = original.Anchor?.Candle;
            // The grid is known before the anchor's OHLC enters the prefix.
            var start = crossing?.Candle.OpenTimeUtc;
            var anchorOpen = anchor?.OpenTimeUtc ?? start?.AddMinutes(-(start.Value.Minute % 5));
            var dependency = five.Where(r => r.Candle.CloseTimeUtc <= anchorOpen)
                .MaxBy(r => r.AvailableAtUtc);

            StructuralAvailabilityArm Arm(CrossingM5Report report, StructuralAvailabilityCut cut)
            {
                var binding = report.Bindings.Single(b => b.Category == original.Category);
                var confirmation = binding.Claims?.FirstOrDefault()?.ConfirmedAtUtc;
                var evidence = confirmation is null ? null : five.Single(r => r.Candle.CloseTimeUtc == confirmation);
                var boundary = cut switch
                {
                    StructuralAvailabilityCut.AnchorOpen => anchorOpen,
                    StructuralAvailabilityCut.BeforeCrossing => crossing?.Candle.OpenTimeUtc,
                    _ => anchor is null ? null : (evidence ?? five.Last()).AvailableAtUtc
                };
                return new(cut, binding, boundary, evidence,
                    NasdaqSimultaneousConfirmationResearch.Compare(report, original.Category));
            }

            return new(original.Category, crossing, anchorOpen, dependency, Arm(baseline, StructuralAvailabilityCut.AnchorOpen),
                Arm(before, StructuralAvailabilityCut.BeforeCrossing), Arm(diagnostic, StructuralAvailabilityCut.Confirmation));
        }

        return new(day, asOfUtc, provenance, inventory is null ? "Documentary" : "ConditionalReceipt",
            baseline.Bindings.Select(CompareReference).ToArray());
    }
}
