using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;

namespace MoneyWay.Worker;

internal sealed record NasdaqLowerTimeframeNativeGrid(Mt5ReceiptPrefixBoundary BindingReceipt, DateTimeOffset AvailableByUtc,
    long M1LondonOpenNative, long M5LondonOpenNative, long PreparationNative, long EntryStartNative, long EntryEndNative,
    NasdaqEvidenceFile Provenance);

internal sealed record NasdaqLowerTimeframeBoundaryTrace(string Version, Mt5ReceiptPrefixBoundary BindingReceipt,
    string ProvenanceSha256, DateTimeOffset QualificationAvailabilityUpperUtc, DateTimeOffset LondonUtc,
    DateTimeOffset NominalPreparationUtc, DateTimeOffset EntryStartUtc, DateTimeOffset EntryEndUtc)
{
    internal bool ResolvesContact(DateTimeOffset boundary, DateTimeOffset edge) => boundary == edge &&
        (boundary == LondonUtc || boundary == NominalPreparationUtc || boundary == EntryStartUtc || boundary == EntryEndUtc);

    internal bool OnGrid(DateTimeOffset open, TimeSpan period) => (open - LondonUtc).Ticks % period.Ticks == 0;
}

internal static class NasdaqLowerTimeframeBoundary
{
    internal const string Version = "EXP-NQ-CAUSAL-LOWER-TIMEFRAME-BOUNDARY-V1";

    internal static (NasdaqLowerTimeframeBoundaryTrace? Trace, string? Blocker) Resolve(string version,
        NasdaqPreparationNativeGrid? grid, NasdaqProspectiveShadowReport shadow, DateTimeOffset decision,
        DateTimeOffset london, DateTimeOffset preparation, NasdaqWindowTiming window, int offset, int hostBudget, decimal uncertainty)
    {
        if (version != Version) return (null, "UnsupportedLowerTimeframeBoundaryPolicy");
        if (grid?.LowerTimeframe is not { Provenance: not null } witness ||
            !NasdaqEffectivePreparation.IsObservable(witness.BindingReceipt, witness.AvailableByUtc, shadow, decision, hostBudget))
            return (null, "LowerTimeframeGridNotObservable");
        if (witness.M1LondonOpenNative != grid.LondonStartNative || witness.M5LondonOpenNative != grid.LondonStartNative ||
            witness.PreparationNative != grid.PreparationNative || witness.EntryStartNative != window.StartUtc.ToUnixTimeSeconds() + offset ||
            witness.EntryEndNative != window.EndUtc.ToUnixTimeSeconds() + offset)
            return (null, "LowerTimeframeGridAmbiguousOrMismatched");

        // Equal nominal edges share one native slot. Distinct M1 edges must remain strictly ordered even at opposite bounds.
        if (2 * uncertainty >= (decimal)TimeSpan.FromMinutes(1).TotalMilliseconds)
            return (null, "LowerTimeframeEventOrderAmbiguous");
        return (new(Version, witness.BindingReceipt, witness.Provenance.Sha256, witness.AvailableByUtc.AddMilliseconds(hostBudget),
            london, preparation, window.StartUtc, window.EndUtc), null);
    }
}
