using FabInspector.Fabric;

namespace FabInspector.AvaloniaUI;

internal sealed class InteractiveTokenProviderCache
{
    private readonly Func<FabricAuthenticationOptions, ITokenProvider?> _createProvider;
    private readonly object _sync = new();
    private ITokenProvider? _provider;
    private string? _tenantId;
    private string? _clientId;
    private bool _hasInteractiveProvider;

    public InteractiveTokenProviderCache(
        Func<FabricAuthenticationOptions, ITokenProvider?> createProvider)
    {
        _createProvider = createProvider ?? throw new ArgumentNullException(nameof(createProvider));
    }

    public ITokenProvider? GetProvider(FabricAuthenticationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.Equals(options.Method, "local", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if (!string.Equals(options.Method, "interactive", StringComparison.OrdinalIgnoreCase))
        {
            return _createProvider(options);
        }

        lock (_sync)
        {
            if (_hasInteractiveProvider
                && string.Equals(_tenantId, options.TenantId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(_clientId, options.ClientId, StringComparison.OrdinalIgnoreCase))
            {
                return _provider;
            }

            var provider = _createProvider(options)
                ?? throw new InvalidOperationException("Interactive authentication must create a token provider.");

            _provider = provider;
            _tenantId = options.TenantId;
            _clientId = options.ClientId;
            _hasInteractiveProvider = true;
            return provider;
        }
    }
}
