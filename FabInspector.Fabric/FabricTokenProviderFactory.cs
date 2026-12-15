using Azure.Core;

namespace FabInspector.Fabric
{
    /// <summary>Creates and validates a token provider for a host-selected identity.</summary>
    public static class FabricTokenProviderFactory
    {
        /// <summary>Creates a provider without acquiring a token until an authenticated operation needs one.</summary>
        public static ITokenProvider? CreateLazy(FabricAuthenticationOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            return string.Equals(options.Method, "local", StringComparison.OrdinalIgnoreCase)
                ? null
                : new CachingTokenProvider(CreateCredential(options));
        }

        internal static TokenCredential CreateCredential(FabricAuthenticationOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            return options.Method.ToLowerInvariant() switch
            {
                "interactive" => FabricAuthenticationHelper.CreateInteractiveCredential(options.ClientId, options.TenantId),
                "clientsecret" => FabricAuthenticationHelper.CreateClientSecretCredential(options.ClientId!, options.ClientSecret!, options.TenantId!),
                "certificate" => FabricAuthenticationHelper.CreateCertificateCredential(options.ClientId!, options.TenantId!, options.CertificatePath!, options.CertificatePassword),
                "federatedtoken" when options.FederatedAssertionProvider != null => FabricAuthenticationHelper.CreateRenewableFederatedCredential(options.ClientId!, options.FederatedAssertionProvider, options.TenantId!),
                "federatedtoken" => FabricAuthenticationHelper.CreateFederatedTokenCredential(options.ClientId!, options.FederatedToken!, options.TenantId!),
                "managedidentity" => FabricAuthenticationHelper.CreateManagedIdentityCredential(options.ClientId),
                "azurecli" => FabricAuthenticationHelper.CreateAzureCliCredential(options.TenantId),
                _ => throw new ArgumentException($"Unsupported authentication method: {options.Method}")
            };
        }
    }
}
