namespace Idempotent.Engine.Abstractions;

/// <summary>Requests an atomic response commit for the current owner.</summary>
/// <param name="Identity">The logical scope and key.</param>
/// <param name="OwnerToken">The token returned to the acquiring owner.</param>
/// <param name="CompletionId">A stable identifier reused for retries of this exact commit.</param>
/// <param name="Response">The complete, bounded serialized response.</param>
/// <param name="ResponseDigest">The SHA-256 digest of the serialized response.</param>
/// <param name="ResponseRetention">How long replay bytes survive after completion.</param>
/// <param name="KeyProtectionRetention">How long the reservation survives after completion.</param>
public sealed record CompleteRequest(StoreIdentity Identity, OwnerToken OwnerToken, Guid CompletionId, StoredResponse Response, ReadOnlyMemory<byte> ResponseDigest, TimeSpan ResponseRetention, TimeSpan KeyProtectionRetention);
