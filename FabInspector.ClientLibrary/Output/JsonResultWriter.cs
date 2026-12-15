using FabInspector.ClientLibrary.Utils;
using Ric.Core;
using Ric.Core.Output;
using System.Text.Json;

namespace FabInspector.ClientLibrary.Output
{
    internal class JsonResultWriter : IResultOutputWriter
    {
        public Task WriteAsync(OutputContext context)
        {
            var jsonFileName = string.Concat("TestRun_", context.TestRunId.ToString("N"), "_", context.Timestamp, ".json");

            if (string.IsNullOrEmpty(context.LocalOutputDirPath))
            {
                throw new ArgumentException("Directory with path \"{0}\" does not exist", context.LocalOutputDirPath);
            }

            var outputFilePath = Path.Combine(context.LocalOutputDirPath, jsonFileName);

            var testRun = new TestRun()
            {
                Id = context.TestRunId,
                CompletionTime = DateTime.Now,
                TestedFilePath = context.TestedFilePath,
                RulesFilePath = context.RulesFilePath,
                RulesCatalogPath = context.RulesCatalogPath,
                TagsFilter = context.TagsFilter,
                Verbose = context.Verbose,
                Results = context.TestResults.Select(result =>
                    result as RuleSetTestResult ?? new RuleSetTestResult(result, null, null))
            };

            context.JsonTestRun = JsonSerializer.Serialize(testRun);

            context.OnMessage(MessageTypeEnum.Information, string.Format("Writing JSON output to file at \"{0}\".", outputFilePath));
            File.WriteAllText(outputFilePath, context.JsonTestRun, System.Text.Encoding.UTF8);

            if (context.IsOneLakeOutput)
            {
                var dateFolder = DateTime.UtcNow.ToString("yyyy-MM-dd");
                var relativeJsonPath = Path.Combine(dateFolder, jsonFileName);
                context.OutputArtifacts.Add((outputFilePath, relativeJsonPath));
            }

            return Task.CompletedTask;
        }
    }
}
