using Microsoft.AspNetCore.Http;

namespace Idempotent.Engine.AspNetCore;

/// <summary>Resolves a trusted namespace for a selected HTTP endpoint.</summary>
public interface IIdempotencyScopeResolver
{
    /// <summary>Returns the stable scope for the current request.</summary>
    ValueTask<string> ResolveScopeAsync(HttpContext context, CancellationToken cancellationToken);
}
