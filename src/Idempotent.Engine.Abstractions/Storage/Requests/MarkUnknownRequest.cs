namespace Idempotent.Engine.Abstractions;

/// <summary>Requests a conservative transition to an unknown business outcome.</summary>
/// <param name="Identity">The logical scope and key.</param>
/// <param name="OwnerToken">The token returned to the acquiring owner.</param>
/// <param name="ReasonCode">A bounded, non-sensitive diagnostic code.</param>
/// <param name="KeyProtectionRetention">Protection after marking the outcome unknown.</param>
public sealed record MarkUnknownRequest(StoreIdentity Identity, OwnerToken OwnerToken, string ReasonCode, TimeSpan KeyProtectionRetention);
