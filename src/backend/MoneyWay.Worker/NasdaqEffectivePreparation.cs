using MoneyWay.Application.MarketData.Receipt;

namespace MoneyWay.Worker;

internal sealed record NasdaqEffectivePreparationPolicy(string Version, DateTimeOffset EffectiveAsOfUtc, NasdaqEvidenceFile GridEvidence,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    NasdaqQualifiedWarmupPolicy? QualifiedWarmup = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    NasdaqClosureAwareCoveragePolicy? ClosureAwareCoverage = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    NasdaqLowerWarmupPolicy? LowerTimeframeWarmup = null);

internal sealed record NasdaqPreparationNativeGrid(DateOnly DevelopmentDate, DateTimeOffset NominalPreparationUtc,
    string Company, string Server, string Symbol, bool Demo, Mt5ReceiptPrefixBoundary Anchor,
    Mt5ReceiptPrefixBoundary BindingReceipt, DateTimeOffset AvailableByUtc,
    long H4StartNative, long AsiaStartNative, long LondonStartNative, long PreparationNative, NasdaqEvidenceFile Provenance,
    Mt5ReceiptPrefixBoundary? QualifiedSnapshot = null, NasdaqLowerTimeframeNativeGrid? LowerTimeframe = null);

internal sealed record NasdaqEffectivePreparationTrace(string Version, DateTimeOffset NominalPreparationUtc,
    DateTimeOffset EffectiveAsOfUtc, string GridEvidenceSha256, DateTimeOffset? GridAvailableByUtc,
    Mt5ReceiptPrefixBoundary? GridBindingReceipt);

internal static class NasdaqEffectivePreparation
{
    internal const string Version = "EXP-NQ-CAUSAL-EFFECTIVE-PREPARATION-V1";

    internal static string? Validate(NasdaqPreparationNativeGrid? grid, NasdaqProspectiveShadowReport shadow,
        DateTimeOffset preparation, DateTimeOffset effective, int offset, int hostBudget, DateTimeOffset h4Start,
        DateTimeOffset asiaStart, DateTimeOffset londonStart)
    {
        if (grid is null || !IsObservable(grid.BindingReceipt, grid.AvailableByUtc, shadow, effective, hostBudget))
            return "PreparationNativeGridNotObservable";
        var source = shadow.Evidence!.ExpectedSource;
        if (grid.DevelopmentDate != shadow.DeclaredDevelopmentDate || grid.NominalPreparationUtc.Offset != TimeSpan.Zero ||
            grid.NominalPreparationUtc != preparation || grid.Anchor is null || grid.Anchor != shadow.Anchor || !grid.Demo ||
            grid.Company != source.Company || grid.Server != source.Server || grid.Symbol != source.NativeSymbol ||
            grid.H4StartNative != h4Start.ToUnixTimeSeconds() + offset ||
            grid.AsiaStartNative != asiaStart.ToUnixTimeSeconds() + offset ||
            grid.LondonStartNative != londonStart.ToUnixTimeSeconds() + offset ||
            grid.PreparationNative != preparation.ToUnixTimeSeconds() + offset)
            return "PreparationNativeGridAmbiguousOrMismatched";
        return null;
    }

    internal static bool IsObservable(Mt5ReceiptPrefixBoundary? pin, DateTimeOffset availableBy,
        NasdaqProspectiveShadowReport shadow, DateTimeOffset decision, int hostBudget) =>
        availableBy.Offset == TimeSpan.Zero && availableBy != default && availableBy <= decision.AddMilliseconds(-hostBudget) &&
        pin is not null && shadow.Anchor is { } anchor && pin.Sequence > anchor.Sequence && pin.Sequence <= shadow.Boundary.Sequence &&
        shadow.DiscoveryPrefix.Any(row => row.Sequence == pin.Sequence && row.Sha256 == pin.RecordSha256 &&
            row.ObservedAtHostUtcCandidate.AddMilliseconds(hostBudget) <= availableBy);
}
