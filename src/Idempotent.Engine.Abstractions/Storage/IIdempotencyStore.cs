namespace Idempotent.Engine.Abstractions;

/// <summary>Provides atomic, authoritative persistence for idempotency reservations.</summary>
/// <remarks>Expected races return typed statuses. Storage failures throw <see cref="IdempotencyStoreException"/>.</remarks>
public interface IIdempotencyStore
{
    /// <summary>Acquires a new reservation or inspects the existing one atomically.</summary>
    Task<AcquireResult> AcquireAsync(AcquireRequest request, CancellationToken cancellationToken);
    /// <summary>Reads one consistent reservation and response snapshot without mutation.</summary>
    Task<ReadResult> ReadAsync(ReadRequest request, CancellationToken cancellationToken);
    /// <summary>Commits a complete response only for the current owner with a live lease.</summary>
    Task<CompleteStatus> CompleteAsync(CompleteRequest request, CancellationToken cancellationToken);
    /// <summary>Marks an uncertain outcome while preserving key protection.</summary>
    Task<MarkUnknownStatus> MarkUnknownAsync(MarkUnknownRequest request, CancellationToken cancellationToken);
    /// <summary>Extends the current owner's unexpired lease.</summary>
    Task<RenewStatus> RenewAsync(RenewRequest request, CancellationToken cancellationToken);
    /// <summary>Releases ownership only after Core proves execution never began.</summary>
    Task<ReleaseStatus> ReleaseAsync(ReleaseRequest request, CancellationToken cancellationToken);
}
