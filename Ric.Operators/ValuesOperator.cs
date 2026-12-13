using System.Text.Json.Serialization;
using Ric.Core;

namespace Ric.Operators;

public class ValuesOperator : BaseJsonLogicOperator
{
    public override string OperatorName => "values";
    public override Type RuleType => typeof(ValuesRule);
}
