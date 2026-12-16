using Xunit;

namespace NetworkMonitor.Objects.Repository.Tests;

public class MessageSecurityPolicyRegistryTests
{
    [Fact]
    public void LlmSessionMessageIsProtectedByLlmHmac()
    {
        Assert.True(MessageSecurityPolicyRegistry.TryResolve(
            "llmSessionMessage",
            string.Empty,
            MessageProtection.LlmHmac,
            out string operation,
            out string target));
        Assert.Equal("llmSessionMessage", operation);
        Assert.Equal("llmSessionMessage", target);
        Assert.True(MessageSecurityPolicyRegistry.Requires(
            "llmSessionMessage",
            target,
            MessageProtection.LlmHmac));
    }
}
