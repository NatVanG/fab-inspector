using Json.Logic;
using Json.More;
using Json.Pointer;
using Ric.Core.Exceptions;
using Ric.Core.Inspection;
using Ric.Core.Output;
using Ric.Core.Part;
using System.Data;
using System.Text.Json.Nodes;
using Rule = Ric.Core.Rule;

namespace FabInspector.Fabric
{
    /// <summary>
    /// Iterates through input rules and runs them against input PBI files
    /// </summary>
    public sealed class Inspector
    {
        private readonly IEnumerable<Rule> _rules;
        private readonly IEnumerable<JsonLogicOperatorRegistry> _registries;
        private readonly IFabricFileSystem _fileSystem;

        public event EventHandler<MessageIssuedEventArgs>? MessageIssued;

        /// <summary>
        /// 
        /// </summary>
        /// <param name="inspectionRules"></param>
        /// <param name="registries"></param>
        /// <param name="fileSystem"></param>
        public Inspector(IEnumerable<Rule> rules, IEnumerable<JsonLogicOperatorRegistry> registries, IFabricFileSystem fileSystem)
        {
            if (fileSystem == null) throw new ArgumentNullException(nameof(fileSystem));
            _fileSystem = fileSystem;
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _registries = registries;
            UseRegistries();
        }

        private void UseRegistries()
        {
            foreach (var registry in _registries)
            {
                registry.RegisterAll();
            }
        }

        public List<TestResult> Inspect()
        {
            var fileSystemPath = _fileSystem.RootPath;
            var rules = RuleApplicabilityService.FilterDisabledRules(_rules);
            var testResults = new List<TestResult>();

            if (rules != null && rules.Any())
            {
                if (!string.IsNullOrEmpty(fileSystemPath))
                {
                    if (_fileSystem.DirectoryExists(fileSystemPath))
                    {
                        //Run rules that apply across types ie. with attribute "itemtype" set to "*"
                        RunRulesByItemType(testResults, rules, "*", fileSystemPath);

                        //Run rules that apply to specific itemtypes
                        var fabricItems = _fileSystem.GetFabricItems(fileSystemPath);

                        if (fabricItems != null && fabricItems.Any())
                        {
                            foreach (var fabricItem in fabricItems)
                            {
                                // Mutates the ambient run-scoped context's FabricItem so operators
                                // (e.g. apiget, daxquery) resolve placeholders against the currently
                                // iterated item. Falls back to a no-op when no scope is pushed
                                // (some tests construct Inspector directly without a holder scope).
                                var ctx = InspectionContextHolder.Current;
                                if (ctx is FabricInspectionContext fabricContext)
                                {
                                    fabricContext.FabricItem = string.IsNullOrEmpty(fabricItem.FilePath) ? fabricItem.Id : fabricItem.FilePath;
                                }
                                RunRulesByItemType(testResults, rules, fabricItem.Type, fabricItem.DirectoryPath);
                                RunDeprecatedRulesByItemType(testResults, rules, fabricItem.Type, fabricItem.DirectoryPath);
                            }
                        }
                        else
                        {
                            //LEGACY: support for report definition folder paths.
                            if (fileSystemPath.ToLowerInvariant().EndsWith("definition") || fileSystemPath.ToLowerInvariant().EndsWith(".report"))
                            {
                                OnMessageIssued(MessageTypeEnum.Information, string.Format("No platform files found in directory \"{0}\". Running legacy behaviour to support file system path ending in '\\definition' or '.report' and assuming fabric item type is report.", fileSystemPath));
                                RunRulesByItemType(testResults, rules, "report_deprecated", fileSystemPath);
                            }
                            else
                            {
                                OnMessageIssued(MessageTypeEnum.Information, string.Format("No legacy PBIP report definition folder nor Fabric .platform files found in directory \"{0}\".", fileSystemPath));
                            }
                        }
                    }
                    else if (_fileSystem.FileExists(fileSystemPath))
                    {
                        var fileExtension = _fileSystem.GetExtension(fileSystemPath).ToLowerInvariant();
                        switch (fileExtension)
                        {
                            case ".pbip":
                                RunRulesByItemType(testResults, rules, "report", fileSystemPath);
                                RunRulesByItemType(testResults, rules, "report_deprecated", fileSystemPath);
                                break;
                            case ".json":
                                RunRulesByItemType(testResults, rules, "json", fileSystemPath);
                                break;
                            default:
                                throw new InspectionException(string.Format("Unsupported file itemType \"{0}\" for path \"{1}\".", fileExtension, fileSystemPath));
                        }

                    }
                    else
                    {
                        throw new InspectionException(string.Format("File or folder with path \"{0}\" not found. Running rules that don't pertain to any item type i.e. rules with itemType property set to \"{1}\".", fileSystemPath, "none"));
                    }
                }
                RunRulesByItemType(testResults, rules, "none", fileSystemPath);
            }
            else
            {
                OnMessageIssued(MessageTypeEnum.Information, "No rules found to run.");
            }

            return testResults;
        }

        private void OnMessageIssued(MessageTypeEnum messageType, string message)
        {
            var args = new MessageIssuedEventArgs(message, messageType);
            OnMessageIssued(args);
        }

        private void OnMessageIssued(MessageIssuedEventArgs e)
        {
            EventHandler<MessageIssuedEventArgs>? handler = MessageIssued;
            if (handler != null)
            {
                handler(this, e);
            }
        }

        #region private methods

        private void RunRulesByItemType(List<TestResult> testResults, IEnumerable<Rule> rules, string type, string fileSystemPath)
        {
            IEnumerable<Rule> rulesFilteredByItemType;

            if (type.Equals("*"))
            {
                rulesFilteredByItemType = rules.Where(rule => RuleApplicabilityService
                    .SplitItemTypes(rule.ItemType)
                    .Any(itemType => itemType.Equals("*", StringComparison.OrdinalIgnoreCase)));
            }
            else
            {
                rulesFilteredByItemType = rules.Where(rule => RuleApplicabilityService
                    .SplitItemTypes(rule.ItemType)
                    .Any(itemType => itemType.Equals(type, StringComparison.OrdinalIgnoreCase)));
            }

            if (rulesFilteredByItemType == null || !rulesFilteredByItemType.Any())
            {
                OnMessageIssued(MessageTypeEnum.Information, string.Format("No rules found for item type \"{0}\".", type));
                return;
            }

            IPartQuery partQuery = PartQueryFactory.CreatePartQuery(type, fileSystemPath, _fileSystem);

            RunRules(testResults, rulesFilteredByItemType, partQuery);
        }

        private void RunDeprecatedRulesByItemType(List<TestResult> testResults, IEnumerable<Rule> rules, string type, string fileSystemPath)
        {
            const string DeprecatedSuffix = "_deprecated";
            var targetTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { type };
            var rulesFilteredByItemType = rules.Where(rule =>
                RuleApplicabilityService.SplitItemTypes(rule.ItemType)
                    .Any(itemType => itemType.EndsWith(DeprecatedSuffix, StringComparison.OrdinalIgnoreCase))
                && RuleApplicabilityService.IsApplicableToTargetItemTypes(rule, targetTypes));

            if (!rulesFilteredByItemType.Any())
            {
                return;
            }

            IPartQuery partQuery = PartQueryFactory.CreatePartQuery(string.Concat(type, DeprecatedSuffix), fileSystemPath, _fileSystem);

            RunRules(testResults, rulesFilteredByItemType, partQuery);
        }

        private void RunRules(List<TestResult> testResults, IEnumerable<Rule> rules, IPartQuery partQuery)
        {
            var evaluator = new RuleEvaluator(_fileSystem);
            evaluator.MessageIssued += (_, message) => OnMessageIssued(message);
            testResults.AddRange(evaluator.Evaluate(rules, partQuery));
        }

        #endregion
    }
}
