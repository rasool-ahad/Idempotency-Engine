namespace Idempotent.Engine.Core;

/// <summary>Validated, transport-neutral settings for one idempotent operation.</summary>
public sealed record IdempotencyPolicy
{
    /// <summary>Gets the behavior for a concurrent request.</summary>
    public InProgressBehavior InProgressBehavior { get; }
    /// <summary>Gets the maximum wait for a concurrent request.</summary>
    public TimeSpan WaitTimeout { get; }
    /// <summary>Gets the owner's lease duration.</summary>
    public TimeSpan LeaseDuration { get; }
    /// <summary>Gets the interval between lease renewals.</summary>
    public TimeSpan RenewalInterval { get; }
    /// <summary>Gets the lifetime of a replayable response after completion.</summary>
    public TimeSpan ResponseRetention { get; }
    /// <summary>Gets the lifetime of key protection after completion or an unknown outcome.</summary>
    public TimeSpan KeyProtectionRetention { get; }

    /// <summary>Creates a policy and rejects unsafe duration combinations.</summary>
    public IdempotencyPolicy(
        InProgressBehavior inProgressBehavior = InProgressBehavior.Reject,
        TimeSpan? waitTimeout = null,
        TimeSpan? leaseDuration = null,
        TimeSpan? renewalInterval = null,
        TimeSpan? responseRetention = null,
        TimeSpan? keyProtectionRetention = null)
    {
        if (!Enum.IsDefined(inProgressBehavior))
            throw new ArgumentOutOfRangeException(nameof(inProgressBehavior));

        InProgressBehavior = inProgressBehavior;
        WaitTimeout = Positive(waitTimeout ?? TimeSpan.FromSeconds(10), nameof(waitTimeout));
        LeaseDuration = Positive(leaseDuration ?? TimeSpan.FromSeconds(30), nameof(leaseDuration));
        RenewalInterval = Positive(renewalInterval ?? TimeSpan.FromSeconds(10), nameof(renewalInterval));
        ResponseRetention = Positive(responseRetention ?? TimeSpan.FromHours(24), nameof(responseRetention));
        KeyProtectionRetention = Positive(keyProtectionRetention ?? TimeSpan.FromHours(48), nameof(keyProtectionRetention));

        if (RenewalInterval >= LeaseDuration)
            throw new ArgumentException("Renewal interval must be shorter than the lease.", nameof(renewalInterval));
        if (KeyProtectionRetention < ResponseRetention)
            throw new ArgumentException("Key protection must last at least as long as response retention.", nameof(keyProtectionRetention));
        if (KeyProtectionRetention > TimeSpan.MaxValue - LeaseDuration)
            throw new ArgumentException("Lease plus key protection exceeds the supported duration range.", nameof(keyProtectionRetention));
    }

    private static TimeSpan Positive(TimeSpan value, string name) => value >= TimeSpan.FromMilliseconds(1)
        ? value : throw new ArgumentOutOfRangeException(name, "Duration must be at least one millisecond.");
}
