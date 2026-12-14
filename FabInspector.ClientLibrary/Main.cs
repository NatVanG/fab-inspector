using FabInspector.ClientLibrary.Utils;
using FabInspector.ClientLibrary.Output;
using FabInspector.Fabric;
using Ric.Core;
using Ric.Core.Output;
using System.Net.Http;

namespace FabInspector.ClientLibrary
{
    /// <summary>
    /// Static facade preserved for CLI / WinForm / MCP back-compat. Each call
    /// constructs a fresh <see cref="InspectionEngine"/> (Phase 3 of the DI
    /// refactor) and forwards its <see cref="InspectionEngine.MessageIssued"/>
    /// events to the process-wide <see cref="WinMessageIssued"/> event. Error
    /// and warning counters are aggregated back into the static counters after
    /// each run completes.
    ///
    /// Hosts that need true concurrency (e.g. the Blazor InspectionRunner)
    /// should construct an <see cref="InspectionEngine"/> directly and
    /// subscribe to its instance event instead.
    /// </summary>
    public class Main
    {
        public static event EventHandler<MessageIssuedEventArgs>? WinMessageIssued;

        private static Args? _args = null;
        private static int _errorCount = 0;
        private static int _warningCount = 0;
        private static readonly HttpClient _httpClient = FabricHttpSecurity.CreateHttpClient();
        private static readonly IFabricFileSystemFactory _fileSystemFactory = new FabricFileSystemFactory();
        private static ITokenProvider? _tokenProvider = null;

        public static int ErrorCount => _errorCount;
        public static int WarningCount => _warningCount;

        public static void IncrementErrorCount() => Interlocked.Increment(ref _errorCount);
        public static void IncrementWarningCount() => Interlocked.Increment(ref _warningCount);

        public static async Task AttendedRun(string fabricWorkspaceId, string fabricItem, string rulesFilePath, string rulesCatalogPath, string outputPath, bool verbose, bool parallel, bool jsonOutput, bool htmlOutput, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            var args = CreateAttendedArgs(fabricWorkspaceId, fabricItem, rulesFilePath, rulesCatalogPath, outputPath, verbose, parallel, jsonOutput, htmlOutput);
            var tokenProvider = FabricTokenProviderFactory.CreateLazy(args.ToFabricAuthenticationOptions());
            await Run(args, tokenProvider, pageRenderer, registries).ConfigureAwait(false);
        }

        /// <summary>Builds the standard desktop host's attended-run settings.</summary>
        public static Args CreateAttendedArgs(string fabricWorkspaceId, string fabricItem, string rulesFilePath, string rulesCatalogPath, string outputPath, bool verbose, bool parallel, bool jsonOutput, bool htmlOutput)
        {
            var hasRulesFilePath = !string.IsNullOrWhiteSpace(rulesFilePath);
            var hasRulesCatalogPath = !string.IsNullOrWhiteSpace(rulesCatalogPath);

            if (hasRulesFilePath == hasRulesCatalogPath)
            {
                throw new ArgumentException("Exactly one of rules file path or rules catalog path must be provided.");
            }

            var formatsString = string.Concat(jsonOutput ? "JSON" : string.Empty, ",", htmlOutput ? "HTML" : string.Empty);
            var verboseString = verbose.ToString();
            var parallelString = parallel.ToString();

            string authmethod = "local";

            // Determine presence of auth-related args; if any are present, default to interactive auth.
            if (!string.IsNullOrWhiteSpace(fabricWorkspaceId)
                || Guid.TryParse(fabricItem, out _)
                || OneLakeRulesFileDownloader.IsOneLakeDfsUrl(rulesFilePath)
                || RulesCatalogAuthHelper.CatalogContainsEnabledOneLakeRuleSets(rulesCatalogPath)
                || OneLakeOutputUploader.IsOneLakeDfsUrl(outputPath))
            {
                authmethod = "interactive";
            }

            return new Args { FabricWorkspaceId = fabricWorkspaceId, FabricItem = fabricItem, RulesFilePath = rulesFilePath, RulesCatalogPath = rulesCatalogPath, OutputPath = outputPath, FormatsString = formatsString, VerboseString = verboseString, ParallelString = parallelString, AuthMethod = authmethod };
        }

        public static InspectionRules DeserialiseRulesFromPath(string rulesPath)
        {
            return RulesFileLoader.DeserialiseRulesFromPath(rulesPath, _tokenProvider,
                msg => WinMessageIssued?.Invoke(null, new MessageIssuedEventArgs(msg, MessageTypeEnum.Information)));
        }

        /// <summary>Loads rules using the provider selected for this call.</summary>
        public static InspectionRules DeserialiseRulesFromPath(string rulesPath, ITokenProvider? tokenProvider)
        {
            return RulesFileLoader.DeserialiseRulesFromPath(rulesPath, tokenProvider,
                msg => WinMessageIssued?.Invoke(null, new MessageIssuedEventArgs(msg, MessageTypeEnum.Information)));
        }

        public static async Task Run(Args args, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            _args = args;

            var engine = new InspectionEngine(_httpClient, _fileSystemFactory);
            using var hook = HookEngine(engine);
            try
            {
                await engine.RunAsync(args, pageRenderer, registries).ConfigureAwait(false);
            }
            finally
            {
                _tokenProvider = engine.TokenProvider;
            }
        }

        /// <summary>Runs with the host-selected provider, or null for a local run.</summary>
        public static async Task Run(Args args, ITokenProvider? tokenProvider, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            _args = args;
            if (tokenProvider == null) _tokenProvider = null;
            var engine = new InspectionEngine(_httpClient, _fileSystemFactory);
            using var hook = HookEngine(engine);
            await engine.RunAsync(args, tokenProvider, pageRenderer, registries).ConfigureAwait(false);
        }

        /// <summary>
        /// Runs inspection and returns structured results without writing files.
        /// Intended for programmatic consumers such as the MCP server mode.
        /// </summary>
        public static async Task<TestRun> RunAndReturnResultsAsync(Args args, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            _args = args;

            var engine = new InspectionEngine(_httpClient, _fileSystemFactory);
            using var hook = HookEngine(engine);
            try
            {
                return await engine.RunAndReturnResultsAsync(args, pageRenderer, registries).ConfigureAwait(false);
            }
            finally
            {
                _tokenProvider = engine.TokenProvider;
            }
        }

        /// <summary>
        /// Resolves applicable rules without executing tests and returns
        /// planning metadata for agent workflows.
        /// </summary>
        public static async Task<DiscoverRulesResponse> DiscoverRulesAsync(Args args)
        {
            _args = args;

            var engine = new InspectionEngine(_httpClient, _fileSystemFactory);
            using var hook = HookEngine(engine);
            try
            {
                return await engine.DiscoverRulesAsync(args).ConfigureAwait(false);
            }
            finally
            {
                _tokenProvider = engine.TokenProvider;
            }
        }

        /// <summary>Discovers rules with the host-selected provider, or null for local discovery.</summary>
        public static async Task<DiscoverRulesResponse> DiscoverRulesAsync(Args args, ITokenProvider? tokenProvider)
        {
            _args = args;
            if (tokenProvider == null) _tokenProvider = null;
            var engine = new InspectionEngine(_httpClient, _fileSystemFactory);
            using var hook = HookEngine(engine);
            return await engine.DiscoverRulesAsync(args, tokenProvider).ConfigureAwait(false);
        }

        /// <summary>Returns results using the host-selected provider, or null for a local run.</summary>
        public static async Task<TestRun> RunAndReturnResultsWithProviderAsync(Args args, ITokenProvider? tokenProvider, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            _args = args;
            if (tokenProvider == null) _tokenProvider = null;
            var engine = new InspectionEngine(_httpClient, _fileSystemFactory);
            using var hook = HookEngine(engine);
            return await engine.RunAndReturnResultsWithProviderAsync(args, tokenProvider, pageRenderer, registries).ConfigureAwait(false);
        }

        /// <summary>
        /// Overload that accepts a pre-built <see cref="ITokenProvider"/> (e.g. a delegated
        /// per-user token provider from a Blazor / ASP.NET host). Skips the
        /// credential construction entirely
        /// so the caller controls token lifetime and audience.
        /// Internally constructs a fresh <see cref="InspectionEngine"/> per call.
        /// Static events, counters and cleanup state are still shared.
        /// </summary>
        public static async Task<TestRun> RunAndReturnResultsAsync(Args args, ITokenProvider tokenProvider, IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
        {
            if (tokenProvider == null) throw new ArgumentNullException(nameof(tokenProvider));

            _args = args;
            var engine = new InspectionEngine(_httpClient, _fileSystemFactory);
            using var hook = HookEngine(engine);
            return await engine.RunAndReturnResultsAsync(args, tokenProvider, pageRenderer, registries).ConfigureAwait(false);
        }

        public static void CleanUpTestRunTempFolder()
        {
            if (_args != null && _args.DeleteOutputDirOnExit && Directory.Exists(_args.OutputDirPath))
            {
                Directory.Delete(_args.OutputDirPath, true);
            }
        }

        public static void CleanUpRootTempFolder()
        {
            if (!Directory.Exists(AppUtils.GetTempRootFolderPath()))
            {
                return;
            }

            var tempRootDir = AppUtils.GetTempRootFolderPath();
            Directory.Delete(tempRootDir, true);
        }

        /// <summary>
        /// Subscribes a forwarder to the engine's per-run <see cref="InspectionEngine.MessageIssued"/>
        /// event that re-raises on the static <see cref="WinMessageIssued"/> event for
        /// back-compat with legacy CLI/WinForm subscribers. Returns an <see cref="IDisposable"/>
        /// that unsubscribes the forwarder AND aggregates the engine's per-run error/warning
        /// counters into the static facade counters once the run completes.
        /// </summary>
        private static IDisposable HookEngine(InspectionEngine engine)
        {
            EventHandler<MessageIssuedEventArgs> forwarder = (s, e) => WinMessageIssued?.Invoke(null, e);
            engine.MessageIssued += forwarder;
            return new EngineHook(engine, forwarder);
        }

        private sealed class EngineHook : IDisposable
        {
            private readonly InspectionEngine _engine;
            private readonly EventHandler<MessageIssuedEventArgs> _forwarder;
            private bool _disposed;

            public EngineHook(InspectionEngine engine, EventHandler<MessageIssuedEventArgs> forwarder)
            {
                _engine = engine;
                _forwarder = forwarder;
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                _engine.MessageIssued -= _forwarder;
                Interlocked.Add(ref _errorCount, _engine.ErrorCount);
                Interlocked.Add(ref _warningCount, _engine.WarningCount);
            }
        }
    }
}
