using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed class NasdaqHistoricalLifecycleAdmissionTests
{
    private const string July = "development-2026-07";
    private const string JulyHash = "1dbe9031fbb500957ed6b6e213be5f66f0f2159096ebdad81d855490a5ce9811";

    [Fact]
    public void ReviewPinsBindNamedScopeHashAndEveryAuthorizedDate()
    {
        var registry = NasdaqRetrospectiveAuthorization.Load();
        var scope = registry.SelectPinnedDevelopment(July, JulyHash);
        Assert.Equal(21, scope.Sessions.Length);
        Assert.Equal(scope, registry.Resolve(JulyHash, scope.Sessions));
        Assert.Throws<ArgumentException>(() => registry.Resolve(JulyHash, scope.Sessions[1..]));
        Assert.Throws<ArgumentException>(() => registry.Resolve(JulyHash,
            scope.Sessions[1..].Append(new DateOnly(2026, 8, 3)).ToArray()));
        Assert.Throws<ArgumentException>(() => registry.Resolve(JulyHash,
            scope.Sessions[1..].Append(new DateOnly(2026, 11, 23)).ToArray()));
        Assert.Throws<ArgumentException>(() => (scope with { RawStart = scope.RawStart.AddHours(-8) })
            .Validate(registry.ClockOffsetsHours, legacy: false));
    }

    [Theory]
    [InlineData("unknown", JulyHash, "0,2,3", "ADR0030", "not registered")]
    [InlineData("development-2026-08", JulyHash, "0,2,3", "ADR0030", "hash does not match")]
    [InlineData(July, JulyHash, "", "ADR0030", "registered clock hypotheses")]
    [InlineData(July, JulyHash, "0,3,3", "ADR0030", "once")]
    [InlineData(July, JulyHash, "0,4", "ADR0030", "registered clock hypotheses")]
    [InlineData(July, JulyHash, "0,2,3", "", "--temporal-provenance ADR0030")]
    public void RefusesInvalidScopeOrClockBeforeReadingPacket(string dataset, string hash, string offsets,
        string provenance, string reason)
    {
        using var error = new StringWriter();
        var status = new NasdaqRetrospectiveDevelopmentCommand().Execute(Arguments(
            Path.Combine(Path.GetTempPath(), "nonexistent-packet", "raw.json"),
            Path.Combine(Path.GetTempPath(), "unused-comparison"), dataset, hash, offsets, provenance),
            TextWriter.Null, error);
        Assert.Equal(2, status);
        Assert.Contains(reason, error.ToString());
    }

    [Fact]
    public void RefusesBytesWhichDoNotMatchTheRegisteredHash()
    {
        var directory = Directory.CreateTempSubdirectory();
        var packet = Path.Combine(directory.FullName, "packet.json");
        try
        {
            File.WriteAllText(packet, "{}");
            using var error = new StringWriter();
            var status = new NasdaqRetrospectiveDevelopmentCommand().Execute(Arguments(packet,
                Path.Combine(Path.GetTempPath(), "unused-comparison"), July, JulyHash, "0,2,3", "ADR0030"),
                TextWriter.Null, error);
            Assert.Equal(2, status);
            Assert.Contains("SHA256 mismatch", error.ToString());
        }
        finally
        {
            File.Delete(packet);
            directory.Delete();
        }
    }

    [Theory]
    [InlineData("Other provider", "US100", NasdaqEvidenceExposure.Development)]
    [InlineData("OANDA Global Markets Limited", "OTHER", NasdaqEvidenceExposure.Development)]
    [InlineData("OANDA Global Markets Limited", "US100", NasdaqEvidenceExposure.Validation)]
    [InlineData("OANDA Global Markets Limited", "US100", NasdaqEvidenceExposure.HeldOut)]
    public void RefusesUnreviewedIdentityOrProtectedExposure(string provider, string symbol, NasdaqEvidenceExposure exposure) =>
        Assert.Throws<ArgumentException>(() => NasdaqRetrospectiveDevelopmentCommand.ValidateIdentity(new(
            NasdaqRetrospectiveDevelopmentCommand.SourceSchema, provider, "OANDA_Global-Demo-1", true, symbol,
            "UnshiftedCopyRatesRangeIntegers", exposure, [new(2026, 7, 3)], [])));

    [Fact]
    public void ComparisonSharesTheCutAndStopsPostWindowCoverageAtTheFirstGap()
    {
        var day = new DateOnly(2026, 7, 3);
        var cut = NasdaqRetrospectiveScope.Preparation(day).AddMinutes(210);
        var provider = new MarketDataProviderId("oanda-global-markets-mt5-demo");
        var symbol = new MarketSymbol("US100");
        var one = new Timeframe(1, TimeframeUnit.Minute);
        var request = new NasdaqConditionalLifecycleRequest(day, cut,
            new(provider, symbol, new(1, TimeframeUnit.Hour), []),
            new(provider, symbol, new(5, TimeframeUnit.Minute), []), new(provider, symbol, one, []),
            $"{July} | {JulyHash} | ADR0030 | offset 3h");
        var source = new CandleSeries(provider, symbol, one, new[] { cut, cut.AddMinutes(2) }
            .Select(at => new Candle(provider, symbol, one, at, at.AddMinutes(1), 100, 101, 99, 100, 1)));

        var session = NasdaqHistoricalLifecycleComparison.CompareSession(request, source, 3);
        Assert.Equal(cut.AddMinutes(1), session.ContinuousObservationCutUtc);
        foreach (var arm in new[] { session.V2, session.V3 })
        {
            Assert.Equal(cut, arm.Simulation.Lifecycle.AsOfUtc);
            Assert.Equal(request.SourceProvenance, arm.Simulation.Lifecycle.SourceProvenance);
            Assert.Equal("RequiredH1InventoryUnavailable_NoQuoteClosureWaiver", arm.FirstBlocker);
            Assert.Null(arm.Simulation.ReservedAtUtc);
            Assert.Null(arm.Outcome);
            Assert.False(arm.Simulation.AuthenticatedTemporalAvailability);
            Assert.False(arm.Simulation.CanonicalAdmissionPermitted);
            Assert.False(arm.Simulation.ProspectiveExecutionEligible);
        }
    }

    private static string[] Arguments(string packet, string output, string dataset, string hash, string offsets, string provenance) =>
        ["nasdaq-retrospective-development", "--packet", packet, "--sha256", hash, "--output", output,
         "--compare-conditional-h1-lifecycles", "--dataset", dataset, "--hypotheses", offsets, "--temporal-provenance", provenance];
}
