using System.Text.Json.Nodes;

namespace FabInspector.Fabric
{
    internal sealed class FabricPartMetadataProvider : IPartMetadataProvider
    {
        internal static FabricPartMetadataProvider Instance { get; } = new();

        public void AddAnnotations(Part part, JsonArray annotations)
        {
            annotations.Add(new JsonObject { ["name"] = "pbiri_filesystempath", ["value"] = part.FileSystemPath });
            annotations.Add(new JsonObject { ["name"] = "pbiri_filesystemname", ["value"] = part.FileSystemName });
        }

        public (string? Name, string DisplayName) GetParentMetadata(Part part, IPartQuery query)
        {
            return part.FileSystemName.ToLowerInvariant().EndsWith("page.json")
                ? (query.PartName(part), query.PartDisplayName(part) ?? query.PartName(part))
                : (null, "N/A");
        }
    }
}
