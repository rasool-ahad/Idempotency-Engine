using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Idempotent.Engine.AspNetCore;

/// <summary>Creates an unambiguous scope from trusted application-defined components.</summary>
public static class IdempotencyScope
{
    private static readonly UTF8Encoding StrictUtf8 = new(false, true);

    /// <summary>Hashes ordered scope components using length-framed UTF-8 values.</summary>
    /// <param name="components">Trusted, nonempty scope components, such as endpoint and tenant identifiers.</param>
    public static string FromComponents(params string[] components)
    {
        ArgumentNullException.ThrowIfNull(components);
        if (components.Length == 0)
            throw new ArgumentException("At least one scope component is required.", nameof(components));

        using var stream = new MemoryStream();
        Span<byte> length = stackalloc byte[sizeof(int)];
        foreach (var component in components)
        {
            if (string.IsNullOrWhiteSpace(component))
                throw new ArgumentException("Scope components cannot be empty or whitespace.", nameof(components));

            byte[] bytes;
            try
            {
                bytes = StrictUtf8.GetBytes(component);
            }
            catch (EncoderFallbackException exception)
            {
                throw new ArgumentException("Scope component contains invalid Unicode.", nameof(components), exception);
            }

            if (bytes.Length > 4096 || stream.Length + sizeof(int) + bytes.Length > 65536)
                throw new ArgumentException("Scope components exceed the supported length.", nameof(components));

            BinaryPrimitives.WriteInt32BigEndian(length, bytes.Length);
            stream.Write(length);
            stream.Write(bytes);
        }

        return "custom:v1:" + Convert.ToHexStringLower(SHA256.HashData(stream.GetBuffer().AsSpan(0, (int)stream.Length)));
    }
}
