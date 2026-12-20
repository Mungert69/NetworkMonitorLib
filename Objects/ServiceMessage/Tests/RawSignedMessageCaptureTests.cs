using System;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NetworkMonitor.Objects.Repository;
using NetworkMonitor.Objects.ServiceMessage;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Xunit;

namespace NetworkMonitor.Objects.ServiceMessage.Tests;

/// <summary>
/// Ensures the listener captures the exact received <c>data</c> JSON before the
/// typed deserialization drops fields the local build does not know about.
/// </summary>
public class RawSignedMessageCaptureTests
{
    private const string Operation = "getCmdProcessorList";
    private const string Target = "target-processor";
    private const string Signature = "c2lnbmF0dXJl";

    [Fact]
    public void ConvertToObjectKeepsUnknownFieldsInRawJson()
    {
        var wire = Encoding.UTF8.GetBytes(
            "{\"specversion\":\"1.0\",\"id\":\"e1\",\"type\":\"t\",\"source\":\"s\"," +
            "\"time\":\"1970-01-01T00:00:00Z\",\"data\":{" +
            "\"MessageID\":\"m1\",\"SomeFutureField\":\"value\"," +
            $"\"BackendSignature\":\"{Signature}\"}}}}");

        var message = new Listener().Parse<ProcessorScanDataObj>(wire);

        Assert.NotNull(message);
        Assert.NotNull(message!.RawSignedDataJson);
        Assert.Contains("SomeFutureField", message.RawSignedDataJson);
        Assert.Equal(Signature, message.BackendSignature);

        var rawPayload = BackendMessageSignaturePayload.CreateFromRaw(
            Operation, Target, message.RawSignedDataJson, Signature);
        var typedPayload = BackendMessageSignaturePayload.Create(Operation, Target, message);

        Assert.NotNull(rawPayload);
        Assert.Contains("SomeFutureField", Encoding.UTF8.GetString(rawPayload!));
        Assert.DoesNotContain("SomeFutureField", Encoding.UTF8.GetString(typedPayload));
    }

    [Fact]
    public void PublishedDataBytesMatchStandaloneSerialization()
    {
        AssertPublishedDataMatches(new ProcessorScanDataObj { AgentID = "agent-1", MessageID = "m1" });
        AssertPublishedDataMatches(new ProcessorInitObj { AppID = "app-1", AuthKey = "key" });
        AssertPublishedDataMatches(new ProcessorQueueDicObj { UserId = "user-1" });
    }

    [Fact]
    public void ProcessorInitAlertStatesRoundTripThroughRawSignedPayload()
    {
        var message = new ProcessorInitObj
        {
            AppID = "app-1",
            AuthKey = "key",
            BackendSignature = Signature,
            MonitorAlertStates = new()
            {
                new MonitorAlertStateObj { MonitorIPID = 9, AlertFlag = true }
            }
        };
        var standalone = JsonSerializer.Serialize(message, typeof(ProcessorInitObj), SourceGenerationContext.Default);

        Assert.Contains("MonitorAlertStates", standalone);
        var payload = BackendMessageSignaturePayload.CreateFromRaw(
            Operation, "target-processor", standalone, Signature);

        Assert.NotNull(payload);
        Assert.Contains("MonitorAlertStates", Encoding.UTF8.GetString(payload!));
        Assert.DoesNotContain(
            "MonitorAlertStates",
            JsonSerializer.Serialize(new ProcessorInitObj { AppID = "app-1", AuthKey = "key" },
                typeof(ProcessorInitObj), SourceGenerationContext.Default));
    }

    [Fact]
    public void ProcessorQueueDicAlertStatesRoundTripThroughRawSignedPayload()
    {
        var message = new ProcessorQueueDicObj
        {
            UserId = "app-1",
            AuthKey = "key",
            BackendSignature = Signature,
            MonitorAlertStates = new()
            {
                new MonitorAlertStateObj { MonitorIPID = 11, AlertFlag = false }
            }
        };
        var standalone = JsonSerializer.Serialize(message, typeof(ProcessorQueueDicObj), SourceGenerationContext.Default);

        Assert.Contains("MonitorAlertStates", standalone);
        var payload = BackendMessageSignaturePayload.CreateFromRaw(
            Operation, "target-processor", standalone, Signature);

        Assert.NotNull(payload);
        Assert.Contains("MonitorAlertStates", Encoding.UTF8.GetString(payload!));
        Assert.DoesNotContain(
            "MonitorAlertStates",
            JsonSerializer.Serialize(new ProcessorQueueDicObj { UserId = "app-1", AuthKey = "key" },
                typeof(ProcessorQueueDicObj), SourceGenerationContext.Default));
    }

    private static void AssertPublishedDataMatches<T>(T message)
        where T : class, IBackendSignedMessage, IRawSignedMessage
    {
        message.BackendSignature = Signature;
        var standalone = JsonSerializer.Serialize(message, typeof(T), SourceGenerationContext.Default);
        var wire = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new CloudEvent
        {
            id = "e1",
            type = "t",
            source = "s",
            time = DateTime.UnixEpoch,
            data = message
        }, typeof(CloudEvent), SourceGenerationContext.Default));

        var captured = new Listener().Parse<T>(wire);

        Assert.NotNull(captured);
        Assert.Equal(standalone, captured!.RawSignedDataJson);
    }

    private sealed class Listener : RabbitListenerBase
    {
        public Listener() : base(NullLogger.Instance, new SystemUrl { RequirePublisherUserId = true }) { }
        protected override void InitRabbitMQObjs() { }
        protected override Task<ResultObj> DeclareConsumers() => Task.FromResult(new ResultObj { Success = true });
        public T Parse<T>(byte[] wire) where T : class => ConvertToObject<T>(null, new BasicDeliverEventArgs(
            "test", 1, false, Operation, "", new BasicProperties { UserId = "test-publisher" }, wire,
            CancellationToken.None))!;
    }
}
