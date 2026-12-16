using Microsoft.AspNetCore.Http;

namespace Idempotent.Engine.AspNetCore;

/// <summary>Supplies optional trusted caller or tenant context for the default fingerprint.</summary>
public interface IHttpRequestFingerprintContextResolver
{
    /// <summary>Returns trusted context, or null when no additional context applies.</summary>
    ValueTask<string?> ResolveContextAsync(HttpContext context, CancellationToken cancellationToken);
}
