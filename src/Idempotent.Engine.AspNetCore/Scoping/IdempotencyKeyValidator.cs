namespace Idempotent.Engine.AspNetCore;

/// <summary>Validates opaque HTTP idempotency keys without changing their value.</summary>
public static class IdempotencyKeyValidator
{
    /// <summary>Returns whether a client key follows the configured length and ASCII syntax rules.</summary>
    /// <param name="key">The exact client-provided key.</param>
    /// <param name="maxLength">The configured maximum length, from 1 through 128.</param>
    public static bool IsValid(string? key, int maxLength)
    {
        if (maxLength is < 1 or > 128)
            throw new ArgumentOutOfRangeException(nameof(maxLength));
        if (string.IsNullOrEmpty(key) || key.Length > maxLength)
            return false;

        foreach (var character in key)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not ('.' or '_' or '~' or '-'))
                return false;
        }

        return true;
    }
}
