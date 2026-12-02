using System.Security.Cryptography;
using Idempotent.Engine.Abstractions;

namespace Idempotent.Engine.Core;

/// <summary>Tracks ownership from acquisition through completion or conservative cleanup.</summary>
public sealed class IdempotencyExecution : IAsyncDisposable
{
    private readonly IIdempotencyStore _store;
    private readonly StoreIdentity _identity;
    private readonly OwnerToken _ownerToken;
    private readonly IdempotencyPolicy _policy;
    private readonly Guid _completionId = Guid.NewGuid();
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _started;
    private bool _settled;
    private bool _disposed;

    internal IdempotencyExecution(IIdempotencyStore store, StoreIdentity identity, OwnerToken ownerToken, IdempotencyPolicy policy)
    {
        _store = store;
        _identity = identity;
        _ownerToken = ownerToken;
        _policy = policy;
    }

    /// <summary>Records that downstream execution may begin; call immediately before invoking it.</summary>
    public void MarkExecutionStarted()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(IdempotencyExecution));
        if (_settled) throw new InvalidOperationException("The execution has already settled.");
        _started = true;
    }

    /// <summary>Commits a complete response for the current owner.</summary>
    /// <remarks>The response must already be bounded and represent a supported terminal outcome.</remarks>
    public async Task<CompleteStatus> CompleteAsync(StoredResponse response, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(response);
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfUnavailable();
            if (!_started) throw new InvalidOperationException("Downstream execution has not started.");
            var bytes = response.Bytes.ToArray();
            var request = new CompleteRequest(_identity, _ownerToken, _completionId,
                new StoredResponse(bytes), SHA256.HashData(bytes),
                _policy.ResponseRetention, _policy.KeyProtectionRetention);
            var status = await _store.CompleteAsync(request, cancellationToken).ConfigureAwait(false);
            _settled = status is CompleteStatus.Completed or CompleteStatus.AlreadyCompleted;
            return status;
        }
        finally { _gate.Release(); }
    }

    /// <summary>Protects a key when downstream effects cannot be proven absent.</summary>
    public async Task<MarkUnknownStatus> MarkUnknownAsync(string reasonCode, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reasonCode);
        if (reasonCode.Length > 64 || reasonCode.Any(character =>
                !(char.IsAsciiLetterOrDigit(character) || character == '_')))
            throw new ArgumentException("Reason code must contain 1–64 ASCII letters, digits, or underscores.", nameof(reasonCode));
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ThrowIfUnavailable();
            if (!_started) throw new InvalidOperationException("Downstream execution has not started.");
            var status = await _store.MarkUnknownAsync(
                new MarkUnknownRequest(_identity, _ownerToken, reasonCode, _policy.KeyProtectionRetention),
                cancellationToken).ConfigureAwait(false);
            _settled = status is MarkUnknownStatus.MarkedUnknown or MarkUnknownStatus.AlreadyUnknown or MarkUnknownStatus.AlreadyCompleted;
            return status;
        }
        finally { _gate.Release(); }
    }

    /// <summary>Releases a proven unused key or conservatively marks a started execution unknown.</summary>
    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_disposed) return;
            _disposed = true;
            if (_settled) return;
            if (_started)
                await _store.MarkUnknownAsync(
                    new MarkUnknownRequest(_identity, _ownerToken, "UNSETTLED_EXECUTION", _policy.KeyProtectionRetention),
                    CancellationToken.None).ConfigureAwait(false);
            else
                await _store.ReleaseAsync(new ReleaseRequest(_identity, _ownerToken), CancellationToken.None).ConfigureAwait(false);
        }
        finally { _gate.Release(); }
    }

    private void ThrowIfUnavailable()
    {
        if (_disposed) throw new ObjectDisposedException(nameof(IdempotencyExecution));
        if (_settled) throw new InvalidOperationException("The execution has already settled.");
    }
}
