namespace Idempotent.Engine.Core;

/// <summary>Optional endpoint values merged over a validated global policy.</summary>
public sealed class IdempotencyPolicyOverrides
{
    /// <summary>Gets or sets the endpoint's in-progress behavior.</summary>
    public InProgressBehavior? InProgressBehavior { get; set; }
    /// <summary>Gets or sets the endpoint's wait timeout.</summary>
    public TimeSpan? WaitTimeout { get; set; }
    /// <summary>Gets or sets the endpoint's response retention.</summary>
    public TimeSpan? ResponseRetention { get; set; }
    /// <summary>Gets or sets the endpoint's key-protection retention.</summary>
    public TimeSpan? KeyProtectionRetention { get; set; }

    /// <summary>Applies only explicitly supplied values and validates the effective policy.</summary>
    public IdempotencyPolicy ApplyTo(IdempotencyPolicy globalPolicy)
    {
        ArgumentNullException.ThrowIfNull(globalPolicy);
        return new IdempotencyPolicy(
            InProgressBehavior ?? globalPolicy.InProgressBehavior,
            WaitTimeout ?? globalPolicy.WaitTimeout,
            globalPolicy.LeaseDuration,
            globalPolicy.RenewalInterval,
            ResponseRetention ?? globalPolicy.ResponseRetention,
            KeyProtectionRetention ?? globalPolicy.KeyProtectionRetention);
    }
}
