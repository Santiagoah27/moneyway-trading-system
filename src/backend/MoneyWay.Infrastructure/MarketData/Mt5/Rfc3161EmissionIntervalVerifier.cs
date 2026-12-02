using System.Globalization;

namespace MoneyWay.Infrastructure.MarketData.Mt5;

// Profiles are executable trust decisions. This feature registers none in production.
internal sealed record Rfc3161EmissionProfile(string Id, int Version, string PolicyOid, string SignerSha256,
    string RootSha256, DateTimeOffset ValidFromUtc, DateTimeOffset ValidThroughUtc,
    long MaximumAccuracyMicroseconds, string AccuracySource);

internal sealed record Rfc3161UtcEmissionInterval(DateTimeOffset EarliestUtc, DateTimeOffset LatestUtc, bool RoundedOutward);

internal sealed record Rfc3161EmissionAssessment(string Status, Rfc3161EmissionProfile? Profile = null,
    Rfc3161UtcEmissionInterval? Interval = null, long? SignedAccuracyMicroseconds = null,
    long? AppliedAccuracyMicroseconds = null, Rfc3161ArchivedRevocationResult? Revocation = null);

internal static class Rfc3161EmissionIntervalVerifier
{
    internal static async Task<Rfc3161EmissionAssessment> VerifyAsync(Rfc3161EmissionProfile profile,
        Rfc3161ProtocolResult protocol, Rfc3161ChainResult path, string? crlDirectory, string outputDirectory, int timeoutSeconds)
    {
        Rfc3161EmissionAssessment Reject(string reason) => new(reason, profile);

        if (profile.Version < 1 || string.IsNullOrWhiteSpace(profile.Id) || string.IsNullOrWhiteSpace(profile.AccuracySource)
            || profile.MaximumAccuracyMicroseconds <= 0 || profile.ValidFromUtc.Offset != TimeSpan.Zero
            || profile.ValidThroughUtc.Offset != TimeSpan.Zero || profile.ValidFromUtc > profile.ValidThroughUtc)
            return Reject("invalid_profile");
        if (!protocol.RequestLinked || !protocol.SignatureVerified || protocol.SignedTime is not { } signed)
            return Reject("signed_time_unverified");
        if (!protocol.PolicyRecognized || signed.PolicyOid != profile.PolicyOid)
            return Reject("policy_mismatch");
        if (protocol.Diagnostics.Count != 0)
            return Reject("unsupported_timestamp_profile");
        if (protocol.SignerSha256 != profile.SignerSha256 || !path.PathToPinnedAnchor || path.ChainCertificates.Count < 2
            || Mt5TimestampManifest.Hash(path.ChainCertificates[0]) != profile.SignerSha256
            || Mt5TimestampManifest.Hash(path.ChainCertificates[^1]) != profile.RootSha256)
            return Reject("pinned_signer_or_path_mismatch");

        if (!signed.AccuracyPresent)
            return Reject("signed_accuracy_missing");
        var seconds = signed.AccuracySeconds ?? 0;
        var millis = signed.AccuracyMillis ?? 0;
        var micros = signed.AccuracyMicros ?? 0;
        if (seconds < 0 || signed.AccuracyMillis is < 1 or > 999 || signed.AccuracyMicros is < 1 or > 999
            || signed.AccuracyMicroseconds is not > 0)
            return Reject("signed_accuracy_invalid");
        try
        {
            if (checked(seconds * 1_000_000 + millis * 1_000 + micros) != signed.AccuracyMicroseconds)
                return Reject("signed_accuracy_invalid");
        }
        catch (OverflowException) { return Reject("signed_accuracy_invalid"); }
        if (signed.AccuracyMicroseconds > profile.MaximumAccuracyMicroseconds)
            return Reject("signed_accuracy_exceeds_profile");

        var interval = Calculate(signed.OriginalGenTime, profile.MaximumAccuracyMicroseconds);
        if (interval is null)
            return Reject("utc_interval_unrepresentable");
        if (interval.EarliestUtc < profile.ValidFromUtc || interval.LatestUtc > profile.ValidThroughUtc)
            return Reject("emission_interval_outside_profile_validity");
        if (crlDirectory is null)
            return Reject("archived_revocation_evidence_not_supplied");
        var revocation = await Rfc3161ArchivedRevocation.VerifyCoreAsync(protocol, path, crlDirectory, outputDirectory,
            timeoutSeconds, profile.RootSha256, interval);
        return revocation.Verified
            ? new("bounded_emission_interval_verified", profile, interval, signed.AccuracyMicroseconds,
                profile.MaximumAccuracyMicroseconds, revocation)
            : new(revocation.Status, profile, Revocation: revocation);
    }

    // The signed fractional digits can exceed DateTimeOffset precision. Use the original DER text.
    internal static Rfc3161UtcEmissionInterval? Calculate(string genTime, long accuracyMicroseconds)
    {
        if (accuracyMicroseconds <= 0 || genTime.Length < 15 || genTime[^1] != 'Z'
            || !DateTimeOffset.TryParseExact(genTime.AsSpan(0, 14), "yyyyMMddHHmmss", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var wholeSecond))
            return null;
        var fractionalTicks = 0;
        var roundUp = false;
        if (genTime.Length > 15)
        {
            if (genTime[14] != '.' || genTime.Length < 17) return null;
            var fraction = genTime.AsSpan(15, genTime.Length - 16);
            for (var index = 0; index < fraction.Length; index++)
            {
                var digit = fraction[index] - '0';
                if (digit is < 0 or > 9) return null;
                if (index < 7) fractionalTicks = fractionalTicks * 10 + digit;
                else roundUp |= digit != 0;
            }
            for (var index = fraction.Length; index < 7; index++) fractionalTicks *= 10;
        }
        try
        {
            var floor = wholeSecond.AddTicks(fractionalTicks);
            var boundTicks = checked(accuracyMicroseconds * TimeSpan.TicksPerMicrosecond);
            return new(floor.AddTicks(-boundTicks), floor.AddTicks(checked(boundTicks + (roundUp ? 1 : 0))), roundUp);
        }
        catch (Exception ex) when (ex is ArgumentOutOfRangeException or OverflowException)
        { return null; }
    }
}
