using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NetworkMonitor.Connection;
using NetworkMonitor.Objects.Repository;
using NetworkMonitor.Security;
using Xunit;

namespace NetworkMonitorLib.Tests.Security;

public class SecurityApprovalTests
{
    private sealed class TestStore : ISecuritySettingsStore
    {
        public TestStore(SecuritySettings settings, bool canWrite = true)
        {
            Settings = settings;
            CanWrite = canWrite;
        }

        public SecuritySettings Settings { get; set; }
        public bool CanWrite { get; }
        public int UpdateCount { get; private set; }

        public Task<SecuritySettings> GetAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(Settings);

        public Task UpdateAsync(Func<SecuritySettings, SecuritySettings> update, CancellationToken cancellationToken = default)
        {
            UpdateCount++;
            Settings = update(Settings);
            return Task.CompletedTask;
        }
    }

    private sealed class FakePrompt : IApprovalPrompt
    {
        public ApprovalPromptResult Result { get; set; } = ApprovalPromptResult.Deny();
        public ApprovalPromptRequest? LastRequest { get; private set; }
        public int Calls { get; private set; }

        public Task<ApprovalPromptResult> RequestApprovalAsync(
            ApprovalPromptRequest request,
            CancellationToken cancellationToken = default)
        {
            Calls++;
            LastRequest = request;
            return Task.FromResult(Result);
        }
    }

    private sealed class FakeAuth : ISenderAuthenticationVerifier
    {
        public SenderAuthenticationResult Result { get; set; } = SenderAuthenticationResult.NotAvailable;

        public Task<SenderAuthenticationResult> AuthenticateAsync(
            SensitiveOperationRequest request,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Result);
    }

    private static SensitiveOperationRequest NmapRequest(string args = "-sV 10.0.0.5") => new()
    {
        Operation = "processorCommand",
        Type = "Nmap",
        Arguments = args,
        CallingService = "test",
        AgentId = "agent-1"
    };

    private static SensitiveOperationGate CreateGate(
        SecuritySettings settings,
        FakePrompt? prompt = null,
        FakeAuth? auth = null,
        bool canWrite = true)
    {
        prompt ??= new FakePrompt();
        auth ??= new FakeAuth();
        var store = new TestStore(settings, canWrite);
        return new SensitiveOperationGate(store, auth, prompt, NullLogger.Instance);
    }

    [Fact]
    public async Task AbsentSecuritySection_DefaultsToNone_AndAllowsSensitiveOperations()
    {
        var path = Path.Combine(Path.GetTempPath(), $"nm-security-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, """{ "Owner": "keep-me" }""");
        try
        {
            var store = new JsonAppSettingsSecurityStore(path, NullLogger.Instance);
            var prompt = new FakePrompt();
            var gate = new SensitiveOperationGate(store, new FakeAuth(), prompt, NullLogger.Instance);

            var decision = await gate.AuthorizeAsync(NmapRequest());

            Assert.True(decision.Allowed);
            Assert.Equal(0, prompt.Calls);
            Assert.True((await store.GetAsync()).Approvals.Count == 0);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData("processorCommand", "Nmap", SensitiveOperationKind.Nmap)]
    [InlineData("processorCommand", "Meta", SensitiveOperationKind.Metasploit)]
    [InlineData("processorCommand", "MetaLive", SensitiveOperationKind.Metasploit)]
    [InlineData("processorCommand", "Ping", SensitiveOperationKind.ProcessorOperation)]
    [InlineData("processorCommand", "Busybox", SensitiveOperationKind.ProcessorOperation)]
    [InlineData("processorScan", "", SensitiveOperationKind.Nmap)]
    [InlineData("addCmdProcessor", "Anything", SensitiveOperationKind.CodeCreation)]
    [InlineData("addConnect", "Anything", SensitiveOperationKind.CodeCreation)]
    [InlineData("deleteCmdProcessor", "MyProcessor", SensitiveOperationKind.ProcessorOperation)]
    [InlineData("deleteConnect", "MyConnect", SensitiveOperationKind.ProcessorOperation)]
    [InlineData("getCmdProcessorSource", "MyProcessor", SensitiveOperationKind.ProcessorOperation)]
    [InlineData("getConnectSource", "MyConnect", SensitiveOperationKind.ProcessorOperation)]
    [InlineData("getCmdProcessorHelp", "Anyone", SensitiveOperationKind.NotSensitive)]
    [InlineData("getCmdProcessorList", "", SensitiveOperationKind.NotSensitive)]
    [InlineData("getConnectList", "", SensitiveOperationKind.NotSensitive)]
    [InlineData("cancelCommand", "Nmap", SensitiveOperationKind.NotSensitive)]
    public void Classifier_IdentifiesSensitiveOperations(string operation, string type, SensitiveOperationKind expected)
    {
        Assert.Equal(expected, SensitiveOperationClassifier.Classify(operation, type));
    }

    [Fact]
    public async Task Medium_WithMatchingExactApproval_AllowsWithoutPrompting()
    {
        var request = NmapRequest();
        var settings = new SecuritySettings
        {
            Level = SecurityLevel.Medium,
            Approvals = new List<ApprovalRule>
            {
                new()
                {
                    Id = "rule-1",
                    Operation = "processorCommand",
                    Type = "Nmap",
                    Scope = ApprovalScope.Exact,
                    ArgumentsSha256 = ApprovalFingerprint.ForRequest(request)
                }
            }
        };
        var prompt = new FakePrompt();
        var gate = CreateGate(settings, prompt);

        var decision = await gate.AuthorizeAsync(request);

        Assert.True(decision.Allowed);
        Assert.NotNull(decision.MatchedRule);
        Assert.Equal(0, prompt.Calls);
    }

    [Fact]
    public async Task Medium_ExactApproval_DoesNotMatchChangedArguments()
    {
        var settings = new SecuritySettings
        {
            Level = SecurityLevel.Medium,
            Approvals = new List<ApprovalRule>
            {
                new()
                {
                    Id = "rule-1",
                    Operation = "processorCommand",
                    Type = "Nmap",
                    Scope = ApprovalScope.Exact,
                    ArgumentsSha256 = ApprovalFingerprint.Compute("-sV 10.0.0.5")
                }
            }
        };
        var prompt = new FakePrompt { Result = ApprovalPromptResult.AllowOnce() };
        var gate = CreateGate(settings, prompt);

        var decision = await gate.AuthorizeAsync(NmapRequest("-sV 10.0.0.9"));

        Assert.True(decision.Allowed);
        Assert.Equal(1, prompt.Calls);
    }

    [Fact]
    public async Task Medium_TypeApproval_AllowsChangedArguments()
    {
        var settings = new SecuritySettings
        {
            Level = SecurityLevel.Medium,
            Approvals = new List<ApprovalRule>
            {
                new()
                {
                    Id = "rule-1",
                    Operation = "processorCommand",
                    Type = "NmAp",
                    Scope = ApprovalScope.Type
                }
            }
        };
        var prompt = new FakePrompt();
        var gate = CreateGate(settings, prompt);

        var decision = await gate.AuthorizeAsync(NmapRequest("-p- 10.0.0.9"));

        Assert.True(decision.Allowed);
        Assert.Equal(0, prompt.Calls);
    }

    [Fact]
    public async Task Medium_AllTypesApproval_AllowsAnyTypeForSameOperation()
    {
        var settings = new SecuritySettings
        {
            Level = SecurityLevel.Medium,
            Approvals = new List<ApprovalRule>
            {
                new()
                {
                    Id = "rule-all",
                    Operation = "processorCommand",
                    Type = "*",
                    Scope = ApprovalScope.AllTypes
                }
            }
        };
        var prompt = new FakePrompt { Result = ApprovalPromptResult.Deny() };
        var gate = CreateGate(settings, prompt);

        var busybox = await gate.AuthorizeAsync(new SensitiveOperationRequest
        {
            Operation = "processorCommand",
            Type = "Busybox",
            Arguments = "ls"
        });
        Assert.True(busybox.Allowed);
        Assert.Equal(0, prompt.Calls);

        var deleteCommand = await gate.AuthorizeAsync(new SensitiveOperationRequest
        {
            Operation = "deleteCmdProcessor",
            Type = "MyProcessor",
            Arguments = ""
        });

        Assert.False(deleteCommand.Allowed);
        Assert.Equal(1, prompt.Calls);
    }

    [Fact]
    public async Task Medium_AllTypesApproval_ExpiredPromptsAgain()
    {
        var settings = new SecuritySettings
        {
            Level = SecurityLevel.Medium,
            Approvals = new List<ApprovalRule>
            {
                new()
                {
                    Id = "rule-all",
                    Operation = "processorCommand",
                    Type = "*",
                    Scope = ApprovalScope.AllTypes,
                    ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1)
                }
            }
        };
        var prompt = new FakePrompt { Result = ApprovalPromptResult.Deny() };
        var gate = CreateGate(settings, prompt);

        var decision = await gate.AuthorizeAsync(NmapRequest());

        Assert.False(decision.Allowed);
        Assert.Equal(1, prompt.Calls);
    }

    [Fact]
    public async Task Medium_RememberAllTypes_PersistsWildcardWithoutHash()
    {
        var settings = new SecuritySettings { Level = SecurityLevel.Medium };
        var prompt = new FakePrompt
        {
            Result = ApprovalPromptResult.Remember(ApprovalScope.AllTypes, ApprovalLifetime.Days7)
        };
        var store = new TestStore(settings);
        var gate = new SensitiveOperationGate(store, new FakeAuth(), prompt, NullLogger.Instance);

        var decision = await gate.AuthorizeAsync(new SensitiveOperationRequest
        {
            Operation = "deleteCmdProcessor",
            Type = "MyProcessor",
            Arguments = ""
        });

        Assert.True(decision.Allowed);
        Assert.Equal(1, prompt.Calls);
        var rule = Assert.Single(store.Settings.Approvals);
        Assert.Equal(ApprovalScope.AllTypes, rule.Scope);
        Assert.Equal("*", rule.Type);
        Assert.Null(rule.ArgumentsSha256);
        Assert.Null(rule.SourceSha256);
    }

    [Fact]
    public async Task Medium_ExpiredApproval_PromptsAgain()
    {
        var settings = new SecuritySettings
        {
            Level = SecurityLevel.Medium,
            Approvals = new List<ApprovalRule>
            {
                new()
                {
                    Id = "rule-1",
                    Operation = "processorCommand",
                    Type = "Nmap",
                    Scope = ApprovalScope.Type,
                    ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-1)
                }
            }
        };
        var prompt = new FakePrompt { Result = ApprovalPromptResult.Deny() };
        var gate = CreateGate(settings, prompt);

        var decision = await gate.AuthorizeAsync(NmapRequest());

        Assert.False(decision.Allowed);
        Assert.Equal(1, prompt.Calls);
    }

    [Fact]
    public async Task Medium_NonSensitiveOperation_IsAllowedWithoutPrompt()
    {
        var settings = new SecuritySettings { Level = SecurityLevel.Medium };
        var prompt = new FakePrompt();
        var gate = CreateGate(settings, prompt);

        var decision = await gate.AuthorizeAsync(new SensitiveOperationRequest
        {
            Operation = "getCmdProcessorList",
            Type = "",
            Arguments = ""
        });

        Assert.True(decision.Allowed);
        Assert.Equal(0, prompt.Calls);
    }

    [Fact]
    public async Task Medium_ProcessorCommand_AnyTypePrompts()
    {
        var settings = new SecuritySettings { Level = SecurityLevel.Medium };
        var prompt = new FakePrompt { Result = ApprovalPromptResult.Deny() };
        var gate = CreateGate(settings, prompt);

        var decision = await gate.AuthorizeAsync(new SensitiveOperationRequest
        {
            Operation = "processorCommand",
            Type = "Busybox",
            Arguments = "ls"
        });

        Assert.False(decision.Allowed);
        Assert.Equal(1, prompt.Calls);
    }

    [Fact]
    public async Task Medium_PromptDenied_ReturnsDenied()
    {
        var settings = new SecuritySettings { Level = SecurityLevel.Medium };
        var prompt = new FakePrompt { Result = ApprovalPromptResult.Deny("Denied by user") };
        var gate = CreateGate(settings, prompt);

        var decision = await gate.AuthorizeAsync(NmapRequest());

        Assert.False(decision.Allowed);
        Assert.Equal(1, prompt.Calls);
    }

    [Fact]
    public async Task Medium_PromptUnavailable_ReturnsDenied()
    {
        var settings = new SecuritySettings { Level = SecurityLevel.Medium };
        var prompt = new FakePrompt { Result = ApprovalPromptResult.Unavailable("No UI") };
        var gate = CreateGate(settings, prompt);

        var decision = await gate.AuthorizeAsync(NmapRequest());

        Assert.False(decision.Allowed);
        Assert.Contains("interactive approver", decision.Reason, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Medium_Remember_AppendsExactRuleAndSubsequentRequestUsesIt()
    {
        var settings = new SecuritySettings
        {
            Level = SecurityLevel.Medium,
            Defaults = new SecurityDefaults { RuntimeCommandScope = DefaultApprovalScope.Exact, Lifetime = ApprovalLifetime.Days7 }
        };
        var prompt = new FakePrompt
        {
            Result = ApprovalPromptResult.Remember(ApprovalScope.Exact, ApprovalLifetime.Days7)
        };
        var store = new TestStore(settings);
        var gate = new SensitiveOperationGate(store, new FakeAuth(), prompt, NullLogger.Instance);
        var request = NmapRequest();

        var first = await gate.AuthorizeAsync(request);
        Assert.True(first.Allowed);
        Assert.Equal(1, prompt.Calls);
        Assert.Single(store.Settings.Approvals);
        var rule = store.Settings.Approvals[0];
        Assert.Equal(ApprovalScope.Exact, rule.Scope);
        Assert.Equal(ApprovalFingerprint.ForRequest(request), rule.ArgumentsSha256);
        Assert.NotNull(rule.ExpiresAt);
        Assert.False(string.IsNullOrWhiteSpace(rule.Summary));

        var second = await gate.AuthorizeAsync(request);
        Assert.True(second.Allowed);
        Assert.Equal(1, prompt.Calls);
        Assert.Equal(2, store.Settings.Approvals[0].UseCount);
    }

    [Fact]
    public async Task Medium_RememberCodeCreation_WithTypeWideDisabled_FallsBackToExactSource()
    {
        var settings = new SecuritySettings
        {
            Level = SecurityLevel.Medium,
            AllowTypeWideCodeApproval = false,
            Defaults = new SecurityDefaults { CodeCreationScope = DefaultApprovalScope.Type }
        };
        var prompt = new FakePrompt
        {
            Result = ApprovalPromptResult.Remember(ApprovalScope.Type, ApprovalLifetime.UntilRevoked)
        };
        var request = new SensitiveOperationRequest
        {
            Operation = "addCmdProcessor",
            Type = "MyProcessor",
            Arguments = "namespace Example { public class MyProcessorCmdProcessor {} }"
        };
        var store = new TestStore(settings);
        var gate = new SensitiveOperationGate(store, new FakeAuth(), prompt, NullLogger.Instance);

        var decision = await gate.AuthorizeAsync(request);

        Assert.True(decision.Allowed);
        Assert.Equal(DefaultApprovalScope.Exact, prompt.LastRequest!.DefaultScope);
        Assert.False(string.IsNullOrWhiteSpace(prompt.LastRequest.Fingerprint));
        var rule = Assert.Single(store.Settings.Approvals);
        Assert.Equal(ApprovalScope.Exact, rule.Scope);
        Assert.Equal(prompt.LastRequest.Fingerprint, rule.SourceSha256);
    }

    [Fact]
    public async Task Extreme_WithRememberedApproval_StillPromptsAndDoesNotPersistNewRule()
    {
        var settings = new SecuritySettings
        {
            Level = SecurityLevel.Extreme,
            Approvals = new List<ApprovalRule>
            {
                new() { Id = "rule-1", Operation = "processorCommand", Type = "Nmap", Scope = ApprovalScope.Type }
            }
        };
        var prompt = new FakePrompt
        {
            Result = ApprovalPromptResult.Remember(ApprovalScope.Type, ApprovalLifetime.UntilRevoked)
        };
        var auth = new FakeAuth { Result = SenderAuthenticationResult.Authenticated };
        var store = new TestStore(settings);
        var gate = new SensitiveOperationGate(store, auth, prompt, NullLogger.Instance);

        var decision = await gate.AuthorizeAsync(NmapRequest());

        Assert.True(decision.Allowed);
        Assert.Equal(1, prompt.Calls);
        Assert.False(prompt.LastRequest!.CanRemember);
        var onlyRule = Assert.Single(store.Settings.Approvals);
        Assert.Equal("rule-1", onlyRule.Id);
        Assert.Equal(0, store.UpdateCount);
    }

    [Fact]
    public async Task Extreme_WithUnavailableAuthentication_DeniesWithoutPrompting()
    {
        var settings = new SecuritySettings { Level = SecurityLevel.Extreme };
        var prompt = new FakePrompt { Result = ApprovalPromptResult.AllowOnce() };
        var auth = new FakeAuth { Result = SenderAuthenticationResult.NotAvailable };
        var gate = CreateGate(settings, prompt, auth);

        var decision = await gate.AuthorizeAsync(NmapRequest());

        Assert.False(decision.Allowed);
        Assert.Contains("authentication", decision.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, prompt.Calls);
    }

    [Fact]
    public async Task High_WithUnavailableAuthentication_DeniesWithoutPrompting()
    {
        var settings = new SecuritySettings { Level = SecurityLevel.High };
        var prompt = new FakePrompt { Result = ApprovalPromptResult.AllowOnce() };
        var auth = new FakeAuth { Result = SenderAuthenticationResult.NotAvailable };
        var gate = CreateGate(settings, prompt, auth);

        var decision = await gate.AuthorizeAsync(NmapRequest());

        Assert.False(decision.Allowed);
        Assert.Contains("authentication", decision.Reason, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, prompt.Calls);
    }

    [Fact]
    public async Task High_WithAuthenticatedSender_AllowsRememberedApproval()
    {
        var settings = new SecuritySettings
        {
            Level = SecurityLevel.High,
            Approvals = new List<ApprovalRule>
            {
                new() { Id = "rule-1", Operation = "processorCommand", Type = "Nmap", Scope = ApprovalScope.Type }
            }
        };
        var prompt = new FakePrompt();
        var auth = new FakeAuth { Result = SenderAuthenticationResult.Authenticated };
        var gate = CreateGate(settings, prompt, auth);

        var decision = await gate.AuthorizeAsync(NmapRequest());

        Assert.True(decision.Allowed);
        Assert.Equal(0, prompt.Calls);
    }

    [Fact]
    public async Task InvalidSecurityConfiguration_DeniesSensitiveOperation()
    {
        var settings = SecuritySettingsValidator.CreateInvalid("bad json");
        var prompt = new FakePrompt { Result = ApprovalPromptResult.AllowOnce() };
        var gate = CreateGate(settings, prompt);

        var decision = await gate.AuthorizeAsync(NmapRequest());

        Assert.False(decision.Allowed);
        Assert.Equal(0, prompt.Calls);
    }

    [Fact]
    public async Task ReadOnlyConfigurationStore_BindsRulesAndIsNotWritable()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Security:Level"] = "Medium",
                ["Security:Approvals:0:Operation"] = "processorCommand",
                ["Security:Approvals:0:Type"] = "MetaLive",
                ["Security:Approvals:0:Scope"] = "Exact",
                ["Security:Approvals:0:Arguments"] = "use exploit/windows/smb/ms17_010_eternalblue"
            })
            .Build();
        var store = new ReadOnlyConfigurationSecurityStore(configuration, NullLogger.Instance);

        var settings = await store.GetAsync();

        Assert.False(store.CanWrite);
        Assert.Equal(SecurityLevel.Medium, settings.Level);
        var rule = Assert.Single(settings.Approvals);
        Assert.Equal(ApprovalScope.Exact, rule.Scope);
        Assert.NotNull(rule.Arguments);
        await Assert.ThrowsAsync<NotSupportedException>(() => store.UpdateAsync(s => s));
    }

    [Fact]
    public async Task ReadOnlyConfigurationStore_WithoutSection_IsNone()
    {
        var configuration = new ConfigurationBuilder().Build();
        var store = new ReadOnlyConfigurationSecurityStore(configuration, NullLogger.Instance);

        var settings = await store.GetAsync();

        Assert.Equal(SecurityLevel.None, settings.Level);
        Assert.True(settings.IsValid);
    }

    [Fact]
    public async Task JsonStore_UpdatePreservesUnrelatedSectionsAndWritesSecurity()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nm-security-store-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, "appsettings.json");
        await File.WriteAllTextAsync(path, """{ "Owner": "acme", "LocalSystemUrl": { "RabbitPort": 5672 } }""");
        try
        {
            var store = new JsonAppSettingsSecurityStore(path, NullLogger.Instance);
            await store.UpdateAsync(settings =>
            {
                settings.Level = SecurityLevel.Medium;
                settings.Approvals.Add(new ApprovalRule
                {
                    Operation = "processorCommand",
                    Type = "Nmap",
                    Scope = ApprovalScope.Type,
                    Summary = "Nmap type"
                });
                return settings;
            });

            var root = JsonNode.Parse(await File.ReadAllTextAsync(path)) as JsonObject;
            Assert.Equal("acme", root!["Owner"]!.GetValue<string>());
            Assert.Equal(5672, root["LocalSystemUrl"]!["RabbitPort"]!.GetValue<int>());
            Assert.Equal("Medium", root["Security"]!["Level"]!.GetValue<string>());

            var reloaded = await store.GetAsync();
            Assert.Equal(SecurityLevel.Medium, reloaded.Level);
            Assert.Equal("Nmap type", Assert.Single(reloaded.Approvals).Summary);
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public async Task ProtectedConfigManager_CopiesSecurityFromConfiguration_WhenCreatingStateFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nm-protected-config-copy-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var appSettingsPath = Path.Combine(dir, "appsettings.json");
        await File.WriteAllTextAsync(appSettingsPath, "{ \"AppID\": \"app\", \"AuthKey\": \"secret\" }");
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AppID"] = "app",
                    ["AuthKey"] = "secret",
                    ["Security:Level"] = "Medium",
                    ["Security:Approvals:0:Operation"] = "processorCommand",
                    ["Security:Approvals:0:Type"] = "Nmap",
                    ["Security:Approvals:0:Scope"] = "Type"
                })
                .Build();
            var envStore = new Mock<IEnvironmentStore>();
            envStore.SetupGet(e => e.EnvFilePath).Returns(Path.Combine(dir, ".env"));
            envStore.Setup(e => e.SetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            var manager = new ProtectedConfigManager(
                configuration,
                envStore.Object,
                new FileRepo(false, dir),
                NullLogger<ProtectedConfigManager>.Instance);
            var netConfig = new NetConnectConfig(configuration, string.Empty);

            await manager.PersistAndSaveAsync(netConfig, ProtectedConfigurationParameters.All, CancellationToken.None);

            var root = JsonNode.Parse(await File.ReadAllTextAsync(appSettingsPath)) as JsonObject;
            Assert.Equal("Medium", root!["Security"]!["Level"]!.GetValue<string>());
            Assert.Single(root["Security"]!["Approvals"]!.AsArray());
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }

    [Fact]
    public async Task ProtectedConfigManager_PreservesSecuritySection()
    {
        var dir = Path.Combine(Path.GetTempPath(), "nm-protected-config-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var appSettingsPath = Path.Combine(dir, "appsettings.json");
        await File.WriteAllTextAsync(appSettingsPath, """
        {
          "AppID": "app",
          "AuthKey": "secret",
          "Security": {
            "Level": "Medium",
            "Approvals": [
              { "Operation": "processorCommand", "Type": "Nmap", "Scope": "Type" }
            ]
          }
        }
        """);
        try
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["AppID"] = "app",
                    ["AuthKey"] = "secret",
                    ["LocalSystemUrl:RabbitPassword"] = "rabbit",
                    ["LocalSystemUrl:RabbitHostName"] = "localhost",
                    ["LocalSystemUrl:RabbitPort"] = "5672"
                })
                .Build();
            var envStore = new Mock<IEnvironmentStore>();
            envStore.SetupGet(e => e.EnvFilePath).Returns(Path.Combine(dir, ".env"));
            envStore.Setup(e => e.SetAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            var fileRepo = new FileRepo(false, dir);
            var manager = new ProtectedConfigManager(
                configuration,
                envStore.Object,
                fileRepo,
                NullLogger<ProtectedConfigManager>.Instance);
            var netConfig = new NetConnectConfig(configuration, string.Empty);

            await manager.PersistAndSaveAsync(netConfig, ProtectedConfigurationParameters.All, CancellationToken.None);

            var root = JsonNode.Parse(await File.ReadAllTextAsync(appSettingsPath)) as JsonObject;
            Assert.NotNull(root!["Security"]);
            Assert.Equal("Medium", root["Security"]!["Level"]!.GetValue<string>());
            var approvals = root["Security"]!["Approvals"]!.AsArray();
            Assert.Single(approvals);
            Assert.Equal("Nmap", approvals[0]!["Type"]!.GetValue<string>());
            Assert.Equal(".env", root["AuthKey"]!.GetValue<string>());
        }
        finally
        {
            Directory.Delete(dir, true);
        }
    }
}
