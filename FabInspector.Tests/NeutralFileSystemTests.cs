using System.Text;
using System.Text.Json.Nodes;
using Ric.Core;
using Ric.Core.Part;

namespace FabInspector.Tests;

[TestFixture]
public class NeutralFileSystemTests
{
    [Test]
    public void PartAndPartInfo_UseSuppliedNonFabricFileSystem()
    {
        var fileSystem = new MemoryFileSystem();
        var root = new Part("root", "/", null, PartFileSystemTypeEnum.Folder, fileSystem);
        var file = new Part("item.json", "/item.json", root, PartFileSystemTypeEnum.File);

        Assert.That(file.GetFileSystem(), Is.SameAs(fileSystem));
        Assert.That(PartUtils.ToJsonNode(file)?["value"]?.GetValue<int>(), Is.EqualTo(1));

        file.JsonContent = new JsonObject { ["value"] = 2 };
        file.Save();

        var info = new PartInfo("/item.json", true, fileSystem);
        Assert.That(info.FileSystem, Is.SameAs(fileSystem));
        Assert.That(info.Exists, Is.True);
        Assert.That(info.FileSize, Is.EqualTo(Encoding.UTF8.GetByteCount(fileSystem.ReadAllText("/item.json"))));
        Assert.That(JsonNode.Parse(fileSystem.ReadAllText("/item.json"))?["value"]?.GetValue<int>(), Is.EqualTo(2));
        Assert.That(PartUtils.TryGetPartInfo(JsonValue.Create("/item.json"), fileSystem)?.FileSystem,
            Is.SameAs(fileSystem));
    }

    [Test]
    public void ExternalQuery_CanTraverseSuppliedNonFabricFileSystem()
    {
        var fileSystem = new MemoryFileSystem();
        var query = new ExamplePartQuery(fileSystem);

        var files = query.Files(query.RootPart);

        Assert.That(files.Select(part => part.FileSystemPath), Is.EqualTo(new[] { "/item.json" }));
        Assert.That(files[0].GetFileSystem(), Is.SameAs(fileSystem));
    }

    [Test]
    public void RuleEvaluator_EvaluatesSuppliedQueryOnNonFabricStorage()
    {
        var fileSystem = new MemoryFileSystem();
        var query = new ExamplePartQuery(fileSystem);
        var rule = new Rule
        {
            Name = "check value",
            ItemType = "unrelated-platform",
            Part = "Files",
            Test = new Ric.Core.Test
            {
                Logic = "{\"==\":[{\"var\":\"value\"},1]}",
                Data = new JsonObject(),
                Expected = JsonValue.Create(true)
            }
        };

        var results = new RuleEvaluator(fileSystem).Evaluate([rule], query);

        Assert.That(results, Has.Count.EqualTo(1));
        Assert.That(results[0].Pass, Is.True);
        Assert.That(results[0].ItemPath, Is.EqualTo("/item.json"));
        Assert.That(results[0].ParentDisplayName, Is.EqualTo("N/A"));
    }

    [Test]
    public void MetadataPolicy_IsInheritedAndControlsLegacyAnnotations()
    {
        var fileSystem = new MemoryFileSystem();
        var generic = new Part("root", "/", null, PartFileSystemTypeEnum.Folder, fileSystem);
        var fabric = new Part("root", "/", null, PartFileSystemTypeEnum.Folder, fileSystem,
            FabricPartMetadataProvider.Instance);
        var child = new Part("child", "/child", fabric, PartFileSystemTypeEnum.Folder);

        var genericNames = PartUtils.ToJsonNode(generic)!["annotations"]!.AsArray()
            .Select(annotation => annotation!["name"]!.GetValue<string>()).ToArray();
        var fabricNames = PartUtils.ToJsonNode(fabric)!["annotations"]!.AsArray()
            .Select(annotation => annotation!["name"]!.GetValue<string>()).ToArray();

        Assert.That(genericNames, Does.Not.Contain("pbiri_filesystempath"));
        Assert.That(fabricNames.Take(2), Is.EqualTo(new[] { "pbiri_filesystempath", "pbiri_filesystemname" }));
        Assert.That(child.MetadataProvider, Is.SameAs(fabric.MetadataProvider));
    }

    [Test]
    public void MissingFileSystem_IsReportedInsteadOfFallingBackToDisk()
    {
        Assert.Throws<ArgumentNullException>(() => new Part("root", "/"));
        Assert.Throws<InvalidOperationException>(() => PartUtils.TryGetPartInfo(JsonValue.Create("/item.json")));
    }

    private sealed class ExamplePartQuery : BasePartQuery
    {
        public ExamplePartQuery(IFileSystem fileSystem) : base(fileSystem.RootPath, fileSystem)
        {
            SetParts(new Part("root", fileSystem.RootPath, null, PartFileSystemTypeEnum.Folder, fileSystem));
        }
    }

    private sealed class MemoryFileSystem : IFileSystem
    {
        private string _content = "{\"value\":1}";

        public string RootPath => "/";
        public string GetRelativePath(string fullPath) => fullPath;
        public bool FileExists(string path) => path == "/item.json";
        public bool DirectoryExists(string path) => path == "/";
        public byte[] ReadAllBytes(string path) => Encoding.UTF8.GetBytes(ReadAllText(path));
        public string ReadAllText(string path) => FileExists(path) ? _content : throw new FileNotFoundException(path);
        public void WriteAllText(string path, string contents)
        {
            if (!FileExists(path)) throw new FileNotFoundException(path);
            _content = contents;
        }
        public IEnumerable<string> GetFiles(string path, string searchPattern, SearchOption searchOption) => GetFiles(path);
        public IEnumerable<string> GetFiles(string path) => DirectoryExists(path) ? ["/item.json"] : [];
        public IEnumerable<string> GetDirectories(string path) => [];
        public string GetFileName(string path) => path.Split('/').Last();
        public string GetDirectoryName(string path) => "/";
        public string GetExtension(string path) => Path.GetExtension(path);
        public string PathCombine(params string[] paths) => string.Join("/", paths);
        public long GetFileSize(string path) => ReadAllBytes(path).Length;
        public string GetFileNameWithoutExtension(string path) => Path.GetFileNameWithoutExtension(path);
    }
}
