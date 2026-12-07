using System.Globalization;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

internal sealed record NasdaqShadowSessionArm(string Arm, string Decision, string Reason,
    IReadOnlyList<string> CompleteSetups);

internal sealed record NasdaqProspectiveShadowReport(DateOnly DeclaredDevelopmentDate, Mt5ReceiptPrefixBoundary? Anchor,
    Mt5ReceiptPrefixBoundary Boundary, Mt5ReceiptStatus Integrity,
    IReadOnlyList<Mt5LocalReceiptLabel> DiscoveryPrefix, IReadOnlyList<string> Blockers,
    Mt5ReceiptCutReport? Evidence, IReadOnlyList<NasdaqNativeResearchFrame> NativeFrames,
    IReadOnlyList<NasdaqNativeH4ShadowProfile> NativeH4Profiles, IReadOnlyList<Mt5ReceiptCutSample> NewSamples,
    IReadOnlyList<NasdaqShadowSessionArm> SessionArms)
{
    public string Schema => "moneyway.nasdaq-prospective-shadow-evaluation";
    public int Version => 1;
    public string NativeH4CandidateId => NasdaqNativeH4ShadowResearch.CandidateId;
    public string Exposure => "ProspectiveDevelopment";
    public string AvailabilityBasis => "FirstUsableHistoricalInValidatedLocalReceiptOrder";
    public string SessionAlignment => "Unresolved";
    public string SimulatedOutcomes => "NotEvaluated_NoAlignedCausalExecutionSeries";
    public string StandardEvaluation => "NotEvaluated";
    public bool CanonicalReady => false;
    public bool CanonicalAdmissionPermitted => false;
    public bool OperationalSignal => false;
}

internal static class NasdaqProspectiveShadowResearch
{
    internal static NasdaqProspectiveShadowReport Evaluate(Mt5ReceiptCutReport cut,
        IReadOnlyList<Mt5LocalReceiptLabel> journal, DateOnly date, DateOnly? earliestAcquisitionDate = null)
    {
        var research = NasdaqMt5ReceiptResearch.Evaluate(cut, journal, date, earliestAcquisitionDate);
        var blockers = research.Blockers.ToList();
        if (HasProtectedHistory(cut, date))
            blockers.Add("protected_shadow_date_or_native_history");

        var decision = blockers.Count > 0 ? "UnverifiedReceiptScopeOrIntegrity" : "UnverifiedNativeToBogotaAlignment";
        NasdaqShadowSessionArm Arm(string name) => new(name, "Abstained", decision, []);
        var arms = new[] { Arm("CompleteH1Inventory") }.Concat(H4PivotProfile.InitialResearchProfiles.Select(profile => Arm(profile.Id))).ToArray();
        if (blockers.Count > 0)
            return new(date, cut.Anchor, cut.Boundary, cut.Integrity, [], blockers.AsReadOnly(), null, [], [], [], arms);

        var discoveryPrefix = journal.Where(label => label.Sequence > cut.Anchor!.Sequence && label.Sequence <= cut.Boundary.Sequence)
            .OrderBy(label => label.Sequence).Select(label => label with { Sha256 = label.Sha256.ToLowerInvariant() }).ToArray();
        var h4 = new List<NasdaqNativeH4ShadowBar>();
        foreach (var sample in cut.Samples.Where(sample => sample.Timeframe == "H4"))
        {
            var first = sample.FirstUsableHistorical;
            if (first.Values.ExactOhlc() is { } price)
                h4.Add(new(sample.OpenTimeNative, first.Receipt.Sequence, price.Open, price.High, price.Low, price.Close));
        }
        var nativeAmbiguous = cut.Timeframes.Any(frame => frame.Timeframe == "H4" && frame.HeadRegressions > 0);
        return new(date, cut.Anchor, cut.Boundary, cut.Integrity, discoveryPrefix, [], cut, research.Frames,
            NasdaqNativeH4ShadowResearch.Evaluate(h4, cut.Boundary.Sequence, nativeAmbiguous),
            cut.Samples.Where(sample => sample.FirstUsableHistorical.Receipt.Sequence == cut.Boundary.Sequence).ToArray(), arms);
    }

    internal static bool HasProtectedHistory(Mt5ReceiptCutReport cut, DateOnly date) =>
        NasdaqRetrospectiveScope.IsProtected(date) || cut.Samples.Select(sample => sample.OpenTimeNative)
            .Concat(cut.Exclusions.Select(exclusion => exclusion.OpenTimeNative)).Any(open => NasdaqRetrospectiveScope.IsProtected(
                DateOnly.ParseExact(open.Display[..10], "yyyy.MM.dd", CultureInfo.InvariantCulture)));
}
