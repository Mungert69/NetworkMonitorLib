namespace NetworkMonitor.Objects.ServiceMessage;

/// <summary>
/// A signed message that can carry the exact JSON text of the received
/// <c>data</c> object. Verification uses these bytes instead of reserializing
/// the typed object, so a receiver built from an older schema can still verify
/// a message that contains fields it does not know about.
///
/// The value is populated by <c>RabbitListenerBase.ConvertToObject</c> and is
/// never serialized.
/// </summary>
public interface IRawSignedMessage
{
    string? RawSignedDataJson { get; set; }
}
