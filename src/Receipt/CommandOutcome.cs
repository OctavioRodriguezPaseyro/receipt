namespace Receipt;

/// <summary>
/// Opaque serialized outcome of a command handler. The runner stores this
/// payload in the receipt; the host adapter serializes and deserializes it
/// with full type knowledge. Core never interprets the bytes.
/// </summary>
public sealed record CommandOutcome(byte[]? Payload);
