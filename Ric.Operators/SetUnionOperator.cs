using System.Text.Json.Serialization;
using Ric.Core;

namespace Ric.Operators;

public class SetUnionOperator : BaseJsonLogicOperator
{
    public override string OperatorName => "union";
    public override Type RuleType => typeof(SetUnionRule);
}