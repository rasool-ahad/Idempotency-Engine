using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Idempotent.Engine.Abstractions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Idempotent.Engine.AspNetCore;

/// <summary>Builds a stable logical storage identity for one selected HTTP endpoint.</summary>
public static class IdempotencyIdentityFactory
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Validates the client key and resolves its scope before storage access.</summary>
    /// <remarks>An explicit scope overrides the resolver. A configured resolver overrides the default endpoint scope.</remarks>
    /// <param name="context">The request whose endpoint has already been selected.</param>
    /// <param name="key">The exact client-provided key.</param>
    /// <param name="options">Global key syntax settings.</param>
    /// <param name="scopeResolver">An optional application-provided scope resolver.</param>
    /// <param name="scopeOverride">An optional trusted endpoint scope override.</param>
    /// <param name="cancellationToken">Cancels custom scope resolution.</param>
    public static async ValueTask<StoreIdentity> CreateAsync(
        HttpContext context,
        string? key,
        IdempotencyOptions options,
        IIdempotencyScopeResolver? scopeResolver = null,
        string? scopeOverride = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(options);
        if (!IdempotencyKeyValidator.IsValid(key, options.MaxKeyLength))
            throw new ArgumentException("A valid idempotency key is required.", nameof(key));

        cancellationToken.ThrowIfCancellationRequested();
        var scope = scopeOverride is not null
            ? scopeOverride
            : scopeResolver is not null
                ? await scopeResolver.ResolveScopeAsync(context, cancellationToken).ConfigureAwait(false)
                : ResolveEndpointScope(context);

        ValidateScope(scope);
        return new StoreIdentity(scope, key!);
    }

    private static string ResolveEndpointScope(HttpContext context)
    {
        if (context.GetEndpoint() is not RouteEndpoint endpoint)
            throw new InvalidOperationException("A selected route endpoint or a custom scope is required.");

        var route = endpoint.RoutePattern.RawText ?? endpoint.RoutePattern.ToString() ?? "";
        var methods = endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods
            .Select(method => method.ToUpperInvariant())
            .OrderBy(method => method, StringComparer.Ordinal)
            .ToArray() ?? [];
        var hosts = endpoint.Metadata.GetMetadata<IHostMetadata>()?.Hosts
            .Select(host => host.ToLowerInvariant())
            .OrderBy(host => host, StringComparer.Ordinal)
            .ToArray() ?? [];

        using var stream = new MemoryStream();
        WriteField(stream, route);
        WriteField(stream, endpoint.DisplayName ?? "");
        WriteField(stream, endpoint.Order.ToString(System.Globalization.CultureInfo.InvariantCulture));
        WriteField(stream, methods.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
        foreach (var method in methods) WriteField(stream, method);
        WriteField(stream, hosts.Length.ToString(System.Globalization.CultureInfo.InvariantCulture));
        foreach (var host in hosts) WriteField(stream, host);

        return "endpoint:v1:" + Convert.ToHexStringLower(SHA256.HashData(stream.GetBuffer().AsSpan(0, (int)stream.Length)));
    }

    private static void ValidateScope(string? scope)
    {
        if (string.IsNullOrWhiteSpace(scope))
            throw new ArgumentException("A nonempty scope is required.", nameof(scope));
        try
        {
            if (StrictUtf8.GetByteCount(scope) > 4096)
                throw new ArgumentException("Scope exceeds the maximum UTF-8 length.", nameof(scope));
        }
        catch (EncoderFallbackException exception)
        {
            throw new ArgumentException("Scope contains invalid Unicode.", nameof(scope), exception);
        }
    }

    private static void WriteField(Stream stream, string value)
    {
        var bytes = StrictUtf8.GetBytes(value);
        Span<byte> length = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length);
        stream.Write(length);
        stream.Write(bytes);
    }
}
