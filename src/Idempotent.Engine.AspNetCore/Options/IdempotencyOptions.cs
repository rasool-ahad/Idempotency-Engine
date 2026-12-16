using Idempotent.Engine.Core;

namespace Idempotent.Engine.AspNetCore;

/// <summary>Global HTTP integration settings and default operation policy.</summary>
public sealed class IdempotencyOptions
{
    /// <summary>Gets or sets the request header containing the client-generated key.</summary>
    public string KeyHeaderName { get; set; } = "Idempotency-Key";
    /// <summary>Gets or sets the maximum key length, up to the protocol limit of 128 ASCII characters.</summary>
    public int MaxKeyLength { get; set; } = 128;
    /// <summary>Gets or sets the maximum request body size in bytes.</summary>
    public int MaxRequestBodyBytes { get; set; } = 1_048_576;
    /// <summary>Gets or sets the maximum captured response body size in bytes.</summary>
    public int MaxResponseBodyBytes { get; set; } = 1_048_576;
    /// <summary>Gets the request components used by the default fingerprint provider.</summary>
    public IdempotencyFingerprintOptions Fingerprint { get; } = new();
    /// <summary>Gets or sets additional request headers included in the fingerprint.</summary>
    public IList<string> FingerprintHeaders { get; } = new List<string>();
    /// <summary>Gets or sets additional response headers persisted and replayed.</summary>
    public IList<string> ReplayResponseHeaders { get; } = new List<string>();
    /// <summary>Gets or sets the behavior when a matching request is still running.</summary>
    public InProgressBehavior InProgressBehavior { get; set; } = InProgressBehavior.Reject;
    /// <summary>Gets or sets the maximum wait for a running request.</summary>
    public TimeSpan WaitTimeout { get; set; } = TimeSpan.FromSeconds(10);
    /// <summary>Gets or sets the ownership lease duration.</summary>
    public TimeSpan LeaseDuration { get; set; } = TimeSpan.FromSeconds(30);
    /// <summary>Gets or sets the renewal interval for an active lease.</summary>
    public TimeSpan RenewalInterval { get; set; } = TimeSpan.FromSeconds(10);
    /// <summary>Gets or sets the replayable response lifetime.</summary>
    public TimeSpan ResponseRetention { get; set; } = TimeSpan.FromHours(24);
    /// <summary>Gets or sets the used-key protection lifetime.</summary>
    public TimeSpan KeyProtectionRetention { get; set; } = TimeSpan.FromHours(48);

    /// <summary>Validates global settings and creates the immutable Core policy.</summary>
    public IdempotencyPolicy ToPolicy()
    {
        if (!IsHeaderName(KeyHeaderName))
            throw new ArgumentException("Key header name must be a valid HTTP token.", nameof(KeyHeaderName));
        if (MaxKeyLength is < 1 or > 128)
            throw new ArgumentOutOfRangeException(nameof(MaxKeyLength));
        if (MaxRequestBodyBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(MaxRequestBodyBytes));
        if (MaxResponseBodyBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(MaxResponseBodyBytes));
        if (FingerprintHeaders.Any(header => !IsHeaderName(header)))
            throw new ArgumentException("Fingerprint headers must be valid HTTP tokens.", nameof(FingerprintHeaders));
        if (ReplayResponseHeaders.Any(header => !IsHeaderName(header)))
            throw new ArgumentException("Replay headers must be valid HTTP tokens.", nameof(ReplayResponseHeaders));

        return new IdempotencyPolicy(InProgressBehavior, WaitTimeout, LeaseDuration,
            RenewalInterval, ResponseRetention, KeyProtectionRetention);
    }

    private static bool IsHeaderName(string? value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        const string punctuation = "!#$%&'*+-.^_`|~";
        return value.All(character => char.IsAsciiLetterOrDigit(character) || punctuation.Contains(character));
    }
}
