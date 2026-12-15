using System.Text.Json.Serialization;
using Ric.Core;

namespace Ric.Operators;

public class IsNullOrEmptyOperator : BaseJsonLogicOperator
{
    public override string OperatorName => "isnullorempty";
    public override Type RuleType => typeof(IsNullOrEmptyRule);
}
