
namespace FabInspector.ClientLibrary.Utils
{
    public class ArgsUtils
    {
        /// <summary>
        /// Displays help information for all available CLI options.
        /// </summary>
        public static void DisplayHelp()
        {
            var helpText = @"Fab Inspector CLI - Inspect Microsoft Fabric items against JSONLogic rules.

USAGE:
  fab-inspector -fabricitem <path> -rules <path-or-url> [options]
  fab-inspector -fabricitem <path> -rulescatalog <path-or-url> [options]
  fab-inspector -fabricworkspace <workspace-id> [-fabricitem <item-id>]
    -rules <path-or-url> -authmethod <method> [options]
  fab-inspector -fabricworkspace <workspace-id> [-fabricitem <item-id>]
    -rulescatalog <path-or-url> -authmethod <method> [options]
  fab-inspector -help
  fab-inspector -version
  fab-inspector serve

  Specify exactly one of -rules or -rulescatalog for inspection.
  <...> denotes a value; [...] denotes optional arguments.
  Boolean options require an explicit true or false value.

EXAMPLES:
  Inspect a local item (console output is the default):
  fab-inspector -fabricitem ""Sales.Report"" -rules ""rules.json""

  Inspect a local folder using a catalog and save JSON results:
  fab-inspector -fabricitem ""FabricProject"" -rulescatalog ""catalog.json"" -formats JSON -output ""out""

  Inspect all items in a workspace after running az login:
  fab-inspector -fabricworkspace 12345678-1234-1234-1234-123456789abc -rules rules.json -authmethod azurecli

TARGET OPTIONS:
  -fabricitem <path-or-id>      Local item/root folder (subfolders are searched), or item GUID
                                with -fabricworkspace. Local .Report folders and .pbip files work.
  -fabricworkspace <guid>       Workspace GUID. Omit -fabricitem to inspect all workspace items;
                                supply an item GUID to inspect one item. Requires non-local auth.

RULES OPTIONS (exactly one required for inspection):
  -rules <path-or-url>          Local rules JSON, anonymous HTTPS .json URL, or OneLake DFS URL.
  -rulescatalog <path-or-url>   Local catalog JSON or OneLake DFS URL; not a generic HTTPS URL.
                                Catalogs reference multiple rulesets, including HTTPS URLs.
  Public HTTPS rules require approved directory scopes in App.config beside the application.
  The bundled rules-library scope is approved by default. No URL queries or origin credentials;
  JSON payloads must be less than 10 MB. System/configured web proxies are supported.
  OneLake rules, catalogs, and output require non-local authentication.
  Use trusted rules: rules can call authenticated APIs and apply patches.

OUTPUT OPTIONS:
  -output <path-or-url>         Local directory or OneLake DFS folder URL (default: temporary).
                                Set -output to keep generated reports.
  -formats <list>               Formats separated by comma, semicolon, or pipe (default: CONSOLE).
                                Values are case-insensitive; quote lists using ';' or '|'.
    CONSOLE                     Print rule results to the console.
    JSON                        Write structured results to a JSON file.
    HTML                        Write an HTML report, including page wireframes.
                                Opens automatically if -output and CONSOLE are both omitted.
    PNG                         Write report page wireframe images highlighting failing visuals.
    ADO                         Emit Azure DevOps pipeline logging commands.
    GITHUB                      Emit GitHub Actions logging/annotations.
  -overwriteoutput <true|false> Allow overwriting existing output artifacts (default: false).

EXECUTION OPTIONS:
  -verbose <true|false>         Include passing rule results (default: false).
  -tags <tag1,tag2,...>         Run rules with any matching tag (case-insensitive); empty runs all.
  -parallel <true|false>        Process rules in parallel (default: false).
                                Remote operators may hit throttling sooner. Avoid parallel use
                                with scannerapi, which polls for up to 5 minutes per request.

AUTHENTICATION:
  -authmethod <method>          Select a method (default: local).
    local                       No authentication; local items and public HTTPS rules.
    interactive                 Browser sign-in; client ID and tenant ID are optional.
    azurecli                    Use a prior az login; optional tenant ID pins the tenant.
    clientsecret                Requires tenant ID, client ID, and client secret.
    certificate                 Requires tenant ID, client ID, and certificate path.
    federatedtoken              Requires tenant ID, client ID, and a fixed federated JWT.
                                The JWT cannot be renewed after expiry.
    managedidentity             System-assigned identity, or client ID for user-assigned identity.

CREDENTIAL OPTIONS:
  -clientid <id>                Microsoft Entra application/client ID.
  -tenantid <id-or-name>        Microsoft Entra tenant ID or name.
  -clientsecret <secret>        Service principal client secret.
  -certificatepath <path>       Certificate file path.
  -certificatepassword <pwd>    Certificate password, if needed.
  -federatedtoken <token>       Actual federated JWT, not the GitHub OIDC request token.

ENVIRONMENT VARIABLES:
  Used when the corresponding option is omitted; explicit flags take precedence.
  FABRIC_CLIENT_ID              -clientid
  FABRIC_TENANT_ID              -tenantid
  FABRIC_CLIENT_SECRET          -clientsecret
  FABRIC_CERTIFICATE_PASSWORD   -certificatepassword
  FABRIC_FEDERATED_TOKEN        -federatedtoken
  Prefer managed identity/federation, or inject secrets from a protected store. Command-line
  secrets may appear in process listings/logs; environment variables are not a secret vault.

HELP AND VERSION:
  -help, --help, -h, /?         Show help and exit; accepted anywhere, ignoring other arguments.
  -version                      Print only the CLI version (vMAJOR.MINOR.PATCH); use on its own.

LEGACY OPTIONS:
  -pbip <path>                  Deprecated alias for -fabricitem.
  -pbipreport <path>            Deprecated alias for -fabricitem.
  -pbix <path>                  Not supported; use an exported Fabric item definition instead.

MCP SERVER:
  serve                         Start a Model Context Protocol server over stdio.
                                Exposes discover_rules and inspect; does not start an inspection.

DOCUMENTATION:
  CLI reference and advanced examples:
  https://github.com/NatVanG/fab-inspector/blob/main/docs/cli-reference.md
  MCP client setup:
  https://github.com/NatVanG/fab-inspector/blob/main/docs/agentic-development.md
  Feedback and issues:
  https://github.com/NatVanG/fab-inspector/issues";
            Console.WriteLine(helpText);
        }

        public static Args ParseArgs(string[] args)
        {
            const string PBIX = "-pbix", PBIP = "-pbip", PBIPREPORT = "-pbipreport", FABRICITEM = "-fabricitem", FABRICWORKSPACE = "-fabricworkspace", RULES = "-rules", RULESCATALOG = "-rulescatalog", OUTPUT = "-output", FORMATS = "-formats", VERBOSE = "-verbose", PARALLEL = "-parallel", OVERWRITEOUTPUT = "-overwriteoutput", TAGS = "-tags", AUTHMETHOD = "-authmethod", TENANTID = "-tenantid", CLIENTID = "-clientid", CLIENTSECRET = "-clientsecret", CERTIFICATEPATH = "-certificatepath", CERTIFICATEPASSWORD = "-certificatepassword", FEDERATEDTOKEN = "-federatedtoken", HELP = "-help";
            const string FALSE = "false";
            string[] validOptions = { PBIX, PBIP, PBIPREPORT, FABRICITEM, FABRICWORKSPACE, RULES, RULESCATALOG, OUTPUT, FORMATS, VERBOSE, PARALLEL, OVERWRITEOUTPUT, TAGS, AUTHMETHOD, TENANTID, CLIENTID, CLIENTSECRET, CERTIFICATEPATH, CERTIFICATEPASSWORD, FEDERATEDTOKEN, HELP };

            int index = 0;
            int maxindex = args.Length - 2;
            var dic = new Dictionary<string, string>();
            while (index <= maxindex)
            {
                if (args[index].StartsWith("-") && validOptions.Contains(args[index], StringComparer.OrdinalIgnoreCase))
                {
                    var argName = args[index].ToLower();
                    var argValue = args[index + 1];
                    dic.Add(argName.ToLower(), argValue);
                    index += 2;
                }
                else
                {
                    throw new ArgumentException(string.Format("Invalid command option: \"{0}\".", args[index]));
                }
            }

            if (dic.ContainsKey(PBIX)) { throw new ArgumentNullException("-pbix option is not currently supported use -pbip instead.");  }
            if (!dic.ContainsKey(PBIPREPORT) && !dic.ContainsKey(PBIP) && !dic.ContainsKey(FABRICITEM) && !dic.ContainsKey(FABRICWORKSPACE)) { throw new ArgumentNullException("-pbipreport, -pbip, -fabricitem, or -fabricworkspace must be defined."); }

            var hasRules = dic.ContainsKey(RULES);
            var hasRulesCatalog = dic.ContainsKey(RULESCATALOG);
            if (hasRules == hasRulesCatalog)
            {
              throw new ArgumentNullException("Exactly one of -rules or -rulescatalog must be defined.");
            }

            var pbiFilePath = dic.ContainsKey(PBIPREPORT) ? dic[PBIPREPORT] : (dic.ContainsKey(PBIP) ? dic[PBIP] : (dic.ContainsKey(FABRICITEM) ? dic[FABRICITEM] : string.Empty));
            var rulesPath = hasRules ? dic[RULES] : string.Empty;
            var rulesCatalogPath = hasRulesCatalog ? dic[RULESCATALOG] : string.Empty;
            var outputPath = dic.ContainsKey(OUTPUT) ? dic[OUTPUT] : string.Empty;
            var verboseString = dic.ContainsKey(VERBOSE) ? dic[VERBOSE] : FALSE;
            var parallelString = dic.ContainsKey(PARALLEL) ? dic[PARALLEL] : FALSE;
            var overwriteOutput = dic.ContainsKey(OVERWRITEOUTPUT) ? dic[OVERWRITEOUTPUT] : FALSE;
            var formatsString = dic.ContainsKey(FORMATS) ? dic[FORMATS] : string.Empty;
            var tags = dic.ContainsKey(TAGS) ? dic[TAGS] : null;
            
            // Fabric workspace parameter
            var fabricWorkspaceId = dic.ContainsKey(FABRICWORKSPACE) ? dic[FABRICWORKSPACE] : null;
            
            // Authentication parameters - defaults to "local" (no authentication)
            var authMethod = dic.ContainsKey(AUTHMETHOD) ? dic[AUTHMETHOD].ToLower() : "local";
            var tenantId = dic.ContainsKey(TENANTID) ? dic[TENANTID] : Environment.GetEnvironmentVariable("FABRIC_TENANT_ID");
            var clientId = dic.ContainsKey(CLIENTID) ? dic[CLIENTID] : Environment.GetEnvironmentVariable("FABRIC_CLIENT_ID");
            var clientSecret = dic.ContainsKey(CLIENTSECRET) ? dic[CLIENTSECRET] : Environment.GetEnvironmentVariable("FABRIC_CLIENT_SECRET");
            var certificatePath = dic.ContainsKey(CERTIFICATEPATH) ? dic[CERTIFICATEPATH] : null;
            var certificatePassword = dic.ContainsKey(CERTIFICATEPASSWORD) ? dic[CERTIFICATEPASSWORD] : Environment.GetEnvironmentVariable("FABRIC_CERTIFICATE_PASSWORD");
            var federatedToken = dic.ContainsKey(FEDERATEDTOKEN) ? dic[FEDERATEDTOKEN] : Environment.GetEnvironmentVariable("FABRIC_FEDERATED_TOKEN");

            // Validate auth method
            string[] validAuthMethods = { "local", "interactive", "azurecli", "clientsecret", "certificate", "federatedtoken", "managedidentity" };
            if (!validAuthMethods.Contains(authMethod))
            {
                throw new ArgumentException($"Invalid auth method: '{authMethod}'. Valid options: local, interactive, azurecli, clientsecret, certificate, federatedtoken, managedidentity");
            }

            // Validate required parameters based on auth method
            if (authMethod == "clientsecret" || authMethod == "certificate" || authMethod == "federatedtoken")
            {
                if (string.IsNullOrWhiteSpace(clientId))
                {
                    throw new ArgumentException("Client ID is required for this authentication method. Provide via -clientid or FABRIC_CLIENT_ID environment variable.");
                }
            }

            if (authMethod == "clientsecret")
            {
                if (string.IsNullOrWhiteSpace(tenantId))
                {
                    throw new ArgumentException("Tenant ID is required for client secret authentication. Provide via -tenantid or FABRIC_TENANT_ID environment variable.");
                }
                if (string.IsNullOrWhiteSpace(clientSecret))
                {
                    throw new ArgumentException("Client secret is required for client secret authentication. Provide via -clientsecret or FABRIC_CLIENT_SECRET environment variable.");
                }
            }

            if (authMethod == "certificate")
            {
                if (string.IsNullOrWhiteSpace(tenantId))
                {
                    throw new ArgumentException("Tenant ID is required for certificate authentication. Provide via -tenantid or FABRIC_TENANT_ID environment variable.");
                }
                if (string.IsNullOrWhiteSpace(certificatePath))
                {
                    throw new ArgumentException("Certificate path is required for certificate authentication. Provide via -certificatepath.");
                }
            }

            if (authMethod == "federatedtoken")
            {
                if (string.IsNullOrWhiteSpace(tenantId))
                {
                    throw new ArgumentException("Tenant ID is required for federated token authentication. Provide via -tenantid or FABRIC_TENANT_ID environment variable.");
                }
                if (string.IsNullOrWhiteSpace(federatedToken))
                {
                    throw new ArgumentException("Federated token is required for federated token authentication. Provide via -federatedtoken or FABRIC_FEDERATED_TOKEN.");
                }
            }

            if (OneLakeRulesFileDownloader.IsOneLakeDfsUrl(rulesPath) && authMethod == "local")
            {
                throw new ArgumentException("OneLake rules URL requires authentication. Use -authmethod interactive, azurecli, clientsecret, certificate, federatedtoken, or managedidentity.");
            }

            if (RulesCatalogAuthHelper.CatalogContainsEnabledOneLakeRuleSets(rulesCatalogPath) && authMethod == "local")
            {
              throw new ArgumentException("OneLake rules catalog URL requires authentication. Use -authmethod interactive, azurecli, clientsecret, certificate, federatedtoken, or managedidentity.");
            }

            if (OneLakeOutputUploader.IsOneLakeDfsUrl(outputPath) && authMethod == "local")
            {
                throw new ArgumentException("OneLake output URL requires authentication. Use -authmethod interactive, azurecli, clientsecret, certificate, federatedtoken, or managedidentity.");
            }

            // Validate Fabric workspace access requirements
            if (!string.IsNullOrWhiteSpace(fabricWorkspaceId))
            {
                if (authMethod == "local")
                {
                    throw new ArgumentException("Fabric workspace access requires authentication. Use -authmethod interactive, azurecli, clientsecret, certificate, federatedtoken, or managedidentity.");
                }

                // Validate workspace ID is a GUID
                if (!Guid.TryParse(fabricWorkspaceId, out _))
                {
                    throw new ArgumentException($"Invalid Fabric workspace ID: '{fabricWorkspaceId}'. Must be a valid GUID.");
                }

                // If fabricitem is provided (for item-scoped mode), validate it's a GUID
                if (!string.IsNullOrWhiteSpace(pbiFilePath) && !Guid.TryParse(pbiFilePath, out _))
                {
                    throw new ArgumentException($"When using -fabricworkspace, the -fabricitem value must be a valid GUID (item ID) or omitted for workspace-scoped access. Received: '{pbiFilePath}'");
                }
            }

            return new Args 
            { 
                FabricItem = pbiFilePath, 
                RulesFilePath = rulesPath, 
                RulesCatalogPath = rulesCatalogPath,
                OutputPath = outputPath, 
                FormatsString = formatsString, 
                VerboseString = verboseString, 
                ParallelString = parallelString, 
                OverwriteOutputString = overwriteOutput, 
                Tags = tags,
                AuthMethod = authMethod,
                TenantId = tenantId,
                ClientId = clientId,
                ClientSecret = clientSecret,
                CertificatePath = certificatePath,
                CertificatePassword = certificatePassword,
                FederatedToken = federatedToken,
                FabricWorkspaceId = fabricWorkspaceId
            };
        }
    }
}