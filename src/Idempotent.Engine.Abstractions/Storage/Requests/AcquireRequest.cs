namespace Idempotent.Engine.Abstractions;

/// <summary>Requests an atomic acquisition or inspection of an existing reservation.</summary>
/// <param name="Identity">The logical scope and key.</param>
/// <param name="Fingerprint">The expected request fingerprint.</param>
/// <param name="OwnerToken">A fresh token used only if acquisition succeeds.</param>
/// <param name="LeaseDuration">The initial ownership lease.</param>
/// <param name="KeyProtectionRetention">Protection after the last lease deadline.</param>
public sealed record AcquireRequest(StoreIdentity Identity, RequestFingerprint Fingerprint, OwnerToken OwnerToken, TimeSpan LeaseDuration, TimeSpan KeyProtectionRetention);
