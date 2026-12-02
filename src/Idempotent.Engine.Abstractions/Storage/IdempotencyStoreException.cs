namespace Idempotent.Engine.Abstractions;

/// <summary>Indicates that authoritative idempotency storage could not be accessed or updated reliably.</summary>
public sealed class IdempotencyStoreException : Exception
{
    /// <summary>Creates a storage failure with an explanatory message.</summary>
    public IdempotencyStoreException(string message) : base(message) { }

    /// <summary>Creates a storage failure caused by another exception.</summary>
    public IdempotencyStoreException(string message, Exception innerException) : base(message, innerException) { }
}
