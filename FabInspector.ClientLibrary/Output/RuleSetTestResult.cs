using System.Diagnostics.CodeAnalysis;
using Ric.Core.Output;

namespace FabInspector.ClientLibrary.Output
{
    public sealed class RuleSetTestResult : TestResult
    {
        public string? RuleSetName { get; set; }
        public string? RuleSetPath { get; set; }

        public RuleSetTestResult() { }

        [SetsRequiredMembers]
        public RuleSetTestResult(TestResult result, string? ruleSetName, string? ruleSetPath) : base(result)
        {
            RuleSetName = ruleSetName;
            RuleSetPath = ruleSetPath;
        }
    }
}
