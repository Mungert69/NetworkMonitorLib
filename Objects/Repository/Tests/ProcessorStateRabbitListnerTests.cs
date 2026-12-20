using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using NetworkMonitor.Objects.ServiceMessage;
using NetworkMonitor.Utils.Helpers;
using Xunit;

namespace NetworkMonitor.Objects.Repository.Tests;

public class ProcessorStateRabbitListnerTests
{
    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, false, false)]
    public async Task UpdateProcessor_PropagatesCapabilityOnlyWhenSignatureIsValid(
        bool original, bool incoming, bool validSignature)
    {
        var cached = new ProcessorObj { AppID = "test", IsQuantumCapable = original, IsReady = true, PType = "original" };
        var state = new ProcessorState();
        state.ResetConcurrentProcessorList(new List<ProcessorObj> { cached });
        var helper = new Mock<ISystemParamsHelper>();
        helper.Setup(x => x.GetSystemParams()).Returns(new SystemParams { ThisSystemUrl = new SystemUrl() });
        var files = new Mock<IFileRepo>();
        files.Setup(x => x.SaveStateJsonAsync("ProcessorList", It.IsAny<List<ProcessorObj>>()))
            .Returns(Task.CompletedTask);
        var verifier = new Mock<IBackendMessageSignatureVerifier>();
        verifier.Setup(x => x.VerifyAsync("updateProcessor", "processor-state",
                It.IsAny<IBackendSignedMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(validSignature);
        var listener = new ProcessorStateRabbitListner(NullLogger<RabbitListenerBase>.Instance,
            helper.Object, state, files.Object, verifier.Object);

        var result = await listener.UpdateProcessor(new ProcessorObj {
            AppID = "test", IsQuantumCapable = incoming, IsReady = false, PType = "ESP32-S3"
        });

        Assert.Equal(validSignature, result.Success);
        Assert.Equal(validSignature ? incoming : original, cached.IsQuantumCapable);
        Assert.Equal(validSignature ? "ESP32-S3" : "original", cached.PType);
        Assert.True(cached.IsReady);
        files.Verify(x => x.SaveStateJsonAsync("ProcessorList",
            It.Is<List<ProcessorObj>>(p => p.Exists(v => v.AppID == "test" && v.IsQuantumCapable == incoming))),
            validSignature ? Times.Once() : Times.Never());
    }

    [Fact]
    public async Task UpdateProcessor_PropagatesControlPlaneFieldsAndPreservesLocalSchedulingState()
    {
        var cached = new ProcessorObj
        {
            AppID = "test",
            IsEnabled = false,
            IsQuantumCapable = false,
            RabbitTopologyVersion = 1,
            SendAgentDownAlert = false,
            DisabledCommands = new List<string> { "old-cmd" },
            DisabledEndPointTypes = new List<string> { "old-type" },
            CustomConnects = new List<string> { "old-connect" },
            IsReady = true,
            IsReportSent = true
        };
        var state = new ProcessorState();
        state.ResetConcurrentProcessorList(new List<ProcessorObj> { cached });
        var helper = new Mock<ISystemParamsHelper>();
        helper.Setup(x => x.GetSystemParams()).Returns(new SystemParams { ThisSystemUrl = new SystemUrl() });
        var files = new Mock<IFileRepo>();
        files.Setup(x => x.SaveStateJsonAsync("ProcessorList", It.IsAny<List<ProcessorObj>>()))
            .Returns(Task.CompletedTask);
        var verifier = new Mock<IBackendMessageSignatureVerifier>();
        verifier.Setup(x => x.VerifyAsync("updateProcessor", "processor-state",
                It.IsAny<IBackendSignedMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var listener = new ProcessorStateRabbitListner(NullLogger<RabbitListenerBase>.Instance,
            helper.Object, state, files.Object, verifier.Object);

        var result = await listener.UpdateProcessor(new ProcessorObj
        {
            AppID = "test",
            Location = "new-location",
            MaxLoad = 42,
            IsEnabled = true,
            IsQuantumCapable = true,
            PType = "ESP32-S3",
            AuthKey = "new-key",
            DisabledCommands = new List<string> { "cmd-a" },
            DisabledEndPointTypes = new List<string> { "type-a" },
            CustomConnects = new List<string> { "custom-a" },
            RabbitTopologyVersion = 2,
            SendAgentDownAlert = true,
            IsReady = false,
            IsReportSent = false
        });

        Assert.True(result.Success);
        Assert.Equal("new-location", cached.Location);
        Assert.Equal(42, cached.MaxLoad);
        Assert.True(cached.IsEnabled);
        Assert.True(cached.IsQuantumCapable);
        Assert.Equal("ESP32-S3", cached.PType);
        Assert.Equal("new-key", cached.AuthKey);
        Assert.Equal(new[] { "cmd-a" }, cached.DisabledCommands);
        Assert.Equal(new[] { "type-a" }, cached.DisabledEndPointTypes);
        Assert.Equal(new[] { "custom-a" }, cached.CustomConnects);
        Assert.Equal(2, cached.RabbitTopologyVersion);
        Assert.True(cached.SendAgentDownAlert);
        Assert.True(cached.IsReady);
        Assert.True(cached.IsReportSent);
    }
}
