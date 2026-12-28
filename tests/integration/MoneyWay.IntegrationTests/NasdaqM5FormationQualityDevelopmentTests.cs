using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Domain.MarketData;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string FormationStudy = "nasdaq-m5-formation-retest-entry-quality-v1";

    // Reconstruct each signal from its own canonical prefix, independently of the support field.
    private static object InspectFormation(NasdaqIntegratedPrefix frame, QualitySignal signal,
        FormationRoute route, string arm)
    {
        Assert.Equal(signal.TriggerId, route.TriggerId);
        Assert.Equal(signal.TriggerAt, route.TriggerAt);
        Assert.Equal(signal.Signal, frame.AsOfUtc);
        var candles = frame.Rows.Where(r => r.Candle.Timeframe == new Timeframe(5, TimeframeUnit.Minute))
            .Select(r => r.Candle).OrderBy(c => c.OpenTimeUtc).ToArray();
        var first = candles[0];
        var five = new CandleSeries(first.ProviderId, first.Symbol, first.Timeframe, candles);
        var observed = new EvaluateM5FvgCandidateUseCase().Execute(new(five, first.OpenTimeUtc, frame.AsOfUtc,
            M5FvgProfile.MiddleCloseConfirmation, frame.Provenance));
        Assert.Empty(observed.SourceGaps);
        var side = signal.Close > signal.Stop ? M5FvgDirection.Bullish : M5FvgDirection.Bearish;
        if (route.Trigger == "IFVG")
        {
            var origin = observed.Zones.Single(z => z.Formation.Id == route.OriginId);
            Assert.Equal(side, origin.Formation.OppositeDirection);
            Assert.Equal(signal.TriggerAt, origin.InversionUtc);
        }
        var same = observed.Zones.Where(z => z.Formation.OriginalDirection == side &&
            z.Formation.Id != route.OriginId).OrderBy(z => z.Formation.FormationUtc).ToArray();
        var eligible = same.FirstOrDefault(z => z.Formation.C1.OpenTimeUtc >= signal.TriggerAt);
        Assert.Equal(signal.Support, eligible?.Formation.Id);
        Assert.Null(eligible?.InversionUtc);
        var zone = eligible?.Formation;
        var touch = zone == null ? null : frame.Rows.Where(r =>
            r.Candle.Timeframe == new Timeframe(1, TimeframeUnit.Minute) &&
            r.Candle.OpenTimeUtc >= zone.FormationUtc && r.Candle.High >= zone.LowerBoundary &&
            r.Candle.Low <= zone.UpperBoundary).Min(r => (DateTimeOffset?)r.AvailableAtUtc);
        return new
        {
            arm, signal.Key, signal.TriggerId, signal.TriggerAt, signal.Pullback, signal.Signal,
            signal.Support, c3 = zone?.FormationUtc, touch,
            earlier = same.Where(z => z.Formation.FormationUtc < signal.TriggerAt).Select(z => z.Formation.Id),
            overlap = same.Where(z => z.Formation.C1.OpenTimeUtc < signal.TriggerAt &&
                z.Formation.FormationUtc >= signal.TriggerAt).Select(z => z.Formation.Id)
        };
    }

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void M5FormationQualityDevelopment()
    {
        Read(Document(FormationStudy + "-protocol.md"), "0931b360937e607506082478b23ff93b889ef814777486d524f54a58b9e61372");
        var frozen = Read(Document(V5Name + ".ndjson"), "dd9f3acad5060aa3bb4de15481de8fa143db01df6bde56e20c279af62abbc595")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonSerializer.Deserialize<JsonElement>(l))
            .ToDictionary(x => x.GetProperty("day").Deserialize<DateOnly>());
        var lines = new List<string>();
        var cuts = new List<string>();
        var dates = new HashSet<DateOnly>();
        foreach (var (market, horizon) in V5Sessions())
        {
            var day = market.Day;
            Assert.True(dates.Add(day));
            var prior = frozen[day];
            Assert.Equal(market.PacketSha256, prior.GetProperty("packetSha256").GetString());
            Assert.Equal(horizon, prior.GetProperty("horizon").GetDateTimeOffset());
            foreach (var window in new[] { NasdaqV4Window.AuditedWindow, NasdaqV4Window.Research })
            {
                var frames = new Dictionary<DateTimeOffset, NasdaqIntegratedPrefix>();
                var study = NasdaqM5FormationQuality.Compare(market, window, horizon, c =>
                {
                    var prefix = NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, c, market.PacketSha256);
                    frames.Add(prefix.AsOfUtc, prefix);
                    return prefix;
                });
                Assert.False(study.EntryAuthorized || study.CanonicalAdmissionPermitted || study.OperationalSignal ||
                    study.BrokerExecution);
                var baseline = prior.GetProperty("windows").EnumerateArray()
                    .Single(w => w.GetProperty("window").GetString() == window.ToString());
                var end = baseline.GetProperty("exclusiveEndUtc").GetDateTimeOffset();
                Assert.Equal(2, study.Controls.Length);
                Assert.Equal(2, study.Required.Length);
                foreach (var a in study.Controls)
                {
                    var saved = baseline.GetProperty("series").EnumerateArray()
                        .Single(x => x.GetProperty("label").GetString() == a.Configuration.Id);
                    MatchV5(saved.GetProperty("arm"), a.Exit, day + "/" + a.Configuration.Id);
                    MatchV5(baseline.GetProperty("tables").GetProperty(saved.GetProperty("timeline").GetString()!),
                        a.Timeline, day + "/timeline");
                }
                foreach (var s in study.Signals)
                {
                    var route = study.Routes.Single(r => r.Key == s.Key);
                    Assert.NotNull(s.Support);
                    Assert.Equal(route.ZoneId, s.Support);
                    Assert.NotEqual(route.OriginId, s.Support);
                    Assert.True(route.TriggerAt < route.Formed && route.Formed <= s.Pullback &&
                        s.Pullback < s.Observed && s.Observed < s.Signal && s.Signal < end);
                    Assert.True(s.Protection <= s.Signal);
                }
                foreach (var b in study.Required)
                {
                    Assert.False(b.EntryAuthorized || b.CanonicalAdmissionPermitted);
                    if (b.Slot.Outcome?.EntryUtc is not { } entry) continue;
                    Assert.True(entry < end && b.Slot.Reserved!.Value.AddMinutes(1) == entry);
                    Assert.NotNull(b.Slot.Outcome.StopPivotId);
                    Assert.All(b.Slot.Keys, k => Assert.Contains(study.Signals, s => s.Key == k &&
                        s.Signal == b.Slot.Reserved && s.StopId == b.Slot.Outcome.StopPivotId));
                }
                var original = study.Controls.Single(a => a.Configuration.Target == QualityPolicy.B).Signals;
                var signals = original.Select(i => (Arm: "A", Signal: i.Source))
                    .Concat(study.Signals.Select(s => (Arm: "B", Signal: s)));
                foreach (var (arm, signal) in signals)
                {
                    var route = study.Routes.Single(r => r.Key == signal.Key);
                    var evidence = InspectFormation(frames[signal.Signal], signal, route, arm);
                    cuts.Add(JsonSerializer.Serialize(new { day, window, evidence }, Json));
                }
                lines.Add(JsonSerializer.Serialize(new
                {
                    day, window, horizon, end, market.PacketSha256, study.Routes, study.Marks, study.Signals,
                    persistence = study.Persistence.Select(p => new { p.Key, p.First, p.Terminal, p.GeometryAvailableAtUtc }),
                    control = study.Controls.Select(a => a.Exit), study.Required
                }, Json));
            }
        }
        Assert.Equal(75, dates.Count);
        Assert.True(dates.SetEquals(frozen.Keys));
        CheckFormationFile(".ndjson", lines);
        CheckFormationFile("-cuts.ndjson", cuts);
    }

    private void CheckFormationFile(string suffix, List<string> lines)
    {
        var text = string.Join('\n', lines) + "\n";
        var bytes = Encoding.UTF8.GetBytes(text);
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        output.WriteLine(hash);
        var path = Document(FormationStudy + suffix);
        if (Environment.GetEnvironmentVariable("MONEYWAY_M5_FORMATION_EXPORT") == "1" && !File.Exists(path))
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(bytes);
        }
        else Assert.Equal(Read(path, hash), text);
    }
}
