using Ric.Core;

namespace Ric.Operators;

public class FromYamlOperator : BaseJsonLogicOperator
{
    public override string OperatorName => "fromyaml";
    public override Type RuleType => typeof(FromYamlRule);
}
