using Idempotent.Engine.Abstractions;
using Idempotent.Engine.AspNetCore;
using Idempotent.Engine.Redis;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;

namespace Idempotent.Engine.UnitTests;

public sealed class IdentityTests
{
    private static readonly IdempotencyOptions Options = new();

    [Theory]
    [InlineData("a")]
    [InlineData("abc.DEF_123~-")]
    [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")]
    public void Accepts_exact_valid_ascii_keys(string key)
    {
        Assert.True(IdempotencyKeyValidator.IsValid(key, 128));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" a")]
    [InlineData("a ")]
    [InlineData("a/b")]
    [InlineData("a+b")]
    [InlineData("é")]
    [InlineData("a\nb")]
    public void Rejects_invalid_keys_without_trimming(string? key)
    {
        Assert.False(IdempotencyKeyValidator.IsValid(key, 128));
    }

    [Fact]
    public void Configured_maximum_length_is_enforced()
    {
        Assert.True(IdempotencyKeyValidator.IsValid("abcd", 4));
        Assert.False(IdempotencyKeyValidator.IsValid("abcde", 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => IdempotencyKeyValidator.IsValid("a", 129));
    }

    [Fact]
    public async Task Selected_endpoints_have_stable_separate_scopes()
    {
        var first = Context("/payments", "POST");
        var same = Context("/payments", "POST");
        var otherRoute = Context("/refunds", "POST");
        var otherMethod = Context("/payments", "DELETE");

        var one = await IdempotencyIdentityFactory.CreateAsync(first, "same-key", Options);
        var two = await IdempotencyIdentityFactory.CreateAsync(same, "same-key", Options);
        var three = await IdempotencyIdentityFactory.CreateAsync(otherRoute, "same-key", Options);
        var four = await IdempotencyIdentityFactory.CreateAsync(otherMethod, "same-key", Options);

        Assert.Equal(one, two);
        Assert.NotEqual(one.Scope, three.Scope);
        Assert.NotEqual(one.Scope, four.Scope);
        Assert.StartsWith("endpoint:v1:", one.Scope);
    }

    [Fact]
    public async Task Custom_resolver_is_used_only_when_supplied_and_isolates_callers()
    {
        var context = Context("/payments", "POST");
        var resolver = new TestResolver("tenant-a");
        var normal = await IdempotencyIdentityFactory.CreateAsync(context, "key", Options);
        Assert.Equal(0, resolver.Calls);

        var tenantA = await IdempotencyIdentityFactory.CreateAsync(context, "key", Options, resolver);
        resolver.Scope = "tenant-b";
        var tenantB = await IdempotencyIdentityFactory.CreateAsync(context, "key", Options, resolver);

        Assert.Equal(2, resolver.Calls);
        Assert.NotEqual(normal.Scope, tenantA.Scope);
        Assert.NotEqual(tenantA.Scope, tenantB.Scope);
        Assert.NotEqual(RedisKeyNames.ForIdentity(tenantA), RedisKeyNames.ForIdentity(tenantB));
    }

    [Fact]
    public async Task Rejects_ambiguous_custom_scope_values()
    {
        var context = new DefaultHttpContext();
        foreach (var scope in new[] { "", "   ", "\ud800" })
        {
            await Assert.ThrowsAsync<ArgumentException>(async () =>
                await IdempotencyIdentityFactory.CreateAsync(context, "key", Options, new TestResolver(scope)));
        }

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await IdempotencyIdentityFactory.CreateAsync(context, "key", Options));
    }

    [Fact]
    public async Task Invalid_key_is_rejected_before_scope_resolution()
    {
        var resolver = new TestResolver("tenant-a");
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await IdempotencyIdentityFactory.CreateAsync(new DefaultHttpContext(), " bad ", Options, resolver));
        Assert.Equal(0, resolver.Calls);
    }

    [Fact]
    public async Task Explicit_scope_override_has_precedence_and_is_validated()
    {
        var resolver = new TestResolver("tenant-a");
        var identity = await IdempotencyIdentityFactory.CreateAsync(
            new DefaultHttpContext(), "key", Options, resolver, "trusted-operation");

        Assert.Equal("trusted-operation", identity.Scope);
        Assert.Equal(0, resolver.Calls);
        await Assert.ThrowsAsync<ArgumentException>(async () =>
            await IdempotencyIdentityFactory.CreateAsync(
                new DefaultHttpContext(), "key", Options, resolver, "   "));
    }

    [Fact]
    public void Framing_prevents_concatenation_ambiguity_and_names_hide_raw_values()
    {
        var left = RedisKeyNames.ForIdentity(new StoreIdentity("ab", "c"));
        var right = RedisKeyNames.ForIdentity(new StoreIdentity("a", "bc"));
        var caseChanged = RedisKeyNames.ForIdentity(new StoreIdentity("ab", "C"));

        Assert.NotEqual(left, right);
        Assert.NotEqual(left, caseChanged);
        Assert.Equal(left, RedisKeyNames.ForIdentity(new StoreIdentity("ab", "c")));
        Assert.Matches("^idem:v1:\\{[0-9a-f]{64}\\}:reservation$", left.Reservation);
        Assert.Equal(left.Reservation[..^"reservation".Length], left.Response[..^"response".Length]);
        Assert.DoesNotContain("secret", RedisKeyNames.ForIdentity(new StoreIdentity("secret-scope", "secret-key")).Reservation);
        Assert.DoesNotContain("secret", new StoreIdentity("secret-scope", "secret-key").ToString());
    }

    [Fact]
    public void Custom_scope_components_cannot_collapse_to_the_same_identity()
    {
        var left = IdempotencyScope.FromComponents("ab", "c");
        var right = IdempotencyScope.FromComponents("a", "bc");

        Assert.NotEqual(left, right);
        Assert.Equal(left, IdempotencyScope.FromComponents("ab", "c"));
        Assert.DoesNotContain("ab", left);
        Assert.Throws<ArgumentException>(() => IdempotencyScope.FromComponents("tenant", " "));
        Assert.Throws<ArgumentException>(() => IdempotencyScope.FromComponents("\ud800"));
    }

    private static DefaultHttpContext Context(string route, string method)
    {
        var builder = new RouteEndpointBuilder(_ => Task.CompletedTask, RoutePatternFactory.Parse(route), 0)
        {
            DisplayName = $"{method} {route}"
        };
        builder.Metadata.Add(new HttpMethodMetadata([method]));
        var context = new DefaultHttpContext();
        context.SetEndpoint(builder.Build());
        return context;
    }

    private sealed class TestResolver(string scope) : IIdempotencyScopeResolver
    {
        public string Scope { get; set; } = scope;
        public int Calls { get; private set; }

        public ValueTask<string> ResolveScopeAsync(HttpContext context, CancellationToken cancellationToken)
        {
            Calls++;
            return ValueTask.FromResult(Scope);
        }
    }
}
