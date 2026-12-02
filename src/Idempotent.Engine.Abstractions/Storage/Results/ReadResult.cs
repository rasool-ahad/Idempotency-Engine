namespace Idempotent.Engine.Abstractions;

/// <summary>Returns an authoritative read decision and replay bytes only for replay.</summary>
public sealed class ReadResult
{
    private ReadResult(ReadStatus status, StoredResponse? response) { Status = status; Response = response; }
    /// <summary>Gets the read decision.</summary>
    public ReadStatus Status { get; }
    /// <summary>Gets the complete response when <see cref="Status"/> is <see cref="ReadStatus.Replay"/>.</summary>
    public StoredResponse? Response { get; }
    /// <summary>Creates a result that does not carry response bytes.</summary>
    public static ReadResult FromStatus(ReadStatus status)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        if (status == ReadStatus.Replay) throw new ArgumentException("Replay requires a response.", nameof(status));
        return new(status, null);
    }
    /// <summary>Creates a replay result with complete response bytes.</summary>
    public static ReadResult Replay(StoredResponse response) => new(ReadStatus.Replay, response ?? throw new ArgumentNullException(nameof(response)));
}
