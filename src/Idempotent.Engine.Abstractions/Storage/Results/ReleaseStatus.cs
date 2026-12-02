namespace Idempotent.Engine.Abstractions;

/// <summary>Possible outcomes of a proven pre-execution release.</summary>
public enum ReleaseStatus
{
    /// <summary>The reservation and any orphan response were removed.</summary>
    Released,
    /// <summary>A different token owns the reservation.</summary>
    OwnershipLost,
    /// <summary>The matching owner's lease has expired.</summary>
    LeaseExpired,
    /// <summary>The reservation cannot be released from its current state.</summary>
    InvalidState,
    /// <summary>The reservation is absent.</summary>
    Missing,
    /// <summary>The persisted record is malformed or contradictory.</summary>
    InconsistentState
}
