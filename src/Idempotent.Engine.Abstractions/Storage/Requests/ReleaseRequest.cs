namespace Idempotent.Engine.Abstractions;

/// <summary>Requests release after Core has proved that downstream execution never started.</summary>
/// <param name="Identity">The logical scope and key.</param>
/// <param name="OwnerToken">The token returned to the acquiring owner.</param>
public sealed record ReleaseRequest(StoreIdentity Identity, OwnerToken OwnerToken);
