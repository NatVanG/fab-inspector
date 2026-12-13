namespace FabInspector.Fabric
{
    public interface IFabricFileSystemFactory
    {
        Task<IFabricFileSystem> CreateAsync(string? workspaceId, string? item,
            ITokenProvider? tokenProvider, HttpClient httpClient);
    }

    public sealed class FabricFileSystemFactory : IFabricFileSystemFactory
    {
        public async Task<IFabricFileSystem> CreateAsync(string? workspaceId, string? item,
            ITokenProvider? tokenProvider, HttpClient httpClient)
        {
            ArgumentNullException.ThrowIfNull(httpClient);
            if (string.IsNullOrWhiteSpace(workspaceId))
            {
                return new FabricLocalFileSystem(item ?? string.Empty);
            }

            if (tokenProvider == null)
            {
                throw new InvalidOperationException("Authentication credential is required for Fabric workspace access.");
            }

            return string.IsNullOrWhiteSpace(item)
                ? new FabricRemoteFileSystem(workspaceId, tokenProvider, httpClient)
                : await FabricRemoteFileSystem.CreateItemScopedAsync(workspaceId, item, tokenProvider, httpClient)
                    .ConfigureAwait(false);
        }
    }
}
