namespace Idempotent.Engine.Abstractions;

/// <summary>Contains opaque response bytes serialized by the HTTP adapter.</summary>
/// <param name="Bytes">The complete serialized response.</param>
public sealed record StoredResponse(ReadOnlyMemory<byte> Bytes);
