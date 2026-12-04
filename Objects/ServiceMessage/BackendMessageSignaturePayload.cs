using System;
using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using NetworkMonitor.Objects;

namespace NetworkMonitor.Objects.ServiceMessage;

public static class BackendMessageSignaturePayload
{
    public static byte[] Create(string operation, string appId, IBackendSignedMessage message)
    {
        var signature = message.BackendSignature;
        string json;
        try
        {
            message.BackendSignature = string.Empty;
            json = JsonSerializer.Serialize(message, message.GetType(), SourceGenerationContext.Default);
        }
        finally
        {
            message.BackendSignature = signature;
        }

        return Pack(operation, appId, json);
    }

    public static byte[] CreateForProcessor(string operation, string target, object message)
    {
        if (message is IBackendSignedMessage signed) return Create(operation, target, signed);
        return Pack(operation, target, JsonSerializer.Serialize(message, message.GetType(), SourceGenerationContext.Default));
    }

    /// <summary>
    /// Builds the signed payload from the exact JSON of the received <c>data</c>
    /// object, replacing only the string value of <c>BackendSignature</c> with
    /// <c>""</c>. The object is never deserialized and reserialized, so fields
    /// the local build does not know about do not change the payload.
    /// Returns null when the JSON is not a single object with exactly one
    /// string <c>BackendSignature</c>, or when it does not match
    /// <paramref name="expectedSignature"/>.
    /// </summary>
    public static byte[]? CreateFromRaw(string operation, string target, string rawDataJson,
        string? expectedSignature = null)
    {
        if (rawDataJson is null) return null;
        return CreateFromRaw(operation, target, Encoding.UTF8.GetBytes(rawDataJson), expectedSignature);
    }

    /// <summary>
    /// Span overload of <see cref="CreateFromRaw(string, string, string, string?)"/>.
    /// </summary>
    public static byte[]? CreateFromRaw(string operation, string target, ReadOnlySpan<byte> rawDataJson,
        string? expectedSignature = null)
    {
        if (rawDataJson.IsEmpty) return null;

        var signatureStart = -1;
        var signatureEnd = -1;
        var matches = 0;
        try
        {
            var reader = new Utf8JsonReader(rawDataJson, new JsonReaderOptions
            {
                CommentHandling = JsonCommentHandling.Disallow,
                AllowTrailingCommas = false,
                MaxDepth = 64
            });
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject) return null;
            var sawRootEnd = false;
            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.EndObject && reader.CurrentDepth == 0)
                {
                    sawRootEnd = true;
                    break;
                }
                if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth != 1) continue;
                var isSignature = reader.ValueTextEquals("BackendSignature");
                if (!reader.Read()) return null;
                if (!isSignature) continue;
                matches++;
                if (reader.TokenType != JsonTokenType.String) return null;
                if (expectedSignature is not null &&
                    !string.Equals(reader.GetString(), expectedSignature, StringComparison.Ordinal)) return null;
                signatureStart = checked((int)reader.TokenStartIndex);
                signatureEnd = checked((int)reader.BytesConsumed);
            }
            if (!sawRootEnd || reader.Read()) return null;
        }
        catch (JsonException)
        {
            return null;
        }
        catch (InvalidOperationException)
        {
            return null;
        }

        if (matches != 1 || signatureStart < 0 || signatureEnd - signatureStart < 2) return null;
        return PackRaw(operation, target, rawDataJson, signatureStart, signatureEnd);
    }

    private static byte[] Pack(string operation, string appId, string json)
    {
        var operationBytes = Encoding.UTF8.GetBytes(operation ?? string.Empty);
        var appIdBytes = Encoding.UTF8.GetBytes(appId ?? string.Empty);
        var messageBytes = Encoding.UTF8.GetBytes(json);
        var payload = new byte[sizeof(int) * 3 + operationBytes.Length + appIdBytes.Length + messageBytes.Length];
        var offset = 0;
        WritePart(payload, ref offset, operationBytes);
        WritePart(payload, ref offset, appIdBytes);
        WritePart(payload, ref offset, messageBytes);
        return payload;
    }

    private static byte[] PackRaw(string operation, string target, ReadOnlySpan<byte> json,
        int replaceStart, int replaceEnd)
    {
        var operationBytes = Encoding.UTF8.GetBytes(operation ?? string.Empty);
        var targetBytes = Encoding.UTF8.GetBytes(target ?? string.Empty);
        var jsonLength = json.Length - (replaceEnd - replaceStart) + 2;
        var payload = new byte[sizeof(int) * 3 + operationBytes.Length + targetBytes.Length + jsonLength];
        var offset = 0;
        WritePart(payload, ref offset, operationBytes);
        WritePart(payload, ref offset, targetBytes);
        BinaryPrimitives.WriteInt32BigEndian(payload.AsSpan(offset, sizeof(int)), jsonLength);
        offset += sizeof(int);
        json[..replaceStart].CopyTo(payload.AsSpan(offset));
        offset += replaceStart;
        payload[offset++] = (byte)'"';
        payload[offset++] = (byte)'"';
        json[replaceEnd..].CopyTo(payload.AsSpan(offset));
        return payload;
    }

    private static void WritePart(byte[] destination, ref int offset, byte[] value)
    {
        BinaryPrimitives.WriteInt32BigEndian(destination.AsSpan(offset, sizeof(int)), value.Length);
        offset += sizeof(int);
        value.CopyTo(destination, offset);
        offset += value.Length;
    }
}
