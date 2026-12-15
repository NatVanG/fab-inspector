using System.Text.Json.Nodes;

namespace Ric.Core.Part
{
    public interface IPartMetadataProvider
    {
        void AddAnnotations(Part part, JsonArray annotations);
        (string? Name, string DisplayName) GetParentMetadata(Part part, IPartQuery query);
    }
}
