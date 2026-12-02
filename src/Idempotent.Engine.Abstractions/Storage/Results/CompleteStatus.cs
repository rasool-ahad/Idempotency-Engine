namespace Idempotent.Engine.Abstractions;

/// <summary>Possible outcomes of an atomic completion.</summary>
public enum CompleteStatus
{
    /// <summary>The response and reservation were committed atomically.</summary>
    Completed,
    /// <summary>The same completion ID and digest were already committed.</summary>
    AlreadyCompleted,
    /// <summary>A different token owns the reservation.</summary>
    OwnershipLost,
    /// <summary>The matching owner's lease has expired.</summary>
    LeaseExpired,
    /// <summary>The reservation cannot be completed from its current state.</summary>
    InvalidState,
    /// <summary>The reservation is absent.</summary>
    Missing,
    /// <summary>The persisted record is malformed or contradictory.</summary>
    InconsistentState
}
