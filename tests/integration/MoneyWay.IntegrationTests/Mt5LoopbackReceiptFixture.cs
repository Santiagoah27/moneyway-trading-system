using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.IntegrationTests;

// Test transport only. The receiver stages the original wire bytes so the production reader
// decides identity, integrity and eligibility. The listener and client are restricted to loopback.
internal sealed class Mt5LoopbackReceiptFixture : IAsyncDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    private static readonly DateTimeOffset SourceEpoch = new(2026, 1, 5, 12, 0, 0, TimeSpan.Zero);
    private readonly Mt5ReceiptSyntheticFixture source = new();
    private readonly Mt5ReceiptSyntheticFixture inbox = new();
    private readonly Mt5ReceiptSyntheticFixture state = new();
    private readonly HttpClient http = new(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false })
    {
        Timeout = TimeSpan.FromSeconds(10)
    };
    private readonly ConcurrentQueue<Trace> trace = new();
    private readonly Dictionary<long, Trace> arrivals = [];
    private readonly Dictionary<long, Mt5LocalReceiptLabel> verified = [];
    private readonly WebApplication server;
    private int ordinal;
    private int requests;
    private Func<HttpContext, Task>? nextResponse;
    private Uri endpoint = null!;

    internal string Identity { get; } = Guid.NewGuid().ToString("N");
    internal string Inbox => inbox.DirectoryPath;
    internal string Checkpoint => Path.Combine(state.DirectoryPath, "checkpoint.json");
    internal Uri Endpoint => endpoint;
    internal int Requests => Volatile.Read(ref requests);
    internal IReadOnlyDictionary<long, Mt5LocalReceiptLabel> Verified => verified;
    internal IReadOnlyDictionary<long, Trace> FirstArrivals => arrivals;
    internal LocalMt5CollectorReceiptReader Reader { get; } = new();

    private Mt5LoopbackReceiptFixture()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
        server = builder.Build();
        server.MapPost("/receipts/" + Identity, async context =>
        {
            Interlocked.Increment(ref requests);
            Record("tcp_request_received", new { context.Connection.Id, RemoteIpAddress = context.Connection.RemoteIpAddress?.ToString() });
            var respond = Interlocked.Exchange(ref nextResponse, null);
            if (respond is null) { context.Response.StatusCode = 409; return; }
            await respond(context);
        });
    }

    internal static async Task<Mt5LoopbackReceiptFixture> StartAsync()
    {
        var fixture = new Mt5LoopbackReceiptFixture();
        try
        {
            await fixture.server.StartAsync();
            fixture.endpoint = new Uri(new Uri(fixture.server.Urls.Single()), "/receipts/" + fixture.Identity);
            if (fixture.endpoint.Host != IPAddress.Loopback.ToString())
                throw new InvalidOperationException("The fixture requires an IPv4 loopback endpoint.");
            fixture.Record("loopback_started", new { fixture.endpoint, fixture.Inbox, Stopwatch.Frequency });
            return fixture;
        }
        catch
        {
            await fixture.DisposeAsync();
            throw;
        }
    }

    internal void Generate(Action<Mt5ReceiptSyntheticFixture> generate)
    {
        generate(source);
        foreach (var file in Directory.GetFiles(source.DirectoryPath, "record-*.json").Order(StringComparer.Ordinal))
        {
            var sequence = long.Parse(Path.GetFileNameWithoutExtension(file).AsSpan(7), CultureInfo.InvariantCulture);
            Record("source_generated", new { sequence, generatedAtUtc = GeneratedAt(sequence),
                receiptSha256 = Mt5ReceiptSyntheticFixture.Hash(file), probeSha256 = Mt5ReceiptSyntheticFixture.Hash(source.ProbePath(sequence)) });
        }
    }

    internal async Task<string> DeliverAsync(long sequence, bool invalidClock = false, bool inconsistentBytes = false)
    {
        var receipt = File.ReadAllBytes(source.RecordPath(sequence));
        var probe = File.ReadAllBytes(source.ProbePath(sequence));
        var wire = new Envelope(Identity, sequence, invalidClock ? "not-a-timestamp" : GeneratedAt(sequence),
            receipt, Hash(receipt), probe, Hash(probe));
        if (inconsistentBytes)
        {
            var updated = new byte[receipt.Length + 1];
            receipt.CopyTo(updated, 0);
            updated[^1] = (byte)' ';
            wire = wire with { Receipt = updated, ReceiptSha256 = Hash(updated) };
        }
        SetResponse(async context =>
        {
            Record("source_delivery", new { wire.Sequence, wire.GeneratedAtUtc, wire.ReceiptSha256, wire.ProbeSha256 });
            await context.Response.WriteAsJsonAsync(wire, Json, context.RequestAborted);
        });
        using var response = await ReceiveAsync(CancellationToken.None);
        response.EnsureSuccessStatusCode();
        var envelope = (await response.Content.ReadFromJsonAsync<Envelope>(Json))!;
        var arrival = Record("received_original_bytes", new { envelope.Sequence, envelope.GeneratedAtUtc,
            envelope.ReceiptSha256, envelope.ProbeSha256 });
        if (envelope.Source != Identity || envelope.Sequence != sequence || envelope.GeneratedAtUtc != GeneratedAt(sequence) ||
            envelope.ReceiptSha256 != Hash(envelope.Receipt) || envelope.ProbeSha256 != Hash(envelope.Probe))
        {
            Record("transport_envelope_rejected", new { sequence });
            return "invalid_envelope";
        }

        var recordPath = inbox.RecordPath(sequence);
        var probePath = inbox.ProbePath(sequence);
        if (File.Exists(recordPath))
        {
            var same = Mt5ReceiptSyntheticFixture.Hash(recordPath) == envelope.ReceiptSha256 &&
                Mt5ReceiptSyntheticFixture.Hash(probePath) == envelope.ProbeSha256;
            Record(same ? "identical_duplicate" : "conflicting_duplicate", new { sequence });
            return same ? "duplicate" : "conflict";
        }

        WriteOnce(probePath, envelope.Probe);
        WriteOnce(recordPath, envelope.Receipt);
        arrivals.Add(sequence, arrival);
        foreach (var record in Reader.Read(Inbox).Records)
        {
            Record("receipt_validation", new { record.FileName, record.Status, record.ReceiptIntegrityValidated,
                record.CompleteNativeSampleObserved, record.Diagnostics });
            if (!record.ReceiptIntegrityValidated || record.Observation is not { } observation ||
                verified.ContainsKey(observation.Metadata.Sequence)) continue;
            var local = Record("first_verified_receipt", new { observation.Metadata.Sequence, observation.RecordSha256,
                FirstWireArrivalOrdinal = arrivals[observation.Metadata.Sequence].Ordinal, VerificationTriggeredBy = arrival.Ordinal });
            verified.Add(observation.Metadata.Sequence,
                new(observation.Metadata.Sequence, observation.RecordSha256!, local.AtHostUtcCandidate));
        }
        return "staged";
    }

    internal async Task DisconnectAsync()
    {
        SetResponse(context =>
        {
            Record("transport_aborted_by_server", new { context.Connection.Id });
            context.Abort();
            return Task.CompletedTask;
        });
        try
        {
            using var response = await ReceiveAsync(CancellationToken.None);
            throw new InvalidOperationException($"Expected TCP interruption, received HTTP {(int)response.StatusCode}.");
        }
        catch (HttpRequestException error)
        {
            Record("transport_failure_observed", new { error.HttpRequestError, error = error.InnerException?.GetType().Name });
        }
    }

    internal Task HoldUntilCancelledAsync(TaskCompletionSource accepted, TaskCompletionSource closed, CancellationToken token)
    {
        SetResponse(async context =>
        {
            Record("transport_stalled", new { context.Connection.Id });
            accepted.TrySetResult();
            try { await Task.Delay(Timeout.InfiniteTimeSpan, context.RequestAborted); }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                Record("stalled_connection_closed", new { context.Connection.Id });
                closed.TrySetResult();
            }
        });
        return AwaitCancelledRequestAsync(token);
    }

    private async Task AwaitCancelledRequestAsync(CancellationToken token)
    {
        try
        {
            using var response = await ReceiveAsync(token);
            throw new InvalidOperationException($"Expected a cancelled transport read, received HTTP {(int)response.StatusCode}.");
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            Record("client_transport_cancelled", new { });
            throw;
        }
    }

    private Task<HttpResponseMessage> ReceiveAsync(CancellationToken token) =>
        http.PostAsync(endpoint, null, token);

    private void SetResponse(Func<HttpContext, Task> response)
    {
        if (Interlocked.CompareExchange(ref nextResponse, response, null) is not null)
            throw new InvalidOperationException("A loopback response is already pending.");
    }

    internal void Save(string name, object value) =>
        File.WriteAllText(Path.Combine(state.DirectoryPath, name), JsonSerializer.Serialize(value, Json));

    internal void SaveText(string name, string text) => File.WriteAllText(Path.Combine(state.DirectoryPath, name), text);

    internal void Retain(string scenario)
    {
        var directory = Environment.GetEnvironmentVariable("MONEYWAY_NETWORK_QUALIFICATION_EVIDENCE");
        if (string.IsNullOrWhiteSpace(directory)) return;
        var target = Path.Combine(Path.GetFullPath(directory), scenario + "-" + Identity);
        Directory.CreateDirectory(target);
        File.WriteAllLines(Path.Combine(target, "events.ndjson"), trace.OrderBy(row => row.Ordinal)
            .Select(row => JsonSerializer.Serialize(row, Json)));
        foreach (var (kind, path) in new[] { ("generated", source.DirectoryPath), ("received", Inbox), ("reports", state.DirectoryPath) })
        {
            var destination = Path.Combine(target, kind);
            Directory.CreateDirectory(destination);
            foreach (var file in Directory.GetFiles(path))
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));
        }
    }

    internal Trace Record(string name, object detail)
    {
        var row = new Trace(Interlocked.Increment(ref ordinal), Identity, DateTimeOffset.UtcNow,
            Stopwatch.GetTimestamp(), name, detail);
        trace.Enqueue(row);
        return row;
    }

    internal static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    private static string GeneratedAt(long sequence) => SourceEpoch.AddMinutes(sequence).ToString("O", CultureInfo.InvariantCulture);
    private static void WriteOnce(string path, byte[] bytes)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        stream.Write(bytes);
    }

    public async ValueTask DisposeAsync()
    {
        http.Dispose();
        await server.DisposeAsync();
        state.Dispose();
        inbox.Dispose();
        source.Dispose();
    }

    internal sealed record Trace(int Ordinal, string Source, DateTimeOffset AtHostUtcCandidate, long MonotonicTicks, string Event, object Detail);
    private sealed record Envelope(string Source, long Sequence, string GeneratedAtUtc,
        byte[] Receipt, string ReceiptSha256, byte[] Probe, string ProbeSha256);
}
