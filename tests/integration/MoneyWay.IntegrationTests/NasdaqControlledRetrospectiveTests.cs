using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Application.Research.Statistics;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;
using static MoneyWay.Worker.NasdaqControlledRetrospectiveManifest;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqControlledRetrospectiveTests
{
    private static readonly DateOnly First = new(2025, 1, 6);
    private static readonly DateTimeOffset RawStart = new(2025, 1, 3, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset RawEnd = new(2025, 1, 9, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void UnauthorizedRequestIsDeniedBeforeOpeningEvenTheManifest()
    {
        using var f = new Fixture();
        var result = f.Run(new NasdaqControlledRetrospectiveCommand(), "unauthorized", 1);
        Assert.Equal(2, result.Code);
        Assert.Contains("approval register", result.Error);
        Assert.False(Directory.Exists(Path.Combine(f.Root, "unauthorized")));
    }

    [Fact]
    public void ResumedAndContinuousSyntheticRunsMatchAndRetainMissingDatesAndClocks()
    {
        using var f = new Fixture();
        Assert.Equal(Configuration, FrozenConfigurationDigest());
        Assert.Equal(0, f.Run(f.Command, "resumed", 1).Code);
        Assert.False(File.Exists(f.Output("resumed", "cohort-report.json")));
        // A pending file can be left by an interrupted atomic write.
        File.WriteAllText(f.Output("resumed", "session-2025-01-07.json.pending"), "partial bytes");
        Assert.Equal(0, f.Run(f.Command, "resumed", 2).Code);
        Assert.Equal(0, f.Run(f.Command, "continuous", 3).Code);
        Assert.Equal(File.ReadAllBytes(f.Output("continuous", "cohort-report.json")),
            File.ReadAllBytes(f.Output("resumed", "cohort-report.json")));
        using var cut = JsonDocument.Parse(File.ReadAllBytes(f.Output("resumed", "session-2025-01-06.json")));
        var clocks = cut.RootElement.GetProperty("payload").GetProperty("clocks").EnumerateArray().ToArray();
        Assert.Equal(Offsets, clocks.Select(x => x.GetProperty("clockOffset").GetInt32()));
        Assert.Contains(clocks[1].GetProperty("lanes").EnumerateArray(), lane =>
            lane.GetProperty("arm").GetString() == "CompleteH1Inventory" &&
            lane.GetProperty("session").GetProperty("state").GetString() == "Evaluated");
        var preparationLanes = clocks[1].GetProperty("lanes").EnumerateArray()
            .Where(lane => lane.GetProperty("arm").GetString() != "CompleteH1Inventory").ToArray();
        Assert.NotEmpty(preparationLanes);
        Assert.All(preparationLanes, lane => Assert.NotEqual("H4WarmupIncomplete", lane.GetProperty("reason").GetString()));
        using var missing = JsonDocument.Parse(File.ReadAllBytes(f.Output("resumed", "session-2025-01-08.json")));
        Assert.All(missing.RootElement.GetProperty("payload").GetProperty("clocks").EnumerateArray(),
            clock => Assert.All(clock.GetProperty("lanes").EnumerateArray(),
                lane => Assert.Equal("DataUnavailable", lane.GetProperty("session").GetProperty("state").GetString())));
        File.Delete(f.Output("resumed", "session-2025-01-07.json"));
        Assert.Contains("checkpoint gap", f.Run(f.Command, "resumed", 2).Error);
    }

    [Theory]
    [InlineData(0, 16)]
    [InlineData(2, 14)]
    [InlineData(3, 13)]
    public void H4CoverageUsesProjectedBoundariesAndRequiresTheWholePreparationWindow(int offset, int closeHour)
    {
        var nativeClose = new DateTimeOffset(2025, 1, 6, 16, 0, 0, TimeSpan.Zero);
        var prep = new DateTimeOffset(2025, 1, 6, closeHour, 0, 0, TimeSpan.Zero);
        var bars = Enumerable.Range(-10, 12).Select(i => FlatBar(nativeClose.AddHours(i * 4))).ToArray();
        var scope = new NasdaqRetrospectiveScope("fixture", RawStart, RawEnd, [First], null, null);
        var projected = NasdaqRetrospectiveDevelopmentCommand.Project(new("H4", "", "", bars), offset, scope);
        var start = prep.AddHours(-40);
        var closed = projected.Candles.Where(c => c.CloseTimeUtc <= prep).ToArray();

        Assert.Equal(10, closed.Length);
        Assert.Equal(prep, closed[^1].CloseTimeUtc);
        Assert.Equal(offset == 0 ? 16 : 12, prep.Hour - prep.Hour % 4);
        Assert.True(Complete(closed, start, prep));
        Assert.False(Complete(closed[..^1], start, prep));
        Assert.False(Complete(closed.Where((_, i) => i != 5), start, prep));
        Assert.False(Complete(projected.Candles, start, prep));
        var beforeClose = prep.AddTicks(-1);
        Assert.False(Complete(closed[..^1], beforeClose.AddHours(-40), beforeClose));

        bool Complete(IEnumerable<Candle> prefix, DateTimeOffset from, DateTimeOffset through) =>
            NasdaqControlledRetrospectiveReplay.Complete(
                new(projected.ProviderId, projected.Symbol, projected.Timeframe, prefix), from, through);
    }

    [Fact]
    public void H1CoverageRequiresTheLastClosedBarAtAHalfHourCut()
    {
        var start = new DateTimeOffset(2025, 1, 6, 13, 0, 0, TimeSpan.Zero);
        var scope = new NasdaqRetrospectiveScope("fixture", RawStart, RawEnd, [First], null, null);
        var hourly = NasdaqRetrospectiveDevelopmentCommand.Project(new("H1", "", "", [FlatBar(start)]), 0, scope);
        Assert.True(NasdaqControlledRetrospectiveReplay.Complete(hourly, start, start.AddMinutes(90)));
        Assert.False(NasdaqControlledRetrospectiveReplay.Complete(hourly, start, start.AddHours(2)));
    }

    private static NasdaqRetrospectiveDevelopmentCommand.RawBar FlatBar(DateTimeOffset time) =>
        new(time.ToUnixTimeSeconds(), 100, 101, 99, 100, 1);

    [Fact]
    public void PinnedFutureSuffixCannotChangeAnEarlierCut()
    {
        using var first = new Fixture();
        using var future = new Fixture(addFuture: true);
        Assert.Equal(0, first.Run(first.Command, "out", 1).Code);
        Assert.Equal(0, future.Run(future.Command, "out", 1).Code);
        Assert.Equal(Clocks(first), Clocks(future));

        static string Clocks(Fixture f)
        {
            using var doc = JsonDocument.Parse(File.ReadAllBytes(f.Output("out", "session-2025-01-06.json")));
            return doc.RootElement.GetProperty("payload").GetProperty("clocks").GetRawText();
        }
    }

    [Fact]
    public void ModifiedSourcesAndOutOfRangeWarmupAreRejected()
    {
        using var f = new Fixture();
        var original = f.Approval.Cohorts[0].Shards[0].Frames[0].Original;
        File.AppendAllText(Path.Combine(f.Input, original.Name), "changed");
        Assert.Contains("pin mismatch", f.Run(f.Command, "bad-source", 1).Error);
        using var leaked = new Fixture(outsideBounds: true);
        Assert.Contains("outside the authorized original range", leaked.Run(leaked.Command, "bad-warmup", 1).Error);
        var c = f.Approval.Cohorts[0];
        Assert.Throws<ArgumentException>(() => Validate(f.Approval with { Cohorts = [c with { Shards = [c.Shards[0], c.Shards[0]] }] }));
        Assert.Throws<ArgumentException>(() => Validate(f.Approval with { Cohorts = [c with { LastDay = c.FirstDay.AddDays(-1) }] }));
        Assert.Throws<ArgumentException>(() => Validate(f.Approval with { Cohorts = [c, c with { Id = "overlap" }] }));
    }

    [Fact]
    public void OutcomeProjectionPreservesUncertaintyAndDoesNotInventCosts()
    {
        var at = new DateTimeOffset(2025, 1, 6, 15, 0, 0, TimeSpan.Zero);
        NasdaqResearchSimulationOutcome Make(string id, NasdaqResearchTradeStatus status, decimal? r = null) =>
            new(id, at, M5FvgDirection.Bullish, 1, 99, 102, status, "fixture",
                ExitEvidenceCloseUtc: r.HasValue ? at.AddMinutes(1) : null, GrossR: r);
        var settled = NasdaqControlledRetrospectiveReplay.Outcome(Make("same", NasdaqResearchTradeStatus.TakeProfit, 2));
        var pending = NasdaqControlledRetrospectiveReplay.Outcome(Make("pending", NasdaqResearchTradeStatus.Incomplete));
        var ambiguous = NasdaqControlledRetrospectiveReplay.Outcome(Make("ambiguous", NasdaqResearchTradeStatus.Unresolved));
        var report = QuantitativeSessionMetrics.Evaluate(new("dataset", "config", "UTC+3", "arm", "lane", "evidence"),
            [new(First, ResearchSessionState.Evaluated, [settled, settled, pending, ambiguous])]);
        Assert.Equal(1, report.DuplicatedOutcomes);
        Assert.Equal(1, report.Incomplete);
        Assert.Equal(1, report.Ambiguous);
        Assert.Null(report.Gross.SessionExpectancyR);
        Assert.Null(report.Net);
    }

    [Fact]
    public void Pcg64IndexImportChecksHashDimensionsAndBounds()
    {
        using var f = new Fixture();
        var dates = Enumerable.Range(0, 10).Select(i => First.AddDays(i)).ToArray();
        var file = f.Write("indices.bin", new byte[49_999 * 2 * 4]);
        var spec = new ControlledBootstrap(file, "NumPy-PCG64/2.0.0", new(5, 49_999, 20261203, .05m, 0m));
        Assert.Equal(file.Sha256, NasdaqControlledRetrospectiveCommand.LoadBootstrap(f.Input, dates, spec).StartsSha256);
        File.AppendAllText(Path.Combine(f.Input, file.Name), "change");
        Assert.Throws<ArgumentException>(() => NasdaqControlledRetrospectiveCommand.LoadBootstrap(f.Input, dates, spec));
        var invalid = new byte[49_999 * 2 * 4];
        invalid[0] = 6;
        Assert.Throws<ArgumentException>(() => NasdaqControlledRetrospectiveCommand.LoadBootstrap(f.Input, dates,
            spec with { Indices = f.Write("outside.bin", invalid) }));
    }

    private sealed class Fixture : IDisposable
    {
        internal string Root { get; } = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        internal string Input => Path.Combine(Root, "sealed");
        internal ControlledAuthorization Approval { get; }
        internal NasdaqControlledRetrospectiveCommand Command { get; }
        private readonly ControlledFile authorization;

        internal Fixture(bool addFuture = false, bool outsideBounds = false)
        {
            Directory.CreateDirectory(Input);
            var pins = new List<ControlledFramePin>();
            var frames = new List<NasdaqRetrospectiveDevelopmentCommand.RawFrame>();
            var preparation = NasdaqRetrospectiveScope.Preparation(First).AddHours(3);
            foreach (var (tf, minutes, hours) in new[] { ("H4", 240, 40), ("H1", 60, 15), ("M5", 5, 6), ("M1", 1, 6) })
            {
                var original = Write($"{tf}.original", [1, 2]);
                var metadata = Write($"{tf}.metadata", [3, 4]);
                pins.Add(new(tf, original, metadata));
                var bars = new List<NasdaqRetrospectiveDevelopmentCommand.RawBar>();
                if (outsideBounds) bars.Add(FlatBar(RawStart.AddHours(-4)));
                var end = tf == "H4" ? preparation : preparation.AddMinutes(210);
                for (var at = preparation.AddHours(-hours); at.AddMinutes(minutes) <= end; at = at.AddMinutes(minutes))
                    bars.Add(FlatBar(at));
                if (addFuture) bars.Add(FlatBar(preparation.AddDays(1)));
                frames.Add(new(tf, original.Sha256, metadata.Sha256, bars.ToArray()));
            }
            var packet = Write("packet.json", JsonSerializer.SerializeToUtf8Bytes(new ControlledPacket(
                "moneyway.controlled-retrospective-raw.v1", Mode, "OANDA Global Markets Limited", "OANDA_Global-Demo-1",
                "US100", true, "UnshiftedCopyRatesRangeIntegers", frames.ToArray()), Json));
            var cohort = new ControlledCohort("fixture", First, First.AddDays(2), [First, First.AddDays(1), First.AddDays(2)],
                [new(RawStart, RawEnd, packet, pins.ToArray())], []);
            Approval = new("moneyway.controlled-retrospective-authorization.v1", "synthetic approval", Mode,
                NasdaqConsolidatedResearch.Id, NasdaqConsolidatedResearch.Version, Configuration, [cohort]);
            authorization = Write("authorization.json", JsonSerializer.SerializeToUtf8Bytes(Approval, Json));
            Command = new(new HashSet<string>(StringComparer.Ordinal) { authorization.Sha256 });
        }

        internal ControlledFile Write(string name, byte[] bytes)
        {
            File.WriteAllBytes(Path.Combine(Input, name), bytes);
            return new(name, NasdaqEvidenceSources.Hash(bytes));
        }

        internal string Output(string dir, string name) => Path.Combine(Root, dir, name);
        internal (int Code, string Error) Run(NasdaqControlledRetrospectiveCommand command, string dir, int max)
        {
            using var error = new StringWriter();
            var code = command.Execute(["nasdaq-controlled-retrospective", "--authorization", Path.Combine(Input, authorization.Name),
                "--sha256", authorization.Sha256, "--cohort", "fixture", "--output", Path.Combine(Root, dir),
                "--max-sessions", max.ToString(System.Globalization.CultureInfo.InvariantCulture)], TextWriter.Null, error);
            return (code, error.ToString());
        }
        public void Dispose() => Directory.Delete(Root, recursive: true);
    }
}
