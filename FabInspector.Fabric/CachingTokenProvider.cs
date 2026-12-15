using Azure.Core;
using System.Collections.Concurrent;

namespace FabInspector.Fabric
{
    /// <summary>
    /// Thread-safe, multi-scope token provider that caches tokens per scope set
    /// and refreshes them with a 5-minute buffer before expiry.
    /// 
    /// Replaces the duplicated EnsureAuthenticatedAsync patterns formerly in
    /// Main.cs and FabricRemoteFileSystem.
    /// </summary>
    public sealed class CachingTokenProvider : ITokenProvider
    {
        private readonly TokenCredential _credential;
        private readonly ConcurrentDictionary<string, ScopeCacheEntry> _cache = new(StringComparer.Ordinal);

        public CachingTokenProvider(TokenCredential credential)
        {
            _credential = credential ?? throw new ArgumentNullException(nameof(credential));
        }

        public TokenCredential Credential => _credential;

        public async Task<string> GetTokenAsync(string[] scopes, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(scopes);
            if (scopes.Length == 0 || scopes.Any(string.IsNullOrWhiteSpace))
                throw new ArgumentException("At least one non-empty token scope is required.", nameof(scopes));
            var cacheKey = string.Concat(scopes.Select(scope => $"{scope.Length}:{scope}"));
            var entry = _cache.GetOrAdd(cacheKey, _ => new ScopeCacheEntry());

            await entry.Semaphore.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                // Double-check after acquiring lock
                if (entry.IsValid)
                {
                    return entry.Token.Token;
                }

                var tokenRequestContext = new TokenRequestContext(scopes);
                var accessToken = await _credential.GetTokenAsync(tokenRequestContext, cancellationToken).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(accessToken.Token) || accessToken.ExpiresOn <= DateTimeOffset.UtcNow)
                    throw new InvalidOperationException("The credential returned an empty or expired access token.");
                entry.Token = accessToken;
                entry.Initialized = true;

                return accessToken.Token;
            }
            finally
            {
                entry.Semaphore.Release();
            }
        }

        private sealed class ScopeCacheEntry
        {
            public readonly SemaphoreSlim Semaphore = new(1, 1);
            public AccessToken Token;
            public bool Initialized;

            public bool IsValid => Initialized
                && Token.ExpiresOn > DateTimeOffset.UtcNow.AddMinutes(5)
                && (!Token.RefreshOn.HasValue || Token.RefreshOn.Value > DateTimeOffset.UtcNow);
        }
    }
}
