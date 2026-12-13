using System.Text.Json.Serialization;
using Ric.Core;

namespace Ric.Operators;

public class SetSymmetricDifferenceOperator : BaseJsonLogicOperator
{
    public override string OperatorName => "symdiff";
    public override Type RuleType => typeof(SetSymmetricDifferenceRule);
}