using Idempotent.Engine.Core;

namespace Idempotent.Engine.AspNetCore;

/// <summary>Endpoint-level settings that override only explicitly configured global values.</summary>
public sealed class IdempotencyEndpointOptions
{
    /// <summary>Gets or sets an optional trusted scope override for this endpoint.</summary>
    public string? Scope { get; set; }
    /// <summary>Gets the endpoint's optional policy overrides.</summary>
    public IdempotencyPolicyOverrides Policy { get; } = new();

    /// <summary>Validates endpoint settings and merges them over the global policy.</summary>
    public IdempotencyPolicy ToPolicy(IdempotencyPolicy globalPolicy)
    {
        if (Scope is not null && string.IsNullOrWhiteSpace(Scope))
            throw new ArgumentException("Scope cannot be empty or whitespace.", nameof(Scope));
        return Policy.ApplyTo(globalPolicy);
    }
}
