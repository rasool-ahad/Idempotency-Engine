using Idempotent.Engine.Abstractions;
using Microsoft.AspNetCore.Http;

namespace Idempotent.Engine.AspNetCore;

/// <summary>Computes the versioned fingerprint of an HTTP request.</summary>
public interface IHttpRequestFingerprintProvider
{
    /// <summary>Returns the request fingerprint; implementations must preserve the body for downstream use.</summary>
    ValueTask<RequestFingerprint> ComputeAsync(HttpContext context, CancellationToken cancellationToken);
}
