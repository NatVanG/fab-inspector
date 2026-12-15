using System.Net;
using System.Net.Http;
using System.Text;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Azure.Core;
using Azure.Identity;
using FabInspector.ClientLibrary;
using FabInspector.ClientLibrary.Hosting;
using FabInspector.ClientLibrary.Utils;
using Ric.Core;
using Ric.Core.Inspection;
using Ric.Core.Output;
using FabInspector.Operators;
using Microsoft.Extensions.DependencyInjection;

namespace FabInspector.Tests;

[TestFixture]
[NonParallelizable]
public class DiRefactorTests
{
    [TestCase("interactive", typeof(InteractiveBrowserCredential))]
    [TestCase("azurecli", typeof(AzureCliCredential))]
    [TestCase("managedidentity", typeof(ManagedIdentityCredential))]
    [TestCase("clientsecret", typeof(ClientSecretCredential))]
    [TestCase("federatedtoken", typeof(ClientAssertionCredential))]
    public void FabricTokenProviderFactory_CreatesSelectedCredential(string method, Type expectedType)
    {
        var options = new FabricAuthenticationOptions
        {
            Method = method.ToUpperInvariant(),
            TenantId = "tenant",
            ClientId = "client",
            ClientSecret = "secret",
            FederatedToken = "assertion"
        };

        Assert.That(FabricTokenProviderFactory.CreateCredential(options), Is.TypeOf(expectedType));
    }

    [Test]
    public void FabricTokenProviderFactory_LocalAndInvalidMethods()
    {
        Assert.That(FabricTokenProviderFactory.CreateLazy(new FabricAuthenticationOptions { Method = "LOCAL" }), Is.Null);
        var error = Assert.Throws<ArgumentException>(() =>
            FabricTokenProviderFactory.CreateLazy(new FabricAuthenticationOptions { Method = "unknown" }));
        Assert.That(error!.Message, Does.Contain("unknown"));
    }

    [Test]
    public void Args_MapsAllAuthenticationSettingsForTheHost()
    {
        var args = new Args
        {
            AuthMethod = "certificate",
            TenantId = "tenant",
            ClientId = "client",
            ClientSecret = "secret",
            CertificatePath = "certificate.pfx",
            CertificatePassword = "password",
            FederatedToken = "assertion"
        };
        var options = args.ToFabricAuthenticationOptions();
        Assert.That(options.Method, Is.EqualTo(args.AuthMethod));
        Assert.That(options.TenantId, Is.EqualTo(args.TenantId));
        Assert.That(options.ClientId, Is.EqualTo(args.ClientId));
        Assert.That(options.ClientSecret, Is.EqualTo(args.ClientSecret));
        Assert.That(options.CertificatePath, Is.EqualTo(args.CertificatePath));
        Assert.That(options.CertificatePassword, Is.EqualTo(args.CertificatePassword));
        Assert.That(options.FederatedToken, Is.EqualTo(args.FederatedToken));
    }

    [TestCase(".pfx")]
    [TestCase(".p12")]
    public void FabricTokenProviderFactory_CreatesCertificateCredential(string extension)
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=inspection-test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{extension}");
        try
        {
            File.WriteAllBytes(path, certificate.Export(X509ContentType.Pfx, "test-password"));
            var options = new FabricAuthenticationOptions
            {
                Method = "certificate",
                TenantId = "tenant",
                ClientId = "client",
                CertificatePath = path,
                CertificatePassword = "test-password"
            };
            Assert.That(FabricTokenProviderFactory.CreateCredential(options), Is.TypeOf<ClientCertificateCredential>());
        }
        finally
        {
            DeleteIfExists(path);
        }
    }

    [Test]
    public void CredentialCompatibilityHelper_ForwardsToFabric()
    {
        var credential = FabInspector.ClientLibrary.Utils.FabricAuthenticationHelper.CreateAzureCliCredential();
        Assert.That(credential, Is.TypeOf<AzureCliCredential>());
    }

    [Test]
    public void AddFabInspectorCore_RegistersSingletonHttpClient()
    {
        var services = new ServiceCollection();

        var returned = services.AddFabInspectorCore();
        using var provider = services.BuildServiceProvider();

        var fromRoot1 = provider.GetRequiredService<HttpClient>();
        var fromRoot2 = provider.GetRequiredService<HttpClient>();
        using var scope = provider.CreateScope();
        var fromScope = scope.ServiceProvider.GetRequiredService<HttpClient>();

        Assert.That(returned, Is.SameAs(services));
        Assert.That(fromRoot2, Is.SameAs(fromRoot1));
        Assert.That(fromScope, Is.SameAs(fromRoot1));
        Assert.That(provider.GetRequiredService<IFabricFileSystemFactory>(), Is.TypeOf<FabricFileSystemFactory>());
        var firstEngine = provider.GetRequiredService<InspectionEngine>();
        var secondEngine = provider.GetRequiredService<InspectionEngine>();
        Assert.That(firstEngine, Is.Not.SameAs(secondEngine));
    }

    [Test]
    public void InspectionContextHolder_PushScope_RestoresPriorContext()
    {
        var ctx1 = CreateAmbientContext(workspaceId: "ws-1");
        var ctx2 = CreateAmbientContext(workspaceId: "ws-2");

        Assert.That(InspectionContextHolder.Current, Is.Null);

        using (InspectionContextHolder.PushScope(ctx1))
        {
            Assert.That(InspectionContextHolder.Current, Is.SameAs(ctx1));

            using (InspectionContextHolder.PushScope(ctx2))
            {
                Assert.That(InspectionContextHolder.Current, Is.SameAs(ctx2));
            }

            Assert.That(InspectionContextHolder.Current, Is.SameAs(ctx1));
        }

        Assert.That(InspectionContextHolder.Current, Is.Null);
    }

    [Test]
    public void InspectionContextHolder_Require_ThrowsWhenNoScope()
    {
        Assert.That(InspectionContextHolder.Current, Is.Null);

        var ex = Assert.Throws<InvalidOperationException>(() => InspectionContextHolder.Require("apiget"));

        Assert.That(ex, Is.Not.Null);
        Assert.That(ex!.Message, Does.Contain("InspectionContextHolder.Current is not configured"));
        Assert.That(ex.Message, Does.Contain("Operator 'apiget'"));
    }

    [Test]
    public void InspectionContextHolder_ReportOperatorProgress_UsesAmbientReporterAndItemPath()
    {
        var captured = new List<MessageIssuedEventArgs>();
        var context = CreateAmbientContext(workspaceId: "ws");
        context.RuleName = "Rule A";
        context.ItemPath = "fake/path/item.json";
        context.MessageReporter = new CaptureReporter(captured);

        using (InspectionContextHolder.PushScope(context))
        {
            InspectionContextHolder.ReportOperatorProgress("apiget", "Starting call");
        }

        Assert.That(captured, Has.Count.EqualTo(1));
        Assert.That(captured[0].ItemPath, Is.EqualTo("fake/path/item.json"));
        Assert.That(captured[0].MessageType, Is.EqualTo(MessageTypeEnum.Information));
        Assert.That(captured[0].Message, Does.Contain("Rule \"Rule A\""));
        Assert.That(captured[0].Message, Does.Contain("Operator \"apiget\""));
        Assert.That(captured[0].Message, Does.Contain("Starting call"));
    }

    [Test]
    public void Inspector_DoesNotOverwritePreconfiguredScopedItemTypes()
    {
        var fileSystem = new FabricLocalFileSystem();
        fileSystem.ScopedItemTypes = ["json", "report"];

        var rules = new InspectionRules
        {
            Rules =
            [
                new Rule
                {
                    Name = "Rule A",
                    ItemType = "scannerapi",
                    Test = new Test
                    {
                        Logic = "true",
                        Expected = true
                    }
                }
            ]
        };

        _ = new Inspector(rules.Rules, Array.Empty<JsonLogicOperatorRegistry>(), fileSystem);

        Assert.That(fileSystem.ScopedItemTypes, Is.EquivalentTo(["json", "report"]));
    }

    [Test]
    public void RuleFile_MissingItemTypeUsesFabricDefaultWithoutReplacingExplicitValues()
    {
        const string json = """
            {"rules":[
              {"name":"omitted","test":[true,true]},
              {"name":"empty","itemtype":"","test":[true,true]},
              {"name":"null","itemtype":null,"test":[true,true]}
            ]}
            """;

        var rules = JsonUtils.Deserialise<InspectionRules>(json)!.Rules;

        Assert.That(rules[0].ItemType, Is.EqualTo("report_deprecated"));
        Assert.That(rules[1].ItemType, Is.Empty);
        Assert.That(rules[2].ItemType, Is.Null);
        Assert.That(new Rule { Name = "neutral", Test = new Test() }.ItemType, Is.Empty);
    }

    [Test]
    public void InspectionEngine_GetScopedItemTypes_UnionsRuleTypesAcrossResolvedRuleSets()
    {
        var resolvedRuleSets = new[]
        {
            new ResolvedRuleSet
            {
                Name = "A",
                SourcePath = "a.json",
                Rules = new InspectionRules
                {
                    Rules =
                    [
                        new Rule
                        {
                            Name = "Rule 1",
                            ItemType = "json|report",
                            Test = new Test { Logic = "true", Expected = true }
                        }
                    ]
                }
            },
            new ResolvedRuleSet
            {
                Name = "B",
                SourcePath = "b.json",
                Rules = new InspectionRules
                {
                    Rules =
                    [
                        new Rule
                        {
                            Name = "Rule 2",
                            ItemType = "REPORT|scannerapi|json",
                            Test = new Test { Logic = "true", Expected = true }
                        }
                    ]
                }
            }
        };

        var scopedItemTypes = InspectionEngine.GetScopedItemTypes(resolvedRuleSets);

        Assert.That(scopedItemTypes, Is.EquivalentTo(["json", "report", "scannerapi"]));
    }

    [Test]
    public async Task InspectionEngine_DiscoverRulesAsync_FiltersByApplicabilityAndDisabled()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "fab-inspector-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        var itemDir = Path.Combine(tempDir, "Sales.Report");
        Directory.CreateDirectory(itemDir);
        File.WriteAllText(Path.Combine(itemDir, ".platform"), "{\"metadata\":{\"type\":\"Report\",\"displayName\":\"Sales\"}}", Encoding.UTF8);

        var rulesPath = Path.Combine(tempDir, "discover-rules.json");
        File.WriteAllText(rulesPath, BuildDiscoverRulesJson(), Encoding.UTF8);

        try
        {
            var args = new Args
            {
                FabricItem = itemDir,
                RulesFilePath = rulesPath,
                AuthMethod = "local"
            };

            using var httpClient = new HttpClient();
            var factory = new RecordingFileSystemFactory();
            var engine = new InspectionEngine(httpClient, factory);
            var discovered = await engine.DiscoverRulesAsync(args);

            Assert.That(factory.Calls, Is.EqualTo(1));
            Assert.That(factory.Item, Is.EqualTo(itemDir));
            Assert.That(factory.HttpClient, Is.SameAs(httpClient));
            Assert.That(discovered.Rules.Select(_ => _.Name), Is.EquivalentTo(new[]
            {
                "None Rule",
                "Report Rule",
                "Multi Rule"
            }));

            Assert.That(discovered.SchemaVersion, Is.EqualTo("1"));
            Assert.That(discovered.TargetItemTypes, Does.Contain("none"));
            Assert.That(discovered.TargetItemTypes, Does.Contain("Report").IgnoreCase);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task InspectionEngine_ExplicitProvider_IsUsedForDiscoveryAndInspection(bool provideToken)
    {
        var itemPath = CreateTempJsonFile("{}", ".json");
        var rulesPath = CreateTempJsonFile("""{"rules":[{"name":"test","itemType":"json","test":[true,true]}]}""", ".json");
        try
        {
            var args = CreateLocalArgs(itemPath, rulesPath);
            args.AuthMethod = "invalid-if-selected";
            var factory = new RecordingFileSystemFactory();
            using var client = new HttpClient();
            var engine = new InspectionEngine(client, factory);
            ITokenProvider? provider = provideToken ? new CachingTokenProvider(new FakeTokenCredential()) : null;

            var discovery = await engine.DiscoverRulesAsync(args, provider);
            Assert.That(discovery.Rules, Has.Count.EqualTo(1));
            Assert.That(factory.TokenProvider, Is.SameAs(provider));

            var run = await engine.RunAndReturnResultsWithProviderAsync(args, provider, new NoOpReportPageWireframeRenderer(), []);
            Assert.That(run.Results.Single().Pass, Is.True);
            Assert.That(factory.TokenProvider, Is.SameAs(provider));
            Assert.That(engine.TokenProvider, Is.SameAs(provider));

            args.FormatsString = "GitHub";
            await engine.RunAsync(args, provider, new NoOpReportPageWireframeRenderer(), []);
            Assert.That(factory.Calls, Is.EqualTo(3));
            Assert.That(factory.TokenProvider, Is.SameAs(provider));
            Assert.That(engine.ErrorCount, Is.Zero);

            await engine.DiscoverRulesAsync(args, null);
            Assert.That(factory.TokenProvider, Is.Null);
            Assert.That(engine.TokenProvider, Is.Null);
        }
        finally
        {
            DeleteIfExists(itemPath);
            DeleteIfExists(rulesPath);
        }
    }

    [Test]
    public async Task StaticFacade_ExplicitProviderDoesNotBecomeImplicitIdentity()
    {
        var itemPath = CreateTempJsonFile("{}", ".json");
        var rulesPath = CreateTempJsonFile("""{"rules":[{"name":"test","itemType":"json","test":[true,true]}]}""", ".json");
        try
        {
            var args = CreateLocalArgs(itemPath, rulesPath);
            await FabInspector.ClientLibrary.Main.DiscoverRulesAsync(args);
            await FabInspector.ClientLibrary.Main.DiscoverRulesAsync(args, new CachingTokenProvider(new FakeTokenCredential()));
            var error = Assert.Throws<Ric.Core.Exceptions.InspectionException>(() =>
                FabInspector.ClientLibrary.Main.DeserialiseRulesFromPath("https://onelake.dfs.fabric.microsoft.com/workspace/item/Files/rules.json"));
            Assert.That(error!.InnerException?.Message, Does.Contain("requires authentication"));

            args.AuthMethod = "interactive";
            await FabInspector.ClientLibrary.Main.DiscoverRulesAsync(args);
            await FabInspector.ClientLibrary.Main.DiscoverRulesAsync(args, null);
            error = Assert.Throws<Ric.Core.Exceptions.InspectionException>(() =>
                FabInspector.ClientLibrary.Main.DeserialiseRulesFromPath("https://onelake.dfs.fabric.microsoft.com/workspace/item/Files/rules.json"));
            Assert.That(error!.InnerException?.Message, Does.Contain("requires authentication"));
        }
        finally
        {
            DeleteIfExists(itemPath);
            DeleteIfExists(rulesPath);
        }
    }

    [Test]
    public async Task InspectionEngine_DiscoverRulesAsync_FiltersByAnyTagCaseInsensitive()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "fab-inspector-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        var itemDir = Path.Combine(tempDir, "Sales.Report");
        Directory.CreateDirectory(itemDir);
        File.WriteAllText(Path.Combine(itemDir, ".platform"), "{\"metadata\":{\"type\":\"Report\",\"displayName\":\"Sales\"}}", Encoding.UTF8);

        var rulesPath = Path.Combine(tempDir, "discover-rules.json");
        File.WriteAllText(rulesPath, BuildDiscoverRulesJson(), Encoding.UTF8);

        try
        {
            var args = new Args
            {
                FabricItem = itemDir,
                RulesFilePath = rulesPath,
                AuthMethod = "local"
            };

            args.Tags = "governance, PERFORMANCE";
            var engine = new InspectionEngine();
            var discovered = await engine.DiscoverRulesAsync(args);

            Assert.That(discovered.Rules.Select(_ => _.Name), Is.EquivalentTo(new[]
            {
                "Report Rule",
                "Multi Rule"
            }));

            Assert.That(discovered.Rules.All(_ => _.InclusionReason.Contains("matched requested tags", StringComparison.OrdinalIgnoreCase)), Is.True);
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    [Test]
    public async Task InspectionEngine_DiscoverRulesAsync_ReturnsMetadataFieldsForOperatorsAndProvenance()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "fab-inspector-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        var itemDir = Path.Combine(tempDir, "Sales.Report");
        Directory.CreateDirectory(itemDir);
        File.WriteAllText(Path.Combine(itemDir, ".platform"), "{\"metadata\":{\"type\":\"Report\",\"displayName\":\"Sales\"}}", Encoding.UTF8);

        var rulesPath = Path.Combine(tempDir, "discover-rules-metadata.json");
        File.WriteAllText(rulesPath, BuildDiscoverRulesJsonWithRemoteOperator(), Encoding.UTF8);

        try
        {
            var args = new Args
            {
                FabricItem = itemDir,
                RulesFilePath = rulesPath,
                AuthMethod = "local"
            };

            var engine = new InspectionEngine();
            var discovered = await engine.DiscoverRulesAsync(args);

            Assert.That(discovered.Rules, Has.Count.EqualTo(1));

            var rule = discovered.Rules.Single();
            Assert.That(rule.RuleSetName, Is.EqualTo("Rules"));
            Assert.That(rule.SourcePath, Is.EqualTo(rulesPath));
            Assert.That(rule.Test.Logic, Does.Contain("apiget"));
            Assert.That(rule.Test.Logic, Does.Contain("\"==\""));
            Assert.That(rule.Test.Logic, Does.Contain("\"var\""));
            Assert.That(rule.Test.Data? ["expectedValue"]?.ToString(), Is.EqualTo("stub"));
            Assert.That(rule.Test.Expected?.GetValue<bool>(), Is.True);
            Assert.That(rule.PartScope.Part, Is.EqualTo("definition/pages"));
            Assert.That(rule.PartScope.AppliesToRootPart, Is.False);
            Assert.That(rule.GuidanceSummary, Does.Contain("definition/pages"));
            Assert.That(rule.InclusionReason.ToLowerInvariant(), Does.Contain("explicit item type 'report'"));
        }
        finally
        {
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, true);
            }
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task InspectionEngine_RunAndReturnResultsAsync_IsolatesPerRunStateAcrossConcurrentEngines(bool parallel)
    {
        var registries = new[]
        {
            new JsonLogicOperatorRegistry(
                new FabInspectorSerializerContext(),
                [new ApiGetOperator()])
        };

        var itemPath = CreateTempJsonFile("{}", ".json");
        var rulesPath1 = CreateRulesFile("one", "{\"value\":[1]}");
        var rulesPath2 = CreateRulesFile("two", "{\"value\":[2]}");

        try
        {
            var args1 = CreateLocalArgs(itemPath, rulesPath1);
            var args2 = CreateLocalArgs(itemPath, rulesPath2);
            args1.ParallelString = parallel.ToString();
            args2.ParallelString = parallel.ToString();

            var factory1 = new RecordingFileSystemFactory();
            var factory2 = new RecordingFileSystemFactory();
            var handler1 = new QueueHttpMessageHandler([CreateJsonResponse(HttpStatusCode.OK, "{\"value\":[1]}")]);
            var handler2 = new QueueHttpMessageHandler([CreateJsonResponse(HttpStatusCode.OK, "{\"value\":[2]}")]);
            using var client1 = new HttpClient(handler1);
            using var client2 = new HttpClient(handler2);
            var engine1 = new InspectionEngine(client1, factory1);
            var engine2 = new InspectionEngine(client2, factory2);

            var tokenProvider1 = new CachingTokenProvider(new FakeTokenCredential("identity-one"));
            var tokenProvider2 = new CachingTokenProvider(new FakeTokenCredential("identity-two"));
            var renderer = new NoOpReportPageWireframeRenderer();

            var runTask1 = engine1.RunAndReturnResultsAsync(args1, tokenProvider1, renderer, registries);
            var runTask2 = engine2.RunAndReturnResultsAsync(args2, tokenProvider2, renderer, registries);

            var runs = await Task.WhenAll(runTask1, runTask2);

            var results1 = runs[0].Results.ToList();
            var results2 = runs[1].Results.ToList();

            Assert.That(results1, Has.Count.EqualTo(1));
            Assert.That(results2, Has.Count.EqualTo(1));
            Assert.That(results1[0].Pass, Is.True);
            Assert.That(results2[0].Pass, Is.True);
            Assert.That(factory1.Calls, Is.EqualTo(1));
            Assert.That(factory2.Calls, Is.EqualTo(1));
            Assert.That(factory1.Item, Is.EqualTo(itemPath));
            Assert.That(factory2.Item, Is.EqualTo(itemPath));
            Assert.That(handler1.Authorization, Is.EqualTo("Bearer identity-one"));
            Assert.That(handler2.Authorization, Is.EqualTo("Bearer identity-two"));
            Assert.That(engine1.ErrorCount, Is.EqualTo(0));
            Assert.That(engine2.ErrorCount, Is.EqualTo(0));
            Assert.That(engine1.WarningCount, Is.EqualTo(0));
            Assert.That(engine2.WarningCount, Is.EqualTo(0));
        }
        finally
        {
            DeleteIfExists(itemPath);
            DeleteIfExists(rulesPath1);
            DeleteIfExists(rulesPath2);
        }
    }

    private static Args CreateLocalArgs(string itemPath, string rulesPath)
    {
        var args = new Args
        {
            FabricItem = itemPath,
            RulesFilePath = rulesPath,
            AuthMethod = "local"
        };
        args.VerboseString = "true";
        return args;
    }

    private sealed class RecordingFileSystemFactory : IFabricFileSystemFactory
    {
        public int Calls { get; private set; }
        public string? Item { get; private set; }
        public HttpClient? HttpClient { get; private set; }
        public ITokenProvider? TokenProvider { get; private set; }

        public Task<IFabricFileSystem> CreateAsync(string? workspaceId, string? item,
            ITokenProvider? tokenProvider, HttpClient httpClient)
        {
            Calls++;
            Item = item;
            HttpClient = httpClient;
            TokenProvider = tokenProvider;
            return Task.FromResult<IFabricFileSystem>(new FabricLocalFileSystem(item ?? string.Empty));
        }
    }

    private static InspectionContext CreateAmbientContext(string workspaceId)
    {
        return new FabricInspectionContext
        {
            HttpClient = new HttpClient(),
            FabricWorkspaceId = workspaceId,
            FabricItem = "item-id",
            TokenProvider = new CachingTokenProvider(new FakeTokenCredential())
        };
    }

    private static string CreateTempJsonFile(string content, string extension)
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}{extension}");
        File.WriteAllText(path, content, Encoding.UTF8);
        return path;
    }

    private static string CreateRulesFile(string suffix, string expectedJson)
    {
        var rules = """
{
  "rules": [
    {
      "id": "DI_TEST",
      "itemType": "json",
      "name": "DI Test",
      "description": "DI test",
      "disabled": false,
      "logType": "warning",
      "part": "",
      "test": [
        { "apiget": ["https://api.fabric.microsoft.com/v1/workspaces"] },
        {},
        __EXPECTED__
      ]
    }
  ]
}
""";

        var content = rules.Replace("__EXPECTED__", expectedJson);
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}_{suffix}_rules.json");
        File.WriteAllText(path, content, Encoding.UTF8);
        return path;
    }

        private static string BuildDiscoverRulesJson()
        {
                return """
{
    "rules": [
        {
            "name": "None Rule",
            "itemType": "none",
            "test": [ { "==": [1, 1] }, true ]
        },
        {
            "name": "Report Rule",
            "itemType": "report",
            "tags": ["governance", "security"],
            "test": [ { "==": [1, 1] }, true ]
        },
        {
            "name": "Disabled Report Rule",
            "itemType": "report",
            "disabled": true,
            "test": [ { "==": [1, 1] }, true ]
        },
        {
            "name": "Json Rule",
            "itemType": "json",
            "tags": ["ops"],
            "test": [ { "==": [1, 1] }, true ]
        },
        {
            "name": "Multi Rule",
            "itemType": "report|json",
            "tags": ["performance"],
            "test": [ { "==": [1, 1] }, true ]
        }
    ]
}
""";
        }

    private static string BuildDiscoverRulesJsonWithRemoteOperator()
    {
        return """
{
    "rules": [
        {
            "id": "RemoteReportRule",
            "name": "Remote Report Rule",
            "description": "Uses apiget for metadata validation",
            "itemType": "report",
            "part": "definition/pages",
            "logType": "error",
            "test": [
                {
                    "==": [
                        { "apiget": ["https://api.fabric.microsoft.com/v1/workspaces"] },
                        { "var": "expectedValue" }
                    ]
                },
                { "expectedValue": "stub" },
                true
            ]
        }
    ]
}
""";
    }

    private static HttpClient CreateHttpClient(params HttpResponseMessage[] responses)
    {
        return new HttpClient(new QueueHttpMessageHandler(responses));
    }

    private static HttpResponseMessage CreateJsonResponse(HttpStatusCode statusCode, string json)
    {
        return new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private sealed class QueueHttpMessageHandler : HttpMessageHandler
    {
        private readonly Queue<HttpResponseMessage> _responses;
        public string? Authorization { get; private set; }

        public QueueHttpMessageHandler(IEnumerable<HttpResponseMessage> responses)
        {
            _responses = new Queue<HttpResponseMessage>(responses);
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Authorization = request.Headers.Authorization?.ToString();
            if (_responses.Count == 0)
            {
                throw new InvalidOperationException($"No mock response configured for request '{request.RequestUri}'.");
            }

            return Task.FromResult(_responses.Dequeue());
        }
    }

    private sealed class FakeTokenCredential(string token = "test-token") : TokenCredential
    {
        private readonly AccessToken _token = new(token, DateTimeOffset.UtcNow.AddHours(1));

        public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
        {
            return _token;
        }

        public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken)
        {
            return ValueTask.FromResult(_token);
        }
    }

    private sealed class CaptureReporter : IInspectionMessageReporter
    {
        private readonly List<MessageIssuedEventArgs> _captured;

        public CaptureReporter(List<MessageIssuedEventArgs> captured)
        {
            _captured = captured;
        }

        public void Report(MessageIssuedEventArgs args)
        {
            _captured.Add(args);
        }
    }

    private sealed class NoOpReportPageWireframeRenderer : IReportPageWireframeRenderer
    {
        public void DrawReportPages(IEnumerable<TestResult> fieldMapResults, IEnumerable<TestResult> testResults, string outputDir)
        {
        }

        public string ConvertBitmapToBase64(string bitmapPath)
        {
            return string.Empty;
        }
    }
}
