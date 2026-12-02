namespace Idempotent.Engine.Abstractions;

/// <summary>Possible outcomes of an atomic acquisition.</summary>
public enum AcquireStatus
{
    /// <summary>The caller owns a newly created reservation.</summary>
    Acquired,
    /// <summary>A complete response can be replayed.</summary>
    Replay,
    /// <summary>The original owner has an active lease.</summary>
    InProgress,
    /// <summary>The response expired while the key remains protected.</summary>
    ResponseExpired,
    /// <summary>The key was previously used for a different request.</summary>
    FingerprintMismatch,
    /// <summary>The business outcome cannot safely be inferred.</summary>
    UnknownOutcome,
    /// <summary>The persisted record is malformed or contradictory.</summary>
    InconsistentState
}
