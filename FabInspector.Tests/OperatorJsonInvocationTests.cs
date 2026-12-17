using Json.Logic;
using Json.More;
using Azure.Core;
using Ric.Core;
using Ric.Core.Exceptions;
using Ric.Core.Inspection;
using FabInspector.Operators;
using Ric.Operators;
using System.Net;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using NUnit.Framework.Constraints;
using Rule = Json.Logic.Rule;

namespace FabInspector.Tests
{
    /// <summary>
    /// Tests to ensure each operator can be successfully invoked from a JSON rule.
    /// </summary>
    [TestFixture]
    public class OperatorJsonInvocationTests
    {
        private static readonly JsonSerializerOptions _serializerOptions;

        static OperatorJsonInvocationTests()
        {
            // Register all operators before running tests
            var ricRegistry = new JsonLogicOperatorRegistry(
                new RicSerializerContext(),
                new IJsonLogicOperator[] {
                    new CountOperator(),
                    new DrillVariableOperator(),
                    new FileSizeOperator(),
                    new FileTextSearchCountOperator(),
                    new IsNullOrEmptyOperator(),
                    new PartInfoOperator(),
                    new PartOperator(),
                    new PathOperator(),
                    new QueryOperator(),
                    new SetDifferenceOperator(),
                    new SetEqualOperator(),
                    new SetIntersectionOperator(),
                    new SetIntersectOperator(),
                    new SetSymmetricDifferenceOperator(),
                    new SetUnionOperator(),
                    new StringContainsOperator(),
                    new ToRecordOperator(),
                    new ToStringOperator(),
                    new FromYamlFileOperator(),
                    new FromYamlOperator(),
                    new LetOperator(),
                    new RectangleOverlapOperator()
                });
            ricRegistry.RegisterAll();

            var fabRegistry = new JsonLogicOperatorRegistry(
                new FabInspectorSerializerContext(),
                new IJsonLogicOperator[] {
                    new DaxQueryOperator(),
                    new SqlQueryOperator(),
                    new ApiGetOperator(),
                    new DfsGetOperator(),
                    new ScannerApiOperator()
                });
            fabRegistry.RegisterAll();

            _serializerOptions = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
        }

        #region Shared operator tests

        [Test]
        public void RectOverlap_CanBeDeserialized()
        {
            var jsonRule = @"{
                ""rectoverlap"": [
                    [
                        {""name"": ""rect1"", ""x"": 0, ""y"": 0, ""width"": 100, ""height"": 100},
                        {""name"": ""rect2"", ""x"": 50, ""y"": 50, ""width"": 100, ""height"": 100}
                    ]
                ]
            }";

            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<RectOverlapRule>());

            var result = rule!.Apply(null);
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<JsonArray>());
            
            var resultArray = result as JsonArray;
            Assert.That(resultArray!.Count, Is.EqualTo(2));
        }

        [Test]
        public void DaxQuery_CanBeDeserialized()
        {
            var jsonRule = @"{""daxquery"": [""EVALUATE SUMMARIZECOLUMNS('Table'[Column])""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<DaxQueryRule>());
        }

        [Test]
        public void SqlQuery_CanBeDeserialized()
        {
            var jsonRule = @"{""sqlquery"": [""SELECT TOP (1) [Name] FROM [dbo].[Products]""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<SqlQueryRule>());
        }

        [Test]
        public void SqlQuery_RejectsSchemaChangingStatements()
        {
            var jsonRule = @"{""sqlquery"": [""CREATE TABLE [dbo].[X] ([Id] INT)""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            Assert.That(rule, Is.Not.Null);
            Assert.That(() => rule!.Apply(null), Throws.TypeOf<JsonLogicException>());
        }

        [Test]
        public void SqlQuery_RejectsSemicolonBatchesAndComments()
        {
            var semicolonRule = JsonSerializer.Deserialize<Rule>(@"{""sqlquery"": [""SELECT [Name] FROM [dbo].[Products]; SELECT 1""]}", _serializerOptions);
            var commentRule = JsonSerializer.Deserialize<Rule>(@"{""sqlquery"": [""SELECT [Name] FROM [dbo].[Products] -- test""]}", _serializerOptions);

            Assert.That(semicolonRule, Is.Not.Null);
            Assert.That(commentRule, Is.Not.Null);

            Assert.That(() => semicolonRule!.Apply(null), Throws.TypeOf<JsonLogicException>());
            Assert.That(() => commentRule!.Apply(null), Throws.TypeOf<JsonLogicException>());
        }

        [TestCase("evil.example")]
        [TestCase("server.datawarehouse.fabric.microsoft.com.evil.example")]
        [TestCase("server.datawarehouse.fabric.microsoft.com,1444")]
        [TestCase("Data Source=server.datawarehouse.fabric.microsoft.com;Failover Partner=evil.example")]
        [TestCase("Data Source=server.datawarehouse.fabric.microsoft.com;Host Name In Certificate=evil.example")]
        [TestCase("Data Source=server.datawarehouse.fabric.microsoft.com;Server Certificate=evil.cer")]
        public void SqlQuery_RejectsUntrustedMetadataBeforeRequestingSqlToken(string dataSource)
        {
            using var client = new HttpClient(new SqlMetadataHandler(dataSource));
            var credential = new DfsTokenCredential();
            using var scope = InspectionContextHolder.PushScope(new FabricInspectionContext
            {
                HttpClient = client,
                TokenProvider = new CachingTokenProvider(credential),
                FabricWorkspaceId = "11111111-1111-1111-1111-111111111111",
                FabricItem = "22222222-2222-2222-2222-222222222222"
            });
            var rule = JsonSerializer.Deserialize<Rule>(@"{""sqlquery"": [""SELECT 1""]}", _serializerOptions);
            Assert.That(() => rule!.Apply(null), Throws.TypeOf<InvalidOperationException>());
            Assert.That(credential.RequestCount, Is.EqualTo(1));
            Assert.That(credential.RequestedScopes, Is.EqualTo(AuthenticationHelper.FabricItemsApiScopes));
        }

        [TestCase("server.datawarehouse.fabric.microsoft.com")]
        [TestCase("tcp:server.datawarehouse.fabric.microsoft.com,1433")]
        public void SqlQuery_AcceptsFabricEndpointAndRequestsSqlAudience(string dataSource)
        {
            using var client = new HttpClient(new SqlMetadataHandler(dataSource));
            var credential = new SqlScopeSentinelCredential();
            using var scope = InspectionContextHolder.PushScope(new FabricInspectionContext
            {
                HttpClient = client,
                TokenProvider = new CachingTokenProvider(credential),
                FabricWorkspaceId = "11111111-1111-1111-1111-111111111111",
                FabricItem = "22222222-2222-2222-2222-222222222222"
            });
            var rule = JsonSerializer.Deserialize<Rule>(@"{""sqlquery"": [""SELECT 1""]}", _serializerOptions);
            Assert.That(() => rule!.Apply(null), Throws.InvalidOperationException.With.Message.EqualTo("SQL audience requested"));
        }

        [TestCase("https://api.fabric.microsoft.com.evil.example/v1/workspaces")]
        [TestCase("https://evil.example@api.fabric.microsoft.com/v1/workspaces")]
        [TestCase("https://api.fabric.microsoft.com:444/v1/workspaces")]
        [TestCase("https://api.powerbi.com/v1.0/myorg.evil/groups")]
        public void ApiGet_RejectsUntrustedInitialUrlBeforeAcquiringToken(string url)
        {
            using var handler = new DfsRecordingHandler();
            using var client = new HttpClient(handler);
            var credential = new DfsTokenCredential();
            using var scope = InspectionContextHolder.PushScope(new FabricInspectionContext
            {
                HttpClient = client,
                TokenProvider = new CachingTokenProvider(credential),
                FabricWorkspaceId = string.Empty
            });
            var json = new JsonObject { ["apiget"] = new JsonArray(url) }.ToJsonString();
            var rule = JsonSerializer.Deserialize<Rule>(json, _serializerOptions);
            Assert.That(() => rule!.Apply(null), Throws.Exception);
            Assert.That(credential.RequestCount, Is.Zero);
            Assert.That(handler.RequestUri, Is.Null);
        }

        [Test]
        public void ScannerApi_CanBeDeserialized()
        {
            var jsonRule = @"{""scannerapi"": [""ws_guid1"", ""ws_guid2""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<ScannerApiRule>());
        }

        [Test]
        public void DfsGet_CanBeDeserialized()
        {
            var jsonRule = @"{""dfsget"": [""https://onelake.dfs.fabric.microsoft.com/{context-fabricworkspace}/{context-fabricitem}/Files/test.json""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<DfsGetRule>());
        }

        [Test]
        public void DfsGet_WithParams_CanBeDeserialized()
        {
            var jsonRule = @"{""dfsget"": [""https://onelake.dfs.fabric.microsoft.com/{context-fabricworkspace}/{context-fabricitem}/Files/{folder}/{fileName}"", ""Config"", ""settings.json""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<DfsGetRule>());
        }

        [TestCase("https://{u}@onelake.dfs.fabric.microsoft.com/test", "example.invalid/")]
        [TestCase("https://{context-fabricworkspace}@onelake.dfs.fabric.microsoft.com/test", null)]
        [TestCase("https://user@onelake.dfs.fabric.microsoft.com/test", null)]
        [TestCase("https://onelake.dfs.fabric.microsoft.com:8443/test", null)]
        [TestCase("https://onelake.dfs.fabric.microsoft.com.example.invalid/test", null)]
        [TestCase("http://onelake.dfs.fabric.microsoft.com/test", null)]
        public void DfsGet_RejectsUnsafeResolvedDestinationBeforeAcquiringToken(string template, string? parameter)
        {
            using var handler = new DfsRecordingHandler();
            using var client = new HttpClient(handler);
            var credential = new DfsTokenCredential();
            using var scope = InspectionContextHolder.PushScope(new FabricInspectionContext
            {
                HttpClient = client,
                TokenProvider = new CachingTokenProvider(credential),
                FabricWorkspaceId = "example.invalid/"
            });
            var arguments = new JsonArray(template);
            if (parameter != null)
                arguments.Add(parameter);
            var json = new JsonObject { ["dfsget"] = arguments }.ToJsonString();
            var rule = JsonSerializer.Deserialize<Rule>(json, _serializerOptions);

            Assert.That(() => rule!.Apply(null), Throws.TypeOf<InspectionException>());
            Assert.That(credential.RequestCount, Is.Zero);
            Assert.That(handler.RequestUri, Is.Null);
        }

        [TestCase("onelake.dfs.fabric.microsoft.com")]
        [TestCase("westus-onelake.dfs.fabric.microsoft.com")]
        [TestCase("onelake.dfs.fabric.microsoft.com:443")]
        public void DfsGet_ResolvesPathParametersAndAuthenticatesApprovedDestination(string host)
        {
            using var handler = new DfsRecordingHandler();
            using var client = new HttpClient(handler);
            var credential = new DfsTokenCredential();
            using var scope = InspectionContextHolder.PushScope(new FabricInspectionContext
            {
                HttpClient = client,
                TokenProvider = new CachingTokenProvider(credential),
                FabricWorkspaceId = "workspace",
                FabricItem = "item"
            });
            var json = new JsonObject
            {
                ["dfsget"] = new JsonArray(
                    $"https://{host}/{{context-fabricworkspace}}/{{context-fabricitem}}/Files/{{file}}",
                    "history/2026/settings.json")
            }.ToJsonString();
            var rule = JsonSerializer.Deserialize<Rule>(json, _serializerOptions);

            var result = rule!.Apply(null);

            Assert.That(result?["ok"]?.GetValue<bool>(), Is.True);
            Assert.That(handler.RequestUri, Is.EqualTo(new Uri($"https://{host}/workspace/item/Files/history/2026/settings.json")));
            Assert.That(handler.Authorization, Is.EqualTo("Bearer test-token"));
            Assert.That(credential.RequestedScopes, Is.EqualTo(AuthenticationHelper.OneLakeDfsScopes));
        }

        [Test]
        public void RectOverlap_WithMargin_CanBeDeserialized()
        {
            var jsonRule = @"{
                ""rectoverlap"": [
                    [
                        {""name"": ""rect1"", ""x"": 0, ""y"": 0, ""width"": 100, ""height"": 100},
                        {""name"": ""rect2"", ""x"": 110, ""y"": 110, ""width"": 100, ""height"": 100}
                    ],
                    10
                ]
            }";

            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<RectOverlapRule>());

            var result = rule!.Apply(null);
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<JsonArray>());
        }

        #endregion

        #region Ric.Operators Tests

        [Test]
        public void Count_CanBeDeserialized()
        {
            var jsonRule = @"{""count"": [[""a"", ""b"", ""c""]]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<CountRule>());

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<int>(), Is.EqualTo(3));
        }

        [Test]
        public void DrillVariable_CanBeDeserialized()
        {
            var jsonRule = @"{""drillvar"": ""testString""}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<DrillVariableRule>());

            //var result = rule!.Apply(null);
            //Assert.That(result, Is.Not.Null);
        }

        [Test]
        public void FileSize_CanBeDeserialized()
        {
            var jsonRule = @"{""filesize"": [""test.txt""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<FileSizeRule>());

            // Note: This will return -1 if file doesn't exist, but the test is about deserialization
            //var result = rule!.Apply(null);
            //Assert.That(result, Is.Not.Null);
        }

        [Test]
        public void FileTextSearchCount_CanBeDeserialized()
        {
            var jsonRule = @"{""filetextsearchcount"": [""test.txt"", ""pattern""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<FileTextSearchCountRule>());

            //var result = rule!.Apply(null);
            //Assert.That(result, Is.Not.Null);
        }

        [Test]
        public void IsNullOrEmpty_CanBeDeserialized()
        {
            var jsonRule = @"{""isnullorempty"": """"}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<IsNullOrEmptyRule>());

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<bool>(), Is.True);
        }

        [Test]
        public void PartInfo_CanBeDeserialized()
        {
            var jsonRule = @"{""partinfo"": [""name""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<PartInfoRule>());

            //var result = rule!.Apply(null);
            //Assert.That(result, Is.Not.Null);
        }

        [Test]
        public void Part_CanBeDeserialized()
        {
            var jsonRule = @"{""part"": [""testPart""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<PartRule>());

            //var result = rule!.Apply(null);
            //Assert.That(result, Is.Not.Null);
        }

        [Test]
        public void Path_CanBeDeserialized()
        {
            var jsonRule = @"{""path"": [""$.test""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<PathRule>());

            var testData = JsonNode.Parse(@"{""test"": ""value""}");
            var result = rule!.Apply(testData);
            Assert.That(result, Is.Not.Null);
        }

        [Test]
        public void Query_CanBeDeserialized()
        {
            var jsonRule = @"{""query"": [""testQuery"", {}]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<QueryRule>());

            var result = rule!.Apply(null);
            Assert.That(result, Is.Not.Null);
        }

        [Test]
        public void SetDifference_CanBeDeserialized()
        {
            var jsonRule = @"{""diff"": [[""a"", ""b"", ""c""], [""b"", ""c"", ""d""]]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<SetDifferenceRule>());

            var result = rule!.Apply(null);
            Assert.That(result, Is.Not.Null);
            JsonAssert.AreEquivalent(JsonNode.Parse(@"[""a""]"), result);
        }

        [Test]
        public void SetEqual_CanBeDeserialized()
        {
            var jsonRule = @"{""equalsets"": [[""a"", ""b""], [""b"", ""a""]]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<SetEqualRule>());

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<bool>(), Is.True);
        }

        [Test]
        public void SetIntersection_CanBeDeserialized()
        {
            var jsonRule = @"{""intersection"": [[""a"", ""b"", ""c""], [""b"", ""c"", ""d""]]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<SetIntersectionRule>());

            var result = rule!.Apply(null);
            Assert.That(result, Is.Not.Null);
            JsonAssert.AreEquivalent(JsonNode.Parse(@"[""b"", ""c""]"), result);
        }

        [Test]
        public void SetIntersect_CanBeDeserialized()
        {
            var jsonRule = @"{""intersect"": [[""a"", ""b"", ""c""], [""b"", ""c"", ""d""]]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<SetIntersectRule>());

            var result = rule!.Apply(null);
            Assert.That(result, Is.Not.Null);
            JsonAssert.AreEquivalent(JsonNode.Parse(@"[""b"", ""c""]"), result);
        }

        [Test]
        public void SetSymmetricDifference_CanBeDeserialized()
        {
            var jsonRule = @"{""symdiff"": [[""a"", ""b"", ""c""], [""b"", ""c"", ""d""]]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<SetSymmetricDifferenceRule>());

            var result = rule!.Apply(null);
            Assert.That(result, Is.Not.Null);
            JsonAssert.AreEquivalent(JsonNode.Parse(@"[""a"", ""d""]"), result);
        }

        [Test]
        public void SetUnion_CanBeDeserialized()
        {
            var jsonRule = @"{""union"": [[""a"", ""b""], [""c"", ""d""]]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<SetUnionRule>());

            var result = rule!.Apply(null);
            Assert.That(result, Is.Not.Null);
            JsonAssert.AreEquivalent(JsonNode.Parse(@"[""a"", ""b"", ""c"", ""d""]"), result);
        }

        [Test]
        public void StringContains_CanBeDeserialized()
        {
            var jsonRule = @"{""strcontains"": [""Hello world"", ""world""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<StringContains>());

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<int>(), Is.GreaterThan(0));
        }

        [Test]
        public void ToRecord_CanBeDeserialized()
        {
            var jsonRule = @"{""torecord"": [[""key1"", ""key2""], [""value1"", ""value2""]]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<ToRecordRule>());

            var result = rule!.Apply(null);
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.InstanceOf<JsonObject>());
        }

        [Test]
        public void ToString_CanBeDeserialized()
        {
            var jsonRule = @"{""tostring"": [""value""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<ToString>());

            //var result = rule!.Apply(null);
            //Assert.That(result, Is.Not.Null);
            //Assert.That(result.ToString(), Does.Contain("test"));
        }

        [Test]
        public void FromYamlFile_CanBeDeserialized()
        {
            var jsonRule = @"{""fromyamlfile"": [""test.yaml""]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            
            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<FromYamlFileRule>());
        }

        [Test]
        public void Let_CanBeDeserialized()
        {
            var jsonRule = @"{""let"": [{""x"": 42}, {""var"": ""x""}]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            Assert.That(rule, Is.Not.Null);
            Assert.That(rule, Is.InstanceOf<LetRule>());
        }

        [Test]
        public void Let_SingleBinding_ResolvesInBody()
        {
            var jsonRule = @"{""let"": [{""greeting"": ""hello""}, {""var"": ""greeting""}]}";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<string>(), Is.EqualTo("hello"));
        }

        [Test]
        public void Let_MultipleBindings_AllResolveInBody()
        {
            var jsonRule = @"{
                ""let"": [
                    { ""a"": 10, ""b"": 20 },
                    { ""+"": [{ ""var"": ""a"" }, { ""var"": ""b"" }] }
                ]
            }";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<decimal>(), Is.EqualTo(30));
        }

        [Test]
        public void Let_BindingFromData_WorksWithVar()
        {
            // The binding expression uses {var} to pull from original data,
            // then the body uses the bound name
            var jsonRule = @"{
                ""let"": [
                    { ""items"": [""x"", ""y"", ""z""] },
                    { ""count"": [{ ""var"": ""items"" }] }
                ]
            }";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<int>(), Is.EqualTo(3));
        }

        [Test]
        public void Let_BindingUsedMultipleTimes_EvaluatedOnce()
        {
            // Verifies the bound value is reused without re-evaluating the expression.
            // We can't observe evaluation count directly, but we verify correctness
            // when the same binding is referenced in two places in the body.
            var jsonRule = @"{
                ""let"": [
                    { ""arr"": [""a"", ""b"", ""c""] },
                    {
                        ""and"": [
                            { "">="": [{ ""count"": [{ ""var"": ""arr"" }] }, 1] },
                            { ""<="": [{ ""count"": [{ ""var"": ""arr"" }] }, 10] }
                        ]
                    }
                ]
            }";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<bool>(), Is.True);
        }

        [Test]
        public void Let_DataPropertiesVisibleInBody()
        {
            // Properties from the original data are available in the body alongside bindings
            var jsonRule = @"{
                ""let"": [
                    { ""doubled"": { "">="": [{ ""var"": ""score"" }, 80] } },
                    { ""var"": ""doubled"" }
                ]
            }";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            var data = JsonNode.Parse(@"{""score"": 90}");
            var result = rule!.Apply(data);
            Assert.That(result?.GetValue<bool>(), Is.True);
        }

        [Test]
        public void Let_BindingsShadowDataProperties()
        {
            // A binding with the same name as a data property shadows the data property
            var jsonRule = @"{
                ""let"": [
                    { ""name"": ""overridden"" },
                    { ""var"": ""name"" }
                ]
            }";
            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);

            var data = JsonNode.Parse(@"{""name"": ""original""}");
            var result = rule!.Apply(data);
            Assert.That(result?.GetValue<string>(), Is.EqualTo("overridden"));
        }

        #endregion

        #region Complex Operator Tests

        [Test]
        public void ComplexRule_WithMultipleOperators_CanBeDeserialized()
        {
            var jsonRule = @"{
                ""and"": [
                    {""equalsets"": [[""a"", ""b""], [""b"", ""a""]]},
                    {"">"": [{""count"": [[1, 2, 3]]}, 2]}
                ]
            }";

            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            Assert.That(rule, Is.Not.Null);

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<bool>(), Is.True);
        }

        [Test]
        public void NestedOperators_CanBeDeserialized()
        {
            var jsonRule = @"{
                ""count"": [
                    {""union"": [[""a"", ""b""], [""c"", ""d""]]}
                ]
            }";

            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            Assert.That(rule, Is.Not.Null);

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<int>(), Is.EqualTo(4));
        }

        [Test]
        public void SetOperations_ChainedTogether_CanBeDeserialized()
        {
            var jsonRule = @"{
                ""count"": [
                    {""intersection"": [
                        {""union"": [[""a"", ""b""], [""b"", ""c""]]},
                        [""a"", ""b"", ""c"", ""d""]
                    ]}
                ]
            }";

            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            Assert.That(rule, Is.Not.Null);

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<int>(), Is.EqualTo(3));
        }

        [Test]
        public void ConditionalWithCustomOperators_CanBeDeserialized()
        {
            var jsonRule = @"{
                ""if"": [
                    {""isnullorempty"": """"},
                    ""empty"",
                    ""not empty""
                ]
            }";

            var rule = JsonSerializer.Deserialize<Rule>(jsonRule, _serializerOptions);
            Assert.That(rule, Is.Not.Null);

            var result = rule!.Apply(null);
            Assert.That(result?.GetValue<string>(), Is.EqualTo("empty"));
        }

        #endregion

        private sealed class SqlScopeSentinelCredential : TokenCredential
        {
            public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
            {
                if (requestContext.Scopes.Contains("https://database.windows.net/.default"))
                    throw new InvalidOperationException("SQL audience requested");
                return new AccessToken("test-token", DateTimeOffset.UtcNow.AddHours(1));
            }

            public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken)
                => ValueTask.FromResult(GetToken(requestContext, cancellationToken));
        }

        private sealed class SqlMetadataHandler(string dataSource) : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var json = JsonSerializer.Serialize(new
                {
                    properties = new { sqlEndpointProperties = new { connectionString = dataSource } }
                });
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json) });
            }
        }

        private sealed class DfsRecordingHandler : HttpMessageHandler
        {
            public Uri? RequestUri { get; private set; }
            public string? Authorization { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                RequestUri = request.RequestUri;
                Authorization = request.Headers.Authorization?.ToString();
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"ok\":true}")
                });
            }
        }

        private sealed class DfsTokenCredential : TokenCredential
        {
            public int RequestCount { get; private set; }
            public string[]? RequestedScopes { get; private set; }

            public override AccessToken GetToken(TokenRequestContext requestContext, CancellationToken cancellationToken)
            {
                RequestCount++;
                RequestedScopes = requestContext.Scopes;
                return new AccessToken("test-token", DateTimeOffset.UtcNow.AddHours(1));
            }

            public override ValueTask<AccessToken> GetTokenAsync(TokenRequestContext requestContext, CancellationToken cancellationToken)
                => ValueTask.FromResult(GetToken(requestContext, cancellationToken));
        }
    }
}
