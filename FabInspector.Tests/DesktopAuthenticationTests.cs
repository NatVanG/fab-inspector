using Azure.Core;
using FabInspector.AvaloniaUI;
using FabInspector.Fabric;

namespace FabInspector.Tests;

[TestFixture]
public class DesktopAuthenticationTests
{
    [Test]
    public void InteractiveProvider_IsReusedAcrossRunsAndUnauthenticatedLocalRuns()
    {
        var factoryCalls = 0;
        var cache = new InteractiveTokenProviderCache(options =>
        {
            factoryCalls++;
            return string.Equals(options.Method, "local", StringComparison.OrdinalIgnoreCase)
                ? null
                : new CachingTokenProvider(new TestTokenCredential());
        });
        var interactiveOptions = new FabricAuthenticationOptions { Method = "interactive" };

        var firstRunProvider = cache.GetProvider(interactiveOptions);
        var secondRunProvider = cache.GetProvider(interactiveOptions);

        Assert.That(secondRunProvider, Is.SameAs(firstRunProvider));
        Assert.That(factoryCalls, Is.EqualTo(1));
        Assert.That(cache.GetProvider(new FabricAuthenticationOptions { Method = "local" }), Is.Null);
        Assert.That(cache.GetProvider(interactiveOptions), Is.SameAs(firstRunProvider));
        Assert.That(factoryCalls, Is.EqualTo(1));
    }

    [Test]
    public void InteractiveProvider_IsRecreatedWhenTenantOrClientChanges()
    {
        var factoryCalls = 0;
        var cache = new InteractiveTokenProviderCache(_ =>
        {
            factoryCalls++;
            return new CachingTokenProvider(new TestTokenCredential());
        });

        var initial = cache.GetProvider(new FabricAuthenticationOptions
        {
            Method = "interactive",
            TenantId = "tenant-a",
            ClientId = "client-a"
        });
        var changedTenant = cache.GetProvider(new FabricAuthenticationOptions
        {
            Method = "interactive",
            TenantId = "tenant-b",
            ClientId = "client-a"
        });
        var changedClient = cache.GetProvider(new FabricAuthenticationOptions
        {
            Method = "interactive",
            TenantId = "tenant-b",
            ClientId = "client-b"
        });

        Assert.That(changedTenant, Is.Not.SameAs(initial));
        Assert.That(changedClient, Is.Not.SameAs(changedTenant));
        Assert.That(factoryCalls, Is.EqualTo(3));
    }

    private sealed class TestTokenCredential : TokenCredential
    {
        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
            => new("test-token", DateTimeOffset.UtcNow.AddHours(1));

        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken)
            => ValueTask.FromResult(GetToken(requestContext, cancellationToken));
    }
}
