using Azure.Core;
using Azure.Identity;
using Ric.Core;
using System.Security.Cryptography.X509Certificates;

namespace FabInspector.Fabric
{
    /// <summary>
    /// Helper class for authenticating with Microsoft Fabric REST API
    /// </summary>
    public static class FabricAuthenticationHelper
    { 


        /// <summary>
        /// Creates an interactive browser credential (suitable for desktop apps)
        /// </summary>
        /// <param name="clientId">Azure AD app client ID</param>
        /// <param name="tenantId">Azure AD tenant ID (optional, uses "organizations" if null)</param>
        /// <returns>TokenCredential for Fabric API</returns>
        public static TokenCredential CreateInteractiveCredential(string? clientId = null, string? tenantId = null)
        {
            if (string.IsNullOrWhiteSpace(clientId) && string.IsNullOrWhiteSpace(tenantId))
            {
                return new InteractiveBrowserCredential();
            }

            return new InteractiveBrowserCredential(CreateInteractiveCredentialOptions(clientId, tenantId));
        }

        internal static InteractiveBrowserCredentialOptions CreateInteractiveCredentialOptions(string? clientId, string? tenantId)
        {
            var options = new InteractiveBrowserCredentialOptions
            {
                TenantId = tenantId ?? "organizations"
            };
            if (!string.IsNullOrWhiteSpace(clientId))
            {
                options.ClientId = clientId;
                options.RedirectUri = new Uri("http://localhost");
            }

            return options;
        }

        /// <summary>
        /// Creates a client secret credential (suitable for service-to-service authentication)
        /// </summary>
        /// <param name="clientId">Azure AD app client ID</param>
        /// <param name="clientSecret">Azure AD app client secret</param>
        /// <param name="tenantId">Azure AD tenant ID</param>
        /// <returns>TokenCredential for Fabric API</returns>
        public static TokenCredential CreateClientSecretCredential(string clientId, string clientSecret, string tenantId)
        {
            return new ClientSecretCredential(tenantId, clientId, clientSecret);
        }

        /// <summary>
        /// Creates a certificate credential for service principal authentication.
        /// Supports PEM, PFX, and P12 files. If <paramref name="certificatePassword"/> is provided,
        /// the certificate is loaded with that password; otherwise it is treated as unprotected.
        /// </summary>
        /// <param name="clientId">Azure AD app client ID</param>
        /// <param name="tenantId">Azure AD tenant ID</param>
        /// <param name="certificatePath">Path to the certificate file (.pem, .pfx, or .p12)</param>
        /// <param name="certificatePassword">Optional certificate password (for password-protected PFX/P12)</param>
        /// <returns>TokenCredential for Fabric API</returns>
        public static TokenCredential CreateCertificateCredential(string clientId, string tenantId, string certificatePath, string? certificatePassword = null)
        {
            if (string.IsNullOrWhiteSpace(certificatePassword))
            {
                return new ClientCertificateCredential(tenantId, clientId, certificatePath);
            }

            var keyStorageFlags = OperatingSystem.IsMacOS()
                ? X509KeyStorageFlags.DefaultKeySet
                : X509KeyStorageFlags.EphemeralKeySet;
            var cert = X509CertificateLoader.LoadPkcs12FromFile(certificatePath, certificatePassword, keyStorageFlags);
            return new ClientCertificateCredential(tenantId, clientId, cert);
        }

        /// <summary>
        /// Creates a federated token credential for workload identity / service principal federation.
        /// </summary>
        /// <param name="clientId">Azure AD app client ID</param>
        /// <param name="federatedToken">The federated identity token (e.g. a GitHub Actions OIDC token)</param>
        /// <param name="tenantId">Azure AD tenant ID</param>
        /// <returns>TokenCredential for Fabric API</returns>
        public static TokenCredential CreateFederatedTokenCredential(string clientId, string federatedToken, string tenantId)
        {
            return new ClientAssertionCredential(tenantId, clientId, _ => Task.FromResult(federatedToken));
        }

        /// <summary>Creates a credential that obtains a fresh assertion for each token exchange.</summary>
        public static TokenCredential CreateRenewableFederatedCredential(string clientId, Func<CancellationToken, Task<string>> assertionProvider, string tenantId)
        {
            ArgumentNullException.ThrowIfNull(assertionProvider);
            return new ClientAssertionCredential(tenantId, clientId,
                cancellationToken => GetAssertionAsync(assertionProvider, cancellationToken));
        }

        internal static async Task<string> GetAssertionAsync(Func<CancellationToken, Task<string>> provider, CancellationToken cancellationToken)
        {
            var assertion = await provider(cancellationToken).ConfigureAwait(false);
            return !string.IsNullOrWhiteSpace(assertion)
                ? assertion
                : throw new InvalidOperationException("The federated assertion provider returned an empty assertion.");
        }

        /// <summary>
        /// Creates a managed identity credential.
        /// Pass <paramref name="clientId"/> for user-assigned managed identity, or leave null for system-assigned.
        /// </summary>
        /// <param name="clientId">Client ID for user-assigned managed identity, or null for system-assigned</param>
        /// <returns>TokenCredential for Fabric API</returns>
        public static TokenCredential CreateManagedIdentityCredential(string? clientId = null)
        {
            if (string.IsNullOrWhiteSpace(clientId))
            {
                return new ManagedIdentityCredential(ManagedIdentityId.SystemAssigned);
            }

            return new ManagedIdentityCredential(ManagedIdentityId.FromUserAssignedClientId(clientId));
        }

        /// <summary>
        /// Creates an Azure CLI credential for developer flow authentication.
        /// Requires a prior <c>az login</c>. Uses <see cref="AzureCliCredential"/> explicitly
        /// rather than <see cref="DefaultAzureCredential"/> to avoid unintended credential
        /// pickup from environment variables or managed identity in shared environments.
        /// </summary>
        /// <param name="tenantId">Optional tenant ID to pin token acquisition to a specific tenant,
        /// preventing cross-tenant token leakage when the developer is logged into multiple tenants.</param>
        /// <returns>TokenCredential backed by the Azure CLI token cache</returns>
        public static TokenCredential CreateAzureCliCredential(string? tenantId = null)
        {
            if (string.IsNullOrWhiteSpace(tenantId))
            {
                return new AzureCliCredential();
            }

            var options = new AzureCliCredentialOptions
            {
                TenantId = tenantId
            };

            return new AzureCliCredential(options);
        }

    }
}
