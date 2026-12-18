using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;

namespace MoneyWay.Application.UnitTests.Research.Nasdaq;

public sealed class NasdaqIntegratedCausalLifecycleTests
{
    private static readonly DateOnly Day = new(2026, 7, 8);
    private static readonly DateTimeOffset Open = new(2026, 7, 8, 13, 30, 0, TimeSpan.Zero);
    private static readonly NasdaqIntegratedConfiguration Configuration = new(NasdaqIntegratedCoverage.StrictDevelopment);

    private static NasdaqIntegratedPrefix Frame(int minute, int close = 100, bool gap = false, int contact = -1,
        bool extend = false, string? missing = null, int crossing = 1)
    {
        var at = Open.AddMinutes(minute);
        NasdaqObservedCandle Edit(NasdaqObservedCandle row)
        {
            var c = row.Candle;
            var t = (int)(c.OpenTimeUtc - Open).TotalMinutes;
            if (t < 0) return row;
            var five = c.Timeframe == new Timeframe(5, TimeframeUnit.Minute);
            var touch = contact >= t && contact < t + (five ? 5 : 1);
            var low = extend && t is >= 5 and < 10 ? 88 : c.Low;
            var high = touch ? 150 : c.High;
            return row with { Candle = new Candle(c.ProviderId, c.Symbol, c.Timeframe, c.OpenTimeUtc, c.CloseTimeUtc,
                c.Open, high, low, c.Close, c.Volume) };
        }
        var rows = NasdaqCausalCrossingM5BindingTests.Fixture(gap: gap, crossing: crossing, close: close, duration: 20)
            .Where(r => r.EvidenceId != missing).Select(Edit).ToArray();
        NasdaqH4DirectionReport H4(DateTimeOffset time) => NasdaqH4DirectionalCompatibility.Evaluate(time,
            H4ClockBasis.DevelopmentNominalPlusThree, [], "fixture");
        return new(Day, at, minute, Configuration.Coverage, "fixture", rows, H4(Open.AddMinutes(-30)), H4(at), H4(at));
    }

    private static NasdaqIntegratedTrace Run(params NasdaqIntegratedPrefix[] frames) =>
        NasdaqIntegratedCausalLifecycle.Run(Day, Configuration, frames[^1].AsOfUtc, frames);

    private static NasdaqIntegratedReference Low(NasdaqIntegratedTrace trace) =>
        trace.Steps[^1].References.Single(r => r.Category == "AL");

    [Theory]
    [InlineData(false, 108, 1, 0)]
    [InlineData(true, 102, 0, 1)]
    [InlineData(true, 106, 1, 1)]
    [InlineData(true, 108, 2, 1)]
    public void DocumentaryArbitrationNeverAuthorizesStrategy(bool gap, int close, int sc, int inversion)
    {
        var trace = Run(Frame(5, close, gap));
        var lane = Low(trace);
        Assert.Equal(sc, lane.Persistence!.Arbitration.StructuralChanges.Count);
        Assert.Equal(inversion, lane.Persistence.Arbitration.Inversions.Count);
        Assert.Equal(sc + inversion == 1, lane.DocumentaryReady);
        if (sc == 1 && inversion == 1)
            Assert.Equal("BranchSpecificRequirements", lane.TriggerDependent!.Reason);
        Assert.Equal(H4Compatibility.InsufficientCoverage, lane.Window);
        Assert.Contains("H4/HumanDirectionRequired", lane.Blockers);
        Assert.False(lane.GrantsStrategicProgression);
        Assert.False(trace.EntryAuthorized);
        Assert.False(trace.CanonicalAdmissionPermitted);
    }

    private static NasdaqIntegratedPrefix[] SyntheticContinuation(int confirmation = 23)
    {
        var first = Frame(5, 108);
        NasdaqIntegratedPrefix Next(int minute)
        {
            var frame = Frame(minute, 108);
            var rows = frame.Rows.Where(r => r.Candle.OpenTimeUtc < Open.AddMinutes(5)).ToList();
            void Add(int start, int length, int open, int high, int low, int close)
            {
                var source = rows[0].Candle;
                var end = Open.AddMinutes(start + length);
                rows.Add(new(new(source.ProviderId, source.Symbol, new(length, TimeframeUnit.Minute),
                    Open.AddMinutes(start), end, open, high, low, close, null), end, $"{length}/{start}"));
            }
            for (var i = 5; i < 20; i++)
            {
                if (i < 10) Add(i, 1, 108, 109, 106, 108);
                else if (i < 15) Add(i, 1, 108, 116, 107, 115);
                else Add(i, 1, 115, 117, 112, 115);
            }
            Add(5, 5, 108, 109, 106, 108);
            Add(10, 5, 108, 116, 107, 115);
            Add(15, 5, 115, 117, 112, 115);
            Add(20, 1, 115, 116, 112, 113);
            Add(21, 1, 113, 116, 112, 115);
            for (var i = 22; i < confirmation - 1; i++) Add(i, 1, 115, 116, 112, 115);
            for (var i = 20; i + 5 < confirmation; i += 5) Add(i, 5, 115, 116, 112, 115);
            Add(confirmation - 1, 1, 115, 118, 114, 117);
            Add(confirmation, 1, 117, 150, 113, 120);
            return frame with { Rows = rows };
        }
        return [first, Next(15), Next(20), Next(21), Next(22), Next(confirmation), Next(confirmation + 1)];
    }

    [Fact]
    public void DownstreamUsesFirstContinuationThenRangeReclaimAndPreservesBlockers()
    {
        var input = SyntheticContinuation();
        var first = input[0];
        var upstream = Run(first);
        NasdaqDownstreamReport Evaluate(DateTimeOffset at) => NasdaqIntegratedDownstream.Run(upstream, "AL", input, at);
        var report = Evaluate(Open.AddMinutes(24));
        var cuts = Assert.Single(report.Branches).Cuts;
        Assert.Equal("WaitingForContinuationFvg", cuts[1].State);
        Assert.Equal("WaitingForPullback", cuts[2].State);
        Assert.Equal("WaitingForRealignment", cuts[3].State);
        Assert.Equal("WaitingForRealignment", cuts[4].State);
        Assert.Equal("DocumentaryRealignment", cuts[5].State);
        Assert.Equal("ActiveTargetReached", cuts[6].State);
        Assert.Equal(Open.AddMinutes(23), report.FirstDocumentaryReadyUtc);
        Assert.Same(Low(upstream), report.Source);
        Assert.False(report.GrantsStrategicProgression);
        Assert.False(report.EntryAuthorized);
        Assert.Equal(JsonSerializer.Serialize(cuts.Take(4)), JsonSerializer.Serialize(Evaluate(Open.AddMinutes(21)).Branches.Single().Cuts));
        Assert.Equal("ExclusiveWindowEnd", Evaluate(Open.AddMinutes(180)).Stop);
        Assert.Equal("ActiveTargetReached", NasdaqIntegratedEntry.Evaluate(report, Open.AddMinutes(24)).State);
        Assert.Null(NasdaqIntegratedEntry.Evaluate(Evaluate(Open.AddMinutes(22)), Open.AddMinutes(22)).Structure);
        Assert.Equal("ActiveStructuralStopUnavailable",
            NasdaqIntegratedEntry.Evaluate(Evaluate(Open.AddMinutes(23)), Open.AddMinutes(23)).State);
        var late = input[2];
        late = late with { Rows = late.Rows.Select(r => r.EvidenceId == "5/15"
            ? r with { AvailableAtUtc = Open.AddMinutes(21) } : r).ToArray() };
        Assert.Equal("RequiredM5CoverageUnavailable", NasdaqIntegratedDownstream.Run(upstream, "AL", [first, late], late.AsOfUtc).Stop);
        var missing = input[3];
        missing = missing with { Rows = missing.Rows.Where(r => r.EvidenceId != "1/20").ToArray() };
        Assert.Equal("RequiredM1CoverageUnavailable", NasdaqIntegratedDownstream.Run(upstream, "AL", [first, missing], missing.AsOfUtc).Stop);
    }

    private static NasdaqIntegratedPrefix[] SyntheticEntryFrames(bool sell, int confirmation = 23)
    {
        NasdaqObservedCandle Edit(NasdaqObservedCandle row)
        {
            var c = row.Candle;
            var minute = (c.OpenTimeUtc - Open).TotalMinutes;
            var high = minute is >= -60 and < -55 ? 130 : c.High;
            var low = minute is >= 10 and < 15 && c.Low == 107 ? 104 : c.Low;
            return row with { Candle = new Candle(c.ProviderId, c.Symbol, c.Timeframe, c.OpenTimeUtc, c.CloseTimeUtc,
                sell ? 200 - c.Open : c.Open, sell ? 200 - low : high, sell ? 200 - high : low,
                sell ? 200 - c.Close : c.Close, c.Volume) };
        }
        return SyntheticContinuation(confirmation).Select(p => p with { Rows = p.Rows.Select(Edit).ToArray() }).ToArray();
    }

    [Theory]
    [InlineData(false, 117, 104, 130)]
    [InlineData(true, 83, 96, 70)]
    public void SyntheticEntryFreezesActiveStructureAndIndependentSwing(bool sell, int entry, int stop, int target)
    {
        var frames = SyntheticEntryFrames(sell);
        var upstream = Run(frames[0]);
        var at = Open.AddMinutes(23);
        NasdaqIntegratedEntryReport Replay(IEnumerable<NasdaqIntegratedPrefix> input, DateTimeOffset cutoff) =>
            NasdaqIntegratedEntry.Evaluate(NasdaqIntegratedDownstream.Run(upstream, sell ? "AH" : "AL", input, cutoff), cutoff);
        var result = Replay(frames, at);
        Assert.Equal("DocumentaryGeometry", result.State);
        Assert.Equal(entry, result.Geometry!.EntryReference);
        Assert.Equal(stop, result.Geometry.Stop);
        Assert.Equal(target, result.Geometry.Target);
        Assert.Equal(1m, result.Geometry.RewardToRisk);
        Assert.NotEqual(result.Downstream.Source.Target!.Selected!.Price, result.Geometry.Target);
        Assert.Equal(Open.AddMinutes(20), result.ActiveStop!.ConfirmedAtUtc);
        Assert.Equal(at, result.SignalCloseUtc);
        Assert.Null(result.ExecutableQuote);
        Assert.False(result.EntryAuthorized);
        Assert.Contains("ScInvalidationUndefined", result.Blockers);
        Assert.Contains("VersionedTradingWindowCorrectionPending", result.Blockers);
        Assert.All(result.Downstream.Source.Blockers, b => Assert.Contains(b, result.Blockers));
        Assert.Equal(JsonSerializer.Serialize(result.Geometry), JsonSerializer.Serialize(Replay(frames.Take(6), at).Geometry));
        Assert.Equal("ExclusiveWindowEnd", Replay(frames, Open.AddMinutes(180)).State);
        var late = frames[5] with { Rows = frames[5].Rows.Select(r => r.EvidenceId == "1/22"
            ? r with { AvailableAtUtc = at.AddSeconds(7) } : r).ToArray() };
        Assert.Null(Replay([frames[0], late], at).Geometry);
        var received = Replay([frames[0], late with { AsOfUtc = at.AddSeconds(7) }], at.AddSeconds(7));
        Assert.Equal(at, received.SignalCloseUtc);
        Assert.Equal(at.AddSeconds(7), received.EvidenceAvailableUtc);
        Assert.Equal("NominalSignalAvailabilityUnverified",
            NasdaqIntegratedTradeOutcome.Evaluate([received], [], at.AddMinutes(3)).Reason);
        var consumed = frames[5] with { Rows = frames[5].Rows.Select(r =>
            r.EvidenceId == "1/22" ? r with { Candle = new Candle(r.Candle.ProviderId, r.Candle.Symbol,
                r.Candle.Timeframe, r.Candle.OpenTimeUtc, r.Candle.CloseTimeUtc, r.Candle.Open,
                sell ? r.Candle.High : target, sell ? target : r.Candle.Low, r.Candle.Close, null) } : r).ToArray() };
        Assert.Equal("StructuralTargetConsumed", Replay([frames[0], consumed], at).State);
    }

    private static NasdaqIntegratedEntryReport Signal(bool sell, int confirmation = 23)
    {
        var frames = SyntheticEntryFrames(sell, confirmation);
        var at = Open.AddMinutes(confirmation);
        var result = NasdaqIntegratedEntry.Evaluate(NasdaqIntegratedDownstream.Run(Run(frames[0]),
            sell ? "AH" : "AL", frames, at), at);
        Assert.Equal("DocumentaryGeometry", result.State);
        return result;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DelayedOpenReservesOnceAndResolvesOnlyVisibleEvidence(bool sell)
    {
        var entry = Signal(sell);
        var source = entry.Signal!.Candle;
        decimal Price(int p) => sell ? 200 - p : p;
        NasdaqObservedCandle Bar(int i, int high = 120, int low = 115, int open = 118)
        {
            var end = Open.AddMinutes(i + 1);
            return new(new(source.ProviderId, source.Symbol, source.Timeframe, end.AddMinutes(-1), end,
                Price(open), Price(sell ? low : high), Price(sell ? high : low), Price(118), null), end, $"1/{i}");
        }
        var wait = Bar(23, open: 117);
        var fill = Bar(24);
        var tp = Bar(25, 130);
        var sl = Bar(25, low: 104);
        NasdaqIntegratedOutcomeReport Replay(int minute, params NasdaqObservedCandle[] rows) =>
            NasdaqIntegratedTradeOutcome.Evaluate([entry], rows, Open.AddMinutes(minute));
        var pending = Replay(24, wait, fill, tp);
        Assert.Equal("EntryMinuteUnavailable", pending.Reason);
        Assert.Null(pending.Outcome!.EntryPrice);
        Assert.Single(pending.Evidence);
        var active = Replay(25, wait, fill, sl);
        Assert.Equal("NoExitBeforeDatasetCutoff", active.Reason);
        Assert.Null(active.Outcome!.GrossR);
        Assert.Equal(Price(118), active.Outcome.EntryPrice);
        Assert.Equal(Open.AddMinutes(24), active.Outcome.EntryUtc);
        Assert.Equal(Open.AddMinutes(25), active.Outcome.EntryEvidenceCloseUtc);
        Assert.Equal(JsonSerializer.Serialize(active.Outcome), JsonSerializer.Serialize(Replay(25, wait, fill, tp).Outcome));
        var win = Replay(26, wait, fill, tp);
        Assert.Equal(NasdaqResearchTradeStatus.TakeProfit, win.Outcome!.Status);
        Assert.Equal(12m / 14, win.Outcome.GrossR);
        Assert.Equal(entry.Geometry!.Stop, win.Outcome.Stop);
        Assert.Equal(entry.Geometry.Target, win.Outcome.Target);
        Assert.Equal(entry.ActiveStop!.Id, win.Outcome.StopPivotId);
        Assert.All(entry.Blockers, b => Assert.Contains(b, win.Blockers));
        Assert.False(win.EntryAuthorized || win.OperationalSignal || win.CanonicalAdmissionPermitted);
        var loss = Replay(26, wait, fill, sl);
        Assert.Equal(NasdaqResearchTradeStatus.StopLoss, loss.Outcome!.Status);
        Assert.Equal(-1m, loss.Outcome.GrossR);
        var both = Replay(26, wait, fill, Bar(25, 130, 104));
        Assert.Equal(NasdaqResearchTradeStatus.Unresolved, both.Outcome!.Status);
        Assert.Null(both.Outcome.GrossR);
        var late = tp with { AvailableAtUtc = Open.AddMinutes(27) };
        Assert.Equal("MissingPostEntryMinute", Replay(26, wait, fill, late).Reason);
        Assert.Equal(win.Outcome, Replay(27, wait, fill, late, Bar(26, low: 104)).Outcome);
        Assert.Equal("WaitingEvidenceLate", Replay(26, wait with { AvailableAtUtc = fill.AvailableAtUtc }, fill).Reason);
        Assert.Equal("WaitingMinuteUnavailable", Replay(26, fill, tp).Reason);
        Assert.Equal("ActiveTargetReached", Replay(26, Bar(23, 150), fill, tp).Reason);
        Assert.Equal("TargetTouchedBeforeModeledEntry", Replay(26, Bar(23, 130), fill, tp).Reason);
        Assert.Equal("StopTouchedBeforeModeledEntry", Replay(26, Bar(23, low: 104), fill, tp).Reason);
        Assert.Equal("ModeledOpenOutsideBracket", Replay(26, wait, Bar(24, 131, open: 130), tp).Reason);
        var later = Signal(sell, 28);
        var repeated = NasdaqIntegratedTradeOutcome.Evaluate([later, entry, entry], [tp, fill, wait], Open.AddMinutes(30));
        Assert.Equal(win.Outcome, repeated.Outcome);
        Assert.Equal(win.Reservation.FirstCandidateIds.Single(), repeated.Reservation.FirstCandidateIds.Single());
    }

    [Fact]
    public void SimultaneousDirectionsAndExclusiveDelayedOpenAbstain()
    {
        var tie = NasdaqIntegratedTradeOutcome.Evaluate([Signal(true), Signal(false)], [], Open.AddMinutes(23));
        Assert.Equal("SimultaneousSetupCandidates", tie.Reason);
        Assert.Null(tie.Outcome);
        var boundary = NasdaqIntegratedTradeOutcome.Evaluate([Signal(false, 179)], [], Open.AddMinutes(180));
        Assert.Equal("DelayedOpenOutsideEntryWindow", boundary.Reason);
        Assert.Null(boundary.Outcome);
    }

    [Fact]
    public void WrongSideAndZeroDistancesCannotProduceRatios()
    {
        Assert.Null(NasdaqIntegratedEntry.Measure(M5FvgDirection.Bullish, 100, 100, 120));
        Assert.Null(NasdaqIntegratedEntry.Measure(M5FvgDirection.Bearish, 100, 90, 80));
        Assert.Null(NasdaqIntegratedEntry.Measure(M5FvgDirection.Bullish, 100, 90, 99));
        Assert.Null(NasdaqIntegratedEntry.Measure(M5FvgDirection.Bearish, 100, 110, 100));
    }

    [Theory]
    [InlineData(102, 1)]
    [InlineData(106, 2)]
    public void InversionRetainsOriginAndSimultaneousClaimsStaySeparate(int close, int branches)
    {
        var first = Frame(5, close, true);
        var report = NasdaqIntegratedDownstream.Run(Run(first), "AL", [first], first.AsOfUtc);
        Assert.Equal(branches, report.Branches.Count);
        var inversion = report.Branches.Single(b => b.Trigger.Kind == M5ConfirmationKind.IFVG);
        var cut = Assert.Single(inversion.Cuts);
        Assert.Contains(cut.Diagnostics, d => d.Reason == "OriginatingInvertedZone");
        Assert.Null(cut.Scan);
        Assert.Null(report.FirstDocumentaryReadyUtc);
        var origin = cut.Origin!;
        var invalid = origin with { InvalidationUtc = Open.AddMinutes(10) };
        var wrong = origin with { Formation = origin.Formation with { Id = "other" } };
        var result = NasdaqIntegratedDownstream.Assess(Frame(10), inversion.Trigger, null, [], [invalid, wrong],
            [], [], Open, Open.AddMinutes(180));
        Assert.Equal("TriggerContextInvalidated", result.State);
        Assert.Equal("DirectionMismatch", EvaluateM5ContextualSequenceUseCase.AssessContinuation(
            inversion.Trigger, wrong, NasdaqCausalCrossingM5Binding.Configuration, first.AsOfUtc, true, false).Reason);
    }

    [Fact]
    public void SelectionIsFrozenAcrossRevisionsAndExactContactCancels()
    {
        var trace = Run(Frame(2), Frame(5), Frame(10, extend: true), Frame(15, contact: 12, extend: true));
        var lanes = trace.Steps.Select(s => s.References.Single(r => r.Category == "AL")).ToArray();
        Assert.Single(lanes.Select(l => l.CandidateId).Distinct());
        Assert.Null(lanes[0].Target);
        Assert.Equal(150m, lanes[1].Target!.Selected!.Price);
        Assert.Equal(Open.AddMinutes(5), lanes[1].Target!.Selected!.SelectedAtUtc);
        Assert.True(lanes[2].Replaced);
        Assert.Same(lanes[1].Target!.Selected, lanes[^1].Target!.Selected);
        Assert.Equal("ActiveTargetReached", lanes[^1].Progress);
        Assert.True(lanes[^1].Invalidation!.Confirmed);
        Assert.False(lanes[^1].DocumentaryReady);
        Assert.Equal("1/12", lanes[^1].Target!.Contact!.EvidenceId);
    }

    [Fact]
    public void ConsumedTargetsCannotBeReselectedAndEqualityDoesNotPass()
    {
        var lane = Low(Run(Frame(5, contact: 3)));
        Assert.Equal("TargetReachedBeforeSelection", lane.Target!.Status);
        Assert.Null(lane.Target.Selected);
        Assert.Contains("TargetReachedBeforeSelection", lane.Blockers);
        var equal = Low(Run(Frame(5, crossing: 0)));
        Assert.Equal("StructuralAvailabilityUnavailable", equal.Progress);
        Assert.False(equal.DocumentaryReady);
    }

    [Fact]
    public void ContactAtRevisionBoundaryIsNotAssignedAnIntrabarOrder()
    {
        var lane = Low(Run(Frame(5), Frame(10, extend: true, contact: 9)));
        Assert.Equal("TargetOrderUnresolved", lane.Progress);
        Assert.False(lane.Invalidation!.Confirmed);
        Assert.False(lane.DocumentaryReady);
    }

    [Fact]
    public void CausalPrefixIsRepeatableAndGapsAndBoundaryStop()
    {
        var first = Frame(5);
        var prefix = first with { Rows = first.Rows.Where(r => r.AvailableAtUtc <= first.AsOfUtc).ToArray() };
        var a = JsonSerializer.Serialize(Run(prefix));
        Assert.Equal(a, JsonSerializer.Serialize(Run(first)));
        Assert.Equal(a, JsonSerializer.Serialize(NasdaqIntegratedCausalLifecycle.Run(Day, Configuration,
            first.AsOfUtc, [first, Frame(10, extend: true)])));
        foreach (var id in new[] { "1/2", "5/0", "60/-930" })
            Assert.Equal("InsufficientCoverage", Run(Frame(5, missing: id)).Stop);
        var end = Run(Frame(180));
        Assert.Equal("ExclusiveWindowEnd", end.Stop);
        Assert.Empty(end.Steps);
    }
}
