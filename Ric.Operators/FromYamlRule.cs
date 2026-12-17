using Json.Logic;
using Json.More;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace Ric.Operators;

/// <summary>
/// Handles the `fromyaml` operation. Converts YAML text from an expression to JSON.
/// </summary>
[Operator("fromyaml")]
[JsonConverter(typeof(FromYamlRuleJsonConverter))]
public class FromYamlRule : Json.Logic.Rule
{
    internal Json.Logic.Rule InputString { get; }

    public FromYamlRule(Json.Logic.Rule inputString)
    {
        InputString = inputString;
    }

    public override JsonNode? Apply(JsonNode? data, JsonNode? contextData = null)
    {
        var node = InputString.Apply(data, contextData);

        if (node is not JsonValue value || !value.TryGetValue(out string? yamlContent))
            throw new JsonLogicException("The fromyaml rule requires a string parameter.");

        try
        {
            return YamlUtils.ParseYaml(yamlContent);
        }
        catch (YamlDotNet.Core.YamlException ex)
        {
            throw new JsonLogicException($"FromYamlRule - error loading YAML text: {ex.Message}");
        }
    }

}

internal class FromYamlRuleJsonConverter : WeaklyTypedJsonConverter<FromYamlRule>
{
    public override FromYamlRule? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var parameters = reader.TokenType == JsonTokenType.StartArray
            ? options.ReadArray(ref reader, RicSerializerContext.Default.Rule)
            : new[] { options.Read(ref reader, RicSerializerContext.Default.Rule)! };

        if (parameters is not { Length: 1 })
            throw new JsonException("The fromyaml rule needs exactly 1 parameter.");

        return new FromYamlRule(parameters[0]);
    }

    public override void Write(Utf8JsonWriter writer, FromYamlRule value, JsonSerializerOptions options)
    {
        throw new NotImplementedException();
    }
}
