using System.Diagnostics;
using System.Globalization;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using MoneyWay.Application.MarketData.Receipt;
using MoneyWay.Infrastructure.MarketData.Mt5;

namespace MoneyWay.Worker;

/// <summary>One explicitly requested timestamp, or offline verification. No Worker host/checkpoint/admission hooks.</summary>
public sealed class Mt5TimestampWitnessCommand
{
    private const string Usage = "mt5-timestamp-witness --source <absolute-directory> --through-sequence <N> --through-sha256 <hash> "
        + "--record <record-N.json> --record-sha256 <hash> --probe-sha256 <hash> --tsa <reviewed-uri> --timeout-seconds <1..30> "
        + "--trust-root <absolute-DER-file> --output <new-absolute-directory-outside-source-and-git> "
        + "[--revocation-mode <offline|online>] [--verify-bundle <existing-absolute-directory>] [--crl-directory <absolute-directory>] "
        + "[--timeframe <M1|M5|H1|H4> --native-open-raw <integer> (offline bundle only)]";
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, WriteIndented = true };

    public Task<int> ExecuteAsync(IReadOnlyList<string> args, TextWriter output, TextWriter error)
        => ExecuteAsync(args, output, error, emissionProfile: null);

    internal async Task<int> ExecuteAsync(IReadOnlyList<string> args, TextWriter output, TextWriter error,
        Rfc3161EmissionProfile? emissionProfile)
    {
        if (args.Count == 2 && args[1] == "--help") { output.WriteLine(Usage); return 0; }
        try
        {
            var options = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var i = 1; i < args.Count; i += 2)
                if (i + 1 == args.Count || args[i] is not ("--source" or "--through-sequence" or "--through-sha256"
                    or "--record" or "--record-sha256" or "--probe-sha256" or "--tsa" or "--timeout-seconds"
                    or "--trust-root" or "--output" or "--revocation-mode" or "--verify-bundle" or "--crl-directory"
                    or "--timeframe" or "--native-open-raw") || !options.TryAdd(args[i], args[i + 1]))
                    throw new ArgumentException();
            string Required(string name) => options.TryGetValue(name, out var value) ? value : throw new ArgumentException();
            string Absolute(string name) => Path.IsPathFullyQualified(Required(name)) ? Path.GetFullPath(Required(name)) : throw new ArgumentException();
            var source = Absolute("--source"); var destination = Absolute("--output");
            var endpoint = new Uri(Required("--tsa"));
            var timeout = int.Parse(Required("--timeout-seconds"), CultureInfo.InvariantCulture);
            var online = options.GetValueOrDefault("--revocation-mode", "offline") switch
            { "online" => true, "offline" => false, _ => throw new ArgumentException() };
            var offline = options.ContainsKey("--verify-bundle");
            var bindObservation = options.ContainsKey("--timeframe") || options.ContainsKey("--native-open-raw");
            if (emissionProfile is not null && !bindObservation)
                throw new ArgumentException("An emission profile requires an exact offline observation binding.");
            var nativeOpen = 0L;
            if (bindObservation && (!offline || online || options.GetValueOrDefault("--timeframe") is not ("M1" or "M5" or "H1" or "H4")
                || !long.TryParse(options.GetValueOrDefault("--native-open-raw"), NumberStyles.None, CultureInfo.InvariantCulture, out nativeOpen)))
                throw new ArgumentException("Observation binding requires an offline bundle and one native candle selector.");
            if (!Rfc3161WitnessTransport.SupportedEndpoint(endpoint) || timeout is < 1 or > 30) throw new ArgumentException();
            GuardDestination(source, destination);
            var crlDirectory = bindObservation && options.ContainsKey("--crl-directory") ? Absolute("--crl-directory") : null;
            if (bindObservation)
            {
                GuardDestination(Absolute("--verify-bundle"), destination);
                if (crlDirectory is not null) GuardDestination(crlDirectory, destination);
            }
            using var root = X509CertificateLoader.LoadCertificate(ReadBounded(Absolute("--trust-root"), 16384));
            var rootPin = emissionProfile?.RootSha256 ?? Rfc3161WitnessVerifier.DigiCertRootSha256;
            if (Mt5TimestampManifest.Hash(root.RawData) != rootPin)
                throw new ArgumentException("Trust anchor not in reviewed profile.");
            var sequence = long.Parse(Required("--through-sequence"), CultureInfo.InvariantCulture);
            if (bindObservation && sequence == 0) throw new ArgumentException("Observation binding requires a nonempty prefix.");
            var boundary = new Mt5ReceiptPrefixBoundary(sequence, Required("--through-sha256"));
            var batch = new LocalMt5CollectorReceiptReader().ReadPrefix(source, boundary);
            var prefix = ValidatedMt5ReceiptPrefix.Select(batch, boundary).Prefix;
            if (prefix is null) { error.WriteLine("validated_prefix_unavailable_no_request_sent"); return 3; }
            var manifest = Mt5TimestampManifest.Create(prefix, Required("--record"), Required("--record-sha256"), Required("--probe-sha256"));
            byte[] request; byte[] response; Rfc3161TransportResult? transport = null;
            if (offline)
            {
                if (online) throw new ArgumentException("Offline bundle verification cannot enable network revocation.");
                var original = Absolute("--verify-bundle");
                if (!ReadBounded(Path.Combine(original, "manifest.json"), 8192).AsSpan().SequenceEqual(manifest))
                    throw new ArgumentException("Retained manifest differs from validated source subject.");
                request = ReadBounded(Path.Combine(original, "request.tsq"), 8192);
                response = ReadBounded(Path.Combine(original, "response.tsr"), Rfc3161WitnessVerifier.MaxResponseBytes);
            }
            else { request = Rfc3161WitnessVerifier.CreateRequest(manifest); response = []; }

            if (bindObservation)
            {
                var receipt = prefix.Records.Single(r => r.FileName == Required("--record"));
                var acquisition = receipt.Observation!;
                var frame = acquisition.Timeframes.SingleOrDefault(f => f.Timeframe == Required("--timeframe"));
                var candle = frame?.Bars.SingleOrDefault(b => b.OpenTimeNative.Raw == nativeOpen);
                if (acquisition.EvidenceKind != Mt5ReceiptEvidenceKind.AcquisitionSnapshot || candle is null)
                {
                    error.WriteLine("exact_native_candle_not_in_selected_pair");
                    return 3;
                }
                var metadata = acquisition.Metadata;
                var observation = new Mt5TemporalObservationIdentity(prefix.DirectoryScope, boundary, prefix.EvidenceManifestSha256,
                    new(acquisition.Company, acquisition.Server, acquisition.NativeSymbol, acquisition.Demo),
                    new(acquisition.RecordFile, acquisition.RecordSha256, metadata.Sequence, metadata.RunId, metadata.PollSequence, metadata.Event),
                    metadata.ProbeFile!, metadata.ProbeSha256!, frame!.Timeframe, frame.PeriodSeconds, candle);
                var verification = Rfc3161WitnessVerifier.Verify(manifest, request, response,
                    emissionProfile?.PolicyOid ?? Rfc3161WitnessVerifier.DigiCertPolicy);
                var path = Rfc3161WitnessVerifier.VerifyChainCore(verification, root, rootPin, false,
                    Math.Min(timeout, 5), checkPlatformRevocation: false);
                Directory.CreateDirectory(destination);
                // Reserve the report before writing any derived CRL files, so concurrent runs cannot mix outputs.
                using var report = new FileStream(Path.Combine(destination, "observation-binding.json"), FileMode.CreateNew, FileAccess.Write, FileShare.None);
                var emission = emissionProfile is null ? new Rfc3161EmissionAssessment("quantitative_profile_not_approved")
                    : await Rfc3161EmissionIntervalVerifier.VerifyAsync(emissionProfile, verification, path, crlDirectory, destination, timeout);
                var revocation = emissionProfile is null && crlDirectory is not null
                    ? await Rfc3161ArchivedRevocation.VerifyAsync(verification, path, crlDirectory, destination, timeout)
                    : emission.Revocation;
                var diagnostic = new
                {
                    Schema = "moneyway.mt5-temporal-witness-observation-binding",
                    Version = 1,
                    DiagnosticOnly = true,
                    ObservationBinding = "exact_native_observation_in_validated_pair",
                    Observation = observation,
                    ReceiptStatus = receipt.Status.ToString(),
                    receipt.CompleteNativeSampleObserved,
                    ManifestPairCoverage = "exact_reconstructed_manifest",
                    ManifestSchema = "moneyway.mt5-receipt-pair-timestamp-subject",
                    ManifestVersion = 1,
                    ManifestSha256 = Mt5TimestampManifest.Hash(manifest),
                    RequestSha256 = Mt5TimestampManifest.Hash(request),
                    ResponseSha256 = Mt5TimestampManifest.Hash(response),
                    verification.RequestLinked,
                    verification.SignatureVerified,
                    verification.PolicyRecognized,
                    verification.SignerSubject,
                    verification.SignerIssuer,
                    verification.SignerSha256,
                    SignedTime = verification.SignedTime is { } time ? new
                    {
                        time.OriginalGenTime, time.GenTime, time.FractionalSecondDigits,
                        time.AccuracyMicroseconds, time.PolicyOid, time.SerialHex, time.Ordering
                    } : null,
                    verification.Diagnostics,
                    path.PathToPinnedAnchor,
                    PinnedRootSha256 = rootPin,
                    PinnedPathCertificateSha256 = path.PathToPinnedAnchor
                        ? path.ChainCertificates.Select(der => Mt5TimestampManifest.Hash(der)).ToArray() : [],
                    ArchivedRevocation = revocation,
                    ArchivedRevocationStatus = revocation?.Status ?? (crlDirectory is null
                        ? "archived_revocation_evidence_not_supplied" : "archived_revocation_not_evaluated"),
                    WitnessTimeUncertainty = emission.Interval is null ? "unresolved" : "bounded_for_emission",
                    WitnessEmission = emission,
                    AuthorizedUtcInterval = (object?)null,
                    ProviderAuthenticity = "unresolved",
                    AuthenticatedPublication = "unresolved",
                    NativeUtcMapping = "unresolved",
                    ProviderFinality = "unresolved",
                    HistoricalUtcAvailability = "unresolved",
                    AtomicMultiTimeframeSnapshot = "unresolved",
                    SelectionIntervalPropagation = "unresolved",
                    OverallUtcUncertainty = "unresolved",
                    WindowsClockAuthenticated = false,
                    Mt5NativeUtcAuthenticated = false,
                    CanonicalUtcConversionAuthorized = false,
                    UtcConversionAuthenticated = false,
                    ConservativeAvailableByUtc = (DateTimeOffset?)null,
                    TemporalAdmissionSupported = false,
                    CanonicalReady = false,
                    CanonicalAdmissionPermitted = false,
                    OperationalSignal = false
                };
                JsonSerializer.Serialize(report, diagnostic, Json);
                report.Flush(true);
                output.WriteLine(JsonSerializer.Serialize(diagnostic, Json));
                return verification.RequestLinked && verification.SignatureVerified && verification.PolicyRecognized
                    && verification.Diagnostics.Count == 0 && (emissionProfile is null || emission.Interval is not null) ? 0 : 3;
            }

            Directory.CreateDirectory(destination);
            Write("manifest.json", manifest); Write("request.tsq", request); Write("trust-root.cer", root.RawData);
            WriteJson("intent.json", new
            {
                Endpoint = endpoint.AbsoluteUri,
                Offline = offline,
                TimeoutSeconds = timeout,
                Attempts = offline ? 0 : 1,
                DigestOnlyTransmission = true,
                Record = Required("--record"),
                prefix.Boundary,
                SourceValidationBeforeRequestCounter = Stopwatch.GetTimestamp(),
                CounterFrequency = Stopwatch.Frequency,
                OrderingEvidence = "local_instrumentation_not_independently_attested",
                RevocationMode = online ? "online" : "offline"
            });
            if (!offline)
            {
                transport = await Rfc3161WitnessTransport.SendAsync(endpoint, request, timeout);
                response = transport.Response;
                WriteJson("transport.json", new
                {
                    transport.HttpStatus,
                    transport.ContentType,
                    transport.StartedCounter,
                    transport.FinishedCounter,
                    transport.CounterFrequency,
                    transport.Error,
                    ResponseBytes = response.Length
                });
            }
            Write("response.tsr", response);
            var protocol = Rfc3161WitnessVerifier.Verify(manifest, request, response);
            if (protocol.TokenDer is { } token) Write("token.p7s", token);
            for (var i = 0; i < protocol.Certificates.Count; i++) Write($"token-certificate-{i}.cer", protocol.Certificates[i]);
            var chain = Rfc3161WitnessVerifier.VerifyChain(protocol, root, online, Math.Min(timeout, 5));
            for (var i = 0; i < chain.ChainCertificates.Count; i++) Write($"chain-certificate-{i}.cer", chain.ChainCertificates[i]);
            var archived = options.ContainsKey("--crl-directory")
                ? await Rfc3161ArchivedRevocation.VerifyAsync(protocol, chain, Absolute("--crl-directory"), destination, timeout) : null;
            WriteJson("verification.json", new
            {
                Schema = "moneyway.mt5-rfc3161-witness",
                Version = 1,
                ManifestSha256 = Mt5TimestampManifest.Hash(manifest),
                RequestSha256 = Mt5TimestampManifest.Hash(request),
                ResponseSha256 = Mt5TimestampManifest.Hash(response),
                protocol.RequestLinked,
                protocol.SignatureVerified,
                protocol.PolicyRecognized,
                protocol.ResponseStatusSuccessful,
                protocol.NonceMatched,
                protocol.MessageImprintMatched,
                protocol.HashAlgorithmMatched,
                protocol.EssCertificateBindingVerified,
                protocol.TsaEkuAndSignerValidityVerified,
                protocol.SignerSubject,
                protocol.SignerIssuer,
                protocol.SignerSha256,
                protocol.SignedTime,
                protocol.Diagnostics,
                chain.PathToPinnedAnchor,
                chain.PlatformChainAndRevocationPassed,
                PlatformRevocationStatus = chain.RevocationStatus,
                RevocationStatus = archived?.Status ?? chain.RevocationStatus,
                chain.ChainStatuses,
                IndependentRevocationEvidenceRetained = archived?.Verified == true,
                CompleteTrustValidation = archived?.Verified == true,
                ArchivedRevocation = archived,
                TsaUtcUncertainty = "unresolved",
                AuthorizedUtcInterval = (object?)null,
                LocalPublicationLink = "local_instrumentation_not_independently_attested",
                HistoricalUtcAvailability = "unresolved",
                ProviderClosure = "unresolved",
                AtomicMultiTimeframeSnapshot = "unresolved",
                SelectionIntervalPropagation = "unresolved",
                OverallUtcUncertainty = "unresolved",
                WindowsClockAuthenticated = false,
                Mt5NativeUtcAuthenticated = false,
                CanonicalUtcConversionAuthorized = false,
                UtcConversionAuthenticated = false,
                CanonicalReady = false,
                TemporalAdmissionSupported = false,
                Runtime = Environment.Version.ToString(),
                CryptoLibraryVersion = FileVersionInfo.GetVersionInfo(typeof(System.Security.Cryptography.Pkcs.Rfc3161TimestampToken).Assembly.Location).FileVersion,
                Offline = offline
            });
            WriteJson("artifacts.json", Directory.GetFiles(destination).Order(StringComparer.Ordinal).Select(p => new
            { Name = Path.GetFileName(p), Bytes = new FileInfo(p).Length, Sha256 = Mt5TimestampManifest.Hash(File.ReadAllBytes(p)) }).ToArray());
            foreach (var artifact in Directory.GetFiles(destination)) File.SetAttributes(artifact, FileAttributes.ReadOnly);
            output.WriteLine(JsonSerializer.Serialize(new
            {
                Bundle = destination,
                InventorySha256 = Mt5TimestampManifest.Hash(File.ReadAllBytes(Path.Combine(destination, "artifacts.json"))),
                protocol.RequestLinked,
                protocol.SignatureVerified,
                chain.PathToPinnedAnchor,
                RevocationStatus = archived?.Status ?? chain.RevocationStatus,
                CompleteTrustValidation = archived?.Verified == true,
                TsaUtcUncertainty = "unresolved",
                CanonicalReady = false
            }, Json));
            // Exit 0 denotes request-linked cryptographic verification; trust and uncertainty have separate report fields.
            return protocol.SignatureVerified && protocol.RequestLinked ? 0 : 3;

            void Write(string name, byte[] bytes)
            {
                var path = Path.Combine(destination, name);
                using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { file.Write(bytes); file.Flush(true); }
                File.SetAttributes(path, FileAttributes.ReadOnly);
            }
            void WriteJson(string name, object value) => Write(name, JsonSerializer.SerializeToUtf8Bytes(value, Json));
        }
        catch (Exception e) when (e is ArgumentException or FormatException or OverflowException or System.Security.Cryptography.CryptographicException)
        { error.WriteLine("invalid_subject_arguments_or_trust_profile\n" + Usage); return 2; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { error.WriteLine("evidence_io_unavailable_preserve_partial_bundle_do_not_retry_automatically"); return 4; }
    }

    private static byte[] ReadBounded(string path, int maximum)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (file.Length > maximum) throw new ArgumentException("Evidence file exceeds bound.");
        var bytes = new byte[checked((int)file.Length)]; file.ReadExactly(bytes); return bytes;
    }

    private static void GuardDestination(string source, string destination)
    {
        if (Directory.Exists(destination) || File.Exists(destination)) throw new IOException("Output already exists.");
        var relative = Path.GetRelativePath(source, destination);
        if (!Path.IsPathRooted(relative) && relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            throw new ArgumentException("Output must be outside source.");
        for (DirectoryInfo? p = new(destination); p is not null; p = p.Parent)
            if (p.Exists && (p.Attributes.HasFlag(FileAttributes.ReparsePoint) || Directory.Exists(Path.Combine(p.FullName, ".git"))
                || File.Exists(Path.Combine(p.FullName, ".git")))) throw new ArgumentException("Unsafe evidence output path.");
    }
}
