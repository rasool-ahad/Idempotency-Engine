namespace Idempotent.Engine.AspNetCore;

/// <summary>Controls the components included by the default HTTP fingerprint provider.</summary>
public sealed class IdempotencyFingerprintOptions
{
    /// <summary>Includes the HTTP method (enabled by default).</summary>
    public bool IncludeMethod { get; set; } = true;
    /// <summary>Includes the effective path and query (enabled by default).</summary>
    public bool IncludeRoute { get; set; } = true;
    /// <summary>Includes the media type and body (enabled by default).</summary>
    public bool IncludeBody { get; set; } = true;
}
