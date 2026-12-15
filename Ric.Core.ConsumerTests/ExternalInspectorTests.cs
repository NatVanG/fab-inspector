using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Json.Logic;
using Json.More;
using NUnit.Framework;
using Ric.Core;
using Ric.Core.Inspection;
using Ric.Core.Part;
using Rule = Ric.Core.Rule;
using ItemPart = Ric.Core.Part.Part;

namespace Ric.Core.ConsumerTests;

[TestFixture]
public class ExternalInspectorTests
{
    [Test]
    public void CoreAssembly_DoesNotReferenceFabricOrAzure()
    {
        var references = typeof(IInspector).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name!);
        Assert.That(references.Any(name => name.StartsWith("FabInspector", StringComparison.Ordinal)
            || name.StartsWith("Azure", StringComparison.Ordinal)), Is.False);
    }

    [Test]
    public async Task ExternalPlatform_UsesTypedSelectorsCustomAuthenticationAndIsolatedRuns()
    {
        new JsonLogicOperatorRegistry(ExternalSerializerContext.Default, [new CredentialOperator()]).RegisterAll();

        static Task<bool> EvaluateAsync(string credential) => Task.Run(() =>
        {
            var storage = new MemoryStorage();
            var query = new ExternalQuery(storage);
            using var scope = InspectionContextHolder.PushScope(new ExternalContext { Credential = credential });
            IInspector inspector = new RuleEvaluator(storage);
            var result = inspector.Evaluate(
            [
                new Rule
                {
                    Name = "external credential",
                    ItemType = "other-platform",
                    Part = "one",
                    Test = new Ric.Core.Test
                    {
                        Logic = """{"external_credential":[]}""",
                        Data = new JsonObject(),
                        Expected = JsonValue.Create(credential)
                    }
                }
            ], query);
            return result.Single().Pass;
        });

        var results = await Task.WhenAll(EvaluateAsync("identity-A"), EvaluateAsync("identity-B"));
        Assert.That(results, Is.All.True);
    }

    [Test]
    public void ExternalPlatform_PatchesItsInjectedStorage()
    {
        var storage = new MemoryStorage();
        var query = new ExternalQuery(storage);
        Assert.That(query.Invoke("one", query.RootPart).Kind, Is.EqualTo(PartQueryResultKind.Part));
        Assert.That(query.Invoke("many", query.RootPart).Parts, Has.Count.EqualTo(1));
        Assert.That(query.Invoke("count", query.RootPart).Value, Is.EqualTo(1));
        Assert.That(query.Invoke("missing", query.RootPart).Kind, Is.EqualTo(PartQueryResultKind.Missing));

        var rule = new Rule
        {
            Name = "fix external document",
            ItemType = "other-platform",
            Part = "one",
            Test = new Ric.Core.Test { Logic = "false", Data = new JsonObject(), Expected = JsonValue.Create(true) },
            ApplyPatch = true,
            Patch = JsonSerializer.Deserialize<Patch>("""["one",[{"op":"replace","path":"/value","value":2}]]""")
        };
        var result = new RuleEvaluator(storage).Evaluate([rule], query);

        Assert.That(result.Single().Pass, Is.False);
        Assert.That(JsonNode.Parse(storage.ReadAllText("/doc.json"))!["value"]!.GetValue<int>(), Is.EqualTo(2));
    }
}

public sealed record ExternalContext : InspectionContext
{
    public required string Credential { get; init; }
}

[Operator("external_credential")]
[JsonConverter(typeof(CredentialRuleConverter))]
public sealed class CredentialRule : Json.Logic.Rule
{
    public override JsonNode? Apply(JsonNode? data, JsonNode? contextData = null) =>
        ((ExternalContext)InspectionContextHolder.Require("external_credential")).Credential;
}

public sealed class CredentialRuleConverter : WeaklyTypedJsonConverter<CredentialRule>
{
    public override CredentialRule Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        reader.Skip();
        return new CredentialRule();
    }

    public override void Write(Utf8JsonWriter writer, CredentialRule value, JsonSerializerOptions options) =>
        throw new NotSupportedException();
}

[JsonSerializable(typeof(CredentialRule))]
public partial class ExternalSerializerContext : JsonSerializerContext;

public sealed class CredentialOperator : BaseJsonLogicOperator
{
    public override string OperatorName => "external_credential";
    public override Type RuleType => typeof(CredentialRule);
}

internal sealed class ExternalQuery : BasePartQuery
{
    private readonly ItemPart _document;

    public ExternalQuery(IFileSystem storage) : base(storage.RootPath, storage)
    {
        RootPart = new ItemPart("root", "/", null, PartFileSystemTypeEnum.Folder, storage);
        _document = new ItemPart("doc.json", "/doc.json", RootPart, PartFileSystemTypeEnum.File);
        RootPart.Parts = [_document];
    }

    public override PartQueryResult Invoke(string query, ItemPart context) => query switch
    {
        "one" => PartQueryResult.FromPart(_document),
        "many" => PartQueryResult.FromParts([_document]),
        "count" => PartQueryResult.FromValue(1),
        _ => PartQueryResult.Missing()
    };
}

internal sealed class MemoryStorage : IFileSystem
{
    private string _content = """{"value":1}""";
    public string RootPath => "/";
    public string GetRelativePath(string path) => path;
    public bool FileExists(string path) => path == "/doc.json";
    public bool DirectoryExists(string path) => path == "/";
    public byte[] ReadAllBytes(string path) => Encoding.UTF8.GetBytes(ReadAllText(path));
    public string ReadAllText(string path) => FileExists(path) ? _content : throw new FileNotFoundException(path);
    public void WriteAllText(string path, string contents)
    {
        if (!FileExists(path)) throw new FileNotFoundException(path);
        _content = contents;
    }
    public IEnumerable<string> GetFiles(string path, string searchPattern, SearchOption searchOption) => GetFiles(path);
    public IEnumerable<string> GetFiles(string path) => DirectoryExists(path) ? ["/doc.json"] : [];
    public IEnumerable<string> GetDirectories(string path) => [];
    public string GetFileName(string path) => path.Split('/').Last();
    public string GetDirectoryName(string path) => "/";
    public string GetExtension(string path) => Path.GetExtension(path);
    public string PathCombine(params string[] paths) => string.Join("/", paths);
    public long GetFileSize(string path) => ReadAllBytes(path).Length;
    public string GetFileNameWithoutExtension(string path) => Path.GetFileNameWithoutExtension(path);
}
