using System.Text.Json.Nodes;
using Yaml2JsonNode;
using YamlDotNet.RepresentationModel;

namespace Ric.Operators;

internal static class YamlUtils
{
    internal static JsonNode? ParseYaml(string yamlContent)
    {
        var stream = new YamlStream();
        using var yamlReader = new StringReader(yamlContent);
        stream.Load(yamlReader);

        if (stream.Documents.Count == 0)
            return null;

        if (stream.Documents.Count == 1)
            return stream.Documents[0].ToJsonNode();

        var jsonArray = new JsonArray();
        foreach (var document in stream.Documents)
        {
            jsonArray.Add(document.ToJsonNode());
        }
        return jsonArray;
    }
}
