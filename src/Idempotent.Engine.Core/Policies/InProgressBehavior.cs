namespace Idempotent.Engine.Core;

/// <summary>Determines how a duplicate request is handled while its owner is active.</summary>
public enum InProgressBehavior
{
    /// <summary>Return an in-progress decision immediately.</summary>
    Reject,
    /// <summary>Wait for a bounded period for a replayable result.</summary>
    Wait
}
