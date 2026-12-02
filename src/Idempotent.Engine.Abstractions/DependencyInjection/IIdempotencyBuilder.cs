using Microsoft.Extensions.DependencyInjection;

namespace Idempotent.Engine.Abstractions;

/// <summary>Exposes the service collection to storage-provider registration extensions.</summary>
public interface IIdempotencyBuilder
{
    /// <summary>Gets the services being configured.</summary>
    IServiceCollection Services { get; }
}
