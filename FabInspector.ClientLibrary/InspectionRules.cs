using System.Text.Json;
using System.Text.Json.Serialization;
using Ric.Core;

namespace FabInspector.ClientLibrary
{
    /// <summary>Rule-file JSON envelope.</summary>
    public sealed class InspectionRules
    {
        [JsonConverter(typeof(FabricRuleListConverter))]
        public List<Rule> Rules { get; set; } = [];
    }

    internal sealed class FabricRuleListConverter : JsonConverter<List<Rule>>
    {
        public override List<Rule>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            using var document = JsonDocument.ParseValue(ref reader);
            var rules = document.RootElement.Deserialize<List<Rule>>(options);
            if (rules == null)
                return null;

            var comparison = options.PropertyNameCaseInsensitive
                ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
            var index = 0;
            foreach (var element in document.RootElement.EnumerateArray())
            {
                if (element.ValueKind == JsonValueKind.Object
                    && !element.EnumerateObject().Any(property =>
                        property.Name.Equals(options.PropertyNamingPolicy?.ConvertName(nameof(Rule.ItemType))
                            ?? nameof(Rule.ItemType), comparison)))
                {
                    rules[index].ItemType = "report_deprecated";
                }
                index++;
            }
            return rules;
        }

        public override void Write(Utf8JsonWriter writer, List<Rule> value, JsonSerializerOptions options)
        {
            JsonSerializer.Serialize(writer, value, options);
        }
    }
}
