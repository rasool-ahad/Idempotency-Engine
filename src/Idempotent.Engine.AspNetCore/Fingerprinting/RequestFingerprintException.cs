namespace Idempotent.Engine.AspNetCore;

/// <summary>Describes a request that cannot be fingerprinted safely.</summary>
public sealed class RequestFingerprintException : Exception
{
    /// <summary>Creates an exception for an invalid fingerprint input.</summary>
    public RequestFingerprintException(string message) : base(message) { }
    /// <summary>Creates an exception for an invalid fingerprint input with its underlying cause.</summary>
    public RequestFingerprintException(string message, Exception innerException) : base(message, innerException) { }
}
