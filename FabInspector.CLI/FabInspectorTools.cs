using System.ComponentModel;
using System.Text.Json;
using FabInspector.ClientLibrary;
using FabInspector.ClientLibrary.Utils;
using Ric.Core;
using FabInspector.Fabric;
using Ric.Core.Output;
using ModelContextProtocol.Server;

[McpServerToolType]
public class FabInspectorTools
{
    private static readonly HttpClient HttpClient = FabricHttpSecurity.CreateHttpClient();
    private readonly IReportPageWireframeRenderer _pageRenderer;
    private readonly IEnumerable<JsonLogicOperatorRegistry> _registries;

    public FabInspectorTools(IReportPageWireframeRenderer pageRenderer, IEnumerable<JsonLogicOperatorRegistry> registries)
    {
        _pageRenderer = pageRenderer;
        _registries = registries;
    }
    
    [McpServerTool(Name = "inspect"), Description("Run Fabric Inspector rules against a Power BI / Fabric item and return structured inspection results as JSON.")]
    public async Task<string> Inspect(
        [Description("Path to a local folder containing Fabric item definitions (e.g. .pbip, .Report folder), or a Fabric item GUID when used with fabricWorkspaceId.")] string fabricItem,
        [Description("Path to the rules file (JSON) or a OneLake DFS URL pointing to the rules file. Provide exactly one of 'rules' or 'rulesCatalogPath'.")] string? rules = null,
        [Description("Path to the rules catalog file (JSON) or a OneLake DFS URL pointing to the rules catalog. Provide exactly one of 'rules' or 'rulesCatalogPath'.")] string? rulesCatalogPath = null,
        [Description("Enable verbose output to include passing results. Default: false.")] bool verbose = false,
        [Description("Optional comma-separated rule tags. When provided, only rules containing any matching tag (case-insensitive) are run; empty runs all applicable rules.")] string tags = "",
        [Description("Authentication method. Valid: local, interactive, azurecli. Default: local.")] string authMethod = "local",
        [Description("Fabric workspace ID (GUID). Requires authentication.")] string? fabricWorkspaceId = null)
    {
        ValidateRulesInput(rules, rulesCatalogPath);

        var args = new Args
        {
            FabricItem = fabricItem,
            RulesFilePath = rules ?? string.Empty,
            RulesCatalogPath = rulesCatalogPath ?? string.Empty,
            VerboseString = verbose.ToString(),
            Tags = tags,
            AuthMethod = authMethod,
            FabricWorkspaceId = fabricWorkspaceId,
            OutputPath = string.Empty,
            FormatsString = string.Empty
        };

        var tokenProvider = FabricTokenProviderFactory.CreateLazy(args.ToFabricAuthenticationOptions());
        var engine = new InspectionEngine(HttpClient);
        var testRun = await engine.RunAndReturnResultsWithProviderAsync(args, tokenProvider, _pageRenderer, _registries);

        return JsonSerializer.Serialize(testRun, new JsonSerializerOptions { WriteIndented = true });
    }

    [McpServerTool(Name = "discover_rules"), Description("Discover applicable Fabric Inspector guardrails for a Power BI / Fabric item and return planning metadata as JSON.")]
    public async Task<string> DiscoverRules(
        [Description("Optional path to a local folder containing Fabric item definitions (e.g. .pbip, .Report folder), or a Fabric item GUID when used with fabricWorkspaceId.")] string? fabricItem = null,
        [Description("If a fabricItem or fabricWorkspaceId is not provided then pass a list of one or more Fabric item types. When provided, discovery filters rules by matching itemType instead of resolving a concrete item.")] List<string>? fabricItemTypes = null,
        [Description("Path to the rules file (JSON) or a OneLake DFS URL pointing to the rules file. Provide exactly one of 'rules' or 'rulesCatalogPath'.")] string? rules = null,
        [Description("Path to the rules catalog file (JSON) or a OneLake DFS URL pointing to the rules catalog. Provide exactly one of 'rules' or 'rulesCatalogPath'.")] string? rulesCatalogPath = null,
        [Description("Optional comma-separated rule tags. When provided, returns rules containing any matching tag.")] string tags = "",
        [Description("Authentication method to retrieve rules or rules catalog file from OneLake if a remote OneLake URL is provided, default is local. Valid: local, interactive, azurecli. Default: local.")] string authMethod = "local",
        [Description("Optional Fabric workspace ID (GUID). Requires authentication.")] string? fabricWorkspaceId = null)
    {
        ValidateRulesInput(rules, rulesCatalogPath);

        var args = new Args
        {
            FabricItem = fabricItem,
            FabricItemTypes = fabricItemTypes,
            RulesFilePath = rules ?? string.Empty,
            RulesCatalogPath = rulesCatalogPath ?? string.Empty,
            Tags = tags,
            AuthMethod = authMethod,
            FabricWorkspaceId = fabricWorkspaceId,
            OutputPath = string.Empty,
            FormatsString = string.Empty
        };

        var tokenProvider = FabricTokenProviderFactory.CreateLazy(args.ToFabricAuthenticationOptions());
        var engine = new InspectionEngine(HttpClient);
        var discoveredRules = await engine.DiscoverRulesAsync(args, tokenProvider);

        return JsonSerializer.Serialize(discoveredRules, new JsonSerializerOptions { WriteIndented = true });
    }

    private static void ValidateRulesInput(string? rules, string? rulesCatalogPath)
    {
        var hasRules = !string.IsNullOrWhiteSpace(rules);
        var hasRulesCatalog = !string.IsNullOrWhiteSpace(rulesCatalogPath);

        if (hasRules == hasRulesCatalog)
        {
            throw new ArgumentException("Exactly one of 'rules' or 'rulesCatalogPath' must be provided.");
        }
    }
}
