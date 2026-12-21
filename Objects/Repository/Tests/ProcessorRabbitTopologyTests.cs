using System;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NetworkMonitor.Objects.Repository.Helpers;
using RabbitMQ.Client;
using Xunit;

namespace NetworkMonitor.Objects.Repository.Tests;

public class ProcessorRabbitTopologyTests
{
    [Fact]
    public void BuildsAndParsesV2ResourceNames()
    {
        const string routingId = "user_123-agent-7";
        const string operation = "processorCommand";

        string routingKey = ProcessorRabbitTopology.BuildRoutingKey(routingId, operation);
        string queueName = ProcessorRabbitTopology.BuildQueueName(routingId, operation);

        Assert.Equal("user_123-agent-7.processorCommand", routingKey);
        Assert.Equal(
            "monitorProcessor.queue.user_123-agent-7.processorCommand",
            queueName);
        Assert.True(ProcessorRabbitTopology.TryParseRoutingKey(
            routingKey,
            out string parsedRoutingId,
            out string parsedOperation));
        Assert.Equal(routingId, parsedRoutingId);
        Assert.Equal(operation, parsedOperation);
    }

    [Theory]
    [InlineData("")]
    [InlineData("contains.dot")]
    [InlineData("contains space")]
    [InlineData("contains/slash")]
    public void RejectsInvalidRoutingIds(string routingId)
    {
        Assert.False(ProcessorRabbitTopology.IsValidRoutingId(routingId));
        Assert.Throws<ArgumentException>(() =>
            ProcessorRabbitTopology.BuildRoutingKey(routingId, "processorCommand"));
    }

    [Fact]
    public void DerivesAStableSafeRoutingIdForAnEmailAppId()
    {
        const string appId = "user@example.com-workstation";

        string routingId = ProcessorRabbitTopology.GetRoutingId(appId);

        Assert.Equal(routingId, ProcessorRabbitTopology.GetRoutingId(appId));
        Assert.Equal(66, routingId.Length);
        Assert.StartsWith("p_", routingId);
        Assert.True(ProcessorRabbitTopology.IsValidRoutingId(routingId));
    }

    [Fact]
    public void PreservesFusionAuthUserIdPrefixWhileHashingTheFullAppId()
    {
        const string userId = "84ab1c49-e8f2-4bb0-b347-06a3713c4798";
        const string appId = userId + "-workstation";

        string routingId = ProcessorRabbitTopology.GetRoutingId(appId);

        Assert.StartsWith("u_" + userId + "_p_", routingId);
        Assert.Equal(105, routingId.Length);
        Assert.True(ProcessorRabbitTopology.IsValidRoutingId(routingId));
        Assert.NotEqual(ProcessorRabbitTopology.GetRoutingId(userId), routingId);
    }

    [Fact]
    public void UsesTheDerivedRoutingIdAsTheSignatureTargetForV2()
    {
        const string appId = "user@example.com-workstation";
        string routingId = ProcessorRabbitTopology.GetRoutingId(appId);

        Assert.False(MessageSecurityPolicyRegistry.TryResolve(
            "processorCommand" + appId,
            string.Empty,
            MessageProtection.MlDsa,
            out _, out _));

        Assert.True(MessageSecurityPolicyRegistry.TryResolve(
            ProcessorRabbitTopology.CommandsExchange,
            ProcessorRabbitTopology.BuildRoutingKey(routingId, "processorCommand"),
            MessageProtection.MlDsa,
            out string v2Operation,
            out string v2Target));
        Assert.Equal("processorCommand", v2Operation);
        Assert.Equal(routingId, v2Target);
    }

    [Fact]
    public void RejectsUnknownOperation()
    {
        Assert.False(ProcessorRabbitTopology.IsSupportedOperation("arbitraryOperation"));
        Assert.Throws<ArgumentException>(() =>
            ProcessorRabbitTopology.BuildRoutingKey("user-agent", "arbitraryOperation"));
    }

    [Fact]
    public void RabbitRepoUsesTopicForV2CommandsExchange()
    {
        var repo = new RabbitRepo(
            NullLogger<RabbitRepo>.Instance,
            new SystemUrl());

        Assert.Equal(
            ExchangeType.Topic,
            repo.GetExchangeType(ProcessorRabbitTopology.CommandsExchange));
        Assert.Equal(ExchangeType.Fanout, repo.GetExchangeType("legacyExchange"));
    }

    [Fact]
    public void TopologyVersionDefaultsToV2AndSurvivesCopies()
    {
        var defaultProcessor = new ProcessorObj();
        var versionTwo = new ProcessorObj
        {
            RabbitTopologyVersion = ProcessorRabbitTopology.Version
        };

        Assert.Equal(ProcessorRabbitTopology.Version, defaultProcessor.RabbitTopologyVersion);
        Assert.Equal(
            ProcessorRabbitTopology.Version,
            new ProcessorObj(versionTwo, showAuthKey: false).RabbitTopologyVersion);
    }

    [Fact]
    public async Task V2PublisherUsesSharedExchangeAndProcessorRoute()
    {
        var rabbitRepo = new Mock<IRabbitRepo>();
        const string appId = "user_123-agent-7";
        var message = new ProcessorObj { AppID = appId };

        await ProcessorRabbitPublisher.PublishAsync(
            rabbitRepo.Object,
            appId,
            "processorCommand",
            message);

        rabbitRepo.Verify(repo => repo.PublishAsync(
            ProcessorRabbitTopology.CommandsExchange,
            message,
            ProcessorRabbitTopology.BuildRoutingKey(
                ProcessorRabbitTopology.GetRoutingId(appId),
                "processorCommand")), Times.Once);
        rabbitRepo.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task V2PublisherUsesAHashedRouteForAnEmailAppId()
    {
        var rabbitRepo = new Mock<IRabbitRepo>();
        var message = new ProcessorObj { AppID = "legacy.app@example.com" };

        await ProcessorRabbitPublisher.PublishAsync(
            rabbitRepo.Object,
            "legacy.app@example.com",
            "processorCommand",
            message);

        rabbitRepo.Verify(repo => repo.PublishAsync(
            ProcessorRabbitTopology.CommandsExchange,
            message,
            ProcessorRabbitTopology.BuildRoutingKey(
                ProcessorRabbitTopology.GetRoutingId("legacy.app@example.com"),
                "processorCommand")), Times.Once);
        rabbitRepo.VerifyNoOtherCalls();
    }
}
