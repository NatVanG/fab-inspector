# Usage scenarios

Fab Inspector supports local, workspace, and API-based validation workflows. The scenarios below show common usage patterns and how inputs/outputs can be mixed.

| Scenario | Fabric items source | Rules source | Test results output targets | Auth method |
|---|---|---|---|---|
| [1. Local-only](#1-local-fabric-item-definitions-local-rules-local-output) | Local folder | Local | Console, HTML | `local` |
| [2. CI/CD checkout](#2-fabric-item-definitions-in-source-control-local-rules-in-cicd) | Git checkout on build agent | Local or OneLake | GitHub, JSON stored in OneLake | `local`, [`clientsecret`](cli-reference.md#handling-client-secrets-safely), or Azure Login with OIDC followed by `azurecli` |
| [3. Workspace-scoped](#3-workspace-scoped-all-items-in-a-fabric-workspace) | Items in a Fabric workspace | Local or OneLake | Console or JSON stored in OneLake | `interactive`, `azurecli`, [`clientsecret`](cli-reference.md#handling-client-secrets-safely), `certificate`, `federatedtoken`, or `managedidentity` |
| [4. Item-scoped workspace](#4-item-scoped-single-item-in-a-fabric-workspace) | Single item in a Fabric workspace | Local or OneLake | Console or JSON stored in OneLake | `interactive`, `azurecli`, [`clientsecret`](cli-reference.md#handling-client-secrets-safely), `certificate`, `federatedtoken`, or `managedidentity` |

Rules input can be provided either as a single rules file (`-rules`) or as a rules catalog (`-rulescatalog`) that references multiple rulesets. The two options are mutually exclusive.

Rules catalog examples are available at [ExampleRules/23-RulesCatalog.json](../ExampleRules/23-RulesCatalog.json).

Single rules files and catalog ruleset references of type `url` can also use direct anonymous HTTPS `.json` URLs, including through a system/configured corporate web proxy. The bundled rules-library directory scope is approved by default; other public HTTPS directory scopes must be approved in the application's external `App.config`. Catalog files themselves remain local or OneLake-hosted. HTTPS payloads must be less than 10 MB (10,000,000 bytes); query strings and origin authentication are not supported. Use trusted rules sources. See [Public rules URL policy](cli-reference.md#public-rules-url-policy) for native and Docker configuration.

For repeatable, reviewed inspections, consider keeping rules files locally in your repository and referencing them by relative path from a local rules catalog. Commit and review the catalog and all referenced rules together; a public URL can serve different content on a later run. See [Rules trust and reproducibility](cli-reference.md#rules-trust-and-reproducibility) for an example and integrity-verification guidance.

## 1. Local Fabric item definitions + local rules + local output

Use this when developing rules or validating item definitions on your machine before committing code. Output formats: `Console`, `JSON`, `HTML`.

```mermaid
flowchart LR
    A[Local Fabric item definitions\nfrom file system] --> C[Fab Inspector CLI or GUI]
    B[Local rules JSON file] --> C
    C --> D[Local JSON output]
    C --> E[Local HTML output]
```

Typical command:

```bash
fab-inspector -fabricitem "C:\FabricProject" -rules "C:\Rules\MyRules.json" -output "C:\FabResults" -formats "Console,JSON"
```

## 2. Fabric item definitions in source control + local rules in source control

Use this when an Azure DevOps pipeline or GitHub action checks out a repository and runs quality gates as part of pull request or deployment validation. The `-formats ADO` or `-formats GitHub` option emits native CI log commands.

An easy way to run Fab Inspector on a GitHub Ubuntu runner is via the published `fab-inspector` Docker image - see the [example GitHub Actions workflow](https://github.com/NatVanG/fab-inspector-cicd-example/blob/main/.github/workflows/fab-inspector.yml).

```mermaid
flowchart LR
    A[Git repo checkout in CI agent\nFabric item definitions] --> C[Fab Inspector CLI in CI/CD pipeline]
    B[Rules file in repo] --> C
    C --> D[Azure DevOps or GitHub logging]
    C --> E[JSON results in OneLake]
```

Typical command (Azure DevOps):

```bash
fab-inspector -fabricitem "./FabricProject" -rules "./Rules/ci-rules.json" -formats "ADO"
```

### Using a repository-local rules catalog

Keep the catalog and its reviewed rules files in the same repository. For example:

```text
Rules\
  catalog.json
  ci-rules.json
  domain\
    domain-rules.json
```

Use this JSON for `Rules\catalog.json`:

```json
{
  "name": "Reviewed project rules",
  "ruleSets": [
    { "name": "CI baseline", "type": "local", "path": "ci-rules.json" },
    { "name": "Domain checks", "type": "local", "path": "domain\\domain-rules.json" }
  ]
}
```

Relative ruleset paths are resolved from the directory containing the catalog, not the current working directory. Here they resolve to `Rules\ci-rules.json` and `Rules\domain\domain-rules.json`. Each referenced file must contain a normal rules definition with a `rules` array.

Run from the repository root (PowerShell):

```powershell
fab-inspector -fabricitem ".\FabricProject" -rulescatalog ".\Rules\catalog.json" -formats "ADO"
```

Use `-rulescatalog` instead of `-rules`, not both. Commit the catalog and all referenced rules files together so rule updates are reviewed and CI uses the checked-out versions without downloading remote rules.

## 3. Workspace-scoped: all items in a Fabric workspace

Use this to inspect every item in a Fabric workspace in a single run. Omit `-fabricitem` to target the whole workspace. Rules and output can be hosted on OneLake.

```mermaid
flowchart LR
    A[All or some items in\nFabric workspace] --> C[Fab Inspector CLI/GUI]
    B[Rules JSON\nlocal or OneLake] --> C
    C --> D[Console, local JSON/HTML]
    C --> E[JSON results stored in OneLake]
```

Typical command (interactive auth):

```bash
fab-inspector -fabricworkspace "<workspace-guid>" -rules ".\Files\Base-rules.json" -authmethod interactive -formats "JSON,HTML"
```

GitHub Actions can use Azure Login with OIDC and then `azurecli` authentication:

```bash
fab-inspector -fabricworkspace "<workspace-guid>" -rules "./Rules/ci-rules.json" -authmethod azurecli -formats "GitHub"
```

See the [GitHub Actions OIDC example](cli-reference.md#examples) for the login and trust configuration.

With OneLake-hosted rules and results using [client secret authentication](cli-reference.md#handling-client-secrets-safely):

```bash
fab-inspector -fabricworkspace "<workspace-guid>" -rules "https://onelake.dfs.fabric.microsoft.com/<workspace>/<lakehouse>/Files/rules/rules.json" -authmethod clientsecret -clientid "<client-id>" -tenantid "<tenant-id>" -output "https://onelake.dfs.fabric.microsoft.com/<workspace>/<lakehouse>/Files/results" -formats "JSON"
```

## 4. Item-scoped: single item in a Fabric workspace

Use this to target a specific published Fabric item by its GUID. Provide the item GUID via `-fabricitem`.

```mermaid
flowchart LR
    A[Single Fabric item\nFabric workspace] --> C[Fab Inspector CLI/GUI]
    B[Rules JSON\nlocal or OneLake] --> C
    C --> D[Console, local JSON/HTML]
    C --> E[JSON results stored in OneLake]
```

Typical command (interactive auth):

```bash
fab-inspector -fabricworkspace "<workspace-guid>" -fabricitem "<item-guid>" -rules ".\Files\Base-rules.json" -authmethod interactive -formats "Console"
```

CI/CD pipeline using [client secret authentication](cli-reference.md#handling-client-secrets-safely):

```bash
fab-inspector -fabricworkspace "<workspace-guid>" -fabricitem "<item-guid>" -rules ".\Files\Base-rules.json" -authmethod clientsecret -clientid "<client-id>" -tenantid "<tenant-id>" -formats "ADO"
```

## 5. Hybrid pattern

Rules can call the Power BI admin scanner API, the Power BI and Fabric REST APIs' GET methods, request JSON files from the OneLake DFS endpoint, or execute DAX and SQL queries directly from within rule logic using the [`apiget`](FabInspector-Operators.md#apiget), [`dfsget`](FabInspector-Operators.md#dfsget), [`daxquery`](FabInspector-Operators.md#daxquery), [`sqlquery`](FabInspector-Operators.md#sqlquery), and [`scannerapi`](FabInspector-Operators.md#scannerapi) operators.

```mermaid
flowchart TB
    subgraph Inputs
      A1[Local or published Fabric items]
      A2["Fabric REST API\n(apiget, dfsget, sqlquery operators within rules)"]
      A3["Power BI REST API\n(apiget, daxquery, scannerapi operators within rules)"]
      B1[Rules: Local JSON]
      B2[Rules: OneLake JSON]
    end

    C[Fab Inspector CLI/GUI]

    subgraph Outputs
      D1[Console]
      D2[Local JSON/HTML results]
      D3[OneLake JSON results]
      D4[Azure DevOps or GitHub logging]
    end

    A1 --> C
    A2 --> C
    A3 --> C
    B1 --> C
    B2 --> C
    C --> D1
    C --> D2
    C --> D3
    C --> D4
```
