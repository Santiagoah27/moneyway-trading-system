using MoneyWay.Application.Research.Statistics;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;

namespace MoneyWay.Application.Research.Nasdaq;

public sealed record NasdaqDemoContract(NasdaqProtectionSource Source, string AccountScope, string CalculationMode,
    string ProfitCurrency, string AccountCurrency, decimal ContractSize, decimal TickSize, decimal TickValueProfit,
    decimal TickValueLoss, decimal MinimumLots, decimal MaximumLots, decimal LotStep, decimal RemainingDirectionalLots,
    NasdaqProtectionEvidenceWindow Window)
{
    internal static bool SupportsLinearProfit(string calculationMode) =>
        calculationMode is "SYMBOL_CALC_MODE_CFDINDEX" or "SYMBOL_CALC_MODE_CFDLEVERAGE";

    public static NasdaqDemoContract? FromCorrelated(Mt5CorrelatedExecutionInput input, DateTimeOffset at,
        NasdaqProtectionSource source, string accountScope, decimal remainingDirectionalLots, NasdaqProtectionEvidenceWindow capacity)
    {
        var observed = input.Evidence.At(at, source.Provider, source.Symbol, input.Qualification);
        var basis = input.Qualification?.MonetarySpecificationBasisSha256;
        if (observed.Input?.Specification is not { } spec || spec.Source != source ||
            observed.Capture?.Monetary.Instrument is not { } instrument || !SupportsLinearProfit(instrument.CalculationMode) ||
            basis is not { Length: 64 } || basis.Any(c => c is not (>= '0' and <= '9' or >= 'a' and <= 'f')) ||
            string.IsNullOrWhiteSpace(accountScope) || !capacity.IsUsableAt(at) || remainingDirectionalLots < 0 ||
            (instrument.VolumeLimit > 0 && remainingDirectionalLots > instrument.VolumeLimit)) return null;
        return new(source, accountScope, instrument.CalculationMode, instrument.ProfitCurrency, instrument.AccountCurrency,
            instrument.ContractSize, spec.TickSize, instrument.TickValueProfit, instrument.TickValueLoss, instrument.VolumeMin,
            instrument.VolumeMax, instrument.VolumeStep, remainingDirectionalLots,
            spec.Window with { EvidenceId = $"{spec.Window.EvidenceId}/{basis}/{capacity.EvidenceId}" });
    }
}

public sealed record NasdaqDemoConversion(string AccountScope, string FromCurrency, string ToCurrency,
    decimal CreditRate, decimal DebitRate, NasdaqProtectionEvidenceWindow Window);

public sealed record NasdaqDemoFill(string EventId, NasdaqProtectionSource Source, string AccountScope,
    decimal Lots, decimal Price, NasdaqProtectionEvidenceWindow Window);

/// <summary>Complete totals by category. Amounts are signed account-currency cash flows, including evidenced zeros.</summary>
public sealed record NasdaqDemoCashFlows(string EventId, NasdaqProtectionSource Source, string AccountScope,
    NasdaqReportedMonetaryCost Commission, NasdaqReportedMonetaryCost Fee, NasdaqReportedMonetaryCost Financing,
    NasdaqReportedMonetaryCost Adjustment, NasdaqProtectionEvidenceWindow Window);

public sealed record NasdaqDemoCostEvidence(NasdaqDemoContract Contract, decimal Lots,
    Mt5CorrelatedExecutionInput? EntryQuote = null, Mt5CorrelatedExecutionInput? ExitQuote = null,
    NasdaqDemoFill? EntryFill = null, NasdaqDemoFill? ExitFill = null, NasdaqDemoConversion? EntryConversion = null,
    NasdaqDemoConversion? ExitConversion = null, NasdaqDemoCashFlows? CashFlows = null);

public sealed record NasdaqDemoCostResult(ResearchOutcome Outcome, string Status, string? Currency = null,
    decimal? InitialRisk = null, decimal? QuoteProfit = null, decimal? FillProfit = null,
    decimal? Commission = null, decimal? Fee = null, decimal? Financing = null, decimal? Adjustment = null,
    decimal? NetProfit = null)
{
    public bool IndependentDatasetQualified => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

/// <summary>Optional accounting for one existing simulation outcome. It does not produce entries or fills.</summary>
public static class NasdaqDemoExecutionCosts
{
    public static ResearchOutcome Baseline(NasdaqResearchSimulationOutcome row) => row.Status switch
    {
        NasdaqResearchTradeStatus.TakeProfit or NasdaqResearchTradeStatus.StopLoss =>
            new(row.RealignmentId, ResearchOutcomeState.Resolved, row.ExitEvidenceCloseUtc, row.GrossR),
        NasdaqResearchTradeStatus.Incomplete => new(row.RealignmentId, ResearchOutcomeState.Incomplete),
        NasdaqResearchTradeStatus.Unresolved => new(row.RealignmentId, ResearchOutcomeState.Ambiguous),
        _ => new(row.RealignmentId, ResearchOutcomeState.Rejected)
    };

    public static NasdaqDemoCostResult Evaluate(NasdaqResearchSimulationOutcome row, DateTimeOffset asOfUtc,
        NasdaqDemoCostEvidence? evidence) => Evaluate(row, asOfUtc, evidence, prospectiveQuote: false);

    public static NasdaqDemoCostResult EvaluateProspectiveQuote(NasdaqResearchSimulationOutcome row, DateTimeOffset asOfUtc,
        NasdaqDemoCostEvidence? evidence) => Evaluate(row, asOfUtc, evidence, prospectiveQuote: true);

    private static NasdaqDemoCostResult Evaluate(NasdaqResearchSimulationOutcome row, DateTimeOffset asOfUtc,
        NasdaqDemoCostEvidence? evidence, bool prospectiveQuote)
    {
        var baseline = Baseline(row);
        if (row.ExitEvidenceCloseUtc is { } futureExit && futureExit > asOfUtc)
            return new(new(row.RealignmentId, ResearchOutcomeState.Incomplete), "ResolvedOutcomeUnavailableAtCut");
        if (baseline.State != ResearchOutcomeState.Resolved || row.GrossR is null || row.EntryUtc is not { } entry ||
            row.ExitEvidenceCloseUtc is not { } exit || row.EntryPrice is not > 0 || row.Stop is not > 0 ||
            asOfUtc.Offset != TimeSpan.Zero || entry.Offset != TimeSpan.Zero || exit.Offset != TimeSpan.Zero ||
            entry >= exit || exit > asOfUtc || !Enum.IsDefined(row.Direction))
            return new(baseline, "ResolvedOutcomeUnavailableAtCut");
        if (evidence is null || !ValidContract(evidence, entry, exit))
            return new(baseline, "MonetarySpecificationOrVolumeUnavailable");

        var spec = evidence.Contract;
        var sign = row.Direction == M5FvgDirection.Bullish ? 1 : -1;
        decimal? Account(decimal amount, NasdaqDemoConversion? fx, DateTimeOffset at) => ConvertToAccount(spec, amount, fx, at);

        try
        {
            var units = spec.ContractSize * evidence.Lots;
            var riskDistance = sign * (row.EntryPrice.Value - row.Stop.Value);
            if (riskDistance <= 0) return new(baseline, "InitialRiskNotPositive", spec.AccountCurrency);
            var risk = -Account(-riskDistance * units, evidence.EntryConversion, entry);
            if (risk is not > 0) return new(baseline, "InitialRiskConversionUnavailable", spec.AccountCurrency);

            var entryQuote = Quote(evidence.EntryQuote, spec, entry);
            var exitQuote = Quote(evidence.ExitQuote, spec, exit);
            decimal? quote = entryQuote is null || exitQuote is null ? null : Account(sign * units *
                (sign > 0 ? exitQuote.Bid - entryQuote.Ask : exitQuote.Ask - entryQuote.Bid), evidence.ExitConversion, exit);
            var opening = evidence.EntryFill;
            var closing = evidence.ExitFill;
            var firstClosingTime = prospectiveQuote ? entry : exit - NasdaqResearchTradeSimulation.Minute;
            decimal? fill = ValidFill(opening, row.RealignmentId, evidence, entry, entry, asOfUtc) &&
                ValidFill(closing, row.RealignmentId, evidence, firstClosingTime, exit, asOfUtc) &&
                closing!.Window.ObservedAtUtc > opening!.Window.ObservedAtUtc
                ? Account(sign * (closing.Price - opening.Price) * units, evidence.ExitConversion, closing.Window.ObservedAtUtc) : null;

            var result = new NasdaqDemoCostResult(baseline, "CostEvidenceUnavailable", spec.AccountCurrency, risk, quote, fill);
            var cash = evidence.CashFlows;
            if (cash is null || cash.EventId != row.RealignmentId || cash.Source != spec.Source || cash.AccountScope != spec.AccountScope ||
                cash.Window.ObservedAtUtc < exit || !cash.Window.IsUsableAt(asOfUtc) ||
                Cash(cash.Commission, "Commission", spec.AccountCurrency) is not { } commission ||
                Cash(cash.Fee, "Fee", spec.AccountCurrency) is not { } fee ||
                Cash(cash.Financing, "Financing", spec.AccountCurrency) is not { } financing ||
                Cash(cash.Adjustment, "Adjustment", spec.AccountCurrency) is not { } adjustment) return result;

            result = result with { Commission = commission, Fee = fee, Financing = financing, Adjustment = adjustment };
            // The quote result is a proxy. Only qualified actual fills include evidenced slippage.
            if (fill is null) return result with { Status = "QualifiedFillOrConversionUnavailable" };
            var net = fill.Value + commission + fee + financing + adjustment;
            return result with { Status = "NetAvailable", NetProfit = net, Outcome = baseline with
            {
                NetR = net / risk.Value,
                CostEvidenceId = string.Join("|", spec.Window.EvidenceId, opening!.Window.EvidenceId, closing!.Window.EvidenceId,
                    cash.Window.EvidenceId, cash.Commission.SourceReference, cash.Fee.SourceReference,
                    cash.Financing.SourceReference, cash.Adjustment.SourceReference,
                    spec.ProfitCurrency == spec.AccountCurrency ? null : evidence.EntryConversion?.Window.EvidenceId,
                    spec.ProfitCurrency == spec.AccountCurrency ? null : evidence.ExitConversion?.Window.EvidenceId)
            } };
        }
        catch (OverflowException)
        {
            return new(baseline, "MonetaryArithmeticOutOfRange", spec.AccountCurrency);
        }
    }

    private static bool ValidContract(NasdaqDemoCostEvidence input, DateTimeOffset entry, DateTimeOffset exit)
    {
        var c = input.Contract;
        return ValidContractAt(c, entry) && c.Window.IsUsableAt(exit) && FitsVolume(c, input.Lots);
    }

    internal static bool ValidContractAt(NasdaqDemoContract c, DateTimeOffset at) =>
        c.Source.Provider.Value == "oanda-global-markets-mt5-demo" && c.Source.Symbol.Value == "US100" &&
            c.Source.Server == "OANDA_Global-Demo-1" && !string.IsNullOrWhiteSpace(c.AccountScope) &&
            NasdaqDemoContract.SupportsLinearProfit(c.CalculationMode) && Currency(c.AccountCurrency) && Currency(c.ProfitCurrency) &&
            c.ContractSize > 0 && c.TickSize > 0 && c.TickValueProfit > 0 && c.TickValueLoss > 0 &&
            c.MinimumLots > 0 && c.LotStep > 0 && c.Window.IsUsableAt(at);

    internal static bool FitsVolume(NasdaqDemoContract c, decimal lots) => lots >= c.MinimumLots && lots <= c.MaximumLots &&
        lots <= c.RemainingDirectionalLots && (lots - c.MinimumLots) % c.LotStep == 0;

    internal static decimal? ConvertToAccount(NasdaqDemoContract spec, decimal amount, NasdaqDemoConversion? fx, DateTimeOffset at)
    {
        if (spec.ProfitCurrency == spec.AccountCurrency) return amount;
        if (fx is null || fx.AccountScope != spec.AccountScope || fx.FromCurrency != spec.ProfitCurrency ||
            fx.ToCurrency != spec.AccountCurrency || fx.CreditRate <= 0 || fx.DebitRate <= 0 || !fx.Window.IsUsableAt(at)) return null;
        return amount * (amount >= 0 ? fx.CreditRate : fx.DebitRate);
    }

    private static bool Currency(string value) => value.Length == 3 && value.All(c => c is >= 'A' and <= 'Z');

    private static NasdaqProtectionQuote? Quote(Mt5CorrelatedExecutionInput? input, NasdaqDemoContract c, DateTimeOffset at)
    {
        var pair = input?.Evidence.At(at, c.Source.Provider, c.Source.Symbol, input.Qualification).Input;
        return pair?.Quote.Source == c.Source && pair.Specification.TickSize == c.TickSize ? pair.Quote : null;
    }

    private static bool ValidFill(NasdaqDemoFill? fill, string id, NasdaqDemoCostEvidence evidence, DateTimeOffset from,
        DateTimeOffset through, DateTimeOffset asOf) => fill is not null && fill.EventId == id && fill.Source == evidence.Contract.Source &&
        fill.AccountScope == evidence.Contract.AccountScope && fill.Lots == evidence.Lots && fill.Price > 0 &&
        fill.Price % evidence.Contract.TickSize == 0 && fill.Window.ObservedAtUtc >= from && fill.Window.ObservedAtUtc <= through &&
        fill.Window.IsUsableAt(asOf);

    private static decimal? Cash(NasdaqReportedMonetaryCost cost, string category, string currency)
    {
        if (cost.Category != category || cost.Currency != currency || cost.OriginalSignMeaning != "SignedCashFlow" ||
            string.IsNullOrWhiteSpace(cost.SourceReference) || cost.Amount is not { Length: > 0 and <= 128 } text) return null;
        try
        {
            var amount = NasdaqSupervisedExecutionEvidenceDraft.Decimal(text.StartsWith('+') ? text[1..] : text);
            return category is ("Commission" or "Fee") && amount > 0 ? null : amount;
        }
        catch (ArgumentException) { return null; }
    }
}
