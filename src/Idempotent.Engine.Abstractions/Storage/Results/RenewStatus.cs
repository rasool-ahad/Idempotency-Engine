namespace Idempotent.Engine.Abstractions;

/// <summary>Possible outcomes of a lease renewal.</summary>
public enum RenewStatus
{
    /// <summary>The owner's lease was extended.</summary>
    Renewed,
    /// <summary>A different token owns the reservation.</summary>
    OwnershipLost,
    /// <summary>The matching owner's lease has expired.</summary>
    LeaseExpired,
    /// <summary>The reservation cannot be renewed from its current state.</summary>
    InvalidState,
    /// <summary>The reservation is absent.</summary>
    Missing,
    /// <summary>The persisted record is malformed or contradictory.</summary>
    InconsistentState
}
