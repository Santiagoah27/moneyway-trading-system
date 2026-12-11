namespace MoneyWay.Application.Research.Nasdaq;

public enum NasdaqDemoSizingBasis { Synthetic, QualifiedQuote }

public sealed record NasdaqDemoRiskAllowance(NasdaqProtectionSource Source, string AccountScope, string Currency,
    M5FvgDirection Direction, decimal Budget, decimal MaximumExposureLots, decimal? MaximumMarginLots,
    NasdaqProtectionEvidenceWindow Window);

/// <summary>Explicit cost allowance in account currency for the modeled stop scenario.</summary>
public sealed record NasdaqDemoRiskCostAllowance(NasdaqProtectionSource Source, string AccountScope, string Currency,
    M5FvgDirection Direction, decimal Fixed, decimal PerLot, bool Hypothetical,
    NasdaqProtectionEvidenceWindow Window);

public sealed record NasdaqDemoRiskSizingRequest(DateTimeOffset AsOfUtc, NasdaqDemoSizingBasis Basis,
    NasdaqReservationEvaluation Reservation, NasdaqExecutableStructuralProtectionResult Protection,
    NasdaqDemoRiskAllowance Allowance, decimal ObservedRemainingDirectionalLots, NasdaqProtectionEvidenceWindow Capacity,
    NasdaqDemoContract? SyntheticContract = null, Mt5CorrelatedExecutionInput? Correlated = null,
    NasdaqDemoConversion? Conversion = null, NasdaqDemoRiskCostAllowance? Costs = null, decimal? HypotheticalGapExit = null);

public sealed record NasdaqDemoRiskSizingResult(string Status, NasdaqDemoSizingBasis Basis, string? EventId = null,
    decimal? StopRiskPerLot = null, decimal? TheoreticalLots = null, decimal? AdmissibleLots = null,
    decimal? ModeledRisk = null, decimal? RemainingBudget = null, decimal? GrossReward = null,
    decimal? GapScenarioLoss = null, bool? GapExceedsBudget = null, bool CostsIncluded = false,
    bool HypotheticalCosts = false, bool MarginCapApplied = false)
{
    public bool ExecutionReady => false;
    public bool IndependentDatasetQualified => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

internal sealed record NasdaqDemoSizingGeometry(string EventId, M5FvgDirection Direction, DateTimeOffset SignalUtc,
    decimal QuotePrice, decimal Stop, string? StopPivotId, decimal? Target);

internal sealed record NasdaqDemoSizingInputs(DateTimeOffset AsOfUtc, NasdaqDemoSizingBasis Basis,
    NasdaqExecutableStructuralProtectionResult Protection, NasdaqDemoRiskAllowance Allowance,
    decimal ObservedRemainingDirectionalLots, NasdaqProtectionEvidenceWindow Capacity,
    NasdaqDemoContract? SyntheticContract = null, Mt5CorrelatedExecutionInput? Correlated = null,
    NasdaqDemoConversion? Conversion = null, NasdaqDemoRiskCostAllowance? Costs = null, decimal? HypotheticalGapExit = null);

/// <summary>Sizes the existing reserved event for observation-only research. It never changes the reservation.</summary>
public static class NasdaqDemoRiskSizing
{
    public static NasdaqDemoRiskSizingResult Evaluate(NasdaqDemoRiskSizingRequest request) => Evaluate(request, quoteCutEntry: false);

    public static NasdaqDemoRiskSizingResult EvaluateProspectiveQuoteEntry(NasdaqDemoRiskSizingRequest request) =>
        Evaluate(request, quoteCutEntry: true);

    private static NasdaqDemoRiskSizingResult Evaluate(NasdaqDemoRiskSizingRequest request, bool quoteCutEntry)
    {
        var at = request.AsOfUtc;
        var limits = request.Allowance;
        var id = request.Reservation.ReservationEventId;
        NasdaqDemoRiskSizingResult Block(string reason) => new(reason, request.Basis, id);
        var inputs = new NasdaqDemoSizingInputs(at, request.Basis, request.Protection, limits, request.ObservedRemainingDirectionalLots,
            request.Capacity, request.SyntheticContract, request.Correlated, request.Conversion, request.Costs, request.HypotheticalGapExit);
        if (!ValidLimits(inputs))
            return Block("RiskOrExposureEvidenceUnavailable");

        // Use the applicable entry evidence without consuming a subsequent exit or resolved result.
        var entered = request.Reservation.Events.Where(item => item.Outcome.EntryUtc.HasValue).ToArray();
        if (string.IsNullOrWhiteSpace(id) || entered.Length != 1 || !entered[0].EligibleAtModeledEntry ||
            entered[0].Outcome is not { EntryPrice: > 0, Stop: > 0 } row ||
            row.RealignmentId != id || row.EntryUtc != request.Reservation.ReservedAtUtc ||
            row.Direction != limits.Direction || !Enum.IsDefined(row.Direction))
            return Block("UniqueVisibleReservedEntryRequired");
        if (quoteCutEntry
            ? request.Basis != NasdaqDemoSizingBasis.QualifiedQuote || row.EntryUtc != at || row.EntryEvidenceCloseUtc is not null ||
                request.Reservation.EntryEvidenceCloseUtc is not null ||
                request.Correlated?.Qualification is not { } qualification || qualification.QualificationAvailableByUtc > at
            : row.EntryEvidenceCloseUtc is not { } visible || visible > at || row.EntryUtc >= visible ||
                visible != request.Reservation.EntryEvidenceCloseUtc)
            return Block("UniqueVisibleReservedEntryRequired");

        return Size(inputs, new(id, row.Direction, row.AvailableAtUtc, row.EntryPrice.Value, row.Stop.Value, row.StopPivotId, row.Target));
    }

    internal static NasdaqDemoRiskSizingResult EvaluateQuoteFeasibility(NasdaqDemoSizingInputs inputs, NasdaqDemoSizingGeometry geometry)
    {
        if (!ValidLimits(inputs))
            return new("RiskOrExposureEvidenceUnavailable", inputs.Basis, geometry.EventId);
        if (inputs.Basis != NasdaqDemoSizingBasis.QualifiedQuote ||
            inputs.Correlated?.Qualification is not { } qualification || qualification.QualificationAvailableByUtc > inputs.AsOfUtc)
            return new("QualifiedQuoteProtectionUnavailable", inputs.Basis, geometry.EventId);
        return Size(inputs, geometry);
    }

    private static bool ValidLimits(NasdaqDemoSizingInputs inputs) =>
        inputs.AsOfUtc.Offset == TimeSpan.Zero && Enum.IsDefined(inputs.Basis) && inputs.Allowance.Budget > 0 &&
        inputs.Allowance.MaximumExposureLots >= 0 && !(inputs.Allowance.MaximumMarginLots < 0) &&
        inputs.Allowance.Window.IsUsableAt(inputs.AsOfUtc) && inputs.Capacity.IsUsableAt(inputs.AsOfUtc) &&
        inputs.ObservedRemainingDirectionalLots >= 0;

    private static NasdaqDemoRiskSizingResult Size(NasdaqDemoSizingInputs request, NasdaqDemoSizingGeometry geometry)
    {
        var at = request.AsOfUtc;
        var limits = request.Allowance;
        var id = geometry.EventId;
        NasdaqDemoRiskSizingResult Block(string reason) => new(reason, request.Basis, id);
        var direction = geometry.Direction == M5FvgDirection.Bullish ? 1 : -1;
        var entry = geometry.QuotePrice;
        var stop = geometry.Stop;
        var distance = direction * (entry - stop);
        if (distance <= 0) return Block("InitialRiskNotPositive");
        var protection = request.Protection;
        if (protection.AsOfUtc != at || protection.Structure is not { Status: NasdaqStructuralProtectionStatus.Valid,
            Selected: { } pivot, Reference: { } reference } || pivot.Price != stop || pivot.Id != geometry.StopPivotId ||
            pivot.ConfirmedAtUtc > geometry.SignalUtc || reference.AsOfUtc != geometry.SignalUtc || reference.Direction != geometry.Direction ||
            reference.CloseReference.Candle.ProviderId != limits.Source.Provider || reference.CloseReference.Candle.Symbol != limits.Source.Symbol)
            return Block("StructuralProtectionUnavailable");

        var correlated = request.Correlated;
        var quoteBased = request.Basis == NasdaqDemoSizingBasis.QualifiedQuote;
        var spec = quoteBased ? correlated is null ? null : NasdaqDemoContract.FromCorrelated(correlated, at, limits.Source,
            limits.AccountScope, request.ObservedRemainingDirectionalLots, request.Capacity) : request.SyntheticContract;
        if (spec is null || spec.Source != limits.Source || spec.AccountScope != limits.AccountScope || spec.AccountCurrency != limits.Currency ||
            !NasdaqDemoExecutionCosts.ValidContractAt(spec, at)) return Block("QualifiedMonetarySpecificationUnavailable");
        if (entry % spec.TickSize != 0 || stop % spec.TickSize != 0) return Block("EntryOrStopOffTickGrid");
        if (quoteBased)
        {
            var quote = correlated!.Assess(at, spec.Source.Provider, spec.Source.Symbol, direction > 0, stop, entry);
            if (quote.Status != NasdaqProtectionFeasibilityStatus.FeasibleUnderObservedConstraints || quote.QuotedEntry != entry)
                return Block("QualifiedQuoteProtectionUnavailable");
        }

        var costs = request.Costs is { } supplied && supplied.Source == limits.Source && supplied.AccountScope == limits.AccountScope &&
            supplied.Currency == limits.Currency && supplied.Direction == limits.Direction && supplied.Window.IsUsableAt(at) ? supplied : null;
        if (costs is { Fixed: < 0 } or { PerLot: < 0 }) return Block("CostAllowanceInvalid");
        try
        {
            decimal? Money(decimal priceDistance) => NasdaqDemoExecutionCosts.ConvertToAccount(spec,
                priceDistance * spec.ContractSize, request.Conversion, at);
            var stopPerLot = -Money(-distance);
            if (stopPerLot is not > 0) return Block("MonetaryRiskConversionUnavailable");
            var fixedCost = costs?.Fixed ?? 0m;
            var perLot = stopPerLot.Value + (costs?.PerLot ?? 0m);
            var margin = limits.MaximumMarginLots;
            var theory = Math.Max(0, limits.Budget - fixedCost) / perLot;
            var cap = new[] { theory, spec.MaximumLots, spec.RemainingDirectionalLots, request.ObservedRemainingDirectionalLots,
                limits.MaximumExposureLots, margin ?? decimal.MaxValue }.Min();
            var minimum = spec.MinimumLots;
            if (cap < minimum || Loss(minimum) > limits.Budget)
                return Block("MinimumVolumeExceedsBudgetOrCapacity") with { StopRiskPerLot = stopPerLot, TheoreticalLots = theory };
            var lots = cap - (cap - minimum) % spec.LotStep;
            // Decimal division may round toward the next boundary. Check the actual budget after selecting the grid point.
            if (Loss(lots) > limits.Budget) lots -= spec.LotStep;
            if (!NasdaqDemoExecutionCosts.FitsVolume(spec, lots) || Loss(lots) > limits.Budget)
                return Block("NoAdmissibleVolume");
            var modeled = Loss(lots);
            var reward = geometry.Target is { } target && direction * (target - entry) > 0 && target % spec.TickSize == 0
                ? Money(direction * (target - entry)) * lots : null;
            var gap = request.HypotheticalGapExit is { } gapExit && gapExit > 0 && direction * (stop - gapExit) > 0
                ? -Money(direction * (gapExit - entry)) * lots + fixedCost + (costs?.PerLot ?? 0m) * lots : null;
            return new(costs is null ? "StopOnlyCostsUnknown" : "ModeledSize", request.Basis, id, stopPerLot, theory, lots,
                modeled, limits.Budget - modeled, reward, gap, gap is null ? null : gap > limits.Budget,
                costs is not null, costs?.Hypothetical == true, margin.HasValue);

            decimal Loss(decimal volume) => fixedCost + volume * perLot;
        }
        catch (OverflowException) { return Block("MonetaryArithmeticOutOfRange"); }
    }
}
