# Fab Inspector — CLI Reference

All command-line parameters for `fab-inspector`.

## Usage

Local item or root folder (subfolders are searched):

```text
fab-inspector -fabricitem <path> -rules <path-or-url> [options]
fab-inspector -fabricitem <path> -rulescatalog <path-or-url> [options]
```

All items in a workspace:

```text
fab-inspector -fabricworkspace <workspace-id>
  -rules <path-or-url> -authmethod <method> [options]
fab-inspector -fabricworkspace <workspace-id>
  -rulescatalog <path-or-url> -authmethod <method> [options]
```

One item in a workspace:

```text
fab-inspector -fabricworkspace <workspace-id> -fabricitem <item-id>
  -rules <path-or-url> -authmethod <method> [options]
fab-inspector -fabricworkspace <workspace-id> -fabricitem <item-id>
  -rulescatalog <path-or-url> -authmethod <method> [options]
```

Specify exactly one of `-rules` or `-rulescatalog` for inspection. Workspace and item IDs must be GUIDs. Angle brackets denote values to replace; square brackets denote optional arguments. Indented usage lines continue the preceding command; enter each command on a single line. Boolean options require an explicit `true` or `false` value.

Start with a local inspection:

```text
fab-inspector -fabricitem "Sales.Report" -rules "rules.json"
```

Use `fab-inspector -help` for the grouped option summary, or see [Examples](#examples) for authentication, OneLake, and CI/CD scenarios.

---

## Parameters

```-fabricitem folderpath|itemid```  
Path to a local CI/CD folder containing one or more Fabric item definitions (local mode), or a Fabric Item ID GUID when used with `-fabricworkspace` (Fabric mode). In local mode, Fab Inspector traverses subfolders so you can specify either a root folder or a specific subfolder. In Fabric workspace-scoped mode, omit this parameter to inspect all items in the workspace.

```-fabricworkspace workspaceid```  
Optional. Microsoft Fabric Workspace ID (GUID). When specified, enables Fabric mode where the Inspector uses the Fabric remote file system to access items directly from a Fabric workspace.
- **Workspace-scoped access**: Omit `-fabricitem` to inspect all items in the workspace.
- **Item-scoped access**: Provide a Fabric Item ID GUID via `-fabricitem` to inspect only that item.
- **Authentication required**: `-authmethod` must be one of `interactive`, `azurecli`, `clientsecret`, `certificate`, `federatedtoken`, or `managedidentity`.

```-rules filepath```  
Required unless `-rulescatalog` is supplied. Path to the rules file: a local JSON file path, an anonymous HTTPS `.json` URL, or a OneLake DFS URL. OneLake rules URLs require non-local authentication.

```-rulescatalog filepath```  
Alternative to `-rules`. Local path or authenticated OneLake DFS URL to a rules catalog JSON file that references multiple rulesets. Catalog files themselves cannot be downloaded from generic HTTPS URLs. Mutually exclusive with `-rules`. See [23-RulesCatalog.json](../ExampleRules/23-RulesCatalog.json).

**HTTPS rules downloads** (both `-rules` URLs and catalog rulesets of type `url`):
- Public downloads require approved HTTPS directory scopes. The bundled rules-library scope is approved by default; approve additional scopes in the application's external `App.config`. See [Public rules URL policy](#public-rules-url-policy), including Docker examples.
- Use a direct HTTPS URL whose decoded path ends in `.json` (case-insensitive), not a web page containing a file.
- URL user information and query strings are rejected, including signed/token URLs. Origin authentication, cookies, and Fabric credentials are not used. Authentication configured for OneLake remains separate.
- Normal system/environment-configured web proxies and standard TLS certificate validation are supported. Proxy authentication is separate from origin authentication.
- Each decoded JSON payload must be strictly less than **10,000,000 bytes (10 MB)**. Downloads use GET without a HEAD preflight: known oversized unencoded responses are rejected from GET headers, and the payload is always size-checked while streaming, including decompressed responses and responses without a declared length.
- Downloads have a 30-second deadline and at most five redirects. Every redirect must remain HTTPS, end in `.json`, and satisfy the same URL restrictions; redirects into OneLake are rejected.
- Use trusted rules sources and review their contents; see [Rules trust and reproducibility](#rules-trust-and-reproducibility). Private-network HTTPS destinations are permitted; the downloader does not enforce network isolation or sandbox rule execution. Hosts may serve valid JSON with a text/plain or application/octet-stream content type.

These download restrictions do not change local-file or authenticated OneLake loading.

```bash
fab-inspector -fabricitem "./FabricProject" -rules "https://raw.githubusercontent.com/NatVanG/fab-inspector/main/Rules/Base-rules.json" -formats "JSON"
```

A local or OneLake catalog can reference the same URL:

```json
{ "name": "Community rules", "type": "url", "path": "https://raw.githubusercontent.com/NatVanG/fab-inspector/main/Rules/Base-rules.json" }
```

```-authmethod local|interactive|azurecli|clientsecret|certificate|federatedtoken|managedidentity```  
Optional, defaults to `local`.

| Value | Description |
|---|---|
| `local` (default) | No authentication, uses local file system. |
| `interactive` | Interactive browser authentication. |
| `azurecli` | Developer authentication using Azure CLI credentials from a prior `az login`. Optionally pair with `-tenantid` to pin to a specific tenant. |
| `clientsecret` | Service principal authentication using client secret. See [Handling client secrets safely](#handling-client-secrets-safely). |
| `certificate` | Service principal authentication using a certificate. |
| `federatedtoken` | Service principal authentication using a fixed federated assertion. It cannot be renewed after expiry. |
| `managedidentity` | Managed identity authentication. |

```-clientid clientid```  
Optional. Microsoft Entra application (client) ID. Required for `clientsecret`, `certificate`, and `federatedtoken`. Optional for `interactive` and `managedidentity`. Can also be provided via the `FABRIC_CLIENT_ID` environment variable.

```-tenantid tenantid```  
Optional. Microsoft Entra tenant ID/name. Required for `clientsecret`, `certificate`, and `federatedtoken`; optional for `interactive` and `azurecli` tenant pinning. Can also be provided via `FABRIC_TENANT_ID`.

```-clientsecret secret```  
Optional. Required for `clientsecret`. Can also be provided via `FABRIC_CLIENT_SECRET`. See [Handling client secrets safely](#handling-client-secrets-safely).

```-certificatepath path```  
Optional. Required for `certificate`. Path to certificate file (`.pem`, `.p12`, etc.).

```-certificatepassword password```  
Optional. Certificate password (used with `certificate` when needed). Can also be provided via `FABRIC_CERTIFICATE_PASSWORD`.

```-federatedtoken token```  
Optional. Required for `federatedtoken`. Can also be provided via `FABRIC_FEDERATED_TOKEN`. This is the actual federated JWT, not the GitHub OIDC request token.

Token acquisition is lazy: prompts and token-acquisition errors occur when the first remote operation needs a token. Invalid configuration or credential construction can still fail earlier.

```-output directorypath|onelakeurl```  
Optional. Output local directory path or OneLake folder URL. If omitted, a temporary local directory is created; specify `-output` to keep generated reports. OneLake output requires non-local authentication.

```-overwriteoutput true|false```  
Optional, false by default. If true, existing output artifacts can be overwritten.

```-formats CONSOLE,JSON,HTML,PNG,ADO,GitHub```  
Optional. List of output formats separated by commas, semicolons, or pipes. Values are case-insensitive. Quote lists containing `;` or `|` so the shell does not interpret them.

| Format | Description |
|---|---|
| `CONSOLE` (default) | Writes results to standard console output. Used when `-formats` is not specified. |
| `JSON` | Writes results to a JSON file. |
| `HTML` | Writes results to a formatted HTML page. If no output directory is specified and `CONSOLE` is not requested, the page opens automatically. HTML output includes report page wireframe images so `PNG` is usually not needed in addition. |
| `PNG` | Writes report page wireframe images highlighting failing visuals. |
| `ADO` | Emits Azure DevOps task commands (`task.logissue`, `task.complete`) for pipeline integration. Can be combined with file formats such as `JSON` or `HTML`. |
| `GitHub` | Emits GitHub Actions-compatible logging/annotations. |

```-verbose true|false```  
Optional, false by default. If false then only rule violations are shown; if true then all results are listed.

```-parallel true|false```  
Optional, false by default. If true, rules are split across available processors and run in parallel before results are merged.

> **Warnings when using `-parallel true`:**
> - Rules that call remote APIs (`apiget`, `dfsget`, `daxquery`, `sqlquery`, `scannerapi`) may hit service throttling/rate limits sooner under parallel fan-out.
> - `scannerapi` polls for up to 5 minutes per request; parallel use with this operator is not recommended.

```-tags tag1,tag2,...```  
Optional. Comma-separated rule tags used to filter which rules run.
- Matching is case-insensitive.
- A rule is included when it contains **any** requested tag.
- If omitted or empty, all applicable rules run.
- Works with both `-rules` and `-rulescatalog`.

```-pbip filepath``` / ```-pbipreport filepath```  
Deprecated. Use `-fabricitem` instead. Targeting a `*.pbip` file still works for local mode.

```-pbix filepath```  
Not currently supported.

```-help``` (or ```--help```, ```-h```, or ```/?```)

Displays grouped CLI options, defaults, and common examples, then exits successfully. Help flags are case-insensitive and accepted anywhere in the argument list. Other arguments are ignored: help does not validate inspection parameters, authenticate, start an inspection, or start the MCP server. For example, `fab-inspector serve --help` displays help instead of starting the server.

```-version```

Use on its own to print only the current CLI version, prefixed with `v` (for example, `v4.2.0`), and exit successfully. No inspection or authentication parameters are required.

```serve```

Starts the Model Context Protocol (MCP) server over stdio, exposing `discover_rules` and `inspect`. Starting the server does not begin an inspection. See [MCP client setup](agentic-development.md#connect-the-cli-as-an-mcp-server) for configuration, and [MCP Tool Examples](#mcp-tool-examples) for tool arguments.

---

## Public rules URL policy

The CLI, MCP server (`serve`), and Avalonia UI use the same directory-scope allowlist on Windows, Linux, and macOS. Local rules files and authenticated OneLake rules/catalogs are unaffected. This is a policy for anonymous rules downloads, not a firewall for other operators or a sandbox for rule execution.

Edit the external **`App.config` beside the application executable or entry DLL**. Use that exact filename and capitalization, including on case-sensitive file systems. CLI, Avalonia, and WinForm build and publish outputs include the shared configuration template below, approving the bundled rules-library scope. For `dotnet run`, edit the copy in the application's build output directory, or edit the source template before building. The loader uses the application directory (`AppContext.BaseDirectory`), not the current working directory, the catalog directory, or automatically named `.dll.config` files.

For example:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <appSettings>
    <add key="RulesUrlPolicy.Mode" value="Allowlist" />
    <add key="RulesUrlPolicy.AllowedPrefix.0"
         value="https://raw.githubusercontent.com/NatVanG/fab-inspector-rules-library/main/rulesets/" />
  </appSettings>
</configuration>
```

This approves every rules JSON file beneath that repository's `main/rulesets/` directory, including:

```text
https://raw.githubusercontent.com/NatVanG/fab-inspector-rules-library/main/rulesets/fabric-best-practice/activities-missing-retry-policy.json
```

Add more entries using `RulesUrlPolicy.AllowedPrefix.1`, `.2`, and so on. Indices must be non-negative integers; gaps are allowed. The only supported mode is `Allowlist`; there is no unrestricted mode or wildcard syntax.

Matching compares the parsed HTTPS hostname (case-insensitive), effective port, and normalized path (case-sensitive). Each approved prefix must end in `/`, establishing a directory boundary: approving `rulesets/` does not approve `rulesets-other/`, another repository, another branch, or a different port. Encoded path separators, double-encoded paths, and raw backslashes are rejected to avoid ambiguous interpretation. Prefixes cannot contain credentials, query strings, or fragments. The existing HTTPS `.json`, credential, size, timeout, and proxy restrictions still apply.

Every redirect destination must independently match an approved scope before it is requested. If an approved publisher redirects to another directory or host, approve that destination explicitly as well.

A missing configuration, missing policy, or empty allowlist blocks all public rules downloads. Invalid policy settings, malformed XML, and unreadable configuration fail explicitly when a public download is attempted. The policy is read once on the first public download in each process; restart Avalonia or the MCP server after editing it. Each CLI invocation starts a new process.

Keep the configuration under administrator/deployment-owner control. Catalogs and MCP tool arguments cannot grant approval or override it. The CLI and Avalonia installations have separate physical configuration files, even though the schema and enforcement are shared.

### Docker

The image includes the configuration above at **`/app/App.config`**, so the bundled rules-library scope works without a configuration mount. To change approved scopes without rebuilding the image, create a host-side `App.config` and bind-mount that file read-only over `/app/App.config`. A mounted configuration replaces, rather than extends, the bundled configuration; retain the rules-library entry if it should remain approved. Ensure the file is readable by the image's non-root user. Host and container paths differ; mounting a configuration under the working/data directory alone does not configure the application.

Assuming the current host directory contains `App.config` and a `FabricProject` folder, run from PowerShell:

```powershell
docker run --rm `
  --mount "type=bind,source=$($PWD.Path),target=/work,readonly" `
  --mount "type=bind,source=$($PWD.Path)\App.config,target=/app/App.config,readonly" `
  ghcr.io/natvang/fab-inspector:latest `
  -fabricitem /work/FabricProject `
  -rules "https://raw.githubusercontent.com/NatVanG/fab-inspector-rules-library/main/rulesets/fabric-best-practice/activities-missing-retry-policy.json" `
  -authmethod local -formats Console
```

Or from a Linux/macOS shell:

```bash
docker run --rm \
  --mount "type=bind,source=$PWD,target=/work,readonly" \
  --mount "type=bind,source=$PWD/App.config,target=/app/App.config,readonly" \
  ghcr.io/natvang/fab-inspector:latest \
  -fabricitem /work/FabricProject \
  -rules "https://raw.githubusercontent.com/NatVanG/fab-inspector-rules-library/main/rulesets/fabric-best-practice/activities-missing-retry-policy.json" \
  -authmethod local -formats Console
```

Replace `latest` with a published version tag for reproducible deployments. Use an image version containing this feature; for a local build, run `docker build -f FabInspector.CLI/Dockerfile -t fab-inspector:local .` from the repository root and substitute `fab-inspector:local` in the examples.

For catalog input, replace `-rules <url>` with `-rulescatalog /work/rules-catalog.json`; every enabled public URL reference is checked against the same policy. To retain JSON/HTML reports, mount a separate writable output directory and pass `-output <container-output-directory> -formats JSON,HTML`. For MCP, retain the configuration mount, add Docker's `-i` flag, and replace the inspection arguments with `serve`.

An approved URL scope does not pin content: approving `main/rulesets/` trusts future updates there. Use a commit-specific prefix or reviewed local rules when repeatability is required.

## Rules trust and reproducibility

Treat rules as trusted operational inputs, not inert JSON. Rules can invoke authenticated operators and, when configured, apply patches to inspected artifacts. Review these capabilities before running third-party rules, and use a least-privilege identity for authenticated inspections.

HTTPS protects the download in transit, but checking a URL once does not approve future contents. A publisher update or compromised hosting account can change the rules at the same URL. Download size, timeout, and redirect limits do not establish that the rules are safe.

**Consider keeping reviewed rules files locally in your repository, with a local rules catalog referencing them by relative path.** Commit the catalog and rules together, review updates through pull requests, and run inspections against those checked-out versions. For example:

```text
Rules\
  catalog.json
  baseline.json
  domain\
    domain-rules.json
```

Contents of `Rules\catalog.json`:

```json
{
  "name": "Reviewed project rules",
  "ruleSets": [
    { "name": "Baseline", "type": "local", "path": "baseline.json" },
    { "name": "Domain", "type": "local", "path": "domain\\domain-rules.json" }
  ]
}
```

Local relative paths are resolved from the catalog's directory, not the current working directory. From the repository root, run:

```bash
fab-inspector -fabricitem ".\FabricProject" -rulescatalog ".\Rules\catalog.json" -formats Console
```

A local catalog that still references public URLs does not pin the referenced rules. Review and store every referenced rules file locally to avoid silently picking up remote changes.

If your workflow must download rules, verify each file against an independently approved SHA-256 hash in your own download step before passing the verified local files to Fab Inspector. Keep expected hashes in trusted, reviewed configuration, not alongside mutable remote content. The URL loader does not currently verify content hashes or signatures. Hash verification establishes that content is unchanged, not that initially approved rules are safe.

## Examples

**Local mode — single report:**
```bash
fab-inspector -fabricitem "C:\Files\Sales.Report" -rules ".\Files\Base-rules.json" -output "C:\Files\TestRun" -formats "Console,JSON"
```

**Local mode — console only:**
```bash
fab-inspector -fabricitem "C:\Files\Sales.Report" -rules ".\Files\Base-rules.json" -formats "Console"
```

**Local mode — Azure DevOps pipeline output:**
```bash
fab-inspector -fabricitem "C:\Files\Sales.Report" -rules ".\Files\Base-rules.json" -formats "ADO"
```

**Local mode — run only tagged rules (`governance` or `performance`):**
```bash
fab-inspector -fabricitem "C:\Files\Sales.Report" -rules ".\Files\Base-rules.json" -tags "governance,performance" -formats "Console,JSON"
```

**Local mode — CopyJob item with GitHub logging:**
```bash
fab-inspector -fabricitem "C:\Files\copyjob1.CopyJob" -rules "C:\Files\Sample-CopyJob-Rules.json" -formats GitHub
```

**Workspace-scoped — all items, interactive auth:**
```bash
fab-inspector -fabricworkspace "12345678-1234-1234-1234-123456789abc" -rules ".\Files\Base-rules.json" -authmethod interactive -formats "Console,JSON"
```

**Workspace-scoped — all items, Azure CLI auth:**
```bash
fab-inspector -fabricworkspace "12345678-1234-1234-1234-123456789abc" -rules ".\Files\Base-rules.json" -authmethod azurecli -formats "Console"
```

**Item-scoped — single item, interactive auth:**
```bash
fab-inspector -fabricworkspace "12345678-1234-1234-1234-123456789abc" -fabricitem "87654321-4321-4321-4321-cba987654321" -rules ".\Files\Base-rules.json" -authmethod interactive -formats Console
```

**Item-scoped — single item with tag filter + Azure CLI auth:**
```bash
fab-inspector -fabricworkspace "12345678-1234-1234-1234-123456789abc" -fabricitem "87654321-4321-4321-4321-cba987654321" -rules ".\Files\Base-rules.json" -authmethod azurecli -tags "security" -formats Console
```

**Item-scoped — CI/CD pipeline with client secret:**
```bash
fab-inspector -fabricworkspace "12345678-1234-1234-1234-123456789abc" -fabricitem "87654321-4321-4321-4321-cba987654321" -rules ".\Files\Base-rules.json" -authmethod clientsecret -clientid "your-client-id" -tenantid "your-tenant-id" -formats ADO
```

Provide `FABRIC_CLIENT_SECRET` through the pipeline's protected secret mechanism.

**GitHub Actions — Azure Login with OIDC:**
```yaml
permissions:
  contents: read
  id-token: write
steps:
  - uses: actions/checkout@v4
  - uses: azure/login@v2
    with:
      client-id: ${{ secrets.AZURE_CLIENT_ID }}
      tenant-id: ${{ secrets.AZURE_TENANT_ID }}
      subscription-id: ${{ secrets.AZURE_SUBSCRIPTION_ID }}
  - run: fab-inspector -fabricworkspace "<workspace-guid>" -rules "./Rules/ci-rules.json" -authmethod azurecli -formats GitHub
```

Configure an Entra federated identity credential with restricted repository/branch or environment claims, grant the identity the required Fabric access, and install Fab Inspector in the job. See [Azure Login with OIDC](https://learn.microsoft.com/en-us/azure/developer/github/connect-from-azure-openid-connect). `ACTIONS_ID_TOKEN_REQUEST_TOKEN` authorizes an OIDC request; it is not the JWT. A long-running Azure CLI session may require a new login when its federated assertion expires.

**OneLake-hosted rules and results — client secret:**
```bash
fab-inspector -fabricworkspace "<workspace-guid>" -rules "https://onelake.dfs.fabric.microsoft.com/<workspace>/<lakehouse>/Files/rules/rules.json" -authmethod clientsecret -clientid "<client-id>" -tenantid "<tenant-id>" -output "https://onelake.dfs.fabric.microsoft.com/<workspace>/<lakehouse>/Files/results" -formats "JSON"
```

**Show all options:**
```bash
fab-inspector -help
```

---

## MCP Tool Examples

Use the `discover_rules` MCP tool to return applicable guardrail metadata before running `inspect`.
This is useful in agentic workflows where an agent is creating or editing Fabric items and needs rule context, scope, and remote-operator hints up front.

### inspect parameters

| Parameter | Required | Description |
|---|---|---|
| `fabricItem` | Yes | Local path to a Fabric item/folder, or a Fabric item GUID when used with `fabricWorkspaceId`. |
| `rules` | Conditional | Local rules JSON path, anonymous HTTPS `.json` URL, or OneLake DFS URL. Provide exactly one of `rules` or `rulesCatalogPath`. |
| `rulesCatalogPath` | Conditional | Local rules catalog JSON path or OneLake DFS URL. Provide exactly one of `rules` or `rulesCatalogPath`. |
| `verbose` | No | `false` by default. If `true`, passing and failing rule results are included. |
| `tags` | No | Comma-separated tags. When supplied, rules are filtered by any matching tag (case-insensitive). If omitted or empty, all applicable rules run. |
| `authMethod` | No | `local` (default), `interactive`, or `azurecli`. |
| `fabricWorkspaceId` | No | Fabric workspace GUID. Required for workspace/item GUID scenarios. |

### inspect examples

**Local folder + local rules:**
```json
{
	"tool": "inspect",
	"arguments": {
		"fabricItem": "C:\\Files\\Sales.Report",
		"rules": "C:\\Rules\\Base-rules.json",
		"authMethod": "local"
	}
}
```

**Local folder + local rules (verbose results):**
```json
{
	"tool": "inspect",
	"arguments": {
		"fabricItem": "C:\\Files\\Sales.Report",
		"rules": "C:\\Rules\\Base-rules.json",
		"verbose": true,
		"authMethod": "local"
	}
}
```

**Local folder + rules catalog:**
```json
{
	"tool": "inspect",
	"arguments": {
		"fabricItem": "C:\\Files\\Sales.Report",
		"rulesCatalogPath": "C:\\Rules\\rules-catalog.json",
		"verbose": true,
		"authMethod": "local"
	}
}
```

**Local folder + local rules (tag-filtered):**
```json
{
	"tool": "inspect",
	"arguments": {
		"fabricItem": "C:\\Files\\Sales.Report",
		"rules": "C:\\Rules\\Base-rules.json",
		"tags": "governance,performance",
		"authMethod": "local"
	}
}
```

**Workspace item GUID + interactive auth:**
```json
{
	"tool": "inspect",
	"arguments": {
		"fabricWorkspaceId": "12345678-1234-1234-1234-123456789abc",
		"fabricItem": "87654321-4321-4321-4321-cba987654321",
		"rules": "./Rules/ci-rules.json",
		"authMethod": "interactive"
	}
}
```

`inspect` returns structured inspection run results as JSON, including run metadata and rule evaluation outcomes.

### discover_rules parameters

| Parameter | Required | Description |
|---|---|---|
| `fabricItem` | No | Local path to a Fabric item/folder, or a Fabric item GUID when used with `fabricWorkspaceId`. |
| `fabricItemTypes` | Conditional | List of item types for discovery without an existing item or workspace, for example `["Report", "SemanticModel"]`. |
| `rules` | Conditional | Local rules JSON path, anonymous HTTPS `.json` URL, or OneLake DFS URL. Provide exactly one of `rules` or `rulesCatalogPath`. |
| `rulesCatalogPath` | Conditional | Local rules catalog JSON path or OneLake DFS URL. Provide exactly one of `rules` or `rulesCatalogPath`. |
| `tags` | No | Comma-separated tags. When supplied, rules are filtered by any matching tag (case-insensitive). If omitted or empty, all applicable rules are returned. |
| `authMethod` | No | `local` (default), `interactive`, or `azurecli`. |
| `fabricWorkspaceId` | No | Fabric workspace GUID. Required for workspace/item GUID scenarios. |

### discover_rules examples

**Local folder + local rules (no tag filter):**
```json
{
	"tool": "discover_rules",
	"arguments": {
		"fabricItem": "C:\\Files\\Sales.Report",
		"rules": "C:\\Rules\\Base-rules.json",
		"authMethod": "local"
	}
}
```

**Local folder + local rules (tag-filtered):**
```json
{
	"tool": "discover_rules",
	"arguments": {
		"fabricItem": "C:\\Files\\Sales.Report",
		"rules": "C:\\Rules\\Base-rules.json",
		"tags": "governance,performance",
		"authMethod": "local"
	}
}
```

**Local folder + rules catalog (tag-filtered):**
```json
{
	"tool": "discover_rules",
	"arguments": {
		"fabricItem": "C:\\Files\\Sales.Report",
		"rulesCatalogPath": "C:\\Rules\\rules-catalog.json",
		"tags": "governance,performance",
		"authMethod": "local"
	}
}
```

**Workspace item GUID + interactive auth:**
```json
{
	"tool": "discover_rules",
	"arguments": {
		"fabricWorkspaceId": "12345678-1234-1234-1234-123456789abc",
		"fabricItem": "87654321-4321-4321-4321-cba987654321",
		"rules": "./Rules/ci-rules.json",
		"tags": "governance,security",
		"authMethod": "interactive"
	}
}
```

**Workspace-scoped (all items) + local rules (tag-filtered):**
```json
{
	"tool": "discover_rules",
	"arguments": {
		"fabricWorkspaceId": "12345678-1234-1234-1234-123456789abc",
		"rules": "./Rules/ci-rules.json",
		"tags": "performance",
		"authMethod": "interactive"
	}
}
```

**Workspace with OneLake-hosted rules + Azure CLI auth:**
```json
{
	"tool": "discover_rules",
	"arguments": {
		"fabricWorkspaceId": "12345678-1234-1234-1234-123456789abc",
		"fabricItem": "87654321-4321-4321-4321-cba987654321",
		"rules": "https://onelake.dfs.fabric.microsoft.com/<workspace>/<lakehouse>/Files/rules/rules.json",
		"tags": "security",
		"authMethod": "azurecli"
	}
}
```

`discover_rules` returns a schema-versioned JSON object containing matching, non-disabled rule metadata using the same rules-loading/auth behavior as `inspect`.

Each returned rule includes planning-oriented fields such as:

- `ruleId`, `name`, `description`, `severity`
- `itemTypes`, `tags`, `ruleSetName`, `sourcePath`
- `test` (`logic`, `data`, `expected`)
- `partScope`, `inclusionReason`, `guidanceSummary`

Use `discover_rules` as the pre-flight planning step and `inspect` as the deterministic enforcement step.

---

## Handling client secrets safely

Treat client secrets as credentials, not configuration. Do not commit them to source control, paste real values into checked-in scripts, or expose them in build logs, screenshots, or shared chat threads.

Prefer managed identity or federation where supported. Otherwise inject secrets from a protected store. Command-line values may be visible in process listings and logs; environment variables can also be exposed to processes and are not a secret vault. If a secret may have been exposed, rotate it immediately and update any dependent pipeline or app configuration. Explicit flags take precedence over environment variables.

The following environment variables are read automatically when the corresponding flags are not provided:

| Variable | Flag |
|---|---|
| `FABRIC_CLIENT_ID` | `-clientid` |
| `FABRIC_TENANT_ID` | `-tenantid` |
| `FABRIC_CLIENT_SECRET` | `-clientsecret` |
| `FABRIC_CERTIFICATE_PASSWORD` | `-certificatepassword` |
| `FABRIC_FEDERATED_TOKEN` | `-federatedtoken` |

Fabric permissions are operation-specific: delegated users need the API's documented scopes and workspace/item permissions. Service principals and managed identities also require the applicable tenant setting and resource access, and are not supported by every API or item. Check [Fabric identity support](https://learn.microsoft.com/en-us/rest/api/fabric/articles/identity-support) and each API's reference. The `.default` scope does not itself grant workspace, item, SQL, or OneLake access.

---

*For CI/CD pipeline setup and tutorials see the example GitHub repository at https://github.com/NatVanG/fab-inspector-cicd-example. For operator reference see [Ric Operators](Ric-Operators.md) and [FabInspector Operators](FabInspector-Operators.md).*