using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using MoneyWay.Domain.MarketData;
using MoneyWay.Application.Research.Nasdaq;
using static MoneyWay.Application.Research.Nasdaq.NasdaqStructuralResumption;

// Fixed private Development archive. No configurable instruments, populations or trading endpoints.
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const string custody = "0d32328020ffd2aa9c04fdcbbc6993f6ef70b392e354b47fff64082fb3fc928b";
const string calendar = "56a5ebce37a7ee1fae84a601f242767d83d596784d7dc5120c71c17ae0ea8016";
const string archive = "C:/MoneyWay/session/nq-raw-archive-v1-766daee3/";
const string vault = "C:/MoneyWay/session/nq-internal-pivot-reclaim-v1-c067a9cd/";
static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
if (args.Length != 2 || args[0] is not ("primary" or "repeat") ||
    Hash(File.ReadAllBytes(vault + "freeze.json")) != args[1] ||
    !File.Exists(vault + args[0] + ".started")) throw new InvalidOperationException("Run binding");
var index = File.ReadAllBytes(archive + "custody-index.json");
var schedule = File.ReadAllText("docs/research/nasdaq-jforex-temporal-stage-a-results-v1/c2-c4-proposal.tsv")
    .ReplaceLineEndings("\n");
if (Hash(index) != custody || Hash(System.Text.Encoding.UTF8.GetBytes(schedule)) != calendar)
    throw new InvalidDataException("Custody or calendar mismatch");
using var doc = JsonDocument.Parse(index);
var hashes = doc.RootElement.GetProperty("quarantine");
var days = schedule.TrimEnd().Split('\n').Skip(1).Select(line => DateOnly.ParseExact(line[..10], "yyyy-MM-dd")).ToArray();
if (days.Length != 782 || !days.SequenceEqual(days.Distinct().Order())) throw new InvalidDataException("Membership");
using var output = new StreamWriter(new FileStream(vault + args[0] + ".jsonl", FileMode.CreateNew, FileAccess.Write));
var current = 0;
var expected = DateTimeOffset.FromUnixTimeMilliseconds(1543694400000);
var session = new List<Pair>();
for (var block = 1; block <= 61; block++)
{
    using var bids = Read("BID");
    using var asks = Read("ASK");
    while (bids.ReadLine() is { } line)
    {
        var ask = asks.ReadLine() ?? throw new InvalidDataException("Missing Ask");
        var local = expected.AddHours(-5);
        if (current < days.Length && DateOnly.FromDateTime(local.Date) == days[current] && local.Hour >= 2)
        {
            session.Add(new(Parse(line), Parse(ask)));
            if (local is { Hour: 23, Minute: 59 })
            {
                if (session.Count != 1320) throw new InvalidDataException("Session size");
                var date = days[current++];
                var trial = NasdaqInternalPivotReclaim.Replay(date, session, expected.AddMinutes(1));
                output.WriteLine(JsonSerializer.Serialize(new
                {
                    date, strategy = NasdaqInternalPivotReclaim.Id, version = NasdaqStructuralResumption.Version, source = Source.Value, instrument = Instrument.Value,
                    zone = "America/Bogota", custody, freeze = args[1], trace = $"{args[1]}/{date:yyyy-MM-dd}", result = trial.Result, pivot = trial.Internal
                }));
                session.Clear();
            }
        }
        expected = expected.AddMinutes(1);
    }
    if (asks.ReadLine() != null) throw new InvalidDataException("Extra Ask");

    StringReader Read(string side)
    {
        var name = $"{block:00}.sealed/{side}.csv";
        var bytes = File.ReadAllBytes(archive + "quarantine/" + name);
        if (Hash(bytes) != hashes.GetProperty(name).GetString()) throw new InvalidDataException("Side digest");
        return new(System.Text.Encoding.ASCII.GetString(bytes));
    }
}
if (current != days.Length || expected.ToUnixTimeMilliseconds() != 1638334800000)
    throw new InvalidDataException("Archive extent");

Candle Parse(string line)
{
    var row = line.Split(',');
    if (row.Length != 6 || long.Parse(row[0]) != expected.ToUnixTimeMilliseconds())
        throw new InvalidDataException("M1 coordinate");
    decimal Number(int i) => decimal.Parse(row[i], NumberStyles.Float);
    return new(Source, Instrument, Minute, expected, expected.AddMinutes(1),
        Number(1), Number(2), Number(3), Number(4), Number(5));
}
