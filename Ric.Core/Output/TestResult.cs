using System.Text.Json.Nodes;
using System.Diagnostics.CodeAnalysis;

namespace Ric.Core.Output
{
    public class TestResult
    {
        public Guid Id { get; private set; }

        public string? RuleId { get; set; }

        public required string RuleName { get; set; }

        public string? RuleDescription { get; set; }

        public MessageTypeEnum LogType { get; set; }

        public string? RuleItemType { get; set; }

        public List<string>? Tags { get; set; }

        public string? ItemPath { get; set; }

        public string? ParentName { get; set; }

        public string? ParentDisplayName { get; set; }

        public bool Pass { get; set; }

        public JsonNode? Expected { get; set; }

        public JsonNode? Actual { get; set; }

        public required string Message { get; set; }

        public TestResult()
        {
            Id = System.Guid.NewGuid();
        }

        [SetsRequiredMembers]
        protected TestResult(TestResult source)
        {
            ArgumentNullException.ThrowIfNull(source);
            Id = source.Id;
            RuleId = source.RuleId;
            RuleName = source.RuleName;
            RuleDescription = source.RuleDescription;
            LogType = source.LogType;
            RuleItemType = source.RuleItemType;
            Tags = source.Tags;
            ItemPath = source.ItemPath;
            ParentName = source.ParentName;
            ParentDisplayName = source.ParentDisplayName;
            Pass = source.Pass;
            Expected = source.Expected;
            Actual = source.Actual;
            Message = source.Message;
        }
    }
}