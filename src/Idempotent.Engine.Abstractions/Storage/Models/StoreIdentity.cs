namespace Idempotent.Engine.Abstractions;

/// <summary>Identifies one client key within an application-defined scope.</summary>
/// <param name="Scope">The stable scope, normally the selected endpoint.</param>
/// <param name="Key">The opaque client-provided idempotency key.</param>
public sealed record StoreIdentity(string Scope, string Key)
{
    /// <summary>Redacts the client key and scope from diagnostic output.</summary>
    public override string ToString() => "StoreIdentity { Scope = [redacted], Key = [redacted] }";
}
