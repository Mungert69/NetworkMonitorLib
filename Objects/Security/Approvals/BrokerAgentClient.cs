using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using NetworkMonitor.Connection;

namespace NetworkMonitor.Security;

public sealed class BrokerAgentIdentity
{
    private readonly ECDsa _key;

    public BrokerAgentIdentity(string keyPath, ILogger logger)
    {
        var fullPath = Path.GetFullPath(string.IsNullOrWhiteSpace(keyPath)
            ? Path.Combine(Environment.CurrentDirectory, "broker-agent-key.pem")
            : keyPath);
        var dir = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(dir)) Directory.CreateDirectory(dir);

        if (File.Exists(fullPath))
        {
            _key = ECDsa.Create();
            _key.ImportFromPem(File.ReadAllText(fullPath));
        }
        else
        {
            _key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            File.WriteAllText(fullPath, _key.ExportPkcs8PrivateKeyPem());
            if (OperatingSystem.IsLinux())
            {
                try { File.SetUnixFileMode(fullPath, UnixFileMode.UserRead | UnixFileMode.UserWrite); }
                catch (Exception ex) { logger.LogWarning(ex, "Unable to set private permissions on broker agent key."); }
            }
        }

        PublicKeyPem = _key.ExportSubjectPublicKeyInfoPem();
    }

    public string PublicKeyPem { get; }

    public string SignBase64(string payload)
    {
        var signature = _key.SignData(
            Encoding.UTF8.GetBytes(payload),
            HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        return Convert.ToBase64String(signature);
    }
}

public static class BrokerAssertionProtocol
{
    public static string BuildCheckPayload(string agentId, string requestId, string nonce, long timestampUnix) =>
        $"v1\n{agentId}\n{requestId}\n{nonce}\n{timestampUnix}";

    public static string BuildAssertionPayload(
        string requestId,
        string agentId,
        string userId,
        string sessionId,
        long authenticatedAtUnix,
        long expiresAtUnix,
        long issuedAtUnix,
        string nonce) =>
        $"v1\n{requestId}\n{agentId}\n{userId}\n{sessionId}\n{authenticatedAtUnix}\n{expiresAtUnix}\n{issuedAtUnix}\n{nonce}";

    public static bool VerifyEcdsaP256(string publicKeyPem, string payload, string signatureBase64)
    {
        try
        {
            using var ecdsa = ECDsa.Create();
            ecdsa.ImportFromPem(publicKeyPem);
            return ecdsa.VerifyData(
                Encoding.UTF8.GetBytes(payload),
                Convert.FromBase64String(signatureBase64),
                HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        }
        catch
        {
            return false;
        }
    }
}

public interface IBrokerAgentRegistrationService
{
    Task RegisterIfConfiguredAsync(string? bearerToken = null, CancellationToken cancellationToken = default);
}

public sealed class BrokerAgentClient : IBrokerAgentRegistrationService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly ISecuritySettingsStore _store;
    private readonly BrokerAgentIdentity _identity;
    private readonly NetConnectConfig _netConfig;
    private readonly ILogger<BrokerAgentClient> _logger;
    private readonly HttpClient _httpClient;
    private readonly SemaphoreSlim _registrationLock = new(1, 1);
    private readonly SemaphoreSlim _keyLock = new(1, 1);
    private readonly Dictionary<string, string> _brokerKeys = new(StringComparer.Ordinal);
    private DateTimeOffset _brokerKeysFetchedAt = DateTimeOffset.MinValue;
    private DateTimeOffset _lastRegistrationAttempt = DateTimeOffset.MinValue;

    public BrokerAgentClient(
        ISecuritySettingsStore store,
        BrokerAgentIdentity identity,
        NetConnectConfig netConfig,
        ILogger<BrokerAgentClient> logger,
        HttpClient? httpClient = null)
    {
        _store = store;
        _identity = identity;
        _netConfig = netConfig;
        _logger = logger;
        _httpClient = httpClient ?? new HttpClient();
    }

    private string EffectiveAgentId(string? fallback = null)
    {
        if (!string.IsNullOrWhiteSpace(_netConfig.AppID)) return _netConfig.AppID.Trim();
        return (fallback ?? string.Empty).Trim();
    }

    public async Task RegisterIfConfiguredAsync(string? bearerToken = null, CancellationToken cancellationToken = default)
    {
        var settings = await _store.GetAsync(cancellationToken).ConfigureAwait(false);
        if (settings.Level != SecurityLevel.High && settings.Level != SecurityLevel.Extreme)
        {
            _logger.LogDebug(
                "Broker agent registration skipped because Security:Level is {Level}.",
                settings.Level);
            return;
        }

        var high = settings.HighAuth;
        if (high == null || string.IsNullOrWhiteSpace(high.BrokerUrl))
        {
            _logger.LogDebug("Broker agent registration skipped because Security:HighAuth:BrokerUrl is not configured.");
            return;
        }

        var agentId = EffectiveAgentId();
        if (string.IsNullOrWhiteSpace(agentId))
        {
            _logger.LogWarning("Broker registration skipped because the agent AppID is empty.");
            return;
        }

        var token = bearerToken;
        if (string.IsNullOrWhiteSpace(token))
        {
            token = _netConfig.LocalSystemUrl?.RabbitPassword ?? _netConfig.RabbitPassword;
        }
        var enrollmentKey = ResolveSecret(high.EnrollmentKey);
        if (string.IsNullOrWhiteSpace(token) && string.IsNullOrWhiteSpace(enrollmentKey))
        {
            _logger.LogWarning("Broker registration skipped: no FusionAuth bearer token or enrollment key is configured.");
            return;
        }

        await _registrationLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            _lastRegistrationAttempt = DateTimeOffset.UtcNow;
            var baseUrl = high.BrokerUrl.TrimEnd('/');
            using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/v1/agents/register");
            var body = new
            {
                agentId,
                ownerUserId = _netConfig.Owner ?? string.Empty,
                publicKeyPem = _identity.PublicKeyPem
            };
            request.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");
            if (!string.IsNullOrWhiteSpace(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            if (!string.IsNullOrWhiteSpace(enrollmentKey))
            {
                request.Headers.TryAddWithoutValidation("X-Broker-Enrollment-Key", enrollmentKey);
            }

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(ClampTimeout(high.TimeoutSeconds)));
            using var response = await _httpClient.SendAsync(request, timeoutCts.Token).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                var responseBody = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                _logger.LogWarning("Broker agent registration failed with status {Status}: {Body}", (int)response.StatusCode, responseBody);
                return;
            }

            _logger.LogInformation("Registered agent {AgentId} with broker {BrokerUrl}.", agentId, baseUrl);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Broker agent registration failed.");
        }
        finally
        {
            _registrationLock.Release();
        }
    }

    public async Task<SenderAuthenticationResult> CheckAsync(
        SensitiveOperationRequest operationRequest,
        CancellationToken cancellationToken = default)
    {
        var settings = await _store.GetAsync(cancellationToken).ConfigureAwait(false);
        var high = settings.HighAuth;
        if (high == null || string.IsNullOrWhiteSpace(high.BrokerUrl))
        {
            _logger.LogWarning("High sender authentication failed: Security:HighAuth:BrokerUrl is not configured.");
            return SenderAuthenticationResult.NotAvailable;
        }

        var agentId = EffectiveAgentId(operationRequest.AgentId);
        if (string.IsNullOrWhiteSpace(agentId))
        {
            return SenderAuthenticationResult.Rejected;
        }

        if (_lastRegistrationAttempt == DateTimeOffset.MinValue ||
            DateTimeOffset.UtcNow - _lastRegistrationAttempt > TimeSpan.FromMinutes(5))
        {
            await RegisterIfConfiguredAsync(null, cancellationToken).ConfigureAwait(false);
        }

            var requestId = Base64Url(RandomNumberGenerator.GetBytes(16));
            var nonce = Base64Url(RandomNumberGenerator.GetBytes(16));
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var signaturePayload = BrokerAssertionProtocol.BuildCheckPayload(agentId, requestId, nonce, timestamp);
            var signature = _identity.SignBase64(signaturePayload);

            try
            {
                var baseUrl = high.BrokerUrl.TrimEnd('/');
                using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/api/v1/agents/authorize/check");
                var body = new
                {
                    agentId,
                    requestingUserId = operationRequest.RequestingUserId ?? string.Empty,
                    requestId,
                    nonce,
                    timestamp
                };
            request.Content = new StringContent(JsonSerializer.Serialize(body, JsonOptions), Encoding.UTF8, "application/json");
            request.Headers.TryAddWithoutValidation("X-Agent-Signature", signature);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(ClampTimeout(high.TimeoutSeconds)));
            using var response = await _httpClient.SendAsync(request, timeoutCts.Token).ConfigureAwait(false);
            var responseText = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Broker authorization check for agent {AgentId} returned {Status}: {Body}",
                    agentId, (int)response.StatusCode, responseText);
                return SenderAuthenticationResult.NotAvailable;
            }

            using var doc = JsonDocument.Parse(responseText);
            var root = doc.RootElement;
            if (!root.TryGetProperty("authorized", out var authorizedProp) || !authorizedProp.GetBoolean())
            {
                var reason = root.TryGetProperty("reason", out var reasonProp) ? reasonProp.GetString() : "unknown";
                _logger.LogInformation("Broker authorization check for agent {AgentId} denied: {Reason}.", agentId, reason);
                return SenderAuthenticationResult.Rejected;
            }

            if (!TryReadString(root, "requestId", out var responseRequestId) ||
                !TryReadString(root, "agentId", out var responseAgentId) ||
                !TryReadString(root, "nonce", out var responseNonce) ||
                !TryReadString(root, "userId", out var userId) ||
                !TryReadString(root, "sessionId", out var sessionId) ||
                !TryReadString(root, "signature", out var brokerSignature) ||
                !TryReadString(root, "brokerKeyId", out var brokerKeyId) ||
                !TryReadString(root, "algorithm", out var algorithm))
            {
                _logger.LogWarning("Broker authorization response for agent {AgentId} was incomplete.", agentId);
                return SenderAuthenticationResult.Rejected;
            }

            if (!string.Equals(responseRequestId, requestId, StringComparison.Ordinal) ||
                !string.Equals(responseAgentId, agentId, StringComparison.Ordinal) ||
                !string.Equals(responseNonce, nonce, StringComparison.Ordinal) ||
                !string.Equals(algorithm, "ES256", StringComparison.Ordinal))
            {
                _logger.LogWarning("Broker authorization response for agent {AgentId} did not match the request.", agentId);
                return SenderAuthenticationResult.Rejected;
            }

            if (!TryReadInt64(root, "authenticatedAt", out var authenticatedAt) ||
                !TryReadInt64(root, "expiresAt", out var expiresAt) ||
                !TryReadInt64(root, "issuedAt", out var issuedAt))
            {
                return SenderAuthenticationResult.Rejected;
            }

            var nowUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            var skew = Math.Max(30, high.BrokerClockSkewSeconds);
            if (Math.Abs(nowUnix - issuedAt) > skew || expiresAt <= nowUnix - 5)
            {
                _logger.LogWarning("Broker authorization response for agent {AgentId} was stale or expired.", agentId);
                return SenderAuthenticationResult.Rejected;
            }

            var assertionPayload = BrokerAssertionProtocol.BuildAssertionPayload(
                responseRequestId, responseAgentId, userId, sessionId,
                authenticatedAt, expiresAt, issuedAt, responseNonce);
            var brokerPublicKey = await GetBrokerPublicKeyAsync(high, brokerKeyId, cancellationToken).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(brokerPublicKey) ||
                !BrokerAssertionProtocol.VerifyEcdsaP256(brokerPublicKey, assertionPayload, brokerSignature))
            {
                _logger.LogWarning("Broker authorization assertion signature was invalid for agent {AgentId}.", agentId);
                return SenderAuthenticationResult.Rejected;
            }

            _logger.LogInformation("High sender authentication passed for agent {AgentId} using broker session {SessionId}.",
                agentId, sessionId);
            return SenderAuthenticationResult.Authenticated;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Broker authorization check failed for agent {AgentId}.", agentId);
            return SenderAuthenticationResult.NotAvailable;
        }
    }

    private async Task<string?> GetBrokerPublicKeyAsync(HighAuthSettings high, string brokerKeyId, CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(high.BrokerPublicKeyPem))
        {
            return high.BrokerPublicKeyPem;
        }

        await _keyLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_brokerKeys.TryGetValue(brokerKeyId, out var cached) &&
                DateTimeOffset.UtcNow - _brokerKeysFetchedAt < TimeSpan.FromHours(1))
            {
                return cached;
            }

            var jwksUrl = !string.IsNullOrWhiteSpace(high.BrokerJwksUrl)
                ? high.BrokerJwksUrl
                : high.BrokerUrl.TrimEnd('/') + "/.well-known/authbroker-jwks.json";
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(ClampTimeout(high.TimeoutSeconds)));
            var json = await _httpClient.GetStringAsync(jwksUrl, timeoutCts.Token).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("keys", out var keys) || keys.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            foreach (var key in keys.EnumerateArray())
            {
                var kid = key.TryGetProperty("kid", out var kidProp) ? kidProp.GetString() : null;
                var kty = key.TryGetProperty("kty", out var ktyProp) ? ktyProp.GetString() : null;
                var crv = key.TryGetProperty("crv", out var crvProp) ? crvProp.GetString() : null;
                if (string.IsNullOrWhiteSpace(kid) ||
                    !string.Equals(kty, "EC", StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(crv, "P-256", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var x = Base64UrlDecode(key.GetProperty("x").GetString()!);
                var y = Base64UrlDecode(key.GetProperty("y").GetString()!);
                using var ecdsa = ECDsa.Create(new ECParameters
                {
                    Curve = ECCurve.NamedCurves.nistP256,
                    Q = new ECPoint { X = x, Y = y }
                });
                _brokerKeys[kid!] = ecdsa.ExportSubjectPublicKeyInfoPem();
            }
            _brokerKeysFetchedAt = DateTimeOffset.UtcNow;
            return _brokerKeys.TryGetValue(brokerKeyId, out var result) ? result : null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Unable to fetch broker public keys from {Url}.", high.BrokerJwksUrl);
            return null;
        }
        finally
        {
            _keyLock.Release();
        }
    }

    private static string ResolveSecret(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        if (value.Equals(".env", StringComparison.Ordinal))
        {
            return Environment.GetEnvironmentVariable("Security:HighAuth:EnrollmentKey")
                   ?? Environment.GetEnvironmentVariable("Security__HighAuth__EnrollmentKey")
                   ?? string.Empty;
        }
        if (value.StartsWith(".env:", StringComparison.OrdinalIgnoreCase))
        {
            var name = value[".env:".Length..].Trim();
            return Environment.GetEnvironmentVariable(name)
                   ?? Environment.GetEnvironmentVariable(name.Replace(":", "__"))
                   ?? string.Empty;
        }
        return value;
    }

    private static int ClampTimeout(int seconds) => Math.Clamp(seconds <= 0 ? 8 : seconds, 1, 60);

    private static bool TryReadString(JsonElement root, string name, out string value)
    {
        value = string.Empty;
        if (!root.TryGetProperty(name, out var prop) || prop.ValueKind != JsonValueKind.String) return false;
        value = prop.GetString() ?? string.Empty;
        return !string.IsNullOrWhiteSpace(value);
    }

    private static bool TryReadInt64(JsonElement root, string name, out long value)
    {
        value = 0;
        if (!root.TryGetProperty(name, out var prop)) return false;
        if (prop.ValueKind == JsonValueKind.Number && prop.TryGetInt64(out value)) return true;
        return prop.ValueKind == JsonValueKind.String && long.TryParse(prop.GetString(), out value);
    }

    private static string Base64Url(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        var padded = value.Replace('-', '+').Replace('_', '/');
        padded += (padded.Length % 4) switch { 2 => "==", 3 => "=", _ => string.Empty };
        return Convert.FromBase64String(padded);
    }
}

public sealed class BrokerSenderAuthenticationVerifier : ISenderAuthenticationVerifier
{
    private readonly BrokerAgentClient _client;

    public BrokerSenderAuthenticationVerifier(BrokerAgentClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public Task<SenderAuthenticationResult> AuthenticateAsync(
        SensitiveOperationRequest request,
        CancellationToken cancellationToken = default) =>
        _client.CheckAsync(request, cancellationToken);
}

public sealed class HighSenderAuthenticationVerifier : ISenderAuthenticationVerifier
{
    private readonly ILocalChatTrustService _localChatTrust;
    private readonly BrokerSenderAuthenticationVerifier _brokerVerifier;
    private readonly string _localOwnerUserId;
    private readonly ILogger? _logger;

    public HighSenderAuthenticationVerifier(
        ILocalChatTrustService localChatTrust,
        BrokerSenderAuthenticationVerifier brokerVerifier,
        NetConnectConfig? netConfig = null,
        ILogger? logger = null)
    {
        _localChatTrust = localChatTrust ?? throw new ArgumentNullException(nameof(localChatTrust));
        _brokerVerifier = brokerVerifier ?? throw new ArgumentNullException(nameof(brokerVerifier));
        _localOwnerUserId = netConfig?.Owner?.Trim() ?? string.Empty;
        _logger = logger;
    }

    public async Task<SenderAuthenticationResult> AuthenticateAsync(
        SensitiveOperationRequest request,
        CancellationToken cancellationToken = default)
    {
        // The LLM function-call object may not retain the original request session ID,
        // but it does carry the signed authenticated user. While a local device High
        // session is active, allow commands for the agent owner only. Public/shared
        // agents deliberately fail this check until an explicit sharing policy exists.
        var requesterMatchesOwner =
            !string.IsNullOrWhiteSpace(request.RequestingUserId) &&
            !string.IsNullOrWhiteSpace(_localOwnerUserId) &&
            string.Equals(request.RequestingUserId.Trim(), _localOwnerUserId, StringComparison.OrdinalIgnoreCase);

        if (requesterMatchesOwner && _localChatTrust.VerifyRequest(request.RequestSessionId))
        {
            return SenderAuthenticationResult.Authenticated;
        }

        if (requesterMatchesOwner && _localChatTrust.IsHighSessionActive)
        {
            _logger?.LogInformation("High sender auth matched active local device session for owner {UserId}.", _localOwnerUserId);
            return SenderAuthenticationResult.Authenticated;
        }

        if (_localChatTrust.IsHighSessionActive && !requesterMatchesOwner)
        {
            _logger?.LogWarning(
                "Local High session is active, but requesting user '{RequestingUserId}' does not match local agent owner '{OwnerUserId}'. Falling back to broker verification.",
                request.RequestingUserId, _localOwnerUserId);
        }

        return await _brokerVerifier.AuthenticateAsync(request, cancellationToken).ConfigureAwait(false);
    }
}
