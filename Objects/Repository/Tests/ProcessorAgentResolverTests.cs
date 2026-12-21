using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NetworkMonitor.Objects.Repository;
using Xunit;

namespace NetworkMonitor.Objects.Repository.Tests;

public class ProcessorAgentResolverTests
{
    private sealed class FakeTimeProvider : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; }
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }

    private sealed class FakeActivityLookup : IProcessorActivityLookup
    {
        public Dictionary<string, DateTime?> LastSeen { get; } = new(StringComparer.OrdinalIgnoreCase);
        public Task<IReadOnlyDictionary<string, DateTime?>> GetLastSeenAsync(
            IReadOnlyCollection<string> appIds,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyDictionary<string, DateTime?> result = LastSeen
                .Where(pair => appIds.Contains(pair.Key, StringComparer.OrdinalIgnoreCase))
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
            return Task.FromResult(result);
        }
    }

    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    private static (ProcessorState State, FakeActivityLookup Activity, FakeTimeProvider Clock) Setup(params ProcessorObj[] processors)
    {
        var state = new ProcessorState();
        state.ResetConcurrentProcessorList(processors.ToList());
        var activity = new FakeActivityLookup();
        foreach (var processor in processors)
        {
            activity.LastSeen[processor.AppID] = Now.AddMinutes(-1);
        }
        return (state, activity, new FakeTimeProvider { UtcNow = Now });
    }

    private static ProcessorAgentResolver Resolver(
        ProcessorState state,
        FakeActivityLookup activity,
        FakeTimeProvider clock,
        int activeWindowMinutes = 10) =>
        new(state, activity, activeWindowMinutes, clock);

    private static ProcessorObj Processor(
        string appId,
        string location,
        string owner = "",
        bool isPrivate = false,
        int load = 0,
        List<string>? disabledCommands = null,
        List<string>? disabledEndpoints = null) => new()
    {
        AppID = appId,
        Location = location,
        Owner = owner,
        IsPrivate = isPrivate,
        IsEnabled = true,
        Load = load,
        MaxLoad = 100,
        DisabledCommands = disabledCommands ?? new List<string>(),
        DisabledEndPointTypes = disabledEndpoints ?? new List<string>()
    };

    [Fact]
    public async Task Command_NoLocation_PrefersActiveOwnedAgentOverSystemAgent()
    {
        var system = Processor("S1", "public", load: 0);
        var owned = Processor("U1", "mine", owner: "user", isPrivate: true, load: 5);
        var (state, activity, clock) = Setup(system, owned);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveCommandAgentAsync("nmap", null, "user");

        Assert.True(result.Success);
        Assert.Equal("U1", result.AgentId);
    }

    [Fact]
    public async Task Command_NoLocation_SkipsStaleOwnedAgentAndUsesActiveSystemAgent()
    {
        var system = Processor("S1", "public");
        var owned = Processor("U1", "mine", owner: "user", isPrivate: true);
        var (state, activity, clock) = Setup(system, owned);
        activity.LastSeen["U1"] = Now.AddMinutes(-11);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveCommandAgentAsync("openssl", null, "user");

        Assert.True(result.Success);
        Assert.Equal("S1", result.AgentId);
    }

    [Fact]
    public async Task Command_NoLocation_WhenOnlyStaleAgentExists_ReturnsActiveGuidance()
    {
        var owned = Processor("U1", "mine", owner: "user", isPrivate: true);
        var (state, activity, clock) = Setup(owned);
        activity.LastSeen["U1"] = Now.AddMinutes(-10).AddSeconds(-1);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveCommandAgentAsync("nmap", null, "user", displayCommand: "run_nmap");

        Assert.False(result.Success);
        Assert.Contains("No active agent can run run_nmap", result.Message);
        Assert.Contains("/download", result.Message);
    }

    [Fact]
    public async Task Command_ExplicitStaleLocation_ReturnsOfflineErrorWithoutSwap()
    {
        var system = Processor("S1", "public");
        var owned = Processor("U1", "stale", owner: "user", isPrivate: true);
        var activeOwned = Processor("U2", "fresh", owner: "user", isPrivate: true);
        var (state, activity, clock) = Setup(system, owned, activeOwned);
        activity.LastSeen["U1"] = Now.AddMinutes(-12);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveCommandAgentAsync("nmap", "stale", "user");

        Assert.False(result.Success);
        Assert.Contains("Agent \"stale\" was last seen 12 minutes ago", result.Message);
        Assert.Contains("offline", result.Message);
    }

    [Fact]
    public async Task Command_ExplicitCapabilityDisabled_SwapsToActiveOwnedAgentWithWarning()
    {
        var system = Processor("S1", "public", disabledCommands: new List<string> { "nmap" });
        var owned = Processor("U1", "mine", owner: "user", isPrivate: true);
        var (state, activity, clock) = Setup(system, owned);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveCommandAgentAsync("nmap", "public", "user", displayCommand: "run_nmap");

        Assert.True(result.Success);
        Assert.Equal("U1", result.AgentId);
        Assert.Contains("agent public could not run command run_nmap", result.Message);
        Assert.Contains("swapped to mine", result.Message);
    }

    [Fact]
    public async Task Command_ExplicitOtherOwnersAgent_ReturnsNotOwned()
    {
        var other = Processor("U1", "other", owner: "other", isPrivate: true);
        var (state, activity, clock) = Setup(other);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveCommandAgentAsync("nmap", "other", "user");

        Assert.False(result.Success);
        Assert.Contains("do not own this agent", result.Message);
    }

    [Fact]
    public async Task OwnedCommand_RequiresActiveOwnedAgent()
    {
        var owned = Processor("U1", "mine", owner: "user", isPrivate: true);
        var (state, activity, clock) = Setup(owned);
        var resolver = Resolver(state, activity, clock);

        var active = await resolver.ResolveCommandAgentAsync("cmdprocessor", "mine", "user", requireOwned: true);
        Assert.True(active.Success);
        Assert.Equal("U1", active.AgentId);

        activity.LastSeen["U1"] = Now.AddMinutes(-20);
        var stale = await resolver.ResolveCommandAgentAsync("cmdprocessor", "mine", "user", requireOwned: true);
        Assert.False(stale.Success);
        Assert.Contains("was last seen 20 minutes ago", stale.Message);
    }

    [Fact]
    public async Task Command_RequireActiveFalse_AllowsStaleOwnedAgent()
    {
        var owned = Processor("U1", "mine", owner: "user", isPrivate: true);
        var (state, activity, clock) = Setup(owned);
        activity.LastSeen["U1"] = Now.AddMinutes(-30);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveCommandAgentAsync(
            "agentflow", "mine", "user", requireOwned: false, requireActive: false);

        Assert.True(result.Success);
        Assert.Equal("U1", result.AgentId);
    }

    [Fact]
    public async Task Endpoint_NoLocation_PrefersActiveOwnedAgentAndReservesLoad()
    {
        var system = Processor("S1", "public", load: 0);
        var owned = Processor("U1", "mine", owner: "user", isPrivate: true, load: 7);
        var (state, activity, clock) = Setup(system, owned);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveEndpointAgentAsync("nmap", null, "user");

        Assert.True(result.Success);
        Assert.Equal("U1", result.AgentId);
        Assert.Equal(8, state.GetProcessorFromID("U1", false)!.Load);
    }

    [Fact]
    public async Task Endpoint_NoLocation_StillSelectsStaleOwnedAgentForConfig()
    {
        var system = Processor("S1", "public");
        var owned = Processor("U1", "mine", owner: "user", isPrivate: true);
        var (state, activity, clock) = Setup(system, owned);
        activity.LastSeen["U1"] = Now.AddMinutes(-11);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveEndpointAgentAsync("nmap", null, "user");

        Assert.True(result.Success);
        Assert.Equal("U1", result.AgentId);
    }

    [Fact]
    public async Task Endpoint_NoActiveCandidate_StillAllowsHostConfiguration()
    {
        var owned = Processor("U1", "mine", owner: "user", isPrivate: true);
        var (state, activity, clock) = Setup(owned);
        activity.LastSeen["U1"] = Now.AddMinutes(-11);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveEndpointAgentAsync("nmap", null, "user");

        Assert.True(result.Success);
        Assert.Equal("U1", result.AgentId);
    }

    [Fact]
    public async Task Endpoint_ExplicitStaleLocation_AllowsHostConfiguration()
    {
        var owned = Processor("U1", "mine", owner: "user", isPrivate: true);
        var (state, activity, clock) = Setup(owned);
        activity.LastSeen["U1"] = Now.AddMinutes(-15);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveEndpointAgentAsync("nmap", "mine", "user");

        Assert.True(result.Success);
        Assert.Equal("U1", result.AgentId);
    }

    [Fact]
    public async Task Endpoint_ExplicitDisabledEndpoint_ReturnsEndpointGuidance()
    {
        var owned = Processor("U1", "mine", owner: "user", isPrivate: true,
            disabledEndpoints: new List<string> { "nmap" });
        var (state, activity, clock) = Setup(owned);
        var resolver = Resolver(state, activity, clock);

        var result = await resolver.ResolveEndpointAgentAsync("nmap", "mine", "user");

        Assert.False(result.Success);
        Assert.Contains("End Point Type nmap is not available to Agent Location mine", result.Message);
    }

    [Fact]
    public async Task Activity_ReportsActiveAndInactiveAndDescription()
    {
        var (state, activity, clock) = Setup(Processor("U1", "mine", owner: "user", isPrivate: true));
        activity.LastSeen["U2"] = Now.AddMinutes(-30);
        var resolver = Resolver(state, activity, clock);

        var map = await resolver.GetActivityAsync(new[] { "U1", "U2", "missing" });

        Assert.True(map["U1"].IsActive);
        Assert.False(map["U2"].IsActive);
        Assert.Equal("30 minutes ago", map["U2"].LastSeenDescription);
        Assert.False(map["missing"].IsActive);
        Assert.Null(map["missing"].LastSeenAtUtc);
    }
}
