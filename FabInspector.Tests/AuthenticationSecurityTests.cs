using System.Net;
using System.Net.Sockets;
using System.Text;
using Azure.Core;
using FabInspector.Fabric;
using OneLakeOutputUploader = FabInspector.ClientLibrary.Utils.OneLakeOutputUploader;

namespace FabInspector.Tests;

[TestFixture]
public class AuthenticationSecurityTests
{
    [TestCase("https://api.fabric.microsoft.com.evil.example/v1/workspaces")]
    [TestCase("https://api.fabric.microsoft.com@evil.example/v1/workspaces")]
    [TestCase("http://api.fabric.microsoft.com/v1/workspaces")]
    [TestCase("https://api.fabric.microsoft.com:444/v1/workspaces")]
    [TestCase("https://api.fabric.microsoft.com/v10/workspaces")]
    [TestCase("https://api.fabric.microsoft.com/v1/workspaces#fragment")]
    public void FabricApi_RejectsUntrustedDestinations(string url)
    {
        Assert.Throws<InvalidOperationException>(() => FabricHttpSecurity.ValidateFabricApiUri(url));
    }

    [TestCase("https://onelake.dfs.fabric.microsoft.com.evil.example/workspace/file")]
    [TestCase("https://user@onelake.dfs.fabric.microsoft.com/workspace/file")]
    [TestCase("https://onelake.dfs.fabric.microsoft.com:444/workspace/file")]
    [TestCase("http://onelake.dfs.fabric.microsoft.com/workspace/file")]
    public void OneLakeOutput_RejectsUntrustedOrigins(string url)
    {
        Assert.That(OneLakeOutputUploader.IsOneLakeDfsUrl(url), Is.False);
    }

    [Test]
    public void OneLakeOutput_AcceptsExplicitHttpsPort()
    {
        Assert.That(OneLakeOutputUploader.IsOneLakeDfsUrl("https://onelake.dfs.fabric.microsoft.com:443/workspace/file"), Is.True);
    }

    [Test]
    public async Task OwnedHttpClient_DoesNotFollowRedirects()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        var server = Task.Run(async () =>
        {
            using var connection = await listener.AcceptTcpClientAsync(timeout.Token);
            await using var stream = connection.GetStream();
            var buffer = new byte[4096];
            var bytesRead = await stream.ReadAsync(buffer, timeout.Token);
            if (bytesRead == 0)
                throw new IOException("Client closed before sending a request.");
            var response = Encoding.ASCII.GetBytes($"HTTP/1.1 302 Found\r\nLocation: http://127.0.0.1:{port}/other\r\nContent-Length: 0\r\nConnection: close\r\n\r\n");
            await stream.WriteAsync(response, timeout.Token);
        }, timeout.Token);
        using var client = FabricHttpSecurity.CreateHttpClient();
        using var result = await client.GetAsync($"http://127.0.0.1:{port}/initial", timeout.Token);
        await server;
        Assert.That(result.StatusCode, Is.EqualTo(HttpStatusCode.Redirect));
    }

    [Test]
    public async Task Cache_RefreshesOnRefreshHintAndSeparatesScopes()
    {
        var credential = new RecordingCredential(call => call == 1
            ? new AccessToken("first", DateTimeOffset.UtcNow.AddHours(1), DateTimeOffset.UtcNow.AddSeconds(-1))
            : new AccessToken($"token-{call}", DateTimeOffset.UtcNow.AddHours(1)));
        var provider = new CachingTokenProvider(credential);
        Assert.That(await provider.GetTokenAsync(["scope-a"]), Is.EqualTo("first"));
        Assert.That(await provider.GetTokenAsync(["scope-a"]), Is.EqualTo("token-2"));
        Assert.That(await provider.GetTokenAsync(["scope-a"]), Is.EqualTo("token-2"));
        Assert.That(await provider.GetTokenAsync(["scope-b"]), Is.EqualTo("token-3"));
        Assert.That(credential.Calls, Is.EqualTo(3));
    }

    [Test]
    public async Task Cache_ConcurrentRequestsShareValidToken()
    {
        var credential = new RecordingCredential(call => new AccessToken($"token-{call}", DateTimeOffset.UtcNow.AddHours(1)));
        var provider = new CachingTokenProvider(credential);
        var tokens = await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => provider.GetTokenAsync(["scope"])));
        Assert.That(tokens, Has.All.EqualTo("token-1"));
        Assert.That(credential.Calls, Is.EqualTo(1));
    }

    [Test]
    public void Cache_RejectsExpiredToken()
    {
        var credential = new RecordingCredential(_ => new AccessToken("expired", DateTimeOffset.UtcNow.AddMinutes(-1)));
        var provider = new CachingTokenProvider(credential);
        Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.GetTokenAsync(["scope"]));
    }

    [Test]
    public async Task Cache_RetriesAfterCredentialFailure()
    {
        var credential = new RecordingCredential(call => call == 1
            ? throw new InvalidOperationException("credential failure")
            : new AccessToken("recovered", DateTimeOffset.UtcNow.AddHours(1)));
        var provider = new CachingTokenProvider(credential);
        Assert.ThrowsAsync<InvalidOperationException>(async () => await provider.GetTokenAsync(["scope"]));
        Assert.That(await provider.GetTokenAsync(["scope"]), Is.EqualTo("recovered"));
    }

    [Test]
    public async Task Cache_CancellationDoesNotPoisonSubsequentRequests()
    {
        var credential = new RecordingCredential(_ => new AccessToken("valid", DateTimeOffset.UtcNow.AddHours(1)));
        var provider = new CachingTokenProvider(credential);
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.CatchAsync<OperationCanceledException>(async () => await provider.GetTokenAsync(["scope"], cts.Token));
        Assert.That(await provider.GetTokenAsync(["scope"]), Is.EqualTo("valid"));
        Assert.That(credential.Calls, Is.EqualTo(1));
    }

    [Test]
    public async Task Cache_DoesNotReuseTokenInsideExpiryBuffer()
    {
        var credential = new RecordingCredential(call => new AccessToken($"token-{call}", DateTimeOffset.UtcNow.AddMinutes(1)));
        var provider = new CachingTokenProvider(credential);
        Assert.That(await provider.GetTokenAsync(["scope"]), Is.EqualTo("token-1"));
        Assert.That(await provider.GetTokenAsync(["scope"]), Is.EqualTo("token-2"));
    }

    [Test]
    public async Task RenewableAssertion_RequestsFreshValueAndPropagatesCancellation()
    {
        var calls = 0;
        Task<string> Provider(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult($"assertion-{++calls}");
        }

        Assert.That(await FabricAuthenticationHelper.GetAssertionAsync(Provider, CancellationToken.None), Is.EqualTo("assertion-1"));
        Assert.That(await FabricAuthenticationHelper.GetAssertionAsync(Provider, CancellationToken.None), Is.EqualTo("assertion-2"));
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        Assert.ThrowsAsync<OperationCanceledException>(async () => await FabricAuthenticationHelper.GetAssertionAsync(Provider, cts.Token));
        Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await FabricAuthenticationHelper.GetAssertionAsync(_ => Task.FromResult(""), CancellationToken.None));
    }

    [Test]
    public void InteractiveOptions_HonorTenantWithoutCustomClient()
    {
        var options = FabricAuthenticationHelper.CreateInteractiveCredentialOptions(null, "tenant-id");
        Assert.That(options.TenantId, Is.EqualTo("tenant-id"));
        Assert.DoesNotThrow(() => FabricAuthenticationHelper.CreateInteractiveCredential(null, "tenant-id"));
    }

    [Test]
    public void LazyFactory_DoesNotAuthenticateDuringConstruction()
    {
        var provider = FabricTokenProviderFactory.CreateLazy(new FabricAuthenticationOptions { Method = "interactive" });
        Assert.That(provider, Is.Not.Null);
        Assert.That(FabricTokenProviderFactory.CreateLazy(new FabricAuthenticationOptions { Method = "local" }), Is.Null);
    }

    private sealed class RecordingCredential(Func<int, AccessToken> createToken) : TokenCredential
    {
        private int _calls;
        public int Calls => _calls;
        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
            => createToken(Interlocked.Increment(ref _calls));
        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken)
            => ValueTask.FromResult(GetToken(requestContext, cancellationToken));
    }
}
