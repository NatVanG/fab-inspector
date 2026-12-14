namespace FabInspector.Fabric;

/// <summary>Validates authenticated API destinations and creates a client that does not follow redirects.</summary>
public static class FabricHttpSecurity
{
    public static HttpClient CreateHttpClient() => new(new HttpClientHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false
    });

    public static Uri ValidateFabricApiUri(string value) =>
        ValidateApiUri(value, "api.fabric.microsoft.com", "/v1");

    public static Uri ValidatePowerBiApiUri(string value) =>
        ValidateApiUri(value, "api.powerbi.com", "/v1.0/myorg");

    private static Uri ValidateApiUri(string value, string host, string path)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || !uri.IdnHost.Equals(host, StringComparison.OrdinalIgnoreCase)
            || !uri.IsDefaultPort
            || !string.IsNullOrEmpty(uri.UserInfo)
            || !string.IsNullOrEmpty(uri.Fragment)
            || !(uri.AbsolutePath.Equals(path, StringComparison.OrdinalIgnoreCase)
                || uri.AbsolutePath.StartsWith(path + "/", StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException($"Authenticated request requires a valid HTTPS {host} API URL.");
        }

        return uri;
    }
}
