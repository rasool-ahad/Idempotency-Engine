namespace Idempotent.Engine.Abstractions;

/// <summary>Possible outcomes of an authoritative read.</summary>
public enum ReadStatus
{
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
    /// <summary>The reservation is absent; waiting callers must not acquire it.</summary>
    Missing,
    /// <summary>The persisted record is malformed or contradictory.</summary>
    InconsistentState
}
