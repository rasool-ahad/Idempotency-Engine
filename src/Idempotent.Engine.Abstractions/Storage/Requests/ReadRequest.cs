namespace Idempotent.Engine.Abstractions;

/// <summary>Requests a consistent read without acquiring or extending ownership.</summary>
/// <param name="Identity">The logical scope and key.</param>
/// <param name="Fingerprint">The expected request fingerprint.</param>
public sealed record ReadRequest(StoreIdentity Identity, RequestFingerprint Fingerprint);
