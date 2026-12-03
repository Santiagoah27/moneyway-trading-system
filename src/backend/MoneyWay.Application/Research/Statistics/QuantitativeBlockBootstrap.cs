using System.Buffers.Binary;
using System.Security.Cryptography;

namespace MoneyWay.Application.Research.Statistics;

public sealed record ResearchBootstrapSettings(int BlockLength, int Replicates, ulong Seed, decimal Alpha, decimal NullSessionR);
public sealed record ResearchInterval(decimal Lower, decimal Upper);
public sealed record ResearchBootstrapMetric(decimal? Point, ResearchInterval? TwoSided, ResearchInterval? OneSidedBounds,
    int ValidReplicates, int UndefinedReplicates, bool Degenerate, decimal? UpperTailP);
public sealed record ResearchBootstrapEstimates(ResearchBootstrapMetric SessionExpectancy,
    ResearchBootstrapMetric ProfitFactor, ResearchBootstrapMetric Drawdown);
public sealed record ResearchBootstrapReport(ResearchSeriesIdentity Identity, ResearchBootstrapSettings Settings,
    string IndexGenerator, string StartsSha256, ResearchBootstrapEstimates Gross, ResearchBootstrapEstimates? Net);

public sealed class ResearchBlockPlan
{
    private readonly int[] starts;
    public ResearchBootstrapSettings Settings { get; }
    public int SessionCount => SessionDates.Count;
    public IReadOnlyList<DateOnly> SessionDates { get; }
    public string IndexGenerator { get; }
    public string StartsSha256 { get; }
    internal int DrawsPerReplicate => 1 + (SessionCount - 1) / Settings.BlockLength;

    private ResearchBlockPlan(ResearchBootstrapSettings settings, DateOnly[] dates, string generator, int[] draws)
    {
        Settings = settings;
        SessionDates = Array.AsReadOnly(dates);
        IndexGenerator = generator;
        starts = draws;
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Span<byte> bytes = stackalloc byte[4];
        foreach (var start in starts)
        {
            BinaryPrimitives.WriteInt32LittleEndian(bytes, start);
            hash.AppendData(bytes);
        }
        StartsSha256 = Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    public static ResearchBlockPlan FromStarts(ResearchBootstrapSettings settings, IEnumerable<DateOnly> sessionDates,
        string generator, IEnumerable<int> starts)
    {
        var dates = Validate(settings, sessionDates);
        ArgumentException.ThrowIfNullOrWhiteSpace(generator);
        var draws = starts.ToArray();
        var expected = checked(settings.Replicates * (1 + (dates.Length - 1) / settings.BlockLength));
        if (draws.Length != expected || draws.Any(i => i < 0 || i > dates.Length - settings.BlockLength))
            throw new ArgumentException("Expected one valid start per non-circular block draw.", nameof(starts));
        return new(settings, dates, generator, draws);
    }

    // Cross-platform fixture generator. Protocol V2 uses externally pinned NumPy PCG64 draws.
    public static ResearchBlockPlan Generate(ResearchBootstrapSettings settings, IEnumerable<DateOnly> sessionDates)
    {
        var dates = Validate(settings, sessionDates);
        var draws = new int[checked(settings.Replicates * (1 + (dates.Length - 1) / settings.BlockLength))];
        var bound = (ulong)(dates.Length - settings.BlockLength + 1);
        var threshold = unchecked(0UL - bound) % bound;
        Span<byte> input = stackalloc byte[16];
        Span<byte> digest = stackalloc byte[32];
        BinaryPrimitives.WriteUInt64LittleEndian(input, settings.Seed);
        ulong counter = 0;
        for (var i = 0; i < draws.Length; i++)
        {
            ulong value;
            do
            {
                BinaryPrimitives.WriteUInt64LittleEndian(input[8..], counter++);
                SHA256.HashData(input, digest);
                value = BinaryPrimitives.ReadUInt64LittleEndian(digest);
            } while (value < threshold);
            draws[i] = (int)(value % bound);
        }
        return new(settings, dates, "SHA256-Counter-LE-v1", draws);
    }

    private static DateOnly[] Validate(ResearchBootstrapSettings settings, IEnumerable<DateOnly> sessionDates)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var dates = sessionDates.ToArray();
        if (settings.BlockLength < 1 || settings.BlockLength > dates.Length || settings.Replicates < 1 ||
            settings.Alpha <= 0 || settings.Alpha >= 0.5m ||
            dates.Zip(dates.Skip(1)).Any(pair => pair.First >= pair.Second))
            throw new ArgumentException("Block settings and strictly chronological market dates are required.");
        return dates;
    }

    internal int Start(int replicate, int block) => starts[replicate * DrawsPerReplicate + block];
}

public static class QuantitativeBlockBootstrap
{
    public static ResearchBootstrapReport Evaluate(ResearchSeriesIdentity identity, IEnumerable<ResearchSession> sessions,
        ResearchBlockPlan plan)
    {
        QuantitativeSessionMetrics.ValidateIdentity(identity);
        ArgumentNullException.ThrowIfNull(plan);
        var prepared = QuantitativeSessionMetrics.Prepare(sessions);
        var market = prepared.Rows.Where(row => row.Session.State != ResearchSessionState.MarketClosed).ToArray();
        if (!market.Select(row => row.Session.Date).SequenceEqual(plan.SessionDates))
            throw new ArgumentException("All market dates, including unavailable dates, must match the shared plan.", nameof(sessions));

        var gross = new Samples();
        var net = prepared.NetUnavailable ? null : new Samples();
        var sampled = new QuantitativeSessionMetrics.Row[market.Length];
        for (var replicate = 0; replicate < plan.Settings.Replicates; replicate++)
        {
            var written = 0;
            for (var draw = 0; draw < plan.DrawsPerReplicate; draw++)
            {
                var count = Math.Min(plan.Settings.BlockLength, sampled.Length - written);
                Array.Copy(market, plan.Start(replicate, draw), sampled, written, count);
                written += count;
            }
            gross.Add(QuantitativeSessionMetrics.Metrics(sampled, net: false));
            net?.Add(QuantitativeSessionMetrics.Metrics(sampled, net: true));
        }
        return new(identity, plan.Settings, plan.IndexGenerator, plan.StartsSha256,
            gross.Report(QuantitativeSessionMetrics.Metrics(market, net: false), plan.Settings),
            net?.Report(QuantitativeSessionMetrics.Metrics(market, net: true), plan.Settings));
    }

    private sealed class Samples
    {
        private readonly List<decimal> expectancy = [];
        private readonly List<decimal> profitFactor = [];
        private readonly List<decimal> drawdown = [];

        internal void Add(ResearchReturnMetrics metrics)
        {
            if (metrics.SessionExpectancyR is { } mean) expectancy.Add(mean);
            if (metrics.ProfitFactor is { } pf) profitFactor.Add(pf);
            if (metrics.MaximumDrawdownR is { } dd) drawdown.Add(dd);
        }

        internal ResearchBootstrapEstimates Report(ResearchReturnMetrics point, ResearchBootstrapSettings settings) => new(
            Bounds(point.SessionExpectancyR, expectancy, settings, settings.NullSessionR),
            Bounds(point.ProfitFactor, profitFactor, settings),
            Bounds(point.MaximumDrawdownR, drawdown, settings));
    }

    private static ResearchBootstrapMetric Bounds(decimal? point, List<decimal> values, ResearchBootstrapSettings settings,
        decimal? nullValue = null)
    {
        values.Sort();
        var undefined = settings.Replicates - values.Count;
        var degenerate = values.Count > 0 && values[0] == values[^1];
        if (point is not { } estimate || values.Count == 0 || degenerate)
            return new(point, null, null, values.Count, undefined, degenerate, null);
        var alpha = settings.Alpha;
        ResearchInterval Basic(decimal tail) => new(2 * estimate - Quantile(1 - tail), 2 * estimate - Quantile(tail));
        decimal Quantile(decimal p) => values[(int)decimal.Ceiling(values.Count * p) - 1];
        decimal? p = nullValue is { } h && undefined == 0
            ? (1m + values.Count(value => value - estimate >= estimate - h)) / (1m + settings.Replicates)
            : null;
        return new(point, Basic(alpha / 2), Basic(alpha), values.Count, undefined, false, p);
    }
}
