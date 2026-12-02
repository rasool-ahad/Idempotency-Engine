using Idempotent.Engine.Abstractions;

namespace Idempotent.Engine.Core;

/// <summary>Describes one already-validated, transport-neutral idempotent request.</summary>
public sealed class IdempotencyOperation
{
    /// <summary>Gets the logical scope and client key.</summary>
    public StoreIdentity Identity { get; }
    /// <summary>Gets the versioned request fingerprint.</summary>
    public RequestFingerprint Fingerprint { get; }
    /// <summary>Gets the effective policy for this operation.</summary>
    public IdempotencyPolicy Policy { get; }

    /// <summary>Creates an operation from its resolved values.</summary>
    public IdempotencyOperation(StoreIdentity identity, RequestFingerprint fingerprint, IdempotencyPolicy policy)
    {
        Identity = identity ?? throw new ArgumentNullException(nameof(identity));
        Fingerprint = fingerprint ?? throw new ArgumentNullException(nameof(fingerprint));
        Policy = policy ?? throw new ArgumentNullException(nameof(policy));
        if (string.IsNullOrWhiteSpace(identity.Scope))
            throw new ArgumentException("Scope is required.", nameof(identity));
        if (string.IsNullOrWhiteSpace(identity.Key))
            throw new ArgumentException("Key is required.", nameof(identity));
        if (fingerprint.Version <= 0 || fingerprint.Digest.Length != 32)
            throw new ArgumentException("A positive fingerprint version and 32-byte digest are required.", nameof(fingerprint));
    }
}
