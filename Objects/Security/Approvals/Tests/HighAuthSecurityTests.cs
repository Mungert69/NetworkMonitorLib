using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using NetworkMonitor.Connection;
using NetworkMonitor.Security;
using Xunit;

namespace NetworkMonitorLib.Tests.Security;

public class HighAuthSecurityTests
{
    private sealed class FixedTimeProvider : TimeProvider
    {
        private DateTimeOffset _now;
        public FixedTimeProvider(DateTimeOffset now) => _now = now;
        public override DateTimeOffset GetUtcNow() => _now;
        public void Advance(TimeSpan delta) => _now = _now.Add(delta);
    }

    private sealed class StaticSecurityStore : ISecuritySettingsStore
    {
        public StaticSecurityStore(SecuritySettings settings) => Settings = settings;
        public SecuritySettings Settings { get; }
        public bool CanWrite => false;
        public Task<SecuritySettings> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(Settings);
        public Task UpdateAsync(Func<SecuritySettings, SecuritySettings> update, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    private sealed class FakeBrokerHandler : HttpMessageHandler
    {
        private readonly ECDsa _brokerKey;
        private readonly bool _tamper;

        public FakeBrokerHandler(ECDsa brokerKey, bool tamper = false)
        {
            _brokerKey = brokerKey;
            _tamper = tamper;
        }

        public int CheckCalls { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri?.AbsolutePath.EndsWith("/api/v1/agents/authorize/check") != true)
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound);
            }

            CheckCalls++;
            var body = await request.Content!.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(body);
            var root = doc.RootElement;
            var agentId = root.GetProperty("agentId").GetString()!;
            var requestId = root.GetProperty("requestId").GetString()!;
            var nonce = root.GetProperty("nonce").GetString()!;
            var timestamp = root.GetProperty("timestamp").GetInt64();
            var now = DateTimeOffset.UtcNow;
            var issuedAt = now.ToUnixTimeSeconds();
            var expiresAt = now.AddMinutes(15).ToUnixTimeSeconds();
            var authenticatedAt = issuedAt;

            Assert.True(request.Headers.TryGetValues("X-Agent-Signature", out var signatures));
            Assert.NotEmpty(signatures);

            var payload = BrokerAssertionProtocol.BuildAssertionPayload(
                requestId, agentId, "owner-1", "session-1", authenticatedAt, expiresAt, issuedAt, nonce);
            var signature = Convert.ToBase64String(_brokerKey.SignData(
                Encoding.UTF8.GetBytes(payload),
                HashAlgorithmName.SHA256,
                DSASignatureFormat.IeeeP1363FixedFieldConcatenation));
            if (_tamper) signature = Convert.ToBase64String(new byte[64]);

            var response = new
            {
                authorized = true,
                requestId,
                agentId,
                userId = "owner-1",
                sessionId = "session-1",
                authenticatedAt,
                expiresAt,
                issuedAt,
                nonce,
                brokerKeyId = "test-broker",
                algorithm = "ES256",
                signature
            };
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(response), Encoding.UTF8, "application/json")
            };
        }
    }

    private static async Task<(NetConnectConfig Config, string Dir)> CreateConfigAsync()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nm-broker-client-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var config = new NetConnectConfig(new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build(), dir);
        await config.SetAppIDAsync("agent-1");
        return (config, dir);
    }

    [Fact]
    public void LocalChatTrust_RequiresActiveSessionAndMatchingChatSession()
    {
        var time = new FixedTimeProvider(DateTimeOffset.Parse("2026-12-23T20:00:00Z"));
        var trust = new InMemoryLocalChatTrustService(time);
        trust.RegisterChatSession("chat-session-1");

        Assert.False(trust.VerifyRequest("chat-session-1_owner-1"));

        trust.ActivateHighSession(TimeSpan.FromMinutes(15));
        Assert.True(trust.IsHighSessionActive);
        Assert.True(trust.VerifyRequest("chat-session-1"));
        Assert.True(trust.VerifyRequest("chat-session-1_owner-1"));
        Assert.False(trust.VerifyRequest("other-session_owner-1"));

        time.Advance(TimeSpan.FromMinutes(16));
        Assert.False(trust.IsHighSessionActive);
        Assert.False(trust.VerifyRequest("chat-session-1"));
    }

    [Fact]
    public async Task BrokerAgentClient_VerifiesSignedBrokerAssertion()
    {
        var (config, dir) = await CreateConfigAsync();
        try
        {
            using var brokerKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            using var agentKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var brokerPublicPem = brokerKey.ExportSubjectPublicKeyInfoPem();
            var agentKeyPath = Path.Combine(dir, "agent-key.pem");
            File.WriteAllText(agentKeyPath, agentKey.ExportPkcs8PrivateKeyPem());

            var settings = new SecuritySettings
            {
                Level = SecurityLevel.High,
                HighAuth = new HighAuthSettings
                {
                    BrokerUrl = "https://broker.test",
                    BrokerPublicKeyPem = brokerPublicPem
                }
            };
            var identity = new BrokerAgentIdentity(agentKeyPath, NullLogger.Instance);
            var handler = new FakeBrokerHandler(brokerKey);
            var client = new BrokerAgentClient(
                new StaticSecurityStore(settings),
                identity,
                config,
                NullLogger<BrokerAgentClient>.Instance,
                new HttpClient(handler));

            var result = await client.CheckAsync(new SensitiveOperationRequest
            {
                Operation = "processorCommand",
                Type = "Nmap",
                RequestingUserId = "owner-1"
            });

            Assert.Equal(SenderAuthenticationResult.Authenticated, result);
            Assert.Equal(1, handler.CheckCalls);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public async Task BrokerAgentClient_RejectsTamperedBrokerAssertion()
    {
        var (config, dir) = await CreateConfigAsync();
        try
        {
            using var brokerKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            using var agentKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var agentKeyPath = Path.Combine(dir, "agent-key.pem");
            File.WriteAllText(agentKeyPath, agentKey.ExportPkcs8PrivateKeyPem());

            var settings = new SecuritySettings
            {
                Level = SecurityLevel.High,
                HighAuth = new HighAuthSettings
                {
                    BrokerUrl = "https://broker.test",
                    BrokerPublicKeyPem = brokerKey.ExportSubjectPublicKeyInfoPem()
                }
            };
            var handler = new FakeBrokerHandler(brokerKey, tamper: true);
            var client = new BrokerAgentClient(
                new StaticSecurityStore(settings),
                new BrokerAgentIdentity(agentKeyPath, NullLogger.Instance),
                config,
                NullLogger<BrokerAgentClient>.Instance,
                new HttpClient(handler));

            var result = await client.CheckAsync(new SensitiveOperationRequest
            {
                Operation = "processorCommand",
                Type = "Nmap",
                RequestingUserId = "owner-1"
            });

            Assert.Equal(SenderAuthenticationResult.Rejected, result);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public async Task HighSenderAuthenticationVerifier_MatchesActiveLocalSessionByOwnerUser()
    {
        var time = new FixedTimeProvider(DateTimeOffset.Parse("2026-12-23T20:00:00Z"));
        var local = new InMemoryLocalChatTrustService(time);
        local.ActivateHighSession();

        using var brokerKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var (config, dir) = await CreateConfigAsync();
        try
        {
            config.Owner = "owner-1";
            var settings = new SecuritySettings { Level = SecurityLevel.High };
            var client = new BrokerAgentClient(
                new StaticSecurityStore(settings),
                new BrokerAgentIdentity(Path.Combine(dir, "agent-key.pem"), NullLogger.Instance),
                config,
                NullLogger<BrokerAgentClient>.Instance,
                new HttpClient(new FakeBrokerHandler(brokerKey)));
            var verifier = new HighSenderAuthenticationVerifier(
                local,
                new BrokerSenderAuthenticationVerifier(client),
                config);

            var matching = await verifier.AuthenticateAsync(new SensitiveOperationRequest
            {
                Operation = "processorCommand",
                Type = "Nmap",
                RequestingUserId = "owner-1"
            });
            Assert.Equal(SenderAuthenticationResult.Authenticated, matching);

            var otherUser = await verifier.AuthenticateAsync(new SensitiveOperationRequest
            {
                Operation = "processorCommand",
                Type = "Nmap",
                RequestingUserId = "other-user"
            });
            Assert.Equal(SenderAuthenticationResult.NotAvailable, otherUser);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public async Task HighSenderAuthenticationVerifier_UsesLocalTrustWithoutBroker()
    {
        var time = new FixedTimeProvider(DateTimeOffset.Parse("2026-12-23T20:00:00Z"));
        var local = new InMemoryLocalChatTrustService(time);
        local.ActivateHighSession();
        local.RegisterChatSession("local-chat");

        using var brokerKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var (config, dir) = await CreateConfigAsync();
        try
        {
            config.Owner = "owner-1";
            var settings = new SecuritySettings { Level = SecurityLevel.High }; // no broker configured
            var client = new BrokerAgentClient(
                new StaticSecurityStore(settings),
                new BrokerAgentIdentity(Path.Combine(dir, "agent-key.pem"), NullLogger.Instance),
                config,
                NullLogger<BrokerAgentClient>.Instance,
                new HttpClient(new FakeBrokerHandler(brokerKey)));
            var verifier = new HighSenderAuthenticationVerifier(local, new BrokerSenderAuthenticationVerifier(client), config);

            var result = await verifier.AuthenticateAsync(new SensitiveOperationRequest
            {
                Operation = "processorCommand",
                Type = "Nmap",
                RequestSessionId = "local-chat_owner-1",
                RequestingUserId = "owner-1"
            });

            Assert.Equal(SenderAuthenticationResult.Authenticated, result);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
