using System;
using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using Xunit;

namespace NetworkMonitor.Objects.ServiceMessage.Tests;

/// <summary>
/// Guards exact-bytes signature payload construction: the payload is built from
/// the received JSON, not from a reserialized typed object, so unknown fields
/// do not break verification.
/// </summary>
public class ExactSignaturePayloadTests
{
    private const string Operation = "getCmdProcessorList";
    private const string Target = "target-processor";
    private const string Signature = "c2lnbmF0dXJl";

    [Fact]
    public void RawPayloadMatchesTypedPayloadForSameShape()
    {
        var message = new ProcessorScanDataObj { AgentID = "agent-1", MessageID = "m1" };
        message.BackendSignature = Signature;

        var rawJson = JsonSerializer.Serialize(
            message, typeof(ProcessorScanDataObj), SourceGenerationContext.Default);

        var typed = BackendMessageSignaturePayload.Create(Operation, Target, message);
        var raw = BackendMessageSignaturePayload.CreateFromRaw(Operation, Target, rawJson, Signature);

        Assert.NotNull(raw);
        Assert.Equal(typed, raw);
    }

    [Fact]
    public void RawPayloadPreservesFieldsTheReceiverDoesNotKnow()
    {
        var rawJson = $$"""
            {"MessageID":"m1","HistoryFromSessionId":"abc","BackendSignature":"{{Signature}}","AgentID":"agent-1"}
            """;

        var payload = BackendMessageSignaturePayload.CreateFromRaw(Operation, Target, rawJson, Signature);

        Assert.NotNull(payload);
        var json = Encoding.UTF8.GetString(UnpackJson(payload!));
        Assert.Contains("\"HistoryFromSessionId\":\"abc\"", json);
        Assert.Contains("\"BackendSignature\":\"\"", json);
        Assert.DoesNotContain(Signature, json);
    }

    [Fact]
    public void DuplicateBackendSignatureIsRejected()
    {
        var rawJson = $$"""
            {"BackendSignature":"{{Signature}}","BackendSignature":"{{Signature}}"}
            """;

        Assert.Null(BackendMessageSignaturePayload.CreateFromRaw(Operation, Target, rawJson, Signature));
    }

    [Fact]
    public void MissingBackendSignatureIsRejected()
    {
        Assert.Null(BackendMessageSignaturePayload.CreateFromRaw(Operation, Target, "{\"MessageID\":\"m1\"}", Signature));
    }

    [Fact]
    public void MismatchedSignatureIsRejected()
    {
        var rawJson = $$"""{"BackendSignature":"{{Signature}}"}""";

        Assert.Null(BackendMessageSignaturePayload.CreateFromRaw(Operation, Target, rawJson, "b3RoZXI="));
    }

    [Fact]
    public void TrailingContentIsRejected()
    {
        var rawJson = $$"""{"BackendSignature":"{{Signature}}"} {"MessageID":"m1"}""";

        Assert.Null(BackendMessageSignaturePayload.CreateFromRaw(Operation, Target, rawJson, Signature));
    }

    [Fact]
    public void NestedBackendSignatureIsIgnored()
    {
        var rawJson = $$"""{"Nested":{"BackendSignature":"x"},"BackendSignature":"{{Signature}}"}""";

        var payload = BackendMessageSignaturePayload.CreateFromRaw(Operation, Target, rawJson, Signature);

        Assert.NotNull(payload);
        var json = Encoding.UTF8.GetString(UnpackJson(payload!));
        Assert.Contains("\"Nested\":{\"BackendSignature\":\"x\"}", json);
        Assert.Contains("\"BackendSignature\":\"\"", json);
    }

    [Fact]
    public void RawPayloadIsNotSerialized()
    {
        var message = new ProcessorScanDataObj { AgentID = "agent-1" };
        message.RawSignedDataJson = "{\"BackendSignature\":\"x\"}";

        var json = JsonSerializer.Serialize(
            message, typeof(ProcessorScanDataObj), SourceGenerationContext.Default);

        Assert.DoesNotContain(nameof(IRawSignedMessage.RawSignedDataJson), json);
    }

    private static byte[] UnpackJson(byte[] payload)
    {
        var offset = 0;
        SkipPart(payload, ref offset);
        SkipPart(payload, ref offset);
        var length = BinaryPrimitives.ReadInt32BigEndian(payload.AsSpan(offset, sizeof(int)));
        offset += sizeof(int);
        return payload.AsSpan(offset, length).ToArray();
    }

    private static void SkipPart(byte[] payload, ref int offset)
    {
        var length = BinaryPrimitives.ReadInt32BigEndian(payload.AsSpan(offset, sizeof(int)));
        offset += sizeof(int) + length;
    }
}
