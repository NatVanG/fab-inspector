using Azure.Core;

namespace FabInspector.ClientLibrary.Utils
{
    /// <summary>Compatibility entry points for Fabric credential creation.</summary>
    public static class FabricAuthenticationHelper
    {
        public static TokenCredential CreateInteractiveCredential(string? clientId = null, string? tenantId = null)
            => Fabric.FabricAuthenticationHelper.CreateInteractiveCredential(clientId, tenantId);

        public static TokenCredential CreateClientSecretCredential(string clientId, string clientSecret, string tenantId)
            => Fabric.FabricAuthenticationHelper.CreateClientSecretCredential(clientId, clientSecret, tenantId);

        public static TokenCredential CreateCertificateCredential(string clientId, string tenantId, string certificatePath, string? certificatePassword = null)
            => Fabric.FabricAuthenticationHelper.CreateCertificateCredential(clientId, tenantId, certificatePath, certificatePassword);

        public static TokenCredential CreateFederatedTokenCredential(string clientId, string federatedToken, string tenantId)
            => Fabric.FabricAuthenticationHelper.CreateFederatedTokenCredential(clientId, federatedToken, tenantId);

        public static TokenCredential CreateManagedIdentityCredential(string? clientId = null)
            => Fabric.FabricAuthenticationHelper.CreateManagedIdentityCredential(clientId);

        public static TokenCredential CreateAzureCliCredential(string? tenantId = null)
            => Fabric.FabricAuthenticationHelper.CreateAzureCliCredential(tenantId);
    }
}
