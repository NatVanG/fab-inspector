using Azure.Core;
using FabInspector.ClientLibrary.Output;
using FabInspector.ClientLibrary.Utils;
using FabInspector.Core;
using FabInspector.Core.Inspection;
using FabInspector.Core.Output;
using System.Net.Http;
using System.Text.Json.Nodes;

namespace FabInspector.ClientLibrary
{
    /// <summary>
    /// Per-run inspection engine. Owns all state that must not bleed across
    /// concurrent inspection runs (args, token provider, error/warning counters,
    /// and the per-run <see cref="MessageIssued"/> event stream).
    ///
    /// Constructed fresh per call by the <see cref="Main"/> static facade (Phase 3
    /// of the DI refactor). Hosts that need true concurrency (e.g. the Blazor
    /// <c>InspectionRunner</c>) can subscribe to a per-instance
    /// <see cref="MessageIssued"/> event and skip the process-wide static event
    /// on <see cref="Main"/> entirely.
    /// </summary>
    public sealed class InspectionEngine
    {
        /// <summary>
        /// Per-instance progress stream. Subscribers receive every message
        /// raised during this engine's run. Use this instead of the static
        /// <see cref="Main.WinMessageIssued"/> event when you need
        /// caller-isolated progress for concurrent inspections.
        /// </summary>
        public event EventHandler<MessageIssuedEventArgs>? MessageIssued;

        private Args? _args;
        private int _errorCount;
        private int _warningCount;
        private readonly HttpClient _httpClient;
        private ITokenProvider? _tokenProvider;

        public int ErrorCount => _errorCount;
        public int WarningCount => _warningCount;
        public ITokenProvider? TokenProvider => _tokenProvider;
        public HttpClient HttpClient => _httpClient;

        public InspectionEngine() : this(new HttpClient()) { }

        public InspectionEngine(HttpClient httpClient)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        }

        /// <summary>
        /// No-op token provider used when no authentication has been configured
        /// (e.g. fully local CLI / WinForm runs against on-disk files where
        /// <c>AuthMethod == "local"</c>). Local-only operators never call into
        /// this provider; remote operators (apiget, daxquery, dfsget, scannerapi,
        /// sqlquery) will fail with a clear message at token-acquisition time.
        /// </summary>
        private sealed class NullTokenProvider : ITokenProvider
        {
            public static readonly NullTokenProvider Instance = new();

            public Task<string> GetTokenAsync(string[] scopes, CancellationToken cancellationToken = default)
                => throw new InvalidOperationException("This operator requires authentication, but the inspection run was started without a token provider (AuthMethod=\"local\" or no credential supplied).");

            public TokenCredential Credential
                => throw new InvalidOperationException("This operator requires a TokenCredential, but the inspection run was started without a token provider (AuthMethod=\"local\" or no credential supplied).");
        }

        public void IncrementErrorCount() => Interlocked.Increment(ref _errorCount);
        public void IncrementWarningCount() => Interlocked.Increment(ref _warningCount);

        public async Task RunAsync(Args args, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            _args = args;

            if (args.AuthMethod != "local")
            {
                await AuthenticateAsync(args).ConfigureAwait(false);
            }

            try
            {
                if (!args.Parallel)
                {
                    await RunSingleThreadedAsync(args, pageRenderer, registries).ConfigureAwait(false);
                }
                else
                {
                    await RunParallelAsync(args, pageRenderer, registries).ConfigureAwait(false);
                }
            }
            catch (Exception e)
            {
                OnMessageIssued(MessageTypeEnum.Error, e.Message);
            }
        }

        public async Task RunSingleThreadedAsync(Args args, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            _args = args;

            OnMessageIssued(MessageTypeEnum.Information, string.Concat("Test run started at (UTC): ", DateTime.Now.ToUniversalTime()));

            SetPartContext();

            var testResults = await ExecuteRuleSetsAsync(args, registries).ConfigureAwait(false);

            if (testResults != null && testResults.Any())
            {
                await OutputResultsAsync(testResults, pageRenderer, registries).ConfigureAwait(false);
            }
            else
            {
                OnMessageIssued(MessageTypeEnum.Information, "No test results found.");
            }
            OnMessageIssued(MessageTypeEnum.Complete, string.Concat("Test run completed at (UTC): ", DateTime.Now.ToUniversalTime()));
        }

        public async Task RunParallelAsync(Args args, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            _args = args;

            OnMessageIssued(MessageTypeEnum.Information, string.Concat("Parallel test run started at (UTC): ", DateTime.Now.ToUniversalTime()));

            SetPartContext();

            var testResults = await ExecuteRuleSetsAsync(args, registries).ConfigureAwait(false);
            await OutputResultsAsync(testResults, pageRenderer, registries).ConfigureAwait(false);
            OnMessageIssued(MessageTypeEnum.Complete, string.Concat("Test run completed at (UTC): ", DateTime.Now.ToUniversalTime()));
        }

        /// <summary>
        /// Runs inspection and returns structured results without writing files.
        /// Intended for programmatic consumers such as the MCP server mode.
        /// </summary>
        public async Task<TestRun> RunAndReturnResultsAsync(Args args, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            _args = args;

            if (args.AuthMethod != "local")
            {
                await AuthenticateAsync(args).ConfigureAwait(false);
            }

            SetPartContext();

            var testResults = await ExecuteRuleSetsAsync(args, registries).ConfigureAwait(false);

            return new TestRun
            {
                CompletionTime = DateTime.UtcNow,
                TestedFilePath = args.FabricItem,
                RulesFilePath = PublicRulesFileDownloader.DisplayPath(args.RulesFilePath),
                RulesCatalogPath = args.RulesCatalogPath,
                Verbose = args.Verbose,
                Results = testResults
            };
        }

        /// <summary>
        /// Overload that accepts a pre-built <see cref="ITokenProvider"/> (e.g. a delegated
        /// per-user token provider from a Blazor / ASP.NET host). Skips the
        /// <see cref="FabricAuthenticationHelper"/>-based credential construction entirely
        /// so the caller controls token lifetime and audience.
        /// </summary>
        public async Task<TestRun> RunAndReturnResultsAsync(Args args, ITokenProvider tokenProvider, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            if (tokenProvider == null) throw new ArgumentNullException(nameof(tokenProvider));

            _args = args;
            _tokenProvider = tokenProvider;

            var testResults = await ExecuteRuleSetsAsync(args, registries).ConfigureAwait(false);

            return new TestRun
            {
                CompletionTime = DateTime.UtcNow,
                TestedFilePath = args.FabricItem,
                RulesFilePath = PublicRulesFileDownloader.DisplayPath(args.RulesFilePath),
                RulesCatalogPath = args.RulesCatalogPath,
                Verbose = args.Verbose,
                Results = testResults
            };
        }

        /// <summary>
        /// Resolves applicable rules for the provided item/workspace context without executing tests
        /// and returns agent-oriented planning metadata.
        /// </summary>
        public async Task<DiscoverRulesResponse> DiscoverRulesAsync(Args args)
        {
            _args = args;

            if (args.AuthMethod != "local")
            {
                await AuthenticateAsync(args).ConfigureAwait(false);
            }

            var resolvedRuleSets = await ResolveRuleSetsAsync(args).ConfigureAwait(false);
            var fileSystem = await CreateFileSystemAsync().ConfigureAwait(false);

            var targetItemTypes = ParseFabricItemTypes(args.FabricItemTypes);
            if (targetItemTypes.Count == 0)
            {
                targetItemTypes = await ResolveTargetItemTypesAsync(fileSystem).ConfigureAwait(false);
            }

            var requestedTags = ParseTags(args.Tags);

            var discoveredRules = resolvedRuleSets
                .SelectMany(ruleSet => ProjectDiscoverableRules(ruleSet, targetItemTypes, requestedTags))
                .ToList();

            return new DiscoverRulesResponse
            {
                GeneratedAt = DateTime.UtcNow,
                FabricItem = args.FabricItem,
                RulesFilePath = PublicRulesFileDownloader.DisplayPath(args.RulesFilePath),
                RulesCatalogPath = args.RulesCatalogPath,
                TargetItemTypes = targetItemTypes.OrderBy(itemType => itemType, StringComparer.OrdinalIgnoreCase).ToList(),
                Rules = discoveredRules
            };
        }

        private async Task AuthenticateAsync(Args args)
        {
            TokenCredential credential;
            switch (args.AuthMethod.ToLower())
            {
                case "interactive":
                    credential = FabricAuthenticationHelper.CreateInteractiveCredential(args.ClientId, args.TenantId);
                    break;
                case "clientsecret":
                    credential = FabricAuthenticationHelper.CreateClientSecretCredential(args.ClientId!, args.ClientSecret!, args.TenantId!);
                    break;
                case "certificate":
                    credential = FabricAuthenticationHelper.CreateCertificateCredential(args.ClientId!, args.TenantId!, args.CertificatePath!, args.CertificatePassword);
                    break;
                case "federatedtoken":
                    credential = FabricAuthenticationHelper.CreateFederatedTokenCredential(args.ClientId!, args.FederatedToken!, args.TenantId!);
                    break;
                case "managedidentity":
                    credential = FabricAuthenticationHelper.CreateManagedIdentityCredential(args.ClientId);
                    break;
                case "azurecli":
                    credential = FabricAuthenticationHelper.CreateAzureCliCredential(args.TenantId);
                    break;
                default:
                    throw new ArgumentException($"Unsupported authentication method: {args.AuthMethod}");
            }

            _tokenProvider = new CachingTokenProvider(credential);
            await _tokenProvider.GetTokenAsync(AuthenticationHelper.FabricScopes).ConfigureAwait(false);
        }

        private async Task<IEnumerable<TestResult>?> RunSingleThreadedCoreAsync(InspectionRules rules, IEnumerable<JsonLogicOperatorRegistry> registries, IFabricFileSystem fileSystem)
        {
            try
            {
                var testResults = await RunInspectionAsync(rules, registries, fileSystem).ConfigureAwait(false);
                return FilterResults(testResults);
            }
            catch (Exception e)
            {
                OnMessageIssued(MessageTypeEnum.Error, e.Message);
            }

            return Enumerable.Empty<TestResult>();
        }

        private async Task<IEnumerable<TestResult>> ExecuteRuleSetsAsync(Args args, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            // Push the ambient InspectionContext for the duration of this run so that
            // operators (apiget, daxquery, dfsget, scannerapi, sqlquery, part, partinfo)
            // can resolve the HttpClient, TokenProvider, and Fabric workspace/item via
            // InspectionContextHolder.Current.
            //
            // For local-only runs (AuthMethod == "local", no Fabric workspace),
            // AuthenticateAsync is skipped so _tokenProvider is null. Substitute
            // NullTokenProvider.Instance: it only throws if a remote operator
            // actually tries to acquire a token, leaving file-based operators free
            // to run without authentication.
            var inspectionContext = new InspectionContext
            {
                HttpClient = _httpClient,
                FabricWorkspaceId = args.FabricWorkspaceId ?? string.Empty,
                FabricItem = args.FabricItem,
                TokenProvider = _tokenProvider ?? NullTokenProvider.Instance
            };

            using var holderScope = InspectionContextHolder.PushScope(inspectionContext);

            var resolvedRuleSets = await ResolveRuleSetsAsync(args).ConfigureAwait(false);
            resolvedRuleSets = FilterRuleSetsByTags(resolvedRuleSets, ParseTags(args.Tags));
            var fileSystem = await CreateFileSystemAsync().ConfigureAwait(false);
            fileSystem.ScopedItemTypes = GetScopedItemTypes(resolvedRuleSets);
            var remoteFs = SubscribeToProgressEvents(fileSystem);
            var combinedResults = new List<TestResult>();

            try
            {
                foreach (var ruleSet in resolvedRuleSets)
                {
                    try
                    {
                        OnMessageIssued(MessageTypeEnum.Information, $"Running ruleset '{ruleSet.Name}' from '{ruleSet.SourcePath}'.");
                        var currentResults = await ExecuteSingleRuleSetAsync(ruleSet, registries, args.Parallel, fileSystem).ConfigureAwait(false);
                        combinedResults.AddRange(currentResults);
                    }
                    catch (Exception ex) when (!string.IsNullOrWhiteSpace(args.RulesCatalogPath))
                    {
                        OnMessageIssued(MessageTypeEnum.Error, $"Failed to execute ruleset '{ruleSet.Name}' from '{ruleSet.SourcePath}'. {ex.Message}");
                    }
                }
            }
            finally
            {
                UnsubscribeFromProgressEvents(remoteFs);
            }

            return combinedResults;
        }

        internal static IEnumerable<string>? GetScopedItemTypes(IEnumerable<ResolvedRuleSet> resolvedRuleSets)
        {
            return RuleApplicabilityService.GetScopedItemTypes(
                resolvedRuleSets.SelectMany(ruleSet => ruleSet.Rules.Rules));
        }

        private async Task<IReadOnlyList<ResolvedRuleSet>> ResolveRuleSetsAsync(Args args)
        {
            if (!string.IsNullOrWhiteSpace(args.RulesCatalogPath))
            {
                var reader = new RulesCatalogReader(_tokenProvider,
                    onProgress: msg => OnMessageIssued(MessageTypeEnum.Information, msg));
                return await reader.ReadResolvedRuleSetsAsync(args.RulesCatalogPath).ConfigureAwait(false);
            }

            var rules = await RulesFileLoader.DeserialiseRulesFromPathAsync(args.RulesFilePath ?? string.Empty, _tokenProvider,
                msg => OnMessageIssued(MessageTypeEnum.Information, msg)).ConfigureAwait(false);
            return new List<ResolvedRuleSet>
            {
                new ResolvedRuleSet
                {
                    Name = "Rules",
                    SourcePath = PublicRulesFileDownloader.DisplayPath(args.RulesFilePath),
                    Rules = rules
                }
            };
        }

        private static HashSet<string> ParseTags(string? tags)
        {
            if (string.IsNullOrWhiteSpace(tags))
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }

            return tags
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Filters the rules within each resolved rule set to those matching any of the
        /// requested tags. When no tags are requested every rule is retained.
        /// </summary>
        private static IReadOnlyList<ResolvedRuleSet> FilterRuleSetsByTags(IReadOnlyList<ResolvedRuleSet> resolvedRuleSets, HashSet<string> requestedTags)
        {
            if (requestedTags.Count == 0)
            {
                return resolvedRuleSets;
            }

            foreach (var ruleSet in resolvedRuleSets)
            {
                ruleSet.Rules.Rules = ruleSet.Rules.Rules
                    .Where(rule => RuleApplicabilityService.MatchesTags(rule, requestedTags))
                    .ToList();
            }

            return resolvedRuleSets;
        }

        private static HashSet<string> ParseFabricItemTypes(IEnumerable<string>? fabricItemTypes)
        {
            if (fabricItemTypes == null)
            {
                return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            }

            return fabricItemTypes
                .Where(itemType => !string.IsNullOrWhiteSpace(itemType))
                .Select(itemType => itemType.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        private static IEnumerable<DiscoverRuleMetadata> ProjectDiscoverableRules(ResolvedRuleSet ruleSet, HashSet<string> targetItemTypes, HashSet<string> requestedTags)
        {
            foreach (var rule in RuleApplicabilityService.FilterDisabledRules(ruleSet.Rules.Rules))
            {
                if (!RuleApplicabilityService.TryDescribeInclusionReason(rule, targetItemTypes, out var inclusionReason))
                {
                    continue;
                }

                if (!RuleApplicabilityService.MatchesTags(rule, requestedTags))
                {
                    continue;
                }

                var operatorsUsed = ExtractOperatorsUsed(rule.Test.Logic);
                yield return new DiscoverRuleMetadata
                {
                    RuleId = rule.Id,
                    Name = rule.Name,
                    Description = rule.Description,
                    Severity = NormalizeSeverity(rule.LogType),
                    ItemTypes = RuleApplicabilityService.SplitItemTypes(rule.ItemType),
                    Tags = (rule.Tags ?? []).ToList(),
                    SourcePath = ruleSet.SourcePath,
                    RuleSetName = ruleSet.Name,
                    Test = new DiscoverRuleTestMetadata
                    {
                        Logic = rule.Test.Logic,
                        Data = rule.Test.Data,
                        Expected = rule.Test.Expected
                    },
                    PartScope = new DiscoverRulePartScopeHint
                    {
                        Part = rule.Part,
                        PathErrorWhenNoMatch = rule.PathErrorWhenNoMatch,
                        AppliesToRootPart = string.IsNullOrWhiteSpace(rule.Part)
                    },
                    InclusionReason = AppendTagReason(inclusionReason, requestedTags),
                    GuidanceSummary = BuildGuidanceSummary(rule)
                };
            }
        }

        private static string NormalizeSeverity(string? logType)
        {
            return string.IsNullOrWhiteSpace(logType) ? "warning" : logType.Trim().ToLowerInvariant();
        }

        private static string AppendTagReason(string inclusionReason, HashSet<string> requestedTags)
        {
            if (requestedTags.Count == 0)
            {
                return inclusionReason;
            }

            return $"{inclusionReason} Rule also matched requested tags '{string.Join(", ", requestedTags.OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase))}'.";
        }

        private static string BuildGuidanceSummary(Rule rule)
        {
            var scope = string.IsNullOrWhiteSpace(rule.Part) ? "root content" : $"part '{rule.Part}'";
            return $"Validate {scope} using the provided test logic payload.";
        }

        private static List<string> ExtractOperatorsUsed(string? logicJson)
        {
            if (string.IsNullOrWhiteSpace(logicJson))
            {
                return [];
            }

            try
            {
                var node = JsonNode.Parse(logicJson);
                var operators = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                CollectOperators(node, operators);
                return operators.OrderBy(name => name, StringComparer.OrdinalIgnoreCase).ToList();
            }
            catch
            {
                return [];
            }
        }

        private static void CollectOperators(JsonNode? node, ISet<string> operators)
        {
            switch (node)
            {
                case JsonObject obj:
                    foreach (var property in obj)
                    {
                        if (!string.IsNullOrWhiteSpace(property.Key))
                        {
                            operators.Add(property.Key);
                        }

                        CollectOperators(property.Value, operators);
                    }
                    break;
                case JsonArray array:
                    foreach (var item in array)
                    {
                        CollectOperators(item, operators);
                    }
                    break;
            }
        }

        private async Task<HashSet<string>> ResolveTargetItemTypesAsync(IFabricFileSystem fileSystem)
        {
            var rootPath = fileSystem.RootPath;
            var targetItemTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "none"
            };

            if (string.IsNullOrWhiteSpace(rootPath))
            {
                return targetItemTypes;
            }

            if (fileSystem.DirectoryExists(rootPath))
            {
                var fabricItems = fileSystem.GetFabricItems(rootPath).ToList();

                if (fabricItems.Count > 0)
                {
                    foreach (var fabricItem in fabricItems)
                    {
                        if (!string.IsNullOrWhiteSpace(fabricItem.Type))
                        {
                            targetItemTypes.Add(fabricItem.Type);
                            targetItemTypes.Add($"{fabricItem.Type}_deprecated");
                        }
                    }

                    return targetItemTypes;
                }

                if (rootPath.EndsWith("definition", StringComparison.OrdinalIgnoreCase)
                    || rootPath.EndsWith(".report", StringComparison.OrdinalIgnoreCase))
                {
                    targetItemTypes.Add("report_deprecated");
                }

                return targetItemTypes;
            }

            if (!fileSystem.FileExists(rootPath))
            {
                return targetItemTypes;
            }

            var extension = fileSystem.GetExtension(rootPath).ToLowerInvariant();
            switch (extension)
            {
                case ".pbip":
                    targetItemTypes.Add("report");
                    targetItemTypes.Add("report_deprecated");
                    break;
                case ".json":
                    targetItemTypes.Add("json");
                    break;
            }

            if (!string.IsNullOrWhiteSpace(_args?.FabricWorkspaceId) && !string.IsNullOrWhiteSpace(_args?.FabricItem))
            {
                var scopedItems = await Task.Run(() => fileSystem.GetFabricItems(rootPath).ToList()).ConfigureAwait(false);
                foreach (var scopedItem in scopedItems)
                {
                    if (!string.IsNullOrWhiteSpace(scopedItem.Type))
                    {
                        targetItemTypes.Add(scopedItem.Type);
                        targetItemTypes.Add($"{scopedItem.Type}_deprecated");
                    }
                }
            }

            return targetItemTypes;
        }

        private async Task<IEnumerable<TestResult>> ExecuteSingleRuleSetAsync(ResolvedRuleSet ruleSet, IEnumerable<JsonLogicOperatorRegistry> registries, bool parallel, IFabricFileSystem fileSystem)
        {
            IEnumerable<TestResult> results;

            if (parallel)
            {
                // The ambient InspectionContext was pushed once by ExecuteRuleSetsAsync.
                // Inspector.RunRules mutates per-rule fields (RuleName, Part, PartQuery,
                // ItemPath, MessageReporter) and Inspector.Inspect mutates FabricItem
                // during workspace iteration. Running multiple buckets against a single
                // shared instance races on those slots and produces inconsistent results.
                // Push a per-task clone so each parallel flow's AsyncLocal slot owns its
                // own mutable context.
                var ambient = InspectionContextHolder.Require("parallel ruleset execution");
                var ruleBuckets = ChunkInspectionRules(ruleSet.Rules);
                var tasks = ruleBuckets.Select(async bucket =>
                {
                    var perTaskContext = ambient with { };
                    using var perTaskScope = InspectionContextHolder.PushScope(perTaskContext);
                    return await RunSingleThreadedAsync(bucket, registries, fileSystem).ConfigureAwait(false);
                });
                var allResults = await Task.WhenAll(tasks).ConfigureAwait(false);
                results = allResults.SelectMany(r => r ?? Enumerable.Empty<TestResult>());
            }
            else
            {
                results = await RunSingleThreadedAsync(ruleSet.Rules, registries, fileSystem).ConfigureAwait(false) ?? Enumerable.Empty<TestResult>();
            }

            return results.Select(result =>
            {
                result.RuleSetName = ruleSet.Name;
                result.RuleSetPath = ruleSet.SourcePath;
                return result;
            });
        }

        private void SetPartContext()
        {
            // No-op: per-run Fabric workspace/item flow through the InspectionContext
            // pushed in ExecuteRuleSetsAsync. Method retained to keep call sites stable.
        }

        private static List<InspectionRules> ChunkInspectionRules(InspectionRules rules)
        {
            var processorCount = Environment.ProcessorCount;
            var allRules = rules.Rules;
            int totalRules = allRules.Count;
            int chunkSize = (int)Math.Ceiling((double)totalRules / processorCount);

            var ruleBuckets = allRules
                .Select((rule, index) => new { rule, index })
                .GroupBy(x => x.index / chunkSize)
                .Select(g => new InspectionRules { Rules = g.Select(x => x.rule).ToList() })
                .ToList();

            return ruleBuckets;
        }

        private async Task<IFabricFileSystem> CreateFileSystemAsync()
        {
            if (!string.IsNullOrWhiteSpace(_args!.FabricWorkspaceId))
            {
                if (_tokenProvider == null)
                {
                    throw new InvalidOperationException("Authentication credential is required for Fabric workspace access.");
                }

                return string.IsNullOrWhiteSpace(_args!.FabricItem)
                    ? new FabricRemoteFileSystem(_args!.FabricWorkspaceId, _tokenProvider, _httpClient)
                    : await FabricRemoteFileSystem.CreateItemScopedAsync(_args!.FabricWorkspaceId, _args!.FabricItem, _tokenProvider, _httpClient).ConfigureAwait(false);
            }

            return new FabricLocalFileSystem(_args!.FabricItem ?? string.Empty);
        }

        private FabricRemoteFileSystem? SubscribeToProgressEvents(IFabricFileSystem fileSystem)
        {
            if (fileSystem is FabricRemoteFileSystem rfs)
            {
                rfs.ProgressReported += Insp_MessageIssued;
                return rfs;
            }
            return null;
        }

        private void UnsubscribeFromProgressEvents(FabricRemoteFileSystem? remoteFs)
        {
            if (remoteFs != null)
            {
                remoteFs.ProgressReported -= Insp_MessageIssued;
            }
        }

        private async Task<IEnumerable<TestResult>> RunInspectionAsync(InspectionRules rules, IEnumerable<JsonLogicOperatorRegistry> registries, IFabricFileSystem fileSystem)
        {
            var insp = new Inspector(rules, registries, fileSystem);
            try
            {
                insp.MessageIssued += Insp_MessageIssued;
                return await Task.Run(() => insp.Inspect()).ConfigureAwait(false);
            }
            finally
            {
                insp.MessageIssued -= Insp_MessageIssued;
            }
        }

        private IEnumerable<TestResult> FilterResults(IEnumerable<TestResult> results)
        {
            return results.Where(_ => _args!.Verbose || !_.Pass);
        }

        private async Task<IEnumerable<TestResult>?> RunSingleThreadedAsync(InspectionRules rules, IEnumerable<JsonLogicOperatorRegistry> registries, IFabricFileSystem fileSystem)
        {
            return await RunSingleThreadedCoreAsync(rules, registries, fileSystem).ConfigureAwait(false);
        }

        private async Task OutputResultsAsync(IEnumerable<TestResult> testResults, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            var orchestrator = new ResultOutputOrchestrator(
                _args!,
                _tokenProvider?.Credential,
                OnMessageIssued,
                OnMessageIssued,
                RaiseDialogMessage,
                CreateFileSystemAsync,
                DeserialiseRulesFromPath,
                RunInspectionAsync,
                SubscribeToProgressEvents,
                UnsubscribeFromProgressEvents);

            await orchestrator.ExecuteAsync(testResults, pageRenderer, registries).ConfigureAwait(false);
        }

        /// <summary>
        /// Deserialise rules from a local path, public HTTPS URL, or OneLake DFS URL. Uses this
        /// engine's token provider for OneLake authentication.
        /// </summary>
        public InspectionRules DeserialiseRulesFromPath(string rulesPath)
        {
            return RulesFileLoader.DeserialiseRulesFromPath(rulesPath, _tokenProvider,
                msg => OnMessageIssued(MessageTypeEnum.Information, msg));
        }

        private void Insp_MessageIssued(object? sender, MessageIssuedEventArgs e)
        {
            RaiseMessage(e);
        }

        private MessageIssuedEventArgs RaiseDialogMessage(MessageTypeEnum messageType, string message)
        {
            var args = new MessageIssuedEventArgs(message, messageType);
            MessageIssued?.Invoke(this, args);
            return args;
        }

        private void OnMessageIssued(MessageTypeEnum messageType, string message)
        {
            var e = new MessageIssuedEventArgs(message, messageType);
            RaiseMessage(e);
        }

        private void OnMessageIssued(string itemPath, MessageTypeEnum messageType, string message)
        {
            var e = new MessageIssuedEventArgs(itemPath, message, messageType);
            RaiseMessage(e);
        }

        private void RaiseMessage(MessageIssuedEventArgs e)
        {
            if (_args != null && (_args.ADOOutput || _args.GITHUBOutput))
            {
                if (e.MessageType == MessageTypeEnum.Error) IncrementErrorCount();
                if (e.MessageType == MessageTypeEnum.Warning) IncrementWarningCount();
            }

            MessageIssued?.Invoke(this, e);
        }
    }
}
