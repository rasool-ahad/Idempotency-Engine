namespace Idempotent.Engine.Abstractions;

/// <summary>Returns an acquisition decision and replay bytes only when the decision is replay.</summary>
public sealed class AcquireResult
{
    private AcquireResult(AcquireStatus status, StoredResponse? response) { Status = status; Response = response; }
    /// <summary>Gets the decision made atomically by the store.</summary>
    public AcquireStatus Status { get; }
    /// <summary>Gets the complete response when <see cref="Status"/> is <see cref="AcquireStatus.Replay"/>.</summary>
    public StoredResponse? Response { get; }
    /// <summary>Creates a result that does not carry response bytes.</summary>
    public static AcquireResult FromStatus(AcquireStatus status)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        if (status == AcquireStatus.Replay) throw new ArgumentException("Replay requires a response.", nameof(status));
        return new(status, null);
    }
    /// <summary>Creates a replay result with complete response bytes.</summary>
    public static AcquireResult Replay(StoredResponse response) => new(AcquireStatus.Replay, response ?? throw new ArgumentNullException(nameof(response)));
}
