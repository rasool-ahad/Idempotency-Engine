using Idempotent.Engine.AspNetCore;
using Idempotent.Engine.Core;

namespace Idempotent.Engine.UnitTests;

public sealed class PolicyValidationTests
{
    [Fact]
    public void Defaults_match_agreed_retention_and_lease()
    {
        var policy = new IdempotencyOptions().ToPolicy();

        Assert.Equal(InProgressBehavior.Reject, policy.InProgressBehavior);
        Assert.Equal(TimeSpan.FromSeconds(30), policy.LeaseDuration);
        Assert.Equal(TimeSpan.FromSeconds(10), policy.RenewalInterval);
        Assert.Equal(TimeSpan.FromHours(24), policy.ResponseRetention);
        Assert.Equal(TimeSpan.FromHours(48), policy.KeyProtectionRetention);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Rejects_nonpositive_retention(int seconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new IdempotencyPolicy(responseRetention: TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void Rejects_duration_that_cannot_be_stored_as_milliseconds()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new IdempotencyPolicy(leaseDuration: TimeSpan.FromTicks(1)));
    }

    [Fact]
    public void Rejects_key_protection_shorter_than_response_retention()
    {
        Assert.Throws<ArgumentException>(() => new IdempotencyPolicy(
            responseRetention: TimeSpan.FromHours(25),
            keyProtectionRetention: TimeSpan.FromHours(24)));
    }

    [Fact]
    public void Rejects_renewal_at_or_after_lease_expiration()
    {
        Assert.Throws<ArgumentException>(() => new IdempotencyPolicy(
            leaseDuration: TimeSpan.FromSeconds(10),
            renewalInterval: TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public void Endpoint_overrides_inherit_unset_values_and_validate_combination()
    {
        var global = new IdempotencyPolicy();
        var overrides = new IdempotencyPolicyOverrides
        {
            InProgressBehavior = InProgressBehavior.Wait,
            ResponseRetention = TimeSpan.FromHours(30)
        };

        var effective = overrides.ApplyTo(global);
        Assert.Equal(InProgressBehavior.Wait, effective.InProgressBehavior);
        Assert.Equal(global.LeaseDuration, effective.LeaseDuration);
        Assert.Equal(TimeSpan.FromHours(30), effective.ResponseRetention);

        overrides.KeyProtectionRetention = TimeSpan.FromHours(20);
        Assert.Throws<ArgumentException>(() => overrides.ApplyTo(global));
    }

    [Fact]
    public void Rejects_invalid_http_limits_and_header_names()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new IdempotencyOptions
        {
            MaxRequestBodyBytes = 0
        }.ToPolicy());
        Assert.Throws<ArgumentOutOfRangeException>(() => new IdempotencyOptions
        {
            MaxKeyLength = 129
        }.ToPolicy());
        Assert.Throws<ArgumentException>(() => new IdempotencyOptions
        {
            KeyHeaderName = "Invalid Header"
        }.ToPolicy());
    }

    [Fact]
    public void Rejects_empty_endpoint_scope_before_merging()
    {
        var endpoint = new IdempotencyEndpointOptions { Scope = "   " };
        Assert.Throws<ArgumentException>(() => endpoint.ToPolicy(new IdempotencyPolicy()));
    }
}
