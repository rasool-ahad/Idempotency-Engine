using System.Buffers.Binary;
using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Idempotent.Engine.Abstractions;
using Microsoft.AspNetCore.Http;
using Org.Webpki.JsonCanonicalizer;

namespace Idempotent.Engine.AspNetCore;

/// <summary>Computes a versioned SHA-256 fingerprint from configured HTTP request components.</summary>
public sealed class DefaultHttpRequestFingerprintProvider : IHttpRequestFingerprintProvider
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);
    private readonly IdempotencyOptions _options;
    private readonly IHttpRequestFingerprintContextResolver? _contextResolver;

    /// <summary>Creates the provider with global options and optional trusted context.</summary>
    public DefaultHttpRequestFingerprintProvider(
        IdempotencyOptions options,
        IHttpRequestFingerprintContextResolver? contextResolver = null)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _options.ToPolicy();
        _contextResolver = contextResolver;
    }

    /// <inheritdoc />
    public async ValueTask<RequestFingerprint> ComputeAsync(HttpContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        cancellationToken.ThrowIfCancellationRequested();

        var request = context.Request;
        var body = await ReadBodyAsync(request, _options.MaxRequestBodyBytes, cancellationToken).ConfigureAwait(false);
        var selectedHeaders = _options.FingerprintHeaders
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var mediaType = _options.Fingerprint.IncludeBody ? NormalizeMediaType(request.ContentType) : null;
        var canonicalBody = _options.Fingerprint.IncludeBody && IsJsonMediaType(mediaType) && body.Length > 0
            ? CanonicalizeJson(body)
            : _options.Fingerprint.IncludeBody ? body : [];
        var contextValue = _contextResolver is null
            ? null
            : await _contextResolver.ResolveContextAsync(context, cancellationToken).ConfigureAwait(false);

        using var encoded = new MemoryStream();
        WriteString(encoded, "idem-http-fingerprint:v1");
        WriteString(encoded, _options.Fingerprint.IncludeMethod ? request.Method.ToUpperInvariant() : null);
        WriteString(encoded, _options.Fingerprint.IncludeRoute ? RequestTarget(request) : null);
        WriteString(encoded, mediaType);
        WriteBytes(encoded, canonicalBody);
        WriteInt(encoded, selectedHeaders.Length);
        foreach (var header in selectedHeaders)
        {
            WriteString(encoded, header.ToLowerInvariant());
            if (!request.Headers.TryGetValue(header, out var values))
            {
                WriteInt(encoded, -1);
                continue;
            }
            WriteInt(encoded, values.Count);
            foreach (var value in values)
                WriteString(encoded, value?.Trim(' ', '\t') ?? "");
        }
        WriteString(encoded, contextValue);
        return new RequestFingerprint(1, SHA256.HashData(encoded.GetBuffer().AsSpan(0, (int)encoded.Length)));
    }

    private static async Task<byte[]> ReadBodyAsync(HttpRequest request, int limit, CancellationToken cancellationToken)
    {
        var originalPosition = request.Body.CanSeek ? request.Body.Position : 0;
        request.EnableBuffering();
        try
        {
            request.Body.Position = 0;
            using var output = new MemoryStream();
            var buffer = new byte[Math.Min(limit + 1L, 81920L)];
            while (true)
            {
                var remaining = limit + 1L - output.Length;
                if (remaining <= 0)
                    throw new BadHttpRequestException("Request body exceeds the configured limit.", StatusCodes.Status413PayloadTooLarge);
                var read = await request.Body.ReadAsync(buffer.AsMemory(0, (int)Math.Min(buffer.Length, remaining)), cancellationToken)
                    .ConfigureAwait(false);
                if (read == 0) break;
                output.Write(buffer, 0, read);
            }
            if (output.Length > limit)
                throw new BadHttpRequestException("Request body exceeds the configured limit.", StatusCodes.Status413PayloadTooLarge);
            return output.ToArray();
        }
        finally
        {
            request.Body.Position = originalPosition;
        }
    }

    private static string RequestTarget(HttpRequest request)
    {
        var path = request.PathBase.ToUriComponent() + request.Path.ToUriComponent();
        if (path.Length == 0) path = "/";
        return path + request.QueryString.ToUriComponent();
    }

    private static string? NormalizeMediaType(string? contentType)
    {
        if (contentType is null) return null;
        if (!MediaTypeHeaderValue.TryParse(contentType, out var parsed))
            throw new RequestFingerprintException("Invalid Content-Type header.");
        var parameters = parsed.Parameters
            .Select(parameter => (
                Name: parameter.Name!.ToLowerInvariant(),
                Value: parameter.Name.Equals("charset", StringComparison.OrdinalIgnoreCase)
                    ? (parameter.Value ?? "").ToLowerInvariant() : parameter.Value ?? ""))
            .OrderBy(parameter => parameter.Name, StringComparer.Ordinal)
            .ThenBy(parameter => parameter.Value, StringComparer.Ordinal);
        return parsed.MediaType!.ToLowerInvariant() + string.Concat(parameters.Select(p => ";" + p.Name + "=" + p.Value));
    }

    private static bool IsJsonMediaType(string? mediaType)
    {
        if (mediaType is null) return false;
        var type = mediaType.Split(';', 2)[0];
        return type == "application/json" || type.EndsWith("+json", StringComparison.Ordinal);
    }

    private static byte[] CanonicalizeJson(byte[] body)
    {
        try
        {
            // JsonDocument alone accepts some non-I-JSON input; validate it before canonicalization.
            var json = StrictUtf8.GetString(body);
            var reader = new Utf8JsonReader(body);
            while (reader.Read())
            {
                if (reader.TokenType is JsonTokenType.PropertyName or JsonTokenType.String)
                    ValidateSurrogateEscapes(reader.ValueSpan);
                else if (reader.TokenType == JsonTokenType.Number &&
                    (!double.TryParse(StrictUtf8.GetString(reader.ValueSpan), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number)))
                    throw new RequestFingerprintException("JSON contains a number outside the finite double range.");
            }
            using var document = JsonDocument.Parse(body);
            ValidateUniqueNames(document.RootElement);
            return new JsonCanonicalizer(json).GetEncodedUTF8();
        }
        catch (Exception exception) when (exception is JsonException or DecoderFallbackException or FormatException or ArgumentException)
        {
            throw new RequestFingerprintException("Request body is not canonicalizable JSON.", exception);
        }
    }

    private static void ValidateUniqueNames(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw new RequestFingerprintException("JSON contains duplicate property names.");
                ValidateUniqueNames(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray()) ValidateUniqueNames(item);
        }
    }

    private static void ValidateSurrogateEscapes(ReadOnlySpan<byte> token)
    {
        for (var index = 0; index < token.Length; index++)
        {
            if (token[index] != (byte)'\\') continue;
            if (++index >= token.Length) break;
            if (token[index] != (byte)'u') continue;
            var code = ReadHex(token.Slice(index + 1, 4));
            index += 4;
            if (code is >= 0xDC00 and <= 0xDFFF)
                throw new RequestFingerprintException("JSON contains an unpaired surrogate.");
            if (code is < 0xD800 or > 0xDBFF) continue;
            if (index + 6 >= token.Length || token[index + 1] != (byte)'\\' || token[index + 2] != (byte)'u' ||
                ReadHex(token.Slice(index + 3, 4)) is < 0xDC00 or > 0xDFFF)
                throw new RequestFingerprintException("JSON contains an unpaired surrogate.");
            index += 6;
        }
    }

    private static int ReadHex(ReadOnlySpan<byte> digits)
    {
        var value = 0;
        foreach (var digit in digits)
            value = (value << 4) + (digit <= '9' ? digit - '0' : (digit | 0x20) - 'a' + 10);
        return value;
    }

    private static void WriteString(Stream stream, string? value) =>
        WriteBytes(stream, value is null ? null : StrictUtf8.GetBytes(value));

    private static void WriteBytes(Stream stream, byte[]? value)
    {
        WriteInt(stream, value?.Length ?? -1);
        if (value is not null) stream.Write(value);
    }

    private static void WriteInt(Stream stream, int value)
    {
        Span<byte> bytes = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32BigEndian(bytes, value);
        stream.Write(bytes);
    }
}
