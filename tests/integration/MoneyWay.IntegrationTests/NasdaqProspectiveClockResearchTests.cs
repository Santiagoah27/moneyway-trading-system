using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Infrastructure.MarketData.Mt5;
using MoneyWay.Worker;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqProspectiveClockResearchTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 13, 0, 0, TimeSpan.Zero);

    [Fact]
    public void SameDayUnattendedPointsSupportLondonThroughPreparationOnlyWithinDeclaredValidity()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (seed, _) = Setup(fixture);
        var london = Start.AddHours(-6);
        var first = london.AddMinutes(-10);
        var second = Start.AddMinutes(-15);
        var at = Start.AddSeconds(3);
        var origin = first.AddMinutes(-1);
        var times = new[] { origin, first.AddMinutes(1), london, second.AddMinutes(1), Start.AddSeconds(1) };
        var journal = times.Select((time, i) => new NasdaqResearchClockLabel(new(i + 2, $"{i + 2:x64}", time),
            (time - origin).Ticks * 100)).ToArray();
        var points = new[] { first, second }.Select((time, index) => new NasdaqResearchClockPoint($"point-{index}",
            "synthetic-reference", "fixture", (time.ToUnixTimeSeconds() + 7200) * 1000, time, time,
            (time - origin).Ticks, (time - origin).Ticks, TimeSpan.TicksPerSecond, 0)
        { BindingReceipt = journal[index == 0 ? 1 : 3].Receipt }).ToArray();
        var last = journal[^1].Receipt;
        var cut = new Mt5ReceiptPrefixBoundary(last.Sequence, last.Sha256);
        var shadow = seed with { Boundary = cut, DiscoveryPrefix = journal.Select(item => item.Receipt).ToArray(),
            Evidence = seed.Evidence! with { Boundary = cut, CutLocalReceiptClockLabel = last.ObservedAtHostUtcCandidate } };
        var basis = new NasdaqEvidenceFile("synthetic-policy", new string('a', 64));
        var policy = new NasdaqCausalClockPolicy(28_800_000, 0, origin.AddSeconds(-1), basis);
        var request = new NasdaqResearchClockRequest(first, at, 1, [], [], policy);
        var result = NasdaqCausalPreparationReplay.Evaluate(at, request, shadow, journal, points, clockOnly: true);
        Assert.Equal("CausalClockAvailable", result.Status);
        Assert.True(first.AddMilliseconds((double)result.EstimatedUncertaintyMs!.Value) < london);
        Assert.True(result.ExpiresUtc > at);
        Assert.Equal(2, result.CalibrationReceipts.Count);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.Equal("CalibrationContinuityGap", NasdaqCausalPreparationReplay.Evaluate(at,
            request with { CausalPolicy = policy with { MaximumValidityMs = 7_200_000 } }, shadow, journal, points, clockOnly: true).Reason);
    }

    [Fact]
    public void CausalClockKnownBeforePreparationRunsFrozenResearchWithoutReadingLaterEvidence()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (seed, _) = Setup(fixture);
        var prep = Start;
        var begin = prep.AddHours(-41);
        var times = new[] { begin, prep.AddHours(-26), prep.AddHours(-12), prep.AddMinutes(-10) };
        var availability = times.Select(time => time.AddSeconds(30)).Concat(
            Enumerable.Range(0, 15).Select(index => prep.AddHours(index - 14)))
            .Concat(Enumerable.Range(0, 10).Select(index => prep.AddHours(-36 + 4 * index)))
            .Append(prep).Distinct().Order().ToArray();
        var journal = availability.Select((time, index) => new NasdaqResearchClockLabel(new(index + 2,
                $"{index + 2:x64}", time), (time - begin.AddMinutes(-1)).Ticks * 100)).ToArray();
        // The first discovery must precede the first calibration bracket.
        var bootstrap = new NasdaqResearchClockLabel(new(2, new string('f', 64), begin.AddSeconds(-30)), 30_000_000_000);
        journal = [bootstrap, .. journal.Select(row =>
            row with { Receipt = row.Receipt with { Sequence = row.Receipt.Sequence + 1, Sha256 = $"{row.Receipt.Sequence + 1:x64}" } })];
        Mt5LocalReceiptLabel Label(DateTimeOffset time) => journal.Single(row => row.Receipt.ObservedAtHostUtcCandidate == time).Receipt;
        NasdaqResearchClockPoint Calibrate(DateTimeOffset time, int i)
        {
            var mono = (time - begin.AddMinutes(-1)).Ticks;
            return new($"point-{i}", "synthetic", "fixture", time.ToUnixTimeMilliseconds() + 7_200_000,
                time, time, mono, mono, TimeSpan.TicksPerSecond, 0) { BindingReceipt = Label(time.AddSeconds(30)) };
        }
        var points = times.Select(Calibrate).ToArray();
        var cutoff = journal[^1].Receipt;
        var boundary = new Mt5ReceiptPrefixBoundary(cutoff.Sequence, cutoff.Sha256);
        var h1 = Enumerable.Range(0, 15).Select(i => Sample("H1", prep.AddHours(i - 15), prep.AddHours(i - 14), 100 + i));
        var h4 = Enumerable.Range(0, 10).Select(i => Sample("H4", prep.AddHours(-40 + i * 4), prep.AddHours(-36 + i * 4), 150));
        var shadow = seed with
        {
            Boundary = boundary,
            DiscoveryPrefix = journal.Select(row => row.Receipt).ToArray(),
            Evidence = seed.Evidence! with { Boundary = boundary, CutLocalReceiptClockLabel = prep, Samples = h1.Concat(h4).ToArray() }
        };
        var policy = new NasdaqCausalClockPolicy((long)TimeSpan.FromHours(16).TotalMilliseconds, 0,
            begin.AddMinutes(-2), new("synthetic", "synthetic"));
        var request = new NasdaqResearchClockRequest(begin, prep.AddMinutes(20), 0, [], [], policy);
        var result = NasdaqCausalPreparationReplay.Evaluate(prep, request, shadow, journal, points);
        Assert.Equal("ResearchPreparationEvaluated", result.Status);
        Assert.Equal(7200, result.EstimatedOffsetSeconds);
        Assert.All(result.H1Sessions, session => Assert.True(session.IsComplete));
        Assert.Equal(114m, result.H1Sessions.Single(session => session.Session == "London").High);
        Assert.Equal(3, result.H4Decisions.Count);
        Assert.All(result.H4Decisions, arm => Assert.Equal("UnconfirmedH4Structure", arm.Status));
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
        Assert.Equal("NotEvaluated", result.SimulatedOutcomes);

        var futurePoint = points[^1] with { Nonce = "later", After = prep.AddMinutes(1), BindingReceipt = cutoff };
        var suffix = new NasdaqResearchClockLabel(cutoff with { Sequence = cutoff.Sequence + 1,
            ObservedAtHostUtcCandidate = prep.AddMinutes(1) }, 0);
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(NasdaqCausalPreparationReplay.Evaluate(
            prep, request, shadow, [.. journal, suffix], [.. points, futurePoint])));
        Assert.Equal("IndependentPointsNotObservableBeforePreparation", NasdaqCausalPreparationReplay.Evaluate(
            prep, request, shadow, journal, [points[0], points[^1] with { BindingReceipt = cutoff }]).Reason);
        Assert.Equal("ClockPolicyNotDeclaredBeforeCalibration", NasdaqCausalPreparationReplay.Evaluate(prep, request with
        {
            CausalPolicy = policy with { DeclaredAtHostUtcCandidate = prep }
        }, shadow, journal, points).Reason);
        var samples = shadow.Evidence!.Samples.Where(sample => sample.LocalReceiptClockLabel < prep).ToArray();
        var missingClosures = shadow with { Evidence = shadow.Evidence with { Samples = samples } };
        Assert.Equal("RequiredWarmupOrBoundaryEvidenceUnavailable", NasdaqCausalPreparationReplay.Evaluate(
            prep, request, missingClosures, journal, points).Reason);
        Assert.Equal("ClockEstimateExpired", NasdaqCausalPreparationReplay.Evaluate(prep, request with
        {
            CausalPolicy = policy with { MaximumValidityMs = 600_000 }
        }, shadow, journal, points).Reason);
        var jump = journal.ToArray();
        jump[^1] = jump[^1] with { MonotonicNs = jump[^1].MonotonicNs + 1_000_000_000 };
        Assert.Equal("ReceiptClockDiscontinuity", NasdaqCausalPreparationReplay.Evaluate(prep, request, shadow, jump, points).Reason);
        Assert.Equal("RequiredWarmupOrBoundaryEvidenceUnavailable", NasdaqCausalPreparationReplay.Evaluate(prep,
            request with { From = prep.AddHours(-1) }, shadow, journal, points).Reason);
        Assert.Equal("RequiredWarmupOrBoundaryEvidenceUnavailable", NasdaqCausalPreparationReplay.Evaluate(prep,
            request with { CausalPolicy = policy with { MaximumDriftPpm = 1 } }, shadow, journal, points).Reason);

        var decision = prep.AddMinutes(36);
        var decisionReceipt = new Mt5LocalReceiptLabel(cutoff.Sequence + 1, new string('a', 64), decision);
        journal = [.. journal, new(decisionReceipt, (decision - begin.AddMinutes(-1)).Ticks * 100)];
        var decisionBoundary = new Mt5ReceiptPrefixBoundary(decisionReceipt.Sequence, decisionReceipt.Sha256);
        var london = result.H1Sessions.Single(session => session.Session == "London").StartUtc;
        var lower = new[] { 1, 5 }.SelectMany(period =>
            Enumerable.Range(0, (int)(decision - london).TotalMinutes / period)
                .Select(index => Sample($"M{period}", london.AddMinutes(index * period), decision, 100))).ToArray();
        var postPreparation = shadow with
        {
            Boundary = decisionBoundary,
            DiscoveryPrefix = journal.Select(row => row.Receipt).ToArray(),
            Evidence = shadow.Evidence with
            {
                Boundary = decisionBoundary, CutLocalReceiptClockLabel = decision,
                Samples = [.. shadow.Evidence.Samples, .. lower]
            }
        };
        var downstream = request with
        {
            Through = decision.AddMinutes(10),
            DecisionConsumer = new(NasdaqProspectiveDecisionConsumer.Version, false)
        };
        var evaluated = NasdaqCausalPreparationReplay.Evaluate(decision, downstream, postPreparation, journal, points);
        Assert.Equal("ResearchDecisionEvaluated", evaluated.Status);
        var diagnostic = Assert.IsType<NasdaqProspectiveDecisionResearch>(evaluated.DecisionConsumer);
        Assert.Equal(decision, diagnostic.AsOfUtc);
        Assert.Equal(7, diagnostic.Arms.Count);
        Assert.Contains(diagnostic.Prefix, row => row.Timeframe == "M1" && row.NominalClose == decision &&
            row.AvailableBy == decision && row.ReceiptSha256 == decisionReceipt.Sha256);
        Assert.Equal("NotEvaluated_NoApprovedProspectiveEntryTiming", diagnostic.SimulatedEntry);
        Assert.Null(diagnostic.NetR);
        Assert.False(diagnostic.CanonicalAdmissionPermitted);
        Assert.False(diagnostic.OperationalSignal);
        Assert.Null(diagnostic.LifecycleResearch);
        var lifecycleRequest = downstream with
        {
            DecisionConsumer = downstream.DecisionConsumer with { LifecycleResearchVersion = NasdaqProspectiveLifecycleResearch.CandidateId }
        };
        var paired = NasdaqCausalPreparationReplay.Evaluate(decision, lifecycleRequest, postPreparation, journal, points);
        var lifecycle = Assert.IsType<NasdaqProspectiveLifecycleReport>(paired.DecisionConsumer?.LifecycleResearch);
        Assert.Equal("ResearchDecisionEvaluated", paired.Status);
        Assert.Equal(decision, lifecycle.AsOfUtc);
        Assert.Equal(policy.Basis.Sha256, lifecycle.ClockBasisSha256);
        Assert.Empty(paired.DecisionConsumer!.Arms);
        Assert.Equal(diagnostic.Prefix.Where(bar => bar.Timeframe != "H4"), lifecycle.Evidence.Select(item => item.Candle));
        Assert.All(lifecycle.Lanes, lane => Assert.Equal(NasdaqConditionalLifecycleState.WaitingForLiquidityTake, lane.NominalProjection!.State));
        Assert.Equal(JsonSerializer.Serialize(paired), JsonSerializer.Serialize(NasdaqCausalPreparationReplay.Evaluate(
            decision, lifecycleRequest, postPreparation, [.. journal, suffix with { Receipt = suffix.Receipt with
                { Sequence = decisionReceipt.Sequence + 1, ObservedAtHostUtcCandidate = decision.AddMinutes(1) } }], points)));
        Assert.Equal("ExplicitCausalPolicyAndDecisionScopeRequired", NasdaqCausalPreparationReplay.Evaluate(decision,
            lifecycleRequest with { CausalPolicy = null }, postPreparation, journal, points).Reason);
        Assert.Equal("InvalidProspectiveLifecycleResearchPolicy", NasdaqCausalPreparationReplay.Evaluate(decision,
            lifecycleRequest with { DecisionConsumer = lifecycleRequest.DecisionConsumer with { RequireContinuationFvg = true } },
            postPreparation, journal, points).Reason);
        Assert.Equal("LowerTimeframeAvailabilityGapOrAmbiguousBoundary", NasdaqCausalPreparationReplay.Evaluate(decision,
            lifecycleRequest, postPreparation with { Evidence = postPreparation.Evidence! with
                { Samples = [.. shadow.Evidence.Samples, .. lower.Skip(1)] } }, journal, points).Reason);
        Assert.Equal("ReceiptCutNotObservableAtDecision", NasdaqCausalPreparationReplay.Evaluate(
            decision.AddSeconds(-1), downstream, postPreparation, journal, points).Reason);
        Assert.Equal("LowerTimeframeAvailabilityGapOrAmbiguousBoundary", NasdaqCausalPreparationReplay.Evaluate(
            decision, downstream, postPreparation with
            {
                Evidence = postPreparation.Evidence with { Samples = postPreparation.Evidence.Samples.Except([lower[1]]).ToArray() }
            }, journal, points).Reason);
        Assert.Equal("DecisionReceiptOrderInvalid", NasdaqCausalPreparationReplay.Evaluate(decision, downstream, postPreparation with
        {
            DiscoveryPrefix = postPreparation.DiscoveryPrefix.Reverse().ToArray()
        }, journal, points).Reason);
        Assert.Equal("DecisionReceiptOrderInvalid", NasdaqCausalPreparationReplay.Evaluate(decision, downstream, postPreparation with
        {
            DiscoveryPrefix = [.. postPreparation.DiscoveryPrefix, decisionReceipt]
        }, journal, points).Reason);
        var afterTradingWindow = prep.AddHours(4);
        var exitScope = downstream with { Through = afterTradingWindow };
        Assert.Equal("OutsideTradingWindow", NasdaqCausalPreparationReplay.Evaluate(afterTradingWindow, exitScope,
            postPreparation, journal, points).Reason);
        Assert.Equal("CausalClockAvailable", NasdaqCausalPreparationReplay.Evaluate(afterTradingWindow, exitScope,
            postPreparation, journal, points, clockOnly: true).Status);
        var future = decision.AddMinutes(1);
        var futureReceipt = new Mt5LocalReceiptLabel(decisionReceipt.Sequence + 1, new string('b', 64), future);
        journal = [.. journal, new(futureReceipt, (future - begin.AddMinutes(-1)).Ticks * 100)];
        Assert.Equal(JsonSerializer.Serialize(evaluated), JsonSerializer.Serialize(NasdaqCausalPreparationReplay.Evaluate(
            decision, downstream, postPreparation with
            {
                Evidence = postPreparation.Evidence with
                {
                    Samples = [.. postPreparation.Evidence.Samples, Sample("M1", decision, future, 999)]
                }
            }, journal, [.. points, futurePoint])));

        Mt5ReceiptCutSample Sample(string frame, DateTimeOffset open, DateTimeOffset received, int high)
        {
            var label = Label(received);
            var reference = new Mt5LifecycleReference($"record-{label.Sequence:D12}.json", label.Sha256, label.Sequence,
                "run-000000000001", label.Sequence, "m1_head_advanced", $"probe-{label.Sequence:D12}.json", label.Sha256);
            return new(frame, new(open.ToUnixTimeSeconds() + 7200, "synthetic"),
                new(reference, 1, new("90", high.ToString(System.Globalization.CultureInfo.InvariantCulture), "80", "95"),
                    Mt5ReceiptStatus.Validated, true, true, true), null, received, false, 0);
        }
    }

    [Fact]
    public void EffectivePreparationAdmitsLateReceiptOnlyForIndependentlyBoundNativeSlots()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (seed, _) = Setup(fixture);
        var nominal = Start;
        var effective = nominal.AddSeconds(5);
        var first = nominal.AddHours(-41);
        var calibration = new[] { first, nominal.AddHours(-26), nominal.AddHours(-12), nominal.AddMinutes(-10) };
        var availability = calibration.Select(at => at.AddSeconds(30))
            .Concat(Enumerable.Range(0, 15).Select(index => nominal.AddHours(index - 14).AddSeconds(2)))
            .Concat(Enumerable.Range(0, 10).Select(index => nominal.AddHours(-36 + 4 * index).AddSeconds(2)))
            .Append(first.AddSeconds(-30)).Distinct().Order().ToArray();
        var journal = availability.Select((at, index) => new NasdaqResearchClockLabel(
            new(index + 2, $"{index + 2:x64}", at), (at - first.AddMinutes(-1)).Ticks * 100)).ToArray();
        Mt5LocalReceiptLabel Label(DateTimeOffset time) => journal.Single(row => row.Receipt.ObservedAtHostUtcCandidate == time).Receipt;
        var points = calibration.Select((time, index) =>
        {
            var mono = (time - first.AddMinutes(-1)).Ticks;
            return new NasdaqResearchClockPoint($"point-{index}", "synthetic", "fixture", Native(time) * 1000,
                time, time, mono, mono, TimeSpan.TicksPerSecond, 0) { BindingReceipt = Label(time.AddSeconds(30)) };
        }).ToArray();
        var last = journal[^1].Receipt;
        var cut = new Mt5ReceiptPrefixBoundary(last.Sequence, last.Sha256);
        var h1 = Enumerable.Range(0, 15).Select(i => Sample("H1", nominal.AddHours(i - 15), 1, 100 + i));
        var h4 = Enumerable.Range(0, 10).Select(i => Sample("H4", nominal.AddHours(-40 + i * 4), 4, 150));
        var shadow = seed with
        {
            Boundary = cut, DiscoveryPrefix = journal.Select(row => row.Receipt).ToArray(),
            Evidence = seed.Evidence! with { Boundary = cut, CutLocalReceiptClockLabel = last.ObservedAtHostUtcCandidate,
                Samples = h1.Concat(h4).ToArray() }
        };
        var source = shadow.Evidence.ExpectedSource;
        var pin = new NasdaqEvidenceFile("synthetic-grid", new string('c', 64));
        var policy = new NasdaqEffectivePreparationPolicy(NasdaqEffectivePreparation.Version, effective, pin);
        var request = new NasdaqResearchClockRequest(first, nominal.AddHours(2), 1, [], [],
            new((long)TimeSpan.FromHours(16).TotalMilliseconds, 0, first.AddMinutes(-2), pin), EffectivePreparation: policy);
        var grid = new NasdaqPreparationNativeGrid(shadow.DeclaredDevelopmentDate, nominal, source.Company, source.Server,
            source.NativeSymbol, true, shadow.Anchor!, cut, nominal.AddSeconds(3), Native(nominal.AddHours(-40)),
            Native(nominal.AddHours(-15)), Native(nominal.AddHours(-6)), Native(nominal), pin);
        var result = Evaluate();
        Assert.Equal("ResearchPreparationEvaluated", result.Status);
        Assert.Equal(1m, result.EstimatedUncertaintyMs);
        Assert.Equal(effective, result.DecisionUtc);
        Assert.Equal(nominal, result.EffectivePreparation!.NominalPreparationUtc);
        Assert.Equal(cut, result.EffectivePreparation.GridBindingReceipt);
        Assert.Equal(114m, result.H1Sessions.Single(session => session.Session == "London").High);
        Assert.All(result.H1Sessions, session => Assert.True(session.IsComplete));
        Assert.Equal(3, result.H4Decisions.Count);
        Assert.All(result.H4Decisions, arm => Assert.Equal(nominal, arm.PreparationUtc));
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(Evaluate()));

        Assert.Equal("InvalidEffectivePreparationCut", NasdaqCausalPreparationReplay.Evaluate(nominal, request,
            shadow, journal, points, nativeGrid: grid).Reason);
        Assert.Equal("ReceiptCutNotObservableAtDecision", NasdaqCausalPreparationReplay.Evaluate(nominal.AddSeconds(1),
            request with { EffectivePreparation = policy with { EffectiveAsOfUtc = nominal.AddSeconds(1) } },
            shadow, journal, points, nativeGrid: grid).Reason);
        Assert.Equal("PreparationNativeGridNotObservable", Evaluate(grid with { AvailableByUtc = effective.AddTicks(1) }).Reason);
        Assert.Equal("PreparationNativeGridNotObservable", NasdaqCausalPreparationReplay.Evaluate(effective, request, shadow, journal, points).Reason);
        Assert.Equal("PreparationNativeGridAmbiguousOrMismatched", Evaluate(grid with { LondonStartNative = grid.LondonStartNative + 1 }).Reason);
        Assert.Equal("PreparationNativeGridAmbiguousOrMismatched", Evaluate(grid with { Server = "different" }).Reason);
        var missing = shadow with { Evidence = shadow.Evidence with
        {
            Samples = shadow.Evidence.Samples.Where(sample => sample.OpenTimeNative.Raw != Native(nominal.AddHours(-1)) &&
                sample.OpenTimeNative.Raw != Native(nominal.AddHours(-4))).ToArray()
        } };
        Assert.Equal("RequiredWarmupOrBoundaryEvidenceUnavailable", Evaluate(input: missing).Reason);
        var jump = journal.ToArray();
        jump[^1] = jump[^1] with { MonotonicNs = jump[^1].MonotonicNs + 1_000_000_000 };
        Assert.Equal("ReceiptClockDiscontinuity", NasdaqCausalPreparationReplay.Evaluate(effective, request, shadow,
            jump, points, nativeGrid: grid).Reason);
        Assert.Equal("RequiredWarmupOrBoundaryEvidenceUnavailable", NasdaqCausalPreparationReplay.Evaluate(effective,
            request with { EffectivePreparation = null }, shadow, journal, points).Reason);

        var suffixAt = nominal.AddHours(1).AddSeconds(2);
        var suffix = new Mt5LocalReceiptLabel(cut.Sequence + 1, new string('b', 64), suffixAt);
        var suffixBoundary = new Mt5ReceiptPrefixBoundary(suffix.Sequence, suffix.Sha256);
        var futureSample = Sample("H1", nominal, 1, 999, suffix);
        var future = shadow with { Evidence = shadow.Evidence with { Samples = [.. shadow.Evidence.Samples, futureSample] } };
        var laterJournal = journal.Append(new NasdaqResearchClockLabel(suffix, (suffixAt - first.AddMinutes(-1)).Ticks * 100)).ToArray();
        Assert.Equal(JsonSerializer.Serialize(result), JsonSerializer.Serialize(NasdaqCausalPreparationReplay.Evaluate(
            effective, request, future, laterJournal, points, nativeGrid: grid)));
        var later = NasdaqCausalPreparationReplay.Evaluate(suffixAt.AddSeconds(2),
            request with { DecisionConsumer = new(NasdaqProspectiveDecisionConsumer.Version, false) }, future with
            {
                Boundary = suffixBoundary, DiscoveryPrefix = [.. shadow.DiscoveryPrefix, suffix],
                Evidence = future.Evidence with { Boundary = suffixBoundary, CutLocalReceiptClockLabel = suffixAt }
            }, laterJournal, points, nativeGrid: grid);
        Assert.Equal(JsonSerializer.Serialize(result.H1Sessions), JsonSerializer.Serialize(later.H1Sessions));

        NasdaqCausalPreparationResult Evaluate(NasdaqPreparationNativeGrid? witness = null, NasdaqProspectiveShadowReport? input = null) =>
            NasdaqCausalPreparationReplay.Evaluate(effective, request, input ?? shadow, journal, points, nativeGrid: witness ?? grid);

        Mt5ReceiptCutSample Sample(string frame, DateTimeOffset open, int hours, int high, Mt5LocalReceiptLabel? observed = null)
        {
            var receipt = observed ?? Label(open.AddHours(hours).AddSeconds(2));
            var reference = new Mt5LifecycleReference($"record-{receipt.Sequence:D12}.json", receipt.Sha256, receipt.Sequence,
                "run-000000000001", receipt.Sequence, "m1_head_advanced", $"probe-{receipt.Sequence:D12}.json", receipt.Sha256);
            return new(frame, new(Native(open), "synthetic"), new(reference, 1,
                new("90", high.ToString(System.Globalization.CultureInfo.InvariantCulture), "80", "95"),
                Mt5ReceiptStatus.Validated, true, true, true), null, receipt.ObservedAtHostUtcCandidate, false, 0);
        }

        static long Native(DateTimeOffset utc) => utc.ToUnixTimeSeconds() + 7200;
    }

    [Fact]
    public void QualifiedSnapshotUsesHistoricalContextAtTheEffectiveCutAndPreservesDownstreamGuards()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (seed, _) = Setup(fixture);
        var nominal = Start;
        var first = nominal.AddHours(-7);
        var second = nominal.AddMinutes(-10);
        var effective = nominal.AddSeconds(5);
        var downstream = nominal.AddMinutes(31).AddSeconds(2);
        var times = new[] { first.AddSeconds(-30), first.AddSeconds(30), second.AddSeconds(30), nominal.AddSeconds(2),
            nominal.AddSeconds(3), downstream.AddMilliseconds(-1) };
        var journal = times.Select((at, i) => new NasdaqResearchClockLabel(new(i + 2, $"{i + 2:x64}", at),
            (at - first.AddMinutes(-1)).Ticks * 100)).ToArray();
        var points = new[] { first, second }.Select((at, i) =>
        {
            var mono = (at - first.AddMinutes(-1)).Ticks;
            return new NasdaqResearchClockPoint($"point-{i}", "synthetic", "fixture", Native(at) * 1000,
                at, at, mono, mono, TimeSpan.TicksPerSecond, 0) { BindingReceipt = journal[i + 1].Receipt };
        }).ToArray();
        var capture = journal[3].Receipt;
        var snapshotPin = new Mt5ReceiptPrefixBoundary(capture.Sequence, capture.Sha256);
        var gridCut = journal[4].Receipt;
        var gridPin = new Mt5ReceiptPrefixBoundary(gridCut.Sequence, gridCut.Sha256);
        var file = new NasdaqEvidenceFile("synthetic-grid", new string('c', 64));
        var policy = new NasdaqEffectivePreparationPolicy(NasdaqEffectivePreparation.Version, effective, file,
            new(NasdaqQualifiedWarmup.Version, snapshotPin));
        var request = new NasdaqResearchClockRequest(first, downstream, 1, [], [],
            new((long)TimeSpan.FromHours(8).TotalMilliseconds, 0, first.AddMinutes(-2), file), EffectivePreparation: policy);
        var evidence = seed.Evidence!;
        var source = evidence.ExpectedSource;
        var grid = new NasdaqPreparationNativeGrid(seed.DeclaredDevelopmentDate, nominal, source.Company, source.Server,
            source.NativeSymbol, true, seed.Anchor!, gridPin, nominal.AddSeconds(4), Native(nominal.AddHours(-40)),
            Native(nominal.AddHours(-15)), Native(nominal.AddHours(-6)), Native(nominal), file, snapshotPin);
        var h1 = Frame("H1", 1, 16);
        var h4 = Frame("H4", 4, 11);
        var metadata = new Mt5CollectorMetadata(capture.Sequence, "run-000000000001", capture.Sequence, "m1_head_advanced",
            0, 60, 1, 17, null, null, null, true, true, true, null, null, "probe.json", new string('d', 64), null);
        var acquisition = new Mt5NativeAcquisition(evidence.DirectoryScope, "record.json", capture.Sha256, metadata,
            1, "passed", true, true, null, null, null, [h1, h4]) { EvidenceKind = Mt5ReceiptEvidenceKind.AcquisitionSnapshot };
        var record = new Mt5ReceiptRecord(acquisition.RecordFile, acquisition.RecordSha256, true, Mt5ReceiptStatus.Validated,
            Mt5ReceiptDisposition.New, acquisition, []);

        var preparation = Evaluate();
        Assert.Equal("ResearchPreparationEvaluated", preparation.Status);
        Assert.Equal(1m, preparation.EstimatedUncertaintyMs);
        Assert.All(preparation.H1Sessions, session => Assert.True(session.IsComplete));
        Assert.Equal(3, preparation.H4Decisions.Count);
        var trace = Assert.IsType<NasdaqQualifiedWarmupTrace>(preparation.QualifiedWarmup);
        Assert.Equal(capture.ObservedAtHostUtcCandidate.AddMilliseconds(1), trace.FirstVerifiedSnapshotAvailabilityUpperUtc);
        Assert.Equal(grid.AvailableByUtc.AddMilliseconds(1), trace.QualificationAvailabilityUpperUtc);
        Assert.Equal(effective, trace.EffectiveAsOfUtc);
        Assert.Equal(25, trace.Bars.Count);
        Assert.Contains(trace.Bars, bar => bar.NominalOpenUtc < first);
        Assert.All(trace.Bars, bar =>
        {
            Assert.True(bar.NominalCloseUtc <= nominal);
            Assert.True(bar.HistoricalSourcePosition > 0);
            Assert.Equal(10UL, bar.CopyStartedElapsedUs);
        });
        Assert.False(preparation.CanonicalAdmissionPermitted);
        Assert.False(preparation.OperationalSignal);

        Assert.Equal("PreparationNativeGridNotObservable", Evaluate(witness: grid with { AvailableByUtc = effective }).Reason);
        Assert.Equal("PreparationNativeGridAmbiguousOrMismatched", Evaluate(witness: grid with { AsiaStartNative = grid.AsiaStartNative + 1 }).Reason);
        Assert.Equal("QualifiedWarmupPolicyOrBindingMismatch", Evaluate(witness: grid with { QualifiedSnapshot = gridPin }).Reason);
        Assert.Equal("QualifiedWarmupSnapshotNotObservable", Evaluate(at: nominal.AddSeconds(1),
            configuration: request with { EffectivePreparation = policy with { EffectiveAsOfUtc = nominal.AddSeconds(1) } },
            witness: grid with { BindingReceipt = new(journal[2].Receipt.Sequence, journal[2].Receipt.Sha256),
                AvailableByUtc = nominal }).Reason);
        Assert.Equal("QualifiedWarmupSnapshotIntegrityOrOrderInvalid", Evaluate(snapshot: record with { Status = Mt5ReceiptStatus.Conflict }).Reason);
        Assert.Equal("QualifiedWarmupFrameUnusable", Evaluate(snapshot: Replace(h1 with { SynchronizedBefore = new(0, 0) })).Reason);
        Assert.Equal("QualifiedWarmupPriceEvidenceConflict", Evaluate(samples: [Sample("H1", nominal.AddHours(-1), capture, "150")]).Reason);
        var withoutLastH1 = Replace(h1 with { Bars = h1.Bars.Where(bar => bar.SeriesPosition != 2).ToArray() });
        Assert.Contains(Evaluate(snapshot: withoutLastH1).Arms, arm => arm.Arm == "CompleteH1Inventory" && arm.Decision == "Abstained");
        var formingRequired = Replace(h1 with { Bars = h1.Bars.Where(bar => bar.SeriesPosition != 0)
            .Select(bar => bar.SeriesPosition == 2 ? bar with { SeriesPosition = 0 } : bar).ToArray() });
        Assert.Contains(Evaluate(snapshot: formingRequired).Arms, arm => arm.Arm == "CompleteH1Inventory" && arm.Decision == "Abstained");
        Assert.Equal("RequiredWarmupOrBoundaryEvidenceUnavailable", Evaluate(configuration: request with
            { EffectivePreparation = policy with { QualifiedWarmup = null } }).Reason);
        Assert.Equal(JsonSerializer.Serialize(preparation), JsonSerializer.Serialize(Evaluate(samples:
            [Sample("H1", nominal.AddHours(-1), journal[^1].Receipt, "150")])));

        var lower = new[] { 1, 5 }.SelectMany(period => Enumerable.Range(0, (int)(downstream - nominal.AddHours(-6)).TotalMinutes / period)
            .Select(i => Sample($"M{period}", nominal.AddHours(-6).AddMinutes(period * i), journal[^1].Receipt))).ToArray();
        var live = request with { DecisionConsumer = new(NasdaqProspectiveDecisionConsumer.Version, false) };
        var guarded = Evaluate(at: downstream, configuration: live, samples: lower);
        Assert.Equal("LowerTimeframeAvailabilityGapOrAmbiguousBoundary", guarded.Reason);
        Assert.Equal(JsonSerializer.Serialize(trace), JsonSerializer.Serialize(guarded.QualifiedWarmup));
        Assert.Contains(guarded.Arms, arm => arm.Arm == "CompleteH1Inventory" && arm.Decision == "Evaluated");
        var exact = Evaluate(at: downstream, configuration: live with { HostDeviationBudgetMs = 0 }, samples: lower);
        Assert.Equal("ResearchDecisionEvaluated", exact.Status);

        var london = nominal.AddHours(-6);
        var entryStart = nominal.AddMinutes(30);
        var entryEnd = nominal.AddHours(3.5);
        var lowerWitness = new NasdaqLowerTimeframeNativeGrid(gridPin, nominal.AddSeconds(7), Native(london), Native(london),
            Native(nominal), Native(entryStart), Native(entryEnd), new("synthetic-lower-grid", new string('e', 64)));
        var reviewed = grid with { LowerTimeframe = lowerWitness };
        var configured = live with { DecisionConsumer = live.DecisionConsumer with { LowerTimeframeBoundaryVersion = NasdaqLowerTimeframeBoundary.Version } };
        var positive = Evaluate(at: downstream, configuration: configured, witness: reviewed, samples: lower);
        Assert.Equal("ResearchDecisionEvaluated", positive.Status);
        Assert.Equal(1m, positive.EstimatedUncertaintyMs);
        Assert.Equal(downstream, positive.DecisionConsumer!.AsOfUtc);
        Assert.Equal(lowerWitness.AvailableByUtc.AddMilliseconds(1), positive.LowerTimeframeBoundary!.QualificationAvailabilityUpperUtc);
        Assert.Equal(JsonSerializer.Serialize(exact.DecisionConsumer!.Arms), JsonSerializer.Serialize(positive.DecisionConsumer.Arms));
        foreach (var frame in new[] { "M1", "M5" })
        {
            var prefix = positive.DecisionConsumer.Prefix.Where(bar => bar.Timeframe == frame).ToArray();
            Assert.Contains(prefix, bar => bar.NativeOpen.Raw == Native(london));
            foreach (var boundary in new[] { nominal, entryStart })
                Assert.Contains(prefix, bar => bar.NominalClose == boundary);
        }
        Assert.False(positive.OperationalSignal);
        Assert.False(positive.CanonicalAdmissionPermitted);
        Assert.Equal("LowerTimeframeGridNotObservable", Downstream(witness: grid).Reason);
        Assert.Equal("LowerTimeframeGridNotObservable", Downstream(witness: reviewed with
            { LowerTimeframe = lowerWitness with { AvailableByUtc = downstream } }).Reason);
        Assert.Equal("LowerTimeframeGridNotObservable", Downstream(witness: reviewed with { LowerTimeframe = lowerWitness with
            { BindingReceipt = new(gridPin.Sequence, new string('f', 64)) } }).Reason);
        Assert.Equal("LowerTimeframeGridAmbiguousOrMismatched", Downstream(witness: reviewed with
            { LowerTimeframe = lowerWitness with { M5LondonOpenNative = lowerWitness.M5LondonOpenNative + 1 } }).Reason);
        Assert.Equal("LowerTimeframeEventOrderAmbiguous", Downstream(configuration: configured with
            { CausalPolicy = configured.CausalPolicy! with { MaximumDriftPpm = 1200 } }).Reason);
        Assert.Equal("LowerTimeframeNativeSlotConflict", Downstream(samples:
            [.. lower, Sample("M1", london.AddSeconds(1), journal[^1].Receipt)]).Reason);
        Assert.Equal("LowerTimeframeAvailabilityGapOrAmbiguousBoundary", Downstream(samples: lower[1..]).Reason);
        var forming = lower[0] with { FirstUsableHistorical = lower[0].FirstUsableHistorical with { SourcePosition = 0 } };
        Assert.Equal("LowerTimeframeAvailabilityGapOrAmbiguousBoundary", Downstream(samples: [forming, .. lower[1..]]).Reason);
        Assert.Equal("LowerTimeframeAvailabilityGapOrAmbiguousBoundary", Downstream(configuration: configured with
            { From = london.AddSeconds(1) }).Reason);
        Assert.Equal("LowerTimeframeAvailabilityGapOrAmbiguousBoundary", Downstream(configuration: configured with
            { Boundaries = [entryStart] }).Reason);
        var ambiguousFrontier = nominal.AddMinutes(32).AddTicks(-5_000);
        Assert.Equal("LowerTimeframeAvailabilityGapOrAmbiguousBoundary", Downstream(at: ambiguousFrontier,
            configuration: configured with { Through = ambiguousFrontier }).Reason);
        Assert.Equal("OutsideTradingWindow", Downstream(at: entryEnd).Reason);
        var futureReceipt = new Mt5LocalReceiptLabel(journal[^1].Receipt.Sequence + 1, new string('9', 64), downstream.AddMinutes(2));
        Assert.Equal(JsonSerializer.Serialize(positive), JsonSerializer.Serialize(Downstream(samples:
            [.. lower, Sample("M1", nominal.AddMinutes(31), futureReceipt, "150")])));

        var asia = nominal.AddHours(-15);
        var scheduleFile = new NasdaqEvidenceFile("synthetic-session-manifest", new string('a', 64));
        var closurePolicy = policy with { ClosureAwareCoverage = new(NasdaqClosureAwareInventory.PolicyId, scheduleFile) };
        var closureRequest = configured with { EffectivePreparation = closurePolicy };
        var scope = Market(asia, nominal);
        var reopen = Market(asia.AddHours(1).AddMinutes(1), nominal);
        var manifest = new NasdaqClosureAwareManifest(NasdaqClosureAwareInventory.PolicyId, seed.DeclaredDevelopmentDate,
            source.Company, source.Server, source.NativeSymbol, true, "America/Bogota", scope, file.Sha256,
            gridPin, nominal.AddSeconds(4), file, file, [reopen], [reopen], []);
        var noFirstHour = Replace(h1 with { Bars = h1.Bars.Where(bar => bar.SeriesPosition != 16).ToArray() });
        var closure = Closure();
        Assert.Equal("ResearchDecisionEvaluated", closure.Status);
        Assert.Equal(new[] { 8, 6 }, closure.H1Sessions.Select(session => session.SourceCandles.Count));
        Assert.Contains(closure.DecisionConsumer!.Arms, arm => arm.Arm == NasdaqClosureAwareInventory.ProfileId);
        Assert.Equal("ClosureAwareProfileRequiresOptionalFvg", Evaluate(at: downstream, configuration: closureRequest with
        {
            DecisionConsumer = closureRequest.DecisionConsumer! with { RequireContinuationFvg = true }
        }, witness: reviewed, snapshot: noFirstHour, samples: lower, closureManifest: manifest).Reason);
        Assert.Equal("OmittedClosure", closure.ClosureAwareInventory!.Slots[0].Status);
        Assert.Equal("ConfirmedClosed", closure.ClosureAwareInventory.Slots[0].Coverage);
        Assert.Null(closure.ConditionalProviderClosure);
        Assert.Equal("PartiallyQuoted", closure.ClosureAwareInventory.Slots[1].Coverage);
        Assert.Equal("ClosureAwareH1InventoryUnavailable", Closure(snapshot: record).Reason);
        Assert.Equal("AsiaLondonWarmupOrBoundaryUnavailable", Evaluate(at: downstream, configuration: configured,
            witness: reviewed, snapshot: noFirstHour, samples: lower).Reason);
        var missingReopen = Replace(h1 with { Bars = h1.Bars.Where(bar => bar.SeriesPosition is not (15 or 16)).ToArray() });
        Assert.Contains(Closure(snapshot: missingReopen).ClosureAwareInventory!.Slots, slot => slot.Status == "MissingQuotedCandle");
        var noAsia = Market(london, nominal);
        var londonOnly = Replace(h1 with { Bars = h1.Bars.Where(bar => bar.SeriesPosition <= 7).ToArray() });
        Assert.Equal("NoQuotedCandles", Closure(manifest with { Quote = [noAsia], Trade = [noAsia] }, londonOnly).H1Sessions[0].CoverageStatus);
        Assert.Equal("ClosureScheduleNotObservable", Closure(manifest with { AvailableByUtc = effective }).Reason);
        Assert.Equal("ClosureScheduleIdentityOrGridMismatch", Closure(manifest with { NativeGridSha256 = scheduleFile.Sha256 }).Reason);
        Assert.Equal("ClosureTradeOutsideQuotedSchedule", Closure(manifest with { Trade = [scope] }).Reason);
        Assert.Equal("ClosureScheduleAmbiguousOrConflicting", Closure(manifest with { Zone = "America/Chicago" }).Reason);
        var dstStart = new DateTimeOffset(2026, 11, 1, 1, 0, 0, TimeSpan.FromHours(-4));
        var dstEnd = dstStart.AddMinutes(30);
        var dstScope = new NasdaqScheduleWindow(dstStart, dstEnd);
        var dstDate = new DateOnly(2026, 11, 1);
        var qualifiedShadow = seed with { DeclaredDevelopmentDate = dstDate, Boundary = gridPin,
            DiscoveryPrefix = journal.Take(5).Select(label => label.Receipt).ToArray() };
        Assert.Equal("ClosureScheduleAmbiguousOrConflicting", NasdaqClosureAwareCoverage.Resolve(closurePolicy, manifest with
        {
            DevelopmentDate = dstDate, Zone = "America/New_York", Scope = dstScope, Quote = [dstScope], Trade = [dstScope]
        }, qualifiedShadow, dstStart.ToUniversalTime(), dstEnd.ToUniversalTime(), 1).Blocker);
        var holidayScope = Market(asia, asia.AddHours(2));
        var holidayQuote = Market(asia.AddHours(1).AddMinutes(1), asia.AddHours(2));
        var holiday = new NasdaqDatedScheduleException(DateOnly.FromDateTime(holidayScope.Start.DateTime), holidayScope,
            [holidayQuote], [holidayQuote], file);
        Assert.Equal(JsonSerializer.Serialize(closure.H1Sessions), JsonSerializer.Serialize(Closure(manifest with
            { Quote = [scope], Trade = [scope], Exceptions = [holiday] }).H1Sessions));
        var earlyM1 = Sample("M1", london, capture);
        var laterM1 = Sample("M1", london.AddMinutes(2), capture);
        Assert.Equal("ClosureAwareH1InventoryUnavailable", Closure(samples: [earlyM1, laterM1, .. lower]).Reason);
        Assert.Equal(JsonSerializer.Serialize(closure), JsonSerializer.Serialize(Closure(samples:
            [.. lower, Sample("M1", asia, journal[^1].Receipt)])));

        var hypothesis = new NasdaqConditionalClosurePolicy(NasdaqConditionalProviderClosure.CandidateId,
            seed.DeclaredDevelopmentDate, 7200, Native(asia), Native(asia.AddHours(1)), file);
        var conditionalRequest = configured with
        {
            DecisionConsumer = configured.DecisionConsumer! with
            {
                LifecycleResearchVersion = NasdaqProspectiveLifecycleResearch.CandidateId,
                ConditionalProviderClosure = hypothesis
            }
        };
        var conditional = Conditional();
        Assert.Equal("ResearchDecisionEvaluated", conditional.Status);
        var conditionalTrace = Assert.IsType<NasdaqConditionalClosureTrace>(conditional.ConditionalProviderClosure);
        Assert.False(conditionalTrace.VerifiedQuoteClosure);
        Assert.False(conditionalTrace.QualifiedAdmissionPermitted);
        Assert.Null(conditional.ClosureSchedule);
        Assert.Null(conditional.ClosureAwareInventory);
        Assert.Equal(new[] { 8, 6 }, conditional.H1Sessions.Select(session => session.SourceCandles.Count));
        Assert.Single(conditionalTrace.Slots!, slot => slot is { Coverage: "HypothesizedClosed", Candle: null });
        Assert.Equal(NasdaqConditionalProviderClosure.CandidateId, conditional.DecisionConsumer!.LifecycleResearch!.CompositionId);
        Assert.Empty(conditional.DecisionConsumer.Arms);
        Assert.Equal(JsonSerializer.Serialize(conditional), JsonSerializer.Serialize(Conditional()));
        Assert.Equal("InvalidConditionalProviderClosurePolicy", Conditional(config: closureRequest with
            { DecisionConsumer = conditionalRequest.DecisionConsumer }).Reason);
        Assert.Equal("InvalidConditionalProviderClosurePolicy", Conditional(config: conditionalRequest with
        {
            DecisionConsumer = conditionalRequest.DecisionConsumer with { ConditionalProviderClosure = hypothesis with { NativeMinusUtcSeconds = 10800 } }
        }).Reason);
        Assert.Equal("ConditionalClosureRequiredH1InventoryUnavailable", Conditional(snapshot: missingReopen).Reason);
        Assert.Equal("ConditionalClosureRequiredH1InventoryUnavailable", Conditional(samples: [earlyM1, laterM1, .. lower]).Reason);
        Assert.Equal("LowerTimeframeAvailabilityGapOrAmbiguousBoundary", Conditional(samples: lower[1..]).Reason);
        Assert.Equal("CollectorClockOrRunDiscontinuity", Conditional(notices:
            [new(capture.Sequence, "acquisition_interrupted_or_connection_unconfirmed")]).Reason);
        Assert.Equal("HypothesizedClosureContradictedByCandle", Conditional(samples:
            [.. lower, Sample("M1", asia, journal[^1].Receipt)]).Reason);
        Assert.Equal("HypothesizedClosureContradictedByCandle", Conditional(snapshot: record).Reason);
        Assert.Equal(JsonSerializer.Serialize(conditional), JsonSerializer.Serialize(Conditional(samples:
            [.. lower, Sample("M1", asia, futureReceipt)])));
        var tick = NasdaqProspectiveEntryTests.Quote(downstream, null).Evidence.CaptureDiagnostic.Capture! with
        {
            NativeQuoteTimeMs = Native(asia) * 1000,
            ReceiptHostUtcCandidate = downstream.AddSeconds(-1)
        };
        Assert.Equal("HypothesizedClosureContradictedByQuote", Conditional(quotes: [tick]).Reason);
        Assert.Equal(JsonSerializer.Serialize(conditional), JsonSerializer.Serialize(Conditional(quotes:
            [tick with { ReceiptHostUtcCandidate = downstream.AddSeconds(1) }])));

        var morningFirst = nominal.AddMinutes(-15);
        var morningSecond = nominal.AddMinutes(-10);
        var morningJournal = journal.Select((row, index) =>
        {
            var at = index switch { 0 => morningFirst.AddSeconds(-30), 1 => morningFirst.AddSeconds(30),
                2 => morningSecond.AddSeconds(30), _ => row.Receipt.ObservedAtHostUtcCandidate };
            return new NasdaqResearchClockLabel(row.Receipt with { ObservedAtHostUtcCandidate = at }, (at - morningFirst.AddMinutes(-1)).Ticks * 100);
        }).ToArray();
        var morningPoints = new[] { morningFirst, morningSecond }.Select((at, index) =>
        {
            var mono = (at - morningFirst.AddMinutes(-1)).Ticks;
            return new NasdaqResearchClockPoint($"point-{index}", "synthetic", "fixture", Native(at) * 1000,
                at, at, mono, mono, TimeSpan.TicksPerSecond, 0) { BindingReceipt = morningJournal[index + 1].Receipt };
        }).ToArray();
        var seam = lower.Where(sample => sample.OpenTimeNative.Raw >= Native(nominal.AddMinutes(-5)))
            .Select(sample => sample.OpenTimeNative.Raw < Native(nominal)
                ? Sample(sample.Timeframe, DateTimeOffset.FromUnixTimeSeconds(sample.OpenTimeNative.Raw - 7200), capture) : sample).ToArray();
        var historicalRows = new[] { 1, 5 }.SelectMany(period => Enumerable.Range(0, 360 / period).Select(i =>
        {
            var at = london.AddMinutes(i * period);
            return new NasdaqLowerWarmupRow($"M{period}", new(Native(at), "synthetic"), 90,
                at == london.AddMinutes(10) ? 125 : 100, 80, 95);
        })).ToArray();
        var lowerManifest = new NasdaqLowerWarmupManifest(NasdaqLowerWarmup.Version, seed.DeclaredDevelopmentDate,
            source.Company, source.Server, source.NativeSymbol, true, file.Sha256, file, scheduleFile,
            Native(london), Native(london), Native(nominal), true, true, nominal.AddMilliseconds(100), nominal.AddSeconds(1),
            snapshotPin, gridPin, nominal.AddSeconds(4), file, scheduleFile);
        var historicalGrid = new NasdaqLowerWarmupHistoricalGrid(seed.DeclaredDevelopmentDate, source.Company, source.Server,
            source.NativeSymbol, true, london, nominal, Native(london), Native(nominal), "DatedProviderMapping", file);
        var morningConfig = closureRequest with { From = morningFirst,
            CausalPolicy = closureRequest.CausalPolicy! with { DeclaredAtHostUtcCandidate = morningFirst.AddMinutes(-2) },
            EffectivePreparation = closurePolicy with { LowerTimeframeWarmup = new(NasdaqLowerWarmup.Version, scheduleFile) } };
        var modern = Morning();
        Assert.Equal("ResearchDecisionEvaluated", modern.Status);
        Assert.Equal(1m, modern.EstimatedUncertaintyMs);
        Assert.Equal(downstream, modern.DecisionUtc);
        Assert.All(modern.CalibrationReceipts, label => Assert.True(label.ObservedAtHostUtcCandidate >= morningFirst));
        Assert.Single(modern.LowerTimeframeWarmup!.OverlapReceipts);
        var modernPrefix = modern.DecisionConsumer!.Prefix;
        Assert.Equal(432, modernPrefix.Count(bar => bar.HistoricalWarmup));
        Assert.Equal(modernPrefix.Count, modernPrefix.Select(bar => (bar.Timeframe, bar.NominalClose)).Distinct().Count());
        Assert.All(modernPrefix.Where(bar => bar.HistoricalWarmup), bar =>
        {
            Assert.True(bar.NominalClose <= nominal);
            Assert.Equal(nominal.AddSeconds(4).AddMilliseconds(1), bar.AvailableBy);
        });
        Assert.NotEmpty(modern.DecisionConsumer.HistoricalConsumedLiquidity!);
        Assert.All(modern.DecisionConsumer.Arms, arm => Assert.Empty(arm.Events));
        Assert.False(modern.CanonicalReady);
        Assert.False(modern.CanonicalAdmissionPermitted);
        Assert.False(modern.OperationalSignal);
        Assert.Equal("ResearchPreparationEvaluated", Morning(at: effective).Status);
        Assert.Equal("LowerWarmupQualificationNotObservable", Morning(lowerManifest with { QualificationAvailableByUtc = effective }).Reason);
        Assert.Equal("LowerWarmupHistoricalGridAmbiguousOrMismatched", Morning(lowerManifest with
            { M5LondonOpenNative = Native(london) + 1 }).Reason);
        Assert.Equal("LowerWarmupHistoricalGridAmbiguousOrMismatched", Morning(gridEvidence: historicalGrid with
            { LondonUtc = morningFirst, EvidenceKind = "MorningCalibration" }).Reason);
        Assert.Equal("LowerWarmupAcquisitionOrClosureUnproven", Morning(lowerManifest with { CaptureStartedUtc = nominal }).Reason);
        Assert.Equal("LowerWarmupCoverageIncomplete", Morning(rows: historicalRows[..^1]).Reason);
        Assert.Equal("LowerWarmupCoverageIncompleteOrOffGrid", Morning(rows: [.. historicalRows[..^1],
            historicalRows[^1] with { Open = new(Native(nominal), "forming") }]).Reason);
        Assert.Equal("LowerWarmupOverlapUnavailable", Morning(samples: seam.Skip(1).ToArray()).Reason);
        Assert.Equal("LowerWarmupOverlapConflict", Morning(samples: [seam[0] with { FirstUsableHistorical = seam[0].FirstUsableHistorical with
            { Values = new("90", "110", "80", "95") } }, .. seam[1..]]).Reason);
        Assert.Equal(JsonSerializer.Serialize(modern), JsonSerializer.Serialize(Morning(samples:
            [.. seam, Sample("M1", nominal.AddMinutes(31), futureReceipt)])));

        NasdaqCausalPreparationResult Morning(NasdaqLowerWarmupManifest? input = null, NasdaqLowerWarmupRow[]? rows = null,
            Mt5ReceiptCutSample[]? samples = null, DateTimeOffset? at = null, NasdaqLowerWarmupHistoricalGrid? gridEvidence = null) =>
            Evaluate(at: at ?? downstream, configuration: at is null ? morningConfig : morningConfig with { DecisionConsumer = null },
                witness: reviewed with { LowerTimeframe = lowerWitness with { AvailableByUtc = nominal.AddSeconds(4) } },
                snapshot: noFirstHour, samples: samples ?? seam, closureManifest: manifest,
                lowerInput: new(input ?? lowerManifest, rows ?? historicalRows, gridEvidence ?? historicalGrid),
                clockJournal: morningJournal, clockPoints: morningPoints);

        NasdaqCausalPreparationResult Closure(NasdaqClosureAwareManifest? input = null,
            Mt5ReceiptRecord? snapshot = null, Mt5ReceiptCutSample[]? samples = null) =>
            Evaluate(at: downstream, configuration: closureRequest, witness: reviewed, snapshot: snapshot ?? noFirstHour,
                samples: samples ?? lower, closureManifest: input ?? manifest);
        NasdaqCausalPreparationResult Conditional(NasdaqResearchClockRequest? config = null, Mt5ReceiptRecord? snapshot = null,
            Mt5ReceiptCutSample[]? samples = null, Mt5ExecutionCapture[]? quotes = null, Mt5ReceiptCutNotice[]? notices = null) =>
            Evaluate(at: downstream, configuration: config ?? conditionalRequest, witness: reviewed, snapshot: snapshot ?? noFirstHour,
                samples: samples ?? lower, quotes: quotes ?? [], notices: notices);
        static NasdaqScheduleWindow Market(DateTimeOffset start, DateTimeOffset end) =>
            new(start.ToOffset(TimeSpan.FromHours(-5)), end.ToOffset(TimeSpan.FromHours(-5)));

        NasdaqCausalPreparationResult Downstream(NasdaqResearchClockRequest? configuration = null,
            NasdaqPreparationNativeGrid? witness = null, Mt5ReceiptCutSample[]? samples = null, DateTimeOffset? at = null) =>
            Evaluate(at ?? downstream, configuration ?? configured, witness ?? reviewed, samples: samples ?? lower);

        NasdaqCausalPreparationResult Evaluate(DateTimeOffset? at = null, NasdaqResearchClockRequest? configuration = null,
            NasdaqPreparationNativeGrid? witness = null, Mt5ReceiptRecord? snapshot = null, Mt5ReceiptCutSample[]? samples = null,
            NasdaqClosureAwareManifest? closureManifest = null, NasdaqLowerWarmupInput? lowerInput = null,
            NasdaqResearchClockLabel[]? clockJournal = null, NasdaqResearchClockPoint[]? clockPoints = null,
            Mt5ExecutionCapture[]? quotes = null, Mt5ReceiptCutNotice[]? notices = null)
        {
            var decision = at ?? effective;
            var observed = (clockJournal ?? journal).Where(label => label.Receipt.ObservedAtHostUtcCandidate <= decision).ToArray();
            var last = observed[^1].Receipt;
            var cut = new Mt5ReceiptPrefixBoundary(last.Sequence, last.Sha256);
            return NasdaqCausalPreparationReplay.Evaluate(decision, configuration ?? request, seed with
            {
                Boundary = cut, DiscoveryPrefix = observed.Select(label => label.Receipt).ToArray(),
                Evidence = evidence with { Boundary = cut, CutLocalReceiptClockLabel = last.ObservedAtHostUtcCandidate,
                    Samples = samples ?? [], Notices = notices ?? evidence.Notices }
            }, clockJournal ?? journal, clockPoints ?? points, nativeGrid: witness ?? grid, warmupSnapshot: snapshot ?? record,
                closureManifest: closureManifest, lowerWarmupInput: lowerInput, closureQuotes: quotes);
        }
        Mt5ReceiptRecord Replace(Mt5NativeFrame frame) => record with { Observation = acquisition with { Timeframes = [frame, h4] } };
        Mt5NativeFrame Frame(string name, int hours, int historical) => new(name, hours * 3600, historical + 1,
            "sample_returned", historical + 1, 0, true, new(1, 0), new(1, 0), null, null, null, null, null, 10, 20,
            Enumerable.Range(0, historical + 1).Select(position => new Mt5NativeBar(position,
                new(Native(nominal.AddHours(hours * (1 - position))), "synthetic"), position == 0 ? "current" : "historical",
                "90", "100", "80", "95", true, null)).ToArray());
        Mt5ReceiptCutSample Sample(string frame, DateTimeOffset open, Mt5LocalReceiptLabel label, string high = "100") =>
            new(frame, new(Native(open), "synthetic"), new(new("record.json", label.Sha256, label.Sequence, metadata.RunId,
                label.Sequence, metadata.Event, "probe.json", metadata.ProbeSha256), 1, new("90", high, "80", "95"),
                Mt5ReceiptStatus.Validated, true, true, true), null, label.ObservedAtHostUtcCandidate, false, 0);
        static long Native(DateTimeOffset at) => at.ToUnixTimeSeconds() + 7200;
    }

    [Fact]
    public void LowerWarmupLoaderBindsNativeExportsToAcquisitionAndGridBytes()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
        NasdaqEvidenceFile Seal(string name, string content)
        {
            var path = Path.Combine(fixture.DirectoryPath, name);
            File.WriteAllText(path, content);
            return new(path, Mt5ReceiptSyntheticFixture.Hash(path));
        }

        const string tsv = "<DATE>\t<TIME>\t<OPEN>\t<HIGH>\t<LOW>\t<CLOSE>\t<TICKVOL>\n2026.12.01\t09:00:00\t90\t100\t80\t95\t12\n";
        var m1 = Seal("m1.tsv", tsv);
        var m5 = Seal("m5.tsv", tsv);
        var basis = Seal("provider-grid.txt", "synthetic independent grid evidence");
        var grid = Seal("grid.json", JsonSerializer.Serialize(new NasdaqLowerWarmupHistoricalGrid(DateOnly.FromDateTime(Start.DateTime),
            "synthetic", "synthetic", "US100", true, Start.AddHours(-6), Start, 1, 2, "DatedProviderMapping", basis), options));
        var receipt = new Mt5ReceiptPrefixBoundary(2, new string('d', 64));
        var acquisition = new NasdaqLowerWarmupAcquisition("synthetic", "synthetic", "US100", true, Start, Start.AddSeconds(1),
            receipt, m1.Sha256, m5.Sha256, true, true);
        var acquisitionPin = Seal("acquisition.json", JsonSerializer.Serialize(acquisition, options));
        var manifest = new NasdaqLowerWarmupManifest(NasdaqLowerWarmup.Version, DateOnly.FromDateTime(Start.DateTime),
            "synthetic", "synthetic", "US100", true, grid.Sha256, grid, acquisitionPin, 1, 1, 2, true, true,
            Start, Start.AddSeconds(1), receipt, receipt, Start.AddSeconds(3), m1, m5);
        NasdaqLowerWarmupInput? Load(NasdaqLowerWarmupManifest input) => Mt5CausalAvailabilityCommand.ReadLowerWarmup(
            Seal("lower.json", JsonSerializer.Serialize(input, options)));
        var parsed = Assert.IsType<NasdaqLowerWarmupInput>(Load(manifest));
        Assert.Equal(new[] { "M1", "M5" }, parsed.Rows.Select(row => row.Frame));
        Assert.Equal(new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero).ToUnixTimeSeconds(), parsed.Rows[0].Open.Raw);
        Assert.Null(Load(manifest with { CaptureFinishedUtc = Start.AddSeconds(2) }));
        File.AppendAllText(m1.Path, "tampered");
        Assert.Null(Load(manifest));
    }

    [Fact]
    public void ClosureManifestAndAllScheduleBasesMustMatchTheirPins()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        NasdaqEvidenceFile Write(string name, string content)
        {
            var path = Path.Combine(fixture.DirectoryPath, name);
            File.WriteAllText(path, content);
            return new(path, Mt5ReceiptSyntheticFixture.Hash(path));
        }

        var quote = Write("quote.txt", "synthetic quote schedule");
        var trade = Write("trade.txt", "synthetic trade schedule");
        var holiday = Write("holiday.txt", "synthetic dated exception");
        var scope = new NasdaqScheduleWindow(Start.AddHours(-15), Start);
        var manifest = new NasdaqClosureAwareManifest(NasdaqClosureAwareInventory.PolicyId, DateOnly.FromDateTime(Start.UtcDateTime),
            "synthetic", "synthetic", "US100", true, "UTC", scope, quote.Sha256,
            new(2, trade.Sha256), Start, quote, trade, [scope], [scope],
            [new(DateOnly.FromDateTime(scope.Start.UtcDateTime), scope, [], [], holiday)]);
        var pin = Write("manifest.json", JsonSerializer.Serialize(manifest, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower }));
        Assert.NotNull(Mt5CausalAvailabilityCommand.ReadClosureManifest(pin));
        File.AppendAllText(holiday.Path, "changed basis");
        Assert.Null(Mt5CausalAvailabilityCommand.ReadClosureManifest(pin));
        File.WriteAllText(holiday.Path, "synthetic dated exception");
        File.AppendAllText(pin.Path, " ");
        Assert.Null(Mt5CausalAvailabilityCommand.ReadClosureManifest(pin));
    }

    [Fact]
    public void BracketedSnapshotUsesOnlyFirstUsableReceiptsAndExcludesBoundaryUncertainty()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (shadow, journal) = Setup(fixture);
        var request = new NasdaqResearchClockRequest(Start, Start.AddMinutes(3.75), 250, [], []);
        var points = new[] { Point("left", Start.AddSeconds(-15)), Point("right", Start.AddMinutes(4.75)) };
        var result = NasdaqProspectiveClockResearch.Assess(request, shadow, journal, points);
        Assert.Equal("ResearchOnlySnapshotAtReceiptCut", result.Status);
        Assert.Equal(7200, result.OffsetSeconds);
        var included = Assert.Single(result.SynchronizedSnapshot);
        Assert.Equal(Start.AddMinutes(2), included.ModeledOpen);
        Assert.Equal(3, included.Evidence.FirstUsableHistorical.Receipt.Sequence);
        Assert.Equal("M1", included.Evidence.Timeframe);
        Assert.False(result.CanonicalAdmissionPermitted);
        Assert.False(result.OperationalSignal);
        Assert.Equal("NoBoundarySafeObservedSamples", NasdaqProspectiveClockResearch.Assess(
            request with { Boundaries = [Start.AddMinutes(2)] }, shadow, journal, points).Reason);
    }

    [Fact]
    public void ProspectiveReplayRejectsLaterCutAndCannotBackdateTheRightPoint()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (shadow, journal) = Setup(fixture);
        var request = new NasdaqResearchClockRequest(Start, Start.AddMinutes(3.75), 250, [], []);
        var left = Point("left", Start.AddSeconds(-15)) with { BindingReceipt = journal[0].Receipt };
        var right = Point("right", Start.AddMinutes(4.75)) with { BindingReceipt = journal[^1].Receipt };
        var clock = NasdaqProspectiveClockResearch.Assess(request, shadow, journal, [left, right]);
        Assert.Equal("ResearchOnlySnapshotAtReceiptCut", clock.Status);

        var historical = NasdaqProspectiveReplayAvailability.Assess(request.Through, request, shadow, clock);
        Assert.All(historical.Arms, arm => Assert.Equal("ReceiptCutNotObservableAtDecision", Assert.Single(arm.Blockers)));
        Assert.All(historical.KnownHistoricalSamples.Values, count => Assert.Equal(0, count));
        Assert.Empty(historical.ClockBindingReceipts);

        var later = NasdaqProspectiveReplayAvailability.Assess(Start.AddMinutes(5).AddSeconds(1), request, shadow, clock);
        Assert.Equal("Abstained", later.Status);
        Assert.Equal(journal[^1].Receipt.ObservedAtHostUtcCandidate.AddMilliseconds(250), later.MappingAvailableFromHostUtcCandidate);
        Assert.All(later.Arms, arm =>
        {
            Assert.Contains("DecisionOutsideSupportedClockInterval", arm.Blockers);
            Assert.Contains("AsiaLondonWarmupOutsideClockCoverage", arm.Blockers);
        });
        Assert.DoesNotContain("H4WarmupOutsideClockCoverage", later.Arms[0].Blockers);
        Assert.All(later.Arms.Skip(1), arm => Assert.Contains("H4WarmupOutsideClockCoverage", arm.Blockers));
        Assert.False(later.CanonicalAdmissionPermitted);
        Assert.False(later.OperationalSignal);
    }

    [Fact]
    public void DecisionVisibilityDeduplicatesFirstSamplesAndKeepsBoundaryUncertaintyExplicit()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (shadow, journal) = Setup(fixture);
        var decision = Start.AddMinutes(5).AddMilliseconds(250);
        var request = new NasdaqResearchClockRequest(Start, decision, 250, [], [decision]);
        var single = new NasdaqResearchClockAssessment("Abstained", "NoBoundarySafeObservedSamples", 7200, 250, [], 1,
            [Point("right", Start.AddMinutes(4.75)) with { BindingReceipt = journal[^1].Receipt }]);
        var prior = NasdaqProspectiveReplayAvailability.Assess(decision, request, shadow, single);
        Assert.Contains("ClockMappingNotObservableBeforeDecision", prior.Arms[0].Blockers);
        Assert.Contains("BoundaryUncertaintyAtDecision", prior.Arms[0].Blockers);
        Assert.True(prior.KnownHistoricalSamples["M1"] > 0);
        var evidence = shadow.Evidence!;
        var sample = evidence.Samples.First(row => row.Timeframe == "M1");
        var late = sample with { OpenTimeNative = new(sample.OpenTimeNative.Raw + 3600, "later"),
            LocalReceiptClockLabel = decision.AddSeconds(1) };
        var reprocessed = shadow with { Evidence = evidence with { Samples = [.. evidence.Samples, sample, late] } };
        var next = NasdaqProspectiveReplayAvailability.Assess(decision, request, reprocessed, single);
        Assert.Equal(JsonSerializer.Serialize(prior), JsonSerializer.Serialize(next));
    }

    [Fact]
    public void DecisionCommandRejectsFutureCutWithoutOpeningAnUnavailableSidecar()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        using var output = new Mt5ReceiptSyntheticFixture();
        var (shadow, journal) = Setup(fixture);
        var request = Path.Combine(output.DirectoryPath, "clock-request.json");
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
        File.WriteAllText(request, JsonSerializer.Serialize(new NasdaqResearchClockRequest(Start, Start.AddMinutes(4), 250,
            [new(Path.Combine(output.DirectoryPath, "not-yet-observed.json"), new string('a', 64))], []), options));
        var discoveries = Path.Combine(output.DirectoryPath, "discoveries.ndjson");
        File.WriteAllLines(discoveries, journal.Select(row => JsonSerializer.Serialize(new
        {
            sequence = row.Receipt.Sequence, sha256 = row.Receipt.Sha256,
            observedAtHostUtcCandidate = row.Receipt.ObservedAtHostUtcCandidate, monotonicNs = row.MonotonicNs
        })));
        var path = Path.Combine(output.DirectoryPath, "decision.json");
        using var stdout = new StringWriter();
        using var stderr = new StringWriter();
        var exit = new Mt5CausalAvailabilityCommand().Execute(["mt5-causal-availability", "--view", "shadow",
            "--source", fixture.DirectoryPath, "--anchor-sequence", "1", "--anchor-sha256", shadow.Anchor!.RecordSha256!,
            "--through-sequence", "4", "--through-sha256", shadow.Boundary.RecordSha256!,
            "--observer-journal", discoveries, "--observer-journal-sha256", Mt5ReceiptSyntheticFixture.Hash(discoveries),
            "--research-date", "2026-12-01", "--report", path, "--clock-request", request,
            "--clock-request-sha256", Mt5ReceiptSyntheticFixture.Hash(request), "--replay-decision-utc", "2026-12-01T13:04:00Z"],
            stdout, stderr);
        Assert.Equal(3, exit);
        Assert.Contains("ReceiptCutNotObservableAtDecision", File.ReadAllText(path));
        Assert.DoesNotContain("synchronized_snapshot", File.ReadAllText(path));
    }

    [Fact]
    public void SidecarPinMustBindToTheSameFirstUsableM1Probe()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        using var output = new Mt5ReceiptSyntheticFixture();
        var (shadow, _) = Setup(fixture);
        var sample = Assert.Single(shadow.Evidence!.Samples, item => item.Timeframe == "M1" &&
            item.FirstUsableHistorical.Receipt.Sequence == 3);
        var point = Point(new string('a', 64), Start.AddMinutes(2.5));
        var source = Mt5ReceiptCutDiagnostic.SupportedSource;
        object Reference(DateTimeOffset utc) => new
        {
            query = new { utc_before_candidate = utc, utc_after_candidate = utc.AddMilliseconds(1) },
            parsed = new { reference_host = point.ReferenceHost, status = "context_specific",
                samples = new[] { new { reported_roundtrip_seconds = 0.001m, reported_ntp_offset_seconds = 0.001m } } }
        };
        var json = JsonSerializer.SerializeToNode(new
        {
            schema = "moneyway.nasdaq-prospective-temporal-basis-sidecar", version = 1,
            UtcCorrelationCandidate = true, UtcMappingVerified = false, CanonicalAdmissionPermitted = false, OperationalSignal = false,
            session = new { date = "2026-12-01" }, source = new { company = source.Company, server = source.Server, symbol = source.NativeSymbol, demo = true },
            receipt_cut = new
            {
                anchor = new { sequence = shadow.Anchor!.Sequence, record_sha256 = shadow.Anchor.RecordSha256 },
                cut_receipt = new { sequence = shadow.Boundary.Sequence, sha256 = shadow.Boundary.RecordSha256 }
            },
            correlated_tick = new
            {
                nonce = point.Nonce, tick_native = new { time_msc = point.NativeTickMs },
                host_brackets = new { request_publish_before = new { utc_candidate = point.Before, monotonic = point.MonotonicBefore },
                    receipt_after = new { utc_candidate = point.After, monotonic = point.MonotonicAfter },
                    monotonic_frequency = point.MonotonicFrequency },
                utc_reference = new { before = Reference(point.Before.AddSeconds(-1)), after = Reference(point.After.AddSeconds(1)) }
            },
            same_session_link = new { matching_m1 = new { native_open = new { raw = sample.OpenTimeNative.Raw },
                first_usable_historical = new { receipt = new { sequence = sample.FirstUsableHistorical.Receipt.Sequence,
                    record_sha256 = sample.FirstUsableHistorical.Receipt.RecordSha256,
                    probe_sha256 = sample.FirstUsableHistorical.Receipt.ProbeSha256 } } } }
        })!;
        var path = Path.Combine(output.DirectoryPath, "point.json");
        File.WriteAllText(path, json.ToJsonString());
        Assert.Equal(point.Nonce, NasdaqProspectiveClockResearch.ReadPoint(
            new(path, Mt5ReceiptSyntheticFixture.Hash(path)), shadow).Nonce);
        json["same_session_link"]!["matching_m1"]!["first_usable_historical"]!["receipt"]!["probe_sha256"] = new string('b', 64);
        File.WriteAllText(path, json.ToJsonString());
        Assert.Throws<JsonException>(() => NasdaqProspectiveClockResearch.ReadPoint(
            new(path, Mt5ReceiptSyntheticFixture.Hash(path)), shadow));
    }

    [Fact]
    public void SinglePointConflictingOffsetsAndClockStepsAbstain()
    {
        using var fixture = new Mt5ReceiptSyntheticFixture();
        var (shadow, journal) = Setup(fixture);
        var request = new NasdaqResearchClockRequest(Start, Start.AddMinutes(3.75), 250, [], []);
        var left = Point("left", Start.AddSeconds(-15));
        var right = Point("right", Start.AddMinutes(4.75));
        string? Reason(params NasdaqResearchClockPoint[] points) =>
            NasdaqProspectiveClockResearch.Assess(request, shadow, journal, points).Reason;
        Assert.Equal("IndependentBracketingPointsRequired", Reason(left));
        Assert.Equal("IndependentBracketingPointsRequired", Reason(left, left));
        Assert.Equal("ConsumedIntervalNotBracketed", Reason(left, Point("right", Start.AddMinutes(3))));
        Assert.Equal("OffsetNotUniqueAndConsistent", Reason(left, right with { NativeTickMs = right.NativeTickMs + 3_600_000 }));
        Assert.Equal("PointReferenceOrClockDiscontinuity", Reason(left, right with { MonotonicBefore = right.MonotonicBefore - 1000 }));
        var suffix = journal.Append(journal[^1] with { Receipt = journal[^1].Receipt with { Sequence = 6 }, MonotonicNs = 0 }).ToArray();
        var expected = NasdaqProspectiveClockResearch.Assess(request, shadow, journal, [left, right]);
        var actual = NasdaqProspectiveClockResearch.Assess(request, shadow, suffix, [left, right]);
        Assert.Equal(expected.SynchronizedSnapshot, actual.SynchronizedSnapshot);
        journal[1] = journal[1] with { MonotonicNs = journal[1].MonotonicNs + 1_000_000_000 };
        Assert.Equal("ReceiptClockDiscontinuity", NasdaqProspectiveClockResearch.Assess(request, shadow, journal, [left, right]).Reason);
        journal[1] = journal[1] with { MonotonicNs = null };
        Assert.Equal("MonotonicReceiptCoverageMissing", NasdaqProspectiveClockResearch.Assess(request, shadow, journal, [left, right]).Reason);
    }

    private static (NasdaqProspectiveShadowReport, NasdaqResearchClockLabel[]) Setup(Mt5ReceiptSyntheticFixture fixture)
    {
        var head = Start.ToUnixTimeSeconds() + 7200 + 60;
        fixture.Add(head: head);
        for (var sequence = 2; sequence <= 4; sequence++)
        {
            var originalHead = head + (sequence - 2) * 60;
            fixture.Add(sequence, sequence - 1, head: originalHead + 60);
            fixture.ChangeRecord(sequence, record => record["previous_committed_m1_head_native"] =
                Mt5ReceiptSyntheticFixture.Native(originalHead));
        }
        Mt5ReceiptPrefixBoundary Pin(int sequence) => new(sequence, Mt5ReceiptSyntheticFixture.Hash(fixture.RecordPath(sequence)));
        var anchor = Pin(1);
        var boundary = Pin(4);
        var source = Mt5ReceiptCutDiagnostic.SupportedSource;
        var measurements = new[] { Start.AddSeconds(-30), Start.AddMinutes(3.5), Start.AddMinutes(5) };
        var journal = measurements.Select((time, i) => new NasdaqResearchClockLabel(new(i + 2, Pin(i + 2).RecordSha256!, time),
            (time - Start.AddHours(-1)).Ticks * 100)).ToArray();
        var labels = journal.Select(row => row.Receipt).ToArray();
        var batch = new LocalMt5CollectorReceiptReader().ReadDiagnosticRange(fixture.DirectoryPath, anchor, boundary);
        var cut = new Mt5ReceiptCutDiagnostic().Inspect(batch, source, boundary, anchor, labels);
        var shadow = NasdaqProspectiveShadowResearch.Evaluate(cut, labels, new(2026, 12, 1));
        Assert.NotNull(shadow.Evidence);
        return (shadow, journal);
    }

    private static NasdaqResearchClockPoint Point(string id, DateTimeOffset time)
    {
        var mono = (long)(time - Start.AddHours(-1)).TotalMilliseconds;
        return new(id, id, "reference", time.ToUnixTimeMilliseconds() + 7_200_000, time.AddMilliseconds(-10),
            time.AddMilliseconds(10), mono - 10, mono + 10, 1000, 1);
    }
}
