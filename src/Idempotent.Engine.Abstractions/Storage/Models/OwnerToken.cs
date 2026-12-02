namespace Idempotent.Engine.Abstractions;

/// <summary>Identifies the current owner of an in-progress reservation.</summary>
/// <param name="Value">An unpredictable token unique to an acquisition attempt.</param>
public sealed record OwnerToken(Guid Value);
