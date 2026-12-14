using Azure.Core;

namespace FabInspector.Fabric
{
    /// <summary>Creates and validates a token provider for a host-selected identity.</summary>
    public static class FabricTokenProviderFactory
    {
        public static async Task<ITokenProvider?> CreateAsync(FabricAuthenticationOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            if (string.Equals(options.Method, "local", StringComparison.OrdinalIgnoreCase))
                return null;

            var credential = CreateCredential(options);
            var provider = new CachingTokenProvider(credential);
            await provider.GetTokenAsync(AuthenticationHelper.FabricScopes).ConfigureAwait(false);
            return provider;
        }

        internal static TokenCredential CreateCredential(FabricAuthenticationOptions options)
        {
            ArgumentNullException.ThrowIfNull(options);
            return options.Method.ToLowerInvariant() switch
            {
                "interactive" => FabricAuthenticationHelper.CreateInteractiveCredential(options.ClientId, options.TenantId),
                "clientsecret" => FabricAuthenticationHelper.CreateClientSecretCredential(options.ClientId!, options.ClientSecret!, options.TenantId!),
                "certificate" => FabricAuthenticationHelper.CreateCertificateCredential(options.ClientId!, options.TenantId!, options.CertificatePath!, options.CertificatePassword),
                "federatedtoken" => FabricAuthenticationHelper.CreateFederatedTokenCredential(options.ClientId!, options.FederatedToken!, options.TenantId!),
                "managedidentity" => FabricAuthenticationHelper.CreateManagedIdentityCredential(options.ClientId),
                "azurecli" => FabricAuthenticationHelper.CreateAzureCliCredential(options.TenantId),
                _ => throw new ArgumentException($"Unsupported authentication method: {options.Method}")
            };
        }
    }
}
