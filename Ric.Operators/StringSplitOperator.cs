using System.Text.Json.Serialization;
using Ric.Core;

namespace Ric.Operators;

public class StringSplitOperator : BaseJsonLogicOperator
{
    public override string OperatorName => "strsplit";
    public override Type RuleType => typeof(StringSplitRule);
}
