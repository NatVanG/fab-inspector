namespace FabInspector.Fabric
{
    /// <summary>Host-selected authentication settings for one Fabric run.</summary>
    public sealed class FabricAuthenticationOptions
    {
        public required string Method { get; init; }
        public string? TenantId { get; init; }
        public string? ClientId { get; init; }
        public string? ClientSecret { get; init; }
        public string? CertificatePath { get; init; }
        public string? CertificatePassword { get; init; }
        public string? FederatedToken { get; init; }
        public Func<CancellationToken, Task<string>>? FederatedAssertionProvider { get; init; }
    }
}
