namespace Idempotent.Engine.Abstractions;

/// <summary>Requests an ownership lease extension.</summary>
/// <param name="Identity">The logical scope and key.</param>
/// <param name="OwnerToken">The token returned to the acquiring owner.</param>
/// <param name="LeaseDuration">The new lease duration from storage-server time.</param>
/// <param name="KeyProtectionRetention">Protection after the new lease deadline.</param>
public sealed record RenewRequest(StoreIdentity Identity, OwnerToken OwnerToken, TimeSpan LeaseDuration, TimeSpan KeyProtectionRetention);
