using System.Text.Json.Serialization;

namespace Ric.Core
{
    public interface IJsonLogicOperator
    {
        string OperatorName { get; }
        Type RuleType { get; }
        void Register(JsonSerializerContext context);
    }
}