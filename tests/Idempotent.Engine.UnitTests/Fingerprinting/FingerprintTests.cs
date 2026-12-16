using System.Text;
using Idempotent.Engine.AspNetCore;
using Microsoft.AspNetCore.Http;

namespace Idempotent.Engine.UnitTests;

public sealed class FingerprintTests
{
    [Fact]
    public async Task Equivalent_json_has_the_same_fingerprint_and_body_remains_readable()
    {
        var first = Context("{ \"z\": [1, {\"b\":2, \"a\": 4.50}], \"a\": 1e30 }", "application/json");
        var second = Context("{\"a\":1E+30,\"z\":[1,{\"a\":4.5,\"b\":2}]}", "Application/JSON");
        var provider = new DefaultHttpRequestFingerprintProvider(new());

        var left = await provider.ComputeAsync(first, default);
        var right = await provider.ComputeAsync(second, default);

        Assert.Equal(1, left.Version);
        Assert.Equal(32, left.Digest.Length);
        Assert.Equal(left.Digest.ToArray(), right.Digest.ToArray());
        Assert.Equal(0, first.Request.Body.Position);
        using var reader = new StreamReader(first.Request.Body, Encoding.UTF8, leaveOpen: true);
        Assert.Equal("{ \"z\": [1, {\"b\":2, \"a\": 4.50}], \"a\": 1e30 }", await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task Changed_payload_or_selected_header_changes_fingerprint()
    {
        var options = new IdempotencyOptions();
        options.FingerprintHeaders.Add("X-Operation-Mode");
        var provider = new DefaultHttpRequestFingerprintProvider(options);
        var baseline = Context("{\"amount\":10}", "application/json");
        baseline.Request.Headers["X-Operation-Mode"] = "fast";
        var changedBody = Context("{\"amount\":11}", "application/json");
        changedBody.Request.Headers["X-Operation-Mode"] = "fast";
        var changedHeader = Context("{\"amount\":10}", "application/json");
        changedHeader.Request.Headers["X-Operation-Mode"] = "slow";

        var original = await provider.ComputeAsync(baseline, default);
        Assert.NotEqual(original.Digest.ToArray(), (await provider.ComputeAsync(changedBody, default)).Digest.ToArray());
        Assert.NotEqual(original.Digest.ToArray(), (await provider.ComputeAsync(changedHeader, default)).Digest.ToArray());
    }

    [Fact]
    public async Task Volatile_and_sensitive_headers_are_excluded_by_default()
    {
        var first = Context("{}", "application/json");
        first.Request.Headers.Authorization = "Bearer secret-a";
        first.Request.Headers.Date = "Wed, 01 Jan 2025 00:00:00 GMT";
        first.Request.Headers.Cookie = "session=a";
        first.Request.Headers["X-Request-Id"] = "one";
        var second = Context("{}", "application/json");
        second.Request.Headers.Authorization = "Bearer secret-b";
        second.Request.Headers.Date = "Thu, 02 Jan 2025 00:00:00 GMT";
        second.Request.Headers.Cookie = "session=b";
        second.Request.Headers["X-Request-Id"] = "two";
        var provider = new DefaultHttpRequestFingerprintProvider(new());

        Assert.Equal((await provider.ComputeAsync(first, default)).Digest.ToArray(),
            (await provider.ComputeAsync(second, default)).Digest.ToArray());
    }

    [Fact]
    public async Task Effective_target_and_method_are_included_and_can_be_disabled()
    {
        var first = Context("", null);
        first.Request.Path = "/orders/1";
        first.Request.QueryString = new QueryString("?x=1&y=2");
        var otherRoute = Context("", null);
        otherRoute.Request.Path = "/orders/2";
        otherRoute.Request.QueryString = first.Request.QueryString;
        var otherMethod = Context("", null);
        otherMethod.Request.Path = first.Request.Path;
        otherMethod.Request.QueryString = first.Request.QueryString;
        otherMethod.Request.Method = "DELETE";
        var provider = new DefaultHttpRequestFingerprintProvider(new());
        var baseline = await provider.ComputeAsync(first, default);
        Assert.NotEqual(baseline.Digest.ToArray(), (await provider.ComputeAsync(otherRoute, default)).Digest.ToArray());
        Assert.NotEqual(baseline.Digest.ToArray(), (await provider.ComputeAsync(otherMethod, default)).Digest.ToArray());

        var options = new IdempotencyOptions();
        options.Fingerprint.IncludeMethod = false;
        options.Fingerprint.IncludeRoute = false;
        provider = new DefaultHttpRequestFingerprintProvider(options);
        Assert.Equal((await provider.ComputeAsync(first, default)).Digest.ToArray(),
            (await provider.ComputeAsync(otherMethod, default)).Digest.ToArray());
    }

    [Fact]
    public async Task Empty_and_non_json_bodies_are_deterministic()
    {
        var provider = new DefaultHttpRequestFingerprintProvider(new());
        var empty = await provider.ComputeAsync(Context("", null), default);
        var emptyAgain = await provider.ComputeAsync(Context("", null), default);
        var raw = await provider.ComputeAsync(Context("a b", "text/plain"), default);
        var rawChanged = await provider.ComputeAsync(Context("a  b", "text/plain"), default);
        Assert.Equal(empty.Digest.ToArray(), emptyAgain.Digest.ToArray());
        Assert.NotEqual(raw.Digest.ToArray(), rawChanged.Digest.ToArray());
    }

    [Fact]
    public async Task Body_limit_is_checked_without_content_length_even_when_body_is_excluded()
    {
        var options = new IdempotencyOptions { MaxRequestBodyBytes = 3 };
        options.Fingerprint.IncludeBody = false;
        var context = Context("abcd", "text/plain");
        context.Request.ContentLength = null;
        var provider = new DefaultHttpRequestFingerprintProvider(options);

        var error = await Assert.ThrowsAsync<BadHttpRequestException>(async () =>
            await provider.ComputeAsync(context, default));
        Assert.Equal(StatusCodes.Status413PayloadTooLarge, error.StatusCode);
        Assert.Equal(0, context.Request.Body.Position);
    }

    [Fact]
    public async Task Body_at_the_limit_is_accepted_and_non_seekable_body_is_replayed()
    {
        var options = new IdempotencyOptions { MaxRequestBodyBytes = 3 };
        var context = Context("", "text/plain");
        context.Request.Body = new NonSeekableStream(Encoding.UTF8.GetBytes("abc"));
        var fingerprint = await new DefaultHttpRequestFingerprintProvider(options).ComputeAsync(context, default);

        Assert.Equal(32, fingerprint.Digest.Length);
        Assert.Equal(0, context.Request.Body.Position);
        using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
        Assert.Equal("abc", await reader.ReadToEndAsync());
    }

    [Fact]
    public async Task Seekable_body_is_hashed_from_the_start_and_original_position_is_restored()
    {
        var provider = new DefaultHttpRequestFingerprintProvider(new());
        var first = Context("abcdef", "text/plain");
        first.Request.Body.Position = 3;
        var second = Context("abcdef", "text/plain");
        var firstFingerprint = await provider.ComputeAsync(first, default);
        var secondFingerprint = await provider.ComputeAsync(second, default);

        Assert.Equal(firstFingerprint.Digest.ToArray(), secondFingerprint.Digest.ToArray());
        Assert.Equal(3, first.Request.Body.Position);
    }

    [Fact]
    public async Task Invalid_utf8_json_is_rejected()
    {
        var context = Context("", "application/json");
        context.Request.Body = new MemoryStream([0x22, 0xFF, 0x22]);
        await Assert.ThrowsAsync<RequestFingerprintException>(async () =>
            await new DefaultHttpRequestFingerprintProvider(new()).ComputeAsync(context, default));
    }

    [Fact]
    public async Task Selected_header_names_are_case_insensitive_and_absence_differs_from_empty()
    {
        var options = new IdempotencyOptions();
        options.FingerprintHeaders.Add("X-Mode");
        options.FingerprintHeaders.Add("x-mode");
        var provider = new DefaultHttpRequestFingerprintProvider(options);
        var absent = await provider.ComputeAsync(Context("", null), default);
        var emptyContext = Context("", null);
        emptyContext.Request.Headers["X-Mode"] = "";
        var empty = await provider.ComputeAsync(emptyContext, default);
        Assert.NotEqual(absent.Digest.ToArray(), empty.Digest.ToArray());
        var sameContext = Context("", null);
        sameContext.Request.Headers["x-mode"] = "";
        Assert.Equal(empty.Digest.ToArray(), (await provider.ComputeAsync(sameContext, default)).Digest.ToArray());
    }

    [Theory]
    [InlineData("{\"a\":1,\"a\":2}")]
    [InlineData("{\"a\":1,\"\\u0061\":2}")]
    [InlineData("{\"a\":")]
    [InlineData("{\"a\":\"\\uD800\"}")]
    [InlineData("1e1000")]
    public async Task Invalid_or_non_canonicalizable_json_is_rejected(string body)
    {
        var provider = new DefaultHttpRequestFingerprintProvider(new());
        await Assert.ThrowsAsync<RequestFingerprintException>(async () =>
            await provider.ComputeAsync(Context(body, "application/json"), default));
    }

    [Fact]
    public async Task Trusted_context_changes_fingerprint_when_supplied()
    {
        var options = new IdempotencyOptions();
        var first = new DefaultHttpRequestFingerprintProvider(options, new TestContextResolver("tenant-a"));
        var second = new DefaultHttpRequestFingerprintProvider(options, new TestContextResolver("tenant-b"));
        Assert.NotEqual((await first.ComputeAsync(Context("{}", "application/json"), default)).Digest.ToArray(),
            (await second.ComputeAsync(Context("{}", "application/json"), default)).Digest.ToArray());
    }

    private static DefaultHttpContext Context(string body, string? contentType)
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/orders";
        context.Request.ContentType = contentType;
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
        return context;
    }

    private sealed class TestContextResolver(string value) : IHttpRequestFingerprintContextResolver
    {
        public ValueTask<string?> ResolveContextAsync(HttpContext context, CancellationToken cancellationToken) =>
            ValueTask.FromResult<string?>(value);
    }

    private sealed class NonSeekableStream(byte[] bytes) : Stream
    {
        private readonly MemoryStream _inner = new(bytes);
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => _inner.Read(buffer, offset, count);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            _inner.ReadAsync(buffer, cancellationToken);
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
