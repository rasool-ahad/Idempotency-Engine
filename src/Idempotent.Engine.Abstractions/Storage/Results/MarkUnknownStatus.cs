namespace Idempotent.Engine.Abstractions;

/// <summary>Possible outcomes of marking an uncertain execution.</summary>
public enum MarkUnknownStatus
{
    /// <summary>The reservation was protected as an unknown outcome.</summary>
    MarkedUnknown,
    /// <summary>The same owner already marked the outcome unknown.</summary>
    AlreadyUnknown,
    /// <summary>A completed reservation was not changed.</summary>
    AlreadyCompleted,
    /// <summary>A different token owns the reservation.</summary>
    OwnershipLost,
    /// <summary>The reservation cannot be marked unknown from its current state.</summary>
    InvalidState,
    /// <summary>The reservation is absent.</summary>
    Missing,
    /// <summary>The persisted record is malformed or contradictory.</summary>
    InconsistentState
}
