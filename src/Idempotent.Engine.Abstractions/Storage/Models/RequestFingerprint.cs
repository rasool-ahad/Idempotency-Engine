namespace Idempotent.Engine.Abstractions;

/// <summary>Identifies a versioned request fingerprint.</summary>
/// <param name="Version">The fingerprint format version.</param>
/// <param name="Digest">The SHA-256 digest bytes.</param>
public sealed record RequestFingerprint(int Version, ReadOnlyMemory<byte> Digest);
