using Idempotent.Engine.Abstractions;

namespace Idempotent.Engine.Core;

/// <summary>One decision returned before the downstream operation is invoked.</summary>
public abstract record BeginResult
{
    private BeginResult() { }

    /// <summary>The caller owns the key and may execute once through this session.</summary>
    public sealed record Acquired(IdempotencyExecution Execution) : BeginResult;
    /// <summary>The original response is available for replay.</summary>
    public sealed record Replay(StoredResponse Response) : BeginResult;
    /// <summary>The original owner is still running and rejection was selected.</summary>
    public sealed record InProgress : BeginResult;
    /// <summary>The configured wait elapsed without a replayable result.</summary>
    public sealed record WaitTimedOut : BeginResult;
    /// <summary>The same key was used with a different request fingerprint.</summary>
    public sealed record FingerprintMismatch : BeginResult;
    /// <summary>The response is gone but the key remains protected.</summary>
    public sealed record ResponseExpired : BeginResult;
    /// <summary>The business outcome is uncertain, so execution is forbidden.</summary>
    public sealed record UnknownOutcome : BeginResult;
}
