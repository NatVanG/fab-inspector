namespace FabInspector.ClientLibrary.Output
{
    public sealed class TestRun
    {
        public Guid Id { get; set; }
            public string? TestedFilePath { get; set; }
            public string? RulesFilePath { get; set; }
            public string? RulesCatalogPath { get; set; }
            public string? TagsFilter { get; set; }
        public DateTime CompletionTime { get; set; }
        public bool Verbose { get; set; }
            public IEnumerable<RuleSetTestResult> Results { get; set; } = [];

        public TestRun()
        {
            Id = System.Guid.NewGuid();
        }

    }
}