using System.Security.Cryptography;
using System.Text.Json;

namespace MoneyWay.Infrastructure.MarketData.Mt5;

// The configured directory is owned by the research Worker and read by the Development API.
public sealed record NasdaqConditionalDemoPublication(string ManifestSha256, string ObserverLaunchSha256, int JournalBytes, string JournalSha256,
    string ReportSha256)
{
    private const int MaxReportBytes = 16 * 1024 * 1024;
    private const string Latest = "latest.json";

    public static NasdaqConditionalDemoPublication Read(string directory) =>
        Parse(ReadFile(Path.Combine(directory, Latest), 4096));

    public static NasdaqConditionalDemoPublication ReadPinnedPointer(string path, string sha256)
    {
        var bytes = ReadFile(path, 4096);
        if (Hash(bytes) != sha256) throw new JsonException("Conditional Demo pointer digest changed.");
        return Parse(bytes);
    }

    private static NasdaqConditionalDemoPublication Parse(byte[] bytes)
    {
        var pointer = JsonSerializer.Deserialize<NasdaqConditionalDemoPublication>(bytes, new JsonSerializerOptions
        {
            AllowDuplicateProperties = false, RespectRequiredConstructorParameters = true
        });
        if (pointer is null || !IsSha256(pointer.ManifestSha256) || !IsSha256(pointer.ObserverLaunchSha256) || !IsSha256(pointer.JournalSha256) ||
            !IsSha256(pointer.ReportSha256) || pointer.JournalBytes is <= 0 or > LocalMt5CollectorReceiptReader.MaxFileBytes)
            throw new JsonException("Invalid conditional Demo publication.");
        return pointer;
    }

    public byte[] ReadReport(string directory) => ReadPinned(Path.Combine(directory, ReportSha256 + ".json"), ReportSha256);

    public void Publish(string directory, byte[] report)
    {
        if (report.Length <= 0 || report.Length > MaxReportBytes)
            throw new IOException("Conditional Demo report exceeds its publication bound.");
        var path = Path.Combine(directory, ReportSha256 + ".json");
        if (!File.Exists(path))
            WriteAtomic(path, report, overwrite: false);
        else
            _ = ReadReport(directory);
        WriteAtomic(Path.Combine(directory, Latest), JsonSerializer.SerializeToUtf8Bytes(this), overwrite: true);
    }

    public static byte[] ReadPinned(string path, string hash)
    {
        var bytes = ReadFile(path, MaxReportBytes);
        if (!Hash(bytes).Equals(hash, StringComparison.OrdinalIgnoreCase))
            throw new JsonException("Conditional Demo report digest changed.");
        return bytes;
    }

    public static string Hash(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    public static bool IsSha256(string? value) => value is { Length: 64 } && value.All(char.IsAsciiHexDigit);

    private static byte[] ReadFile(string path, int maximum)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
        if (file.Length <= 0 || file.Length > maximum) throw new JsonException("Invalid conditional Demo file size.");
        var bytes = new byte[file.Length];
        file.ReadExactly(bytes);
        if (file.ReadByte() != -1) throw new JsonException("Conditional Demo file changed while reading.");
        return bytes;
    }

    private static void WriteAtomic(string path, byte[] bytes, bool overwrite)
    {
        var pending = path + "." + Guid.NewGuid().ToString("N") + ".pending";
        try
        {
            using (var file = new FileStream(pending, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                file.Write(bytes);
                file.Flush(true);
            }
            File.Move(pending, path, overwrite);
        }
        finally
        {
            File.Delete(pending);
        }
    }
}
