using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MoneyWay.Application.Research.Nasdaq;
using MoneyWay.Worker;

namespace MoneyWay.IntegrationTests;

public sealed partial class NasdaqH4PolicyComparisonTests
{
    private const string OverlapStudy = "nasdaq-m5-inversion-candle-continuation-overlap-v1";

    [NasdaqCrossingBindingDevelopmentTests.DevelopmentFact]
    public void M5InversionCandleDevelopment()
    {
        Read(Document(OverlapStudy + "-protocol.md"), "f5f00af8135cebab49cf9d6c597c1064446d2cf43f4cf649da924efdccc37b69");
        var prior = Read(Document(FormationStudy + ".ndjson"), "1db06fbc4436893f35e1d247d2302d3e4d3e5f9bf28aa0d723186d01f3e0f229")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonSerializer.Deserialize<JsonElement>(l))
            .ToDictionary(x => (x.GetProperty("day").Deserialize<DateOnly>(), x.GetProperty("window").GetString()!));
        var lines = new List<string>();
        var dates = new HashSet<DateOnly>();
        foreach (var (market, horizon) in V5Sessions())
        {
            var day = market.Day;
            Assert.True(dates.Add(day));
            foreach (var window in new[] { NasdaqV4Window.AuditedWindow, NasdaqV4Window.Research })
            {
                Assert.True(prior.Remove((day, window.ToString()), out var baseline));
                Assert.Equal(market.PacketSha256, baseline.GetProperty("packetSha256").GetString());
                Assert.Equal(horizon, baseline.GetProperty("horizon").GetDateTimeOffset());
                var end = baseline.GetProperty("end").GetDateTimeOffset();
                var c = NasdaqM5InversionCandle.Replay(market, window, horizon,
                    ctx => NasdaqIntegratedLifecycleEvidence.FromDevelopment(day, ctx, market.PacketSha256));
                Assert.False(c.EntryAuthorized || c.BrokerExecution || c.CanonicalAdmissionPermitted || c.OperationalSignal);
                var result = c.Result;
                var strict = baseline.GetProperty("routes").EnumerateArray()
                    .ToDictionary(r => r.GetProperty("key").GetString()!);
                Assert.Equal(strict.Count, result.Routes.Length);
                foreach (var route in result.Routes)
                {
                    var priorRoute = strict[route.Key];
                    Assert.Equal(priorRoute.GetProperty("triggerId").GetString(), route.TriggerId);
                    Assert.Equal(priorRoute.GetProperty("triggerAt").GetDateTimeOffset(), route.TriggerAt);
                    Assert.Equal(priorRoute.GetProperty("originId").GetString(), route.OriginId);
                    Assert.True(route.Through < end);
                    var shared = c.Evidence.SingleOrDefault(e => e.Key == route.Key && e.Selected);
                    if (shared == null)
                    {
                        MatchV5(priorRoute, route, route.Key);
                        continue;
                    }
                    Assert.Equal("C2", shared.Role);
                    Assert.Equal(shared.InversionOpen, shared.C2);
                    Assert.Equal(shared.C2.AddMinutes(-5), shared.C1);
                    Assert.Equal(route.TriggerAt, shared.C3);
                    Assert.Equal(route.TriggerAt.AddMinutes(5), route.Formed);
                    Assert.Equal(route.Formed, shared.Available);
                    Assert.True(shared.Available <= route.Through && shared.Lower < shared.Upper);
                    Assert.NotEqual(route.OriginId, route.ZoneId);
                }
                if (!c.Evidence.Any(e => e.Selected))
                {
                    MatchV5(baseline.GetProperty("required"), result.Exits, day + "/strict");
                    MatchV5(baseline.GetProperty("signals"), result.Signals, day + "/strict/signals");
                }
                foreach (var s in result.Signals)
                {
                    var route = result.Routes.Single(r => r.Key == s.Key);
                    Assert.NotNull(s.Support);
                    Assert.Equal(route.ZoneId, s.Support);
                    Assert.Equal(route.TriggerId, s.TriggerId);
                    Assert.True(s.Crossing < s.TriggerAt && s.TriggerAt < route.Formed &&
                        route.Formed <= s.Pullback && s.Pullback < s.Observed && s.Observed < s.Signal &&
                        s.Protection <= s.Signal && s.Signal < end);
                }
                Assert.Equal(2, result.Exits.Length);
                if (day == new DateOnly(2026, 8, 11))
                {
                    var s = Assert.Single(result.Signals);
                    Assert.True(s.Persistent);
                    Assert.Equal("IFVG", s.Trigger);
                    Assert.Equal(s.TriggerAt.AddMinutes(29), s.First);
                    Assert.Equal(s.First.AddMinutes(1), s.Protection);
                    Assert.Equal(s.TriggerAt.AddMinutes(47), s.Signal);
                    Assert.Equal(Assert.Single(c.Evidence, e => e.Selected).ZoneId, s.Support);
                    Assert.All(result.Exits, a =>
                    {
                        Assert.True(a.Persistent);
                        Assert.Equal(s.Signal.AddMinutes(1), a.Slot.Outcome!.EntryUtc);
                    });
                }
                if (day == new DateOnly(2026, 9, 18))
                {
                    var s = Assert.Single(result.Signals);
                    Assert.Equal("StructuralChange", s.Trigger);
                    Assert.All(result.Exits, a =>
                    {
                        Assert.Equal(s.Signal, a.Slot.Reserved);
                        Assert.Equal("TargetTouchedBeforeModeledEntry", a.Slot.Reason);
                        Assert.Null(a.Slot.Outcome?.EntryUtc);
                    });
                }
                if (day is { Year: 2026, Month: 10, Day: 2 or 7 })
                {
                    Assert.Empty(c.Evidence);
                    Assert.Equal(day.Day == 2 ? 129.2m : 66.1m,
                        result.Exits[0].Observation!.Effective!.RiskPoints);
                }
                foreach (var arm in result.Exits)
                {
                    Assert.False(arm.EntryAuthorized || arm.CanonicalAdmissionPermitted);
                    if (arm.Slot.Outcome?.EntryUtc is not { } open) continue;
                    Assert.True(open < end && arm.Slot.Reserved!.Value.AddMinutes(1) == open);
                    Assert.NotNull(arm.Slot.Outcome.StopPivotId);
                    Assert.All(arm.Slot.Keys, k => Assert.Contains(result.Signals, s => s.Key == k &&
                        s.Signal == arm.Slot.Reserved && s.StopId == arm.Slot.Outcome.StopPivotId));
                }
                lines.Add(JsonSerializer.Serialize(new
                {
                    day, window, horizon, end, market.PacketSha256, c.Evidence, result.Routes, result.Signals,
                    persistence = result.Persistence.Select(p => new
                    {
                        p.Key, p.First, p.Terminal, p.GeometryAvailableAtUtc,
                        last = p.Events.LastOrDefault()?.AsOfUtc, vetoes = p.Events.LastOrDefault()?.Vetoes
                    }),
                    result.Exits
                }, Json));
            }
        }
        Assert.Equal(75, dates.Count);
        Assert.Empty(prior);
        var text = string.Join('\n', lines) + "\n";
        var bytes = Encoding.UTF8.GetBytes(text);
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        output.WriteLine(hash);
        var path = Document(OverlapStudy + ".ndjson");
        if (Environment.GetEnvironmentVariable("MONEYWAY_M5_OVERLAP_EXPORT") == "1" && !File.Exists(path))
        {
            using var file = new FileStream(path, FileMode.CreateNew);
            file.Write(bytes);
        }
        else Assert.Equal(Read(path, hash), text);
    }
}
