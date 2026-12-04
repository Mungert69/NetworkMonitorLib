# Signed service messages

Message objects in this directory are serialized by the backend, sent over
RabbitMQ/MQTT, and verified by another process. Verification must use the
**exact bytes the sender signed**. It must not deserialize the message into a
typed object and reserialize it to rebuild the payload.

See also:

- [`../../PROCESSOR-COMMAND-SIGNING.md`](../../PROCESSOR-COMMAND-SIGNING.md)
- [`CHAT_PROTOCOL.md`](CHAT_PROTOCOL.md)

## The rule

```text
sender:   data JSON A (BackendSignature = "") -> sign(A) -> publish A with signature
receiver: publish bytes -> replace only the BackendSignature value with "" -> verify
```

The receiver never needs to know the sender's schema. Fields it does not
understand stay in the bytes and therefore stay covered by the signature.

This is the same approach the ESP32 firmware uses
(`NetworkMonitorProcessorAgentEmbedded/firmware/main/command_mldsa.c`): it
preserves the received `data` span and replaces the signature value with `""`.
The ECDSA envelope (`ProcessorSignedCommand`) also carries the exact signed
payload.

## How it works here

1. `RabbitListenerBase.ConvertToObject` keeps the raw `data` text from the
   `JsonElement` and stores it on the message when the type implements
   [`IRawSignedMessage`](IRawSignedMessage.cs).

   ```csharp
   if (result is IRawSignedMessage rawSignedMessage)
       rawSignedMessage.RawSignedDataJson = rawDataJson;
   ```

   `RawSignedDataJson` is `[JsonIgnore]`; it is never sent back on the wire.

2. [`BackendMessageSignaturePayload.CreateFromRaw`](BackendMessageSignaturePayload.cs)
   parses the raw JSON, requires exactly one top-level string
   `BackendSignature`, and packs:

   - big-endian length-prefixed `operation`
   - big-endian length-prefixed `target` (routing id)
   - the raw JSON with only the signature value replaced by `""`

   It rejects duplicate `BackendSignature`, missing/non-string signatures,
   trailing content, and a signature that does not match the typed value.

3. The processor verifier (`AuthKeySignatureVerifier`) uses the raw payload when
   `RawSignedDataJson` is present and falls back to the typed payload only for
   messages that do not carry raw bytes.

## Adding a field

With this contract, adding a field to a signed object is safe for receivers
that use raw verification, even if they do not know the field. There is no
requirement to make new fields nullable or omitted.

The requirements are on the sender, not on the shape:

- Sign the exact JSON that is published as `data`. Today
  `BackendMessageSignaturePayload.Create` serializes the typed object and
  `RabbitRepo` serializes the `CloudEvent` separately. Both use
  `SourceGenerationContext.Default`, and
  `RawSignedMessageCaptureTests.PublishedDataBytesMatchStandaloneSerialization`
  pins that they produce identical bytes. Keep that invariant.
- Do not modify the object between signing and publishing.
- Keep `BackendSignature` serialized on the wire (it is the field being
  normalized).

## Adding a signed message type

- Implement `IRawSignedMessage` on types that are received and verified, so the
  listener can attach the raw JSON.
- Use `CreateFromRaw` in the verifier instead of
  `BackendMessageSignaturePayload.Create`.
- Verify before acting on the typed object.

## Compatibility

- Old senders and new receivers: the bytes are whatever the sender published,
  so verification is unchanged.
- New senders and old receivers: only works if the old receiver uses raw
  verification. A receiver that reserializes a typed object still drops fields
  it does not know.
- The ESP32 firmware already uses raw verification and needs no change for a
  schema-only change.

## Remaining gap: HMAC paths

`BackendMessageHmacService.VerifyAsync` and the LLM HMAC verifier still take a
typed message and rebuild the payload with
`BackendMessageSignaturePayload.Create`. They have the same schema-skew
fragility and can adopt `CreateFromRaw` the same way. The raw JSON is already
captured on messages that implement `IRawSignedMessage`.

## Checklist

- [ ] Receiver uses `CreateFromRaw` and the raw `data` bytes.
- [ ] Message type implements `IRawSignedMessage`.
- [ ] `RawSignedDataJson` is `[JsonIgnore]`.
- [ ] Signer and publisher produce identical `data` bytes (pinned by test).
- [ ] Duplicate/missing `BackendSignature` is rejected.
- [ ] Signature is verified before the typed object is used.
