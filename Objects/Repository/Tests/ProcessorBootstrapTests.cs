using NetworkMonitor.Objects.Repository.Helpers;
using Xunit;

namespace NetworkMonitor.Objects.Repository.Tests;

public class ProcessorBootstrapTests
{
    [Theory]
    [InlineData("usersetup")]
    [InlineData("6f758d64-0284-4f90-b23a-2016772fcdaf-usersetup")]
    [InlineData("USERSETUP")]
    [InlineData("  6f758d64-0284-4f90-b23a-2016772fcdaf-usersetup  ")]
    public void IsBootstrapAppId_MatchesSupportedForms(string appId)
    {
        Assert.True(ProcessorBootstrap.IsBootstrapAppId(appId));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("user-setup")]
    [InlineData("usersetupx")]
    [InlineData("usersetup-workstation")]
    [InlineData("my-usersetup-extra")]
    public void IsBootstrapAppId_RejectsOtherValues(string? appId)
    {
        Assert.False(ProcessorBootstrap.IsBootstrapAppId(appId));
    }

    [Theory]
    [InlineData("usersetup")]
    [InlineData("UserSetup")]
    public void IsBootstrapPublisher_MatchesUsersetup(string publisher)
    {
        Assert.True(ProcessorBootstrap.IsBootstrapPublisher(publisher));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("user1")]
    [InlineData("usersetup-agent")]
    public void IsBootstrapPublisher_RejectsOtherValues(string? publisher)
    {
        Assert.False(ProcessorBootstrap.IsBootstrapPublisher(publisher));
    }

    [Fact]
    public void IsBootstrapPublisherForApp_RequiresBothBootstrapPublisherAndAppId()
    {
        Assert.True(ProcessorBootstrap.IsBootstrapPublisherForApp("usersetup", "293d2aa8-0fb9-436d-89aa-868c74a0e7a2-usersetup"));
        Assert.False(ProcessorBootstrap.IsBootstrapPublisherForApp("user1", "293d2aa8-0fb9-436d-89aa-868c74a0e7a2-usersetup"));
        Assert.False(ProcessorBootstrap.IsBootstrapPublisherForApp("usersetup", "user1-agent"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("none")]
    [InlineData("NONE")]
    public void IsBootstrapAuthKey_MatchesMissingOrPlaceholder(string? authKey)
    {
        Assert.True(ProcessorBootstrap.IsBootstrapAuthKey(authKey));
    }

    [Fact]
    public void IsBootstrap_MatchesAppIdOrAuthKey()
    {
        Assert.True(ProcessorBootstrap.IsBootstrap("6f758d64-0284-4f90-b23a-2016772fcdaf-usersetup", "real-key"));
        Assert.True(ProcessorBootstrap.IsBootstrap("user1-agent", "none"));
        Assert.False(ProcessorBootstrap.IsBootstrap("user1-agent", "real-key"));
    }
}
