using System.Globalization;
using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;
using Xunit;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqHypothesisDecisionAdapterTests
{
    private static readonly DateOnly Date = new(2026, 12, 7);
    private static readonly DateTimeOffset Nominal = new(2026, 12, 7, 13, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Effective = Nominal.AddMinutes(1);
    private static readonly string Hash = new('a', 64);
    private static readonly Mt5LocalReceiptLabel Label = new(2, Hash, Effective);
    private static readonly Mt5ReceiptPrefixBoundary Anchor = new(1, Hash);
    private static readonly Mt5ReceiptPrefixBoundary Boundary = new(2, Hash);
    private static readonly NasdaqHypothesisDecisionManifest Manifest = new(NasdaqHypothesisDecisionAdapter.Policy, 1, "synthetic",
        Mt5ReceiptCutDiagnostic.SupportedSource, Date, Nominal.AddHours(-40), Nominal.AddHours(2), 7200,
        Nominal.AddMinutes(-2), Nominal.AddMinutes(-1), Effective, Effective,
        [new("synthetic", Hash, Nominal.AddMinutes(-3))], "Fixed offset", "Synthetic conditional scope",
        NasdaqClosureAwareInventory.ProfileId, 2, "Pending", "AssumedConstantOffsetForDeclaredInterval", Anchor, Boundary);

    [Fact]
    public void CompleteClosedEvidenceReachesExistingSessionAndH4Evaluators()
    {
        var result = Evaluate(Bars());
        Assert.Equal("ConditionalH1InventoryEvaluated", result.Status);
        Assert.Collection(result.H1Sessions,
            asia => { Assert.Equal(9, asia.CandleCount); Assert.Equal(102m, asia.High); },
            london => { Assert.Equal(6, london.CandleCount); Assert.Equal(99m, london.Low); });
        Assert.Equal(Nominal, result.H4Diagnostic!.AsOfUtc);
        Assert.Equal("V2NotEvaluated", result.StrategyEvaluation);
        Assert.True(result.ResearchOnly);
        Assert.False(result.CanonicalReady);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.ExecutionReady);
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(Evaluate(Bars())));
    }

    [Theory]
    [InlineData("late-manifest", "HypothesisOrSupportNotAvailableByPreparation")]
    [InlineData("late-support", "HypothesisOrSupportNotAvailableByPreparation")]
    [InlineData("server", "HypothesisOutsideDeclaredScope")]
    [InlineData("symbol", "HypothesisOutsideDeclaredScope")]
    [InlineData("date", "HypothesisOutsideDeclaredScope")]
    [InlineData("interval", "HypothesisOutsideDeclaredScope")]
    [InlineData("transition", "HistoricalGridMissingOrTransitionUnresolved")]
    [InlineData("recovery", "NominalPreparationUnavailable")]
    public void ScopeAndEvidenceGuardsAbstain(string change, string reason)
    {
        var manifest = change switch
        {
            "late-manifest" => Manifest with { DeclaredUtc = Effective.AddSeconds(1), SealedUtc = Effective.AddSeconds(1) },
            "late-support" => Manifest with { Support = [Manifest.Support[0] with { AvailableByUtc = Effective.AddSeconds(1) }] },
            "server" => Manifest with { Source = Manifest.Source with { Server = "other" } },
            "symbol" => Manifest with { Source = Manifest.Source with { NativeSymbol = "other" } },
            "date" => Manifest with { Date = Date.AddDays(1) },
            "interval" => Manifest with { FromUtc = Nominal },
            "transition" => Manifest with { HistoricalGridBasis = "OffsetChangeUnresolved" },
            _ => Manifest with { EffectivePreparationUtc = Nominal.AddMinutes(40), AsOfUtc = Nominal.AddHours(1) }
        };
        Assert.Equal(reason, Evaluate(Bars(), manifest).Reason);
    }

    [Fact]
    public void MissingOrLateH1CannotBeSilentlyTreatedAsAClosure()
    {
        var bars = Bars();
        Assert.StartsWith("H1StrictCoverageUnresolved", Evaluate(bars.Skip(1).ToArray()).Reason);
        bars[14] = bars[14] with { LocalReceiptClockLabel = Effective.AddSeconds(1) };
        Assert.StartsWith("H1StrictCoverageUnresolved", Evaluate(bars).Reason);
    }

    [Fact]
    public void MissingH4DoesNotInventAContextAndOtherOffsetsRemainSeparate()
    {
        var bars = Bars();
        var incomplete = Evaluate(bars.Where(bar => bar.Timeframe == "H1").ToArray());
        Assert.Null(incomplete.H4Diagnostic);
        Assert.Equal("H4WarmupIncomplete_V2NotEvaluated", incomplete.Reason);
        Assert.Equal("Abstained", Evaluate(bars, Manifest with { NativeMinusUtcSeconds = 10800 }).Status);
    }

    [Fact]
    public void FutureObservationsCannotChangeThePreparationResult()
    {
        var bars = Bars();
        var future = bars[0] with { LocalReceiptClockLabel = Effective.AddSeconds(1) };
        Assert.Equal(JsonSerializer.Serialize(Evaluate(bars)), JsonSerializer.Serialize(Evaluate([.. bars, future])));
    }

    [Fact]
    public void FormingOrOffGridBarsCannotCompletePreparation()
    {
        var samples = Bars();
        var final = samples[14];
        samples[14] = final with { FirstUsableHistorical = final.FirstUsableHistorical with { SourcePosition = 0 } };
        Assert.StartsWith("H1StrictCoverageUnresolved", Evaluate(samples).Reason);

        Assert.Equal("PreparationCandleMembershipAmbiguous",
            Evaluate([.. Bars(), Bar("H1", Nominal.AddHours(-15).AddMinutes(-30))]).Reason);
    }

    private static Mt5ReceiptCutSample[] Bars() =>
        [.. Enumerable.Range(0, 15).Select(i => Bar("H1", Nominal.AddHours(i - 15))),
         .. Enumerable.Range(0, 10).Select(i => Bar("H4", Nominal.AddHours(i * 4 - 40)))];

    private static Mt5ReceiptCutSample Bar(string frame, DateTimeOffset open)
    {
        var native = open.AddHours(2);
        return new(frame, new(native.ToUnixTimeSeconds(), native.ToString("yyyy.MM.dd HH:mm:ss", CultureInfo.InvariantCulture)),
            new(new("record", Hash, Label.Sequence, "run", 2, "test", "probe", Hash), 1,
                new("100", "102", "99", "101"), Mt5ReceiptStatus.Validated, true, true, true),
            null, Label.ObservedAtHostUtcCandidate, false, 0);
    }

    private static NasdaqHypothesisDecisionReport Evaluate(Mt5ReceiptCutSample[] samples,
        NasdaqHypothesisDecisionManifest? manifest = null) =>
        NasdaqHypothesisDecisionAdapter.Evaluate(manifest ?? Manifest,
            new(Mt5ReceiptCutDiagnostic.SupportedSource, "fixture", Anchor, Boundary, null, Effective, Hash,
                Mt5ReceiptStatus.Validated, "PriorScopeUnresolved", samples, [], [], [], [], [], []), [Label], Date);
}
