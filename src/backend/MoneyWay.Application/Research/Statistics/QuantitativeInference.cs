namespace MoneyWay.Application.Research.Statistics;

public sealed record ResearchHypothesis(string Id, decimal? PValue);
public sealed record ResearchHolmResult(string Id, decimal? PValue, decimal AdjustedPValue, bool Reject);

public sealed record ResearchPowerSettings(double EffectR, double SessionStandardDeviationR, double DesignEffect,
    double PlanningUsableFraction, double FamilyAlpha, int PlanningFamilySize, double TargetPower);
public sealed record ResearchSampleFloors(int MinimumResolvedOutcomes, int MinimumInformativeBlocks,
    int InformativeBlockLength, decimal MinimumCoverage, decimal MinimumResolution);
public sealed record ResearchPowerReport(ResearchSeriesIdentity Identity, ResearchPowerSettings Settings, ResearchSampleFloors Floors,
    long RequiredNominalDates, int ScheduledMarketDates, int ObservableReturnDates, int ResolvedOutcomes,
    int InformativeBlocks, decimal? CoverageRate, decimal? ResolutionRate, double EffectiveObservedDates,
    double PlannedPower, double ObservedSampleDesignPower, IReadOnlyList<string> Insufficiencies);

public static class QuantitativeInference
{
    public static IReadOnlyList<ResearchHolmResult> Holm(IEnumerable<ResearchHypothesis> family, decimal alpha)
    {
        ArgumentNullException.ThrowIfNull(family);
        var order = family.OrderBy(x => x.PValue ?? 1m).ThenBy(x => x.Id, StringComparer.Ordinal).ToArray();
        if (alpha <= 0 || alpha >= 1 ||
            order.Any(x => string.IsNullOrWhiteSpace(x.Id) || x.PValue is < 0 or > 1) ||
            order.Select(x => x.Id).Distinct(StringComparer.Ordinal).Count() != order.Length)
            throw new ArgumentException("Holm requires a unique predeclared family and valid probabilities.");

        var results = new List<ResearchHolmResult>(order.Length);
        decimal adjusted = 0;
        for (var i = 0; i < order.Length; i++)
        {
            var item = order[i];
            adjusted = Math.Max(adjusted, Math.Min(1m, (order.Length - i) * (item.PValue ?? 1m)));
            results.Add(new(item.Id, item.PValue, adjusted, item.PValue.HasValue && adjusted <= alpha));
        }
        return results.AsReadOnly();
    }

    public static ResearchPowerReport Power(ResearchSeriesIdentity identity, IEnumerable<ResearchSession> sessions,
        ResearchPowerSettings settings, ResearchSampleFloors floors, bool net)
    {
        QuantitativeSessionMetrics.ValidateIdentity(identity);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(floors);
        if (!double.IsFinite(settings.EffectR) || settings.EffectR <= 0 ||
            !double.IsFinite(settings.SessionStandardDeviationR) || settings.SessionStandardDeviationR <= 0 ||
            !double.IsFinite(settings.DesignEffect) || settings.DesignEffect <= 0 ||
            !double.IsFinite(settings.PlanningUsableFraction) || settings.PlanningUsableFraction is <= 0 or > 1 ||
            !double.IsFinite(settings.FamilyAlpha) || settings.FamilyAlpha is <= 0 or >= 0.5 ||
            settings.PlanningFamilySize < 1 || !double.IsFinite(settings.TargetPower) || settings.TargetPower is <= 0.5 or >= 1 ||
            floors.MinimumResolvedOutcomes < 0 || floors.MinimumInformativeBlocks < 0 || floors.InformativeBlockLength < 1 ||
            floors.MinimumCoverage is < 0 or > 1 || floors.MinimumResolution is < 0 or > 1)
            throw new ArgumentException("Valid explicit assumptions and sample floors are required.");
        var tail = settings.FamilyAlpha / settings.PlanningFamilySize;
        if (tail < 1e-9 || 1 - settings.TargetPower < 1e-9)
            throw new ArgumentException("Probabilities outside the supported normal approximation range.");
        var critical = NormalQuantile(1 - tail);
        var required = Math.Ceiling(Math.Pow((critical + NormalQuantile(settings.TargetPower)) *
            settings.SessionStandardDeviationR / settings.EffectR, 2) * settings.DesignEffect / settings.PlanningUsableFraction);
        if (required > long.MaxValue || !double.IsFinite(required))
            throw new ArgumentException("Required sample exceeds the supported date count.");

        var prepared = QuantitativeSessionMetrics.Prepare(sessions);
        var market = prepared.Rows.Where(row => row.Session.State != ResearchSessionState.MarketClosed).ToArray();
        var observed = market.Count(row => (net ? row.Net : row.Gross).HasValue);
        var priced = market.Count(row => row.Session.State != ResearchSessionState.DataUnavailable);
        var resolved = market.Sum(row => row.Resolved.Length);
        var attempted = market.Sum(row => row.Session.Outcomes.Count(o => o.State != ResearchOutcomeState.Rejected));
        var informative = market.Chunk(floors.InformativeBlockLength).Count(block =>
            block.Length == floors.InformativeBlockLength && block.Any(row => row.Resolved.Length != 0 &&
                (net ? row.Net : row.Gross).HasValue));
        decimal? coverage = market.Length == 0 ? null : (decimal)priced / market.Length;
        decimal? resolution = attempted == 0 ? null : (decimal)resolved / attempted;
        var effective = observed / settings.DesignEffect;
        var actualPower = PowerAt(effective);
        var reasons = new List<string>();
        if (market.Length == 0) reasons.Add("EmptyMarketSample");
        if (observed == 0) reasons.Add("NoObservableReturns");
        if (coverage is null || coverage < floors.MinimumCoverage) reasons.Add("InsufficientCoverage");
        if (resolution is null || resolution < floors.MinimumResolution) reasons.Add("InsufficientResolution");
        if (resolved < floors.MinimumResolvedOutcomes) reasons.Add("InsufficientResolvedOutcomes");
        if (informative < floors.MinimumInformativeBlocks) reasons.Add("InsufficientInformativeBlocks");
        if (actualPower < settings.TargetPower) reasons.Add("InsufficientDesignPower");
        if (net && prepared.NetUnavailable) reasons.Add("MissingCostEvidence");
        return new(identity, settings, floors, (long)required, market.Length, observed, resolved, informative, coverage, resolution,
            effective, PowerAt(market.Length * settings.PlanningUsableFraction / settings.DesignEffect), actualPower, reasons.AsReadOnly());

        double PowerAt(double dates) =>
            NormalCdf(Math.Sqrt(dates) * settings.EffectR / settings.SessionStandardDeviationR - critical);
    }

    private static double NormalQuantile(double probability)
    {
        var low = -10d;
        var high = 10d;
        for (var i = 0; i < 60; i++)
        {
            var middle = (low + high) / 2;
            if (NormalCdf(middle) < probability) low = middle;
            else high = middle;
        }
        return (low + high) / 2;
    }

    // Standard normal tail approximation with maximum absolute CDF error below 8e-8.
    private static double NormalCdf(double x)
    {
        var absolute = Math.Abs(x);
        var t = 1 / (1 + 0.2316419 * absolute);
        var polynomial = t * (0.319381530 + t * (-0.356563782 + t * (1.781477937 +
            t * (-1.821255978 + t * 1.330274429))));
        var tail = Math.Exp(-absolute * absolute / 2) / Math.Sqrt(2 * Math.PI) * polynomial;
        return x < 0 ? tail : 1 - tail;
    }
}
