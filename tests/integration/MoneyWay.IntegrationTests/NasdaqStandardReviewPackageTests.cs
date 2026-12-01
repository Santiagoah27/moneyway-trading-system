using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using MoneyWay.Application.Strategies.Nasdaq.MentorSessions;
using MoneyWay.Application.Strategies.Nasdaq.ReplayInputs;
using MoneyWay.Application.StrategyDefinitions.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;
using static MoneyWay.Application.Strategies.Nasdaq.MentorSessions.NasdaqReviewStage;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqStandardReviewPackageTests
{
    private static readonly DateOnly Day = new(2026, 12, 2);
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    [Fact]
    public void CompleteSyntheticStandardInventoryUsesPublishedWindowAndExistingWorkflow()
    {
        var package = Export(Fixture());
        Assert.Null(package.FirstUnmetDependency);
        Assert.Equal(At(13), package.PreparationStartUtc);
        Assert.Equal(At(13, 30), package.TradingStartUtc);
        Assert.Equal(At(16), package.TradingEndUtc);
        Assert.Equal(NasdaqStrategyPath.Standard, package.Path);
        Assert.All(package.Dependencies, item => Assert.Equal("Documented", item.Status));
        var m1 = Assert.Single(package.Workflow, item => item.RuleId == "NQ-M1-001");
        Assert.Equal(new[] { "NQ-M5-001" }, m1.Prerequisites);
        Assert.Equal("NQ-WF2-002", Assert.Single(package.Workflow, item => item.RuleId == "NQ-SL-001").AlternativePrerequisite);
        Assert.Equal("PendingTemporalAdmission", package.TemporalAdmission);
        Assert.False(package.CanonicalAdmissionPermitted);
        Assert.False(package.OperationalSignal);
        Assert.False(package.BrokerExecutionPermitted);
        Assert.False(package.SourceBytesVerified);
        Assert.Null(package.StrategyVerdict);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NoSelectedContinuationFvgAllowsTriggerBoundM1(bool explicitAbsence)
    {
        var request = Fixture();
        request = request with { Records = request.Records.Where(row => row.Stage is not (ContinuationFvg or FvgQuality)).ToArray() };
        if (explicitAbsence)
            request = Append(request, Row("absent", ContinuationFvg, At(14, 11), "m5") with
            { Disposition = NasdaqReviewDisposition.CleanAbsence, Candles = [], Details = null });
        var package = Export(request);
        Assert.Null(package.FirstUnmetDependency);
        Assert.Equal(explicitAbsence ? "CleanAbsence" : "OptionalEvidenceNotSelected", Dependency(package, ContinuationFvg).Status);
        Assert.Equal("Documented", Dependency(package, M1Pullback).Status);
        Assert.Null(Dependency(package, M1Pullback).BlockingStage);
        Assert.DoesNotContain(package.Records, row => row.Stage == ContinuationFvg && row.Disposition == NasdaqReviewDisposition.Reviewed);
    }

    [Fact]
    public void SelectedFvgWithNoQualityReviewRemainsOptional()
    {
        var request = Fixture();
        var package = Export(request with { Records = request.Records.Where(row => row.Stage != FvgQuality).ToArray() });
        Assert.Null(package.FirstUnmetDependency);
        Assert.Equal("OptionalEvidenceNotSelected", Dependency(package, FvgQuality).Status);
        Assert.Null(Dependency(package, M1Pullback).BlockingStage);
    }

    [Fact]
    public void RejectedSelectedFvgIsNotCleanAbsence()
    {
        var package = Export(Change(Fixture(), FvgQuality, row => row with { FvgQuality = NasdaqHumanM5FvgQualityDecision.Rejected }));
        Assert.Equal(FvgQuality, package.FirstUnmetDependency!.Stage);
        Assert.Equal("SelectedFvgRejected", package.FirstUnmetDependency.Status);
        Assert.Equal(nameof(FvgQuality), Dependency(package, M1Pullback).BlockingStage);
    }

    [Fact]
    public void MissingPreparationIsFirstDespiteMissingDownstreamDependencies()
    {
        var package = Export(Fixture() with { Records = [] });
        Assert.Equal(Preparation, package.FirstUnmetDependency!.Stage);
        Assert.Equal("MissingEvidence", package.FirstUnmetDependency.Status);
        Assert.Equal(nameof(H4Context), Dependency(package, LiquidityTake).BlockingStage);
        var request = Fixture();
        var h4Only = Export(request with { Records = request.Records.Where(row => row.Stage == H4Context).ToArray() });
        Assert.Equal(nameof(Preparation), Dependency(h4Only, LiquidityTake).BlockingStage);
    }

    [Fact]
    public void PreparationFirstRecordedAtExclusiveDeadlineRetainsClaimButCannotClearPreflight()
    {
        var request = Change(Fixture(), Preparation, row => row with { AnnotatedAtUtc = At(13, 30) });
        var package = Export(request);
        Assert.Equal("PreparationOutsideWindow", package.FirstUnmetDependency!.Status);
        Assert.Equal(At(13, 20), package.Records.Single(row => row.Stage == Preparation).OriginalObservedAtUtc);
    }

    [Fact]
    public void ContradictoryH4ReviewRetainsBothSourcesWithoutChoosingTheLatest()
    {
        var request = Fixture();
        var first = request.Records.Single(row => row.Stage == H4Context);
        var conflict = first with { Id = "h4-alternative", Direction = NasdaqHumanH4PermittedDirection.Sell, AnnotatedAtUtc = At(13, 21) };
        var package = Export(Append(request, conflict));
        Assert.Equal(H4Context, package.FirstUnmetDependency!.Stage);
        Assert.Equal("ConflictingEvidence", package.FirstUnmetDependency.Status);
        Assert.Equal(new[] { "h4", "h4-alternative" }, package.FirstUnmetDependency.RecordIds);
    }

    [Fact]
    public void InitialH4FirstRecordedAfterPreparationIsStillExported()
    {
        var request = Change(Fixture(), H4Context, row => row with { AnnotatedAtUtc = At(13, 31) });
        var package = Export(request);
        Assert.Equal(H4Context, package.FirstUnmetDependency!.Stage);
        Assert.Equal("InitialH4ReviewOutsidePreparationWindow", package.FirstUnmetDependency.Status);
        Assert.Equal(At(13, 31), package.Records.Single(row => row.Stage == H4Context).AnnotatedAtUtc);
    }

    [Theory]
    [InlineData("foreign-provider", "US100")]
    [InlineData("synthetic-demo", "USTEC")]
    public void RejectsSourceWithWrongProviderOrOriginalInstrument(string provider, string instrument)
    {
        var request = Fixture();
        Assert.Throws<ArgumentException>(() => Export(request with
        {
            Sources = [request.Sources[0] with { ProviderId = provider, Symbol = instrument }],
        }));
    }

    [Fact]
    public void RejectsInactiveVersionAndNonStandardPackage()
    {
        var request = Fixture();
        Assert.Throws<ArgumentException>(() => Export(request with { Scope = request.Scope with
        {
            StrategyVersion = MoneyWayNasdaqWindow1130Candidate.Version.Value,
        } }));
        Assert.Throws<ArgumentException>(() => Export(request with { Path = NasdaqStrategyPath.WickfillScenario2 }));
        Assert.Throws<ArgumentException>(() => Export(request with { Path = null }));
    }

    [Fact]
    public void StandardPackageStillNeedsExplicitBranchReviewForExactTake()
    {
        var request = Change(Fixture(), BranchApplicability, row => row with { ReviewedPath = NasdaqStrategyPath.WickfillScenario2 });
        var package = Export(request);
        Assert.Equal(BranchApplicability, package.FirstUnmetDependency!.Stage);
        Assert.Equal("InvalidBranchApplicability", package.FirstUnmetDependency.Status);
        Assert.Equal(nameof(BranchApplicability), Dependency(package, M5Trigger).BlockingStage);
        var wrongLink = Export(Change(Fixture(), BranchApplicability, row => row with { DependsOn = ["prep"] }));
        Assert.Equal("MissingDependencyLink", wrongLink.FirstUnmetDependency!.Status);
    }

    [Fact]
    public void MissingSourceAndUnavailableMarketDataRemainDistinct()
    {
        var missing = Export(Change(Fixture(), M5Trigger, row => row with { SourceIds = ["missing"], Candles = [] }));
        Assert.Equal("MissingSourceEvidence", missing.FirstUnmetDependency!.Status);
        var unavailable = Export(Change(Fixture(), M5Trigger, row => row with { Disposition = NasdaqReviewDisposition.UnavailableMarketData }));
        Assert.Equal("UnavailableMarketData", unavailable.FirstUnmetDependency!.Status);
        Assert.Equal("PendingTemporalAdmission", unavailable.TemporalAdmission);
    }

    [Fact]
    public void RetrospectiveAnnotationKeepsOriginalClaimAndNeverQualifiesAsOriginal()
    {
        var request = Change(Fixture(), Preparation, row => row with
        {
            Kind = NasdaqReviewRecordKind.RetrospectiveAnnotation, Reason = "Transcribed from the retained review.",
            AnnotatedAtUtc = At(15, 30),
        });
        var package = Export(request);
        Assert.Equal("RetrospectiveAnnotation", package.FirstUnmetDependency!.Status);
        var preparation = package.Records.Single(row => row.Stage == Preparation);
        Assert.Equal(At(13, 20), preparation.OriginalObservedAtUtc);
        Assert.Equal(At(15, 30), preparation.AnnotatedAtUtc);
        Assert.False(package.CanonicalAdmissionPermitted);
    }

    [Fact]
    public void SubsequentCorrectionPreservesHistoryAndDoesNotRebindDependents()
    {
        var request = Fixture();
        var original = request.Records.Single(row => row.Stage == H4Context);
        var correction = original with
        {
            Id = "h4-revision", Kind = NasdaqReviewRecordKind.Correction, SupersedesId = original.Id,
            Reason = "Corrected the context classification.", AnnotatedAtUtc = At(15, 30),
            H4Context = NasdaqHumanH4ContextKind.Fakeout,
        };
        var package = Export(Append(request, correction));
        Assert.Equal(new[] { "h4", "h4-revision" }, package.Records.Where(row => row.Stage == H4Context).Select(row => row.Id));
        Assert.Equal(LiquidityTake, package.FirstUnmetDependency!.Stage);
        Assert.Equal("SupersededDependencyLink", package.FirstUnmetDependency.Status);
        Assert.Equal(new[] { "h4-revision" }, Dependency(package, H4Context).RecordIds);
    }

    [Fact]
    public void CorrectionCannotPromoteARetrospectiveRecord()
    {
        var request = Change(Fixture(), H4Context, row => row with
        {
            Kind = NasdaqReviewRecordKind.RetrospectiveAnnotation, Reason = "Later source comparison.", AnnotatedAtUtc = At(14),
        });
        var original = request.Records.Single(row => row.Stage == H4Context);
        var package = Export(Append(request, original with
        {
            Id = "h4-retro-correction", Kind = NasdaqReviewRecordKind.Correction, SupersedesId = original.Id,
            Reason = "Corrected retrospective note.", AnnotatedAtUtc = At(15),
        }));
        Assert.Equal("RetrospectiveAnnotation", package.FirstUnmetDependency!.Status);
    }

    [Fact]
    public void FirstUnresolvedDependencyFollowsStandardProgression()
    {
        var request = Change(Fixture(), M1Pullback, row => row with { Disposition = NasdaqReviewDisposition.Unresolved });
        var package = Export(request);
        Assert.Equal(M1Pullback, package.FirstUnmetDependency!.Stage);
        Assert.Equal("UnresolvedHumanReview", package.FirstUnmetDependency.Status);
        Assert.Equal(nameof(M1Pullback), Dependency(package, M1Realignment).BlockingStage);
        Assert.Equal(nameof(M1Realignment), Dependency(package, StructuralStopLoss).BlockingStage);
    }

    [Fact]
    public void SameCloseM5ReviewRequiresExplicitOrderEvidence()
    {
        var request = Change(Fixture(), M5Trigger, row => row with
        {
            EffectiveAtUtc = At(13, 45),
            Candles = [new("original", "5m", null, null, At(13, 40), At(13, 45))],
        });
        Assert.Equal("SameCloseOrderUnresolved", Export(request).FirstUnmetDependency!.Status);
        Assert.Null(Export(Change(request, M5Trigger, row => row with
        {
            SameCandleOrder = NasdaqHumanM5TakeTriggerOrder.TakeBeforeTriggerConfirmation,
        })).FirstUnmetDependency);
    }

    [Fact]
    public void WorkerExportIsByteReproducibleAndInvariantToFutureSourcesRecordsAndLinks()
    {
        var request = Fixture() with { AsOfUtc = At(14, 45) };
        var h4 = request.Records.Single(row => row.Stage == H4Context);
        var suffix = Append(request, h4 with
        {
            Id = "future-h4", Kind = NasdaqReviewRecordKind.Correction, Reason = "Future correction.",
            SupersedesId = h4.Id, AnnotatedAtUtc = At(15),
        }) with
        {
            Sources = [.. request.Sources, request.Sources[0] with { Id = "future-source", RecordedAtUtc = At(15) }],
            DiagnosticLink = new(new(SessionKey(), new string('a', 64), 1, At(14)), At(15)),
        };

        using var dir = new ExportDirectory();
        var first = dir.Run("first", JsonSerializer.Serialize(request, Json));
        var second = dir.Run("second", JsonSerializer.Serialize(suffix, Json));
        Assert.Equal(first, second);
        Assert.Equal(first, dir.Run("first", JsonSerializer.Serialize(request, Json)));
        var storedHash = File.ReadAllText(Path.Combine(dir.Path, "first", "review-package.sha256"));
        Assert.StartsWith(Convert.ToHexStringLower(SHA256.HashData(first)), storedHash);
        Assert.Throws<InvalidOperationException>(() => dir.Run("first", JsonSerializer.Serialize(request with { AsOfUtc = At(14, 46) }, Json)));
    }

    [Fact]
    public void WorkerRejectsAuthorityOverridesAndWritesOnlyDocumentaryFiles()
    {
        using var dir = new ExportDirectory();
        var input = JsonSerializer.Serialize(Fixture(), Json);
        Assert.Throws<InvalidOperationException>(() => dir.Run("bad", input.Insert(1, "\"canonicalAdmissionPermitted\":true,")));
        Assert.False(Directory.Exists(Path.Combine(dir.Path, "bad")));
        Assert.Throws<InvalidOperationException>(() => dir.Run("missing-kind", input.Replace("\"kind\":\"Original\",", "", StringComparison.Ordinal)));
        using var doc = JsonDocument.Parse(dir.Run("safe", input));
        var package = doc.RootElement;
        Assert.Equal(JsonValueKind.Null, package.GetProperty("strategyVerdict").ValueKind);
        Assert.False(package.GetProperty("canonicalAdmissionPermitted").GetBoolean());
        Assert.False(package.GetProperty("operationalSignal").GetBoolean());
        Assert.False(package.GetProperty("brokerExecutionPermitted").GetBoolean());
        Assert.Equal(2, Directory.GetFiles(Path.Combine(dir.Path, "safe")).Length);
    }

    private static NasdaqStandardReviewPackage Export(NasdaqStandardReviewRequest request) => new NasdaqStandardReviewPreflight().Export(request);
    private static NasdaqReviewDependency Dependency(NasdaqStandardReviewPackage package, NasdaqReviewStage stage) =>
        package.Dependencies.Single(item => item.Stage == stage);
    private static NasdaqStandardReviewRequest Change(NasdaqStandardReviewRequest request, NasdaqReviewStage stage,
        Func<NasdaqStandardReviewRecord, NasdaqStandardReviewRecord> change) =>
        request with { Records = request.Records.Select(row => row.Stage == stage ? change(row) : row).ToArray() };
    private static NasdaqStandardReviewRequest Append(NasdaqStandardReviewRequest request, NasdaqStandardReviewRecord row) =>
        request with { Records = [.. request.Records, row] };
    private static DateTimeOffset At(int hour, int minute = 0) => new(2026, 12, 2, hour, minute, 0, TimeSpan.Zero);

    private static NasdaqStandardReviewRecord Row(string id, NasdaqReviewStage stage, DateTimeOffset time, params string[] dependencies)
    {
        var timeframe = stage switch
        {
            H4Context => "4h",
            M5Trigger or ContinuationFvg or StructuralStopLoss => "5m",
            M1Pullback or M1Realignment => "1m",
            _ => null,
        };
        var close = stage == H4Context ? At(13) : time;
        var open = timeframe == "4h" ? close.AddHours(-4) : close.AddMinutes(timeframe == "5m" ? -5 : -1);
        return new(id, stage, NasdaqReviewRecordKind.Original, NasdaqReviewDisposition.Reviewed, "synthetic reviewer", time, ["original"])
        {
            OriginalObservedAtUtc = time, EffectiveAtUtc = time,
            DependsOn = dependencies,
            Details = JsonSerializer.SerializeToElement(new { provenance = "synthetic fixture", selectionId = id }),
            Candles = timeframe is null ? [] : [new("original", timeframe, null, null, open, close)],
        };
    }

    private static string SessionKey() => NasdaqSupervisedSessionPolicy.SessionKey(new(
        MoneyWayNasdaqStrategyDefinition.Instance.StrategyId, MoneyWayNasdaqStrategyDefinition.Instance.Version,
        new MarketDataProviderId("synthetic-demo"), new MarketSymbol("US100"), Day));

    private static NasdaqStandardReviewRequest Fixture() => new("synthetic-standard-review",
        new("moneyway-nasdaq", "nasdaq-0.1.0-draft", "synthetic-demo", "US100", Day),
        NasdaqStrategyPath.Standard, At(16),
        [new("original", "synthetic-demo", "US100", "note:synthetic original inventory", At(13), new string('b', 64))],
        [
            Row("prep", Preparation, At(13, 20)) with
            {
                Preparation = new(SessionKey(), "synthetic reviewer", "note:synthetic preparation", "Original")
                {
                    SourceProviderId = "synthetic-demo", OriginalSymbol = "US100", Direction = "Buy", H4Context = "Breakout",
                    OriginalTime = "08:20:00", OriginalClockDomain = "America/Bogota", TimePrecision = "SourceReportedSecond",
                    H4ReviewReportedComplete = true, LiquidityReviewReportedComplete = true, HumanValidationStatus = "confirmed",
                    References =
                    [
                        new("anchor", "Structure") { SourceReference = "note:synthetic H4 selection", Role = "HL", Timeframe = "4h",
                            Price = "20000", PriceUnit = "NativeInstrumentPrice", HumanValidationStatus = "confirmed" },
                        new("level", "Liquidity") { SourceReference = "note:synthetic H1 selection", Role = "LondonLow", Timeframe = "1h",
                            Price = "19999", PriceUnit = "NativeInstrumentPrice", HumanValidationStatus = "confirmed" },
                    ],
                },
                PreparationReceipt = new(Guid.Parse("2ac436fd-f5fa-460c-bd1d-c6878ed0147a"), 1, new string('c', 64), At(13, 20), At(13, 20)),
            },
            Row("h4", H4Context, At(13, 15)) with
            {
                Direction = NasdaqHumanH4PermittedDirection.Buy, H4Context = NasdaqHumanH4ContextKind.Breakout,
            },
            Row("liq-ref", StructuralLiquidity, At(13, 18)),
            Row("take", LiquidityTake, At(13, 45), "prep", "h4", "liq-ref"),
            Row("branch", BranchApplicability, At(13, 46), "take") with { ReviewedPath = NasdaqStrategyPath.Standard },
            Row("m5", M5Trigger, At(14), "take", "branch"),
            Row("fvg", ContinuationFvg, At(14, 10), "m5"),
            Row("quality", FvgQuality, At(14, 12), "fvg") with { FvgQuality = NasdaqHumanM5FvgQualityDecision.Approved },
            Row("pullback", M1Pullback, At(14, 16), "m5"),
            Row("realignment", M1Realignment, At(14, 17), "pullback"),
            Row("sl", StructuralStopLoss, At(14, 19), "realignment"),
            Row("tp", TakeProfit, At(14, 20), "sl"),
            Row("risk", RiskExposure, At(14, 21), "sl"),
            Row("lifecycle", SessionLifecycle, At(14, 25), "risk"),
        ]);

    private sealed class ExportDirectory : IDisposable
    {
        public string Path { get; } = Directory.CreateTempSubdirectory("nasdaq-standard-review-").FullName;
        public byte[] Run(string directory, string request)
        {
            var output = System.IO.Path.Combine(Path, directory);
            var input = System.IO.Path.Combine(Path, "request.json");
            File.WriteAllText(input, request);
            using var error = new StringWriter();
            var code = new NasdaqStandardReviewCommand().Execute(
                ["nasdaq-standard-review", "--request", input, "--output", output], TextWriter.Null, error);
            if (code != 0) throw new InvalidOperationException(error.ToString());
            return File.ReadAllBytes(System.IO.Path.Combine(output, "review-package.json"));
        }

        public void Dispose() => Directory.Delete(Path, recursive: true);
    }
}
