using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Idempotent.Engine.Abstractions;

namespace Idempotent.Engine.Redis;

/// <summary>Derives opaque, same-slot Redis names from a logical storage identity.</summary>
public static class RedisKeyNames
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Returns reservation and response names sharing one Redis Cluster hash slot.</summary>
    public static (string Reservation, string Response) ForIdentity(StoreIdentity identity)
    {
        ArgumentNullException.ThrowIfNull(identity);
        if (string.IsNullOrWhiteSpace(identity.Scope) || string.IsNullOrEmpty(identity.Key))
            throw new ArgumentException("Scope and key are required.", nameof(identity));

        try
        {
            using var stream = new MemoryStream();
            WriteField(stream, identity.Scope);
            WriteField(stream, identity.Key);
            var digest = Convert.ToHexStringLower(SHA256.HashData(stream.GetBuffer().AsSpan(0, (int)stream.Length)));
            var prefix = $"idem:v1:{{{digest}}}";
            return ($"{prefix}:reservation", $"{prefix}:response");
        }
        catch (EncoderFallbackException exception)
        {
            throw new ArgumentException("Identity contains invalid Unicode.", nameof(identity), exception);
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
