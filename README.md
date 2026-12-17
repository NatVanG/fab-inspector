[![CodeQL](https://github.com/NatVanG/fab-inspector/actions/workflows/github-code-scanning/codeql/badge.svg)](https://github.com/NatVanG/fab-inspector/actions/workflows/github-code-scanning/codeql)
[![PBIRInspector Tests](https://github.com/NatVanG/fab-inspector/actions/workflows/tests.yml/badge.svg)](https://github.com/NatVanG/fab-inspector/actions/workflows/tests.yml)
[![Build and Publish Docker Image](https://github.com/NatVanG/fab-inspector/actions/workflows/docker-publish.yml/badge.svg)](https://github.com/NatVanG/fab-inspector/actions/workflows/docker-publish.yml)

# Fab Inspector

## Deterministic rules-based testing for Microsoft Fabric in the age of AI

Meet Ric, the Fab Inspector.

<div style="display: flex; gap: 20px; align-items: center;">
  <img src="docs/Images/Ric_480x480_speech.png" alt="Hi! I'm Ric, the Fab Inspector." height="300"/>
  <img src="docs/Images/FabInsp_500x500.png" alt="Fab Inspector logo" height="240"/>
</div>

## Note

This is a community project that is not supported by Microsoft.

Please note that when testing Power BI reports, Fab Inspector can only read the enhanced report metadata format (PBIR), not the PBIR-legacy format. Use PBIP or `{my-report}.Report` folders as input, not PBIX files.

## What It Does

Fab Inspector validates Fabric artifacts with declarative JSON rules. You can run the same rules:

- Locally against checked-out Fabric item definitions
  - *To test Power BI reports, use PBIP or `{my-report}.Report` folders. For other Fabric items, use the standard folder structure with a `.platform` file and artifact definitions.*
- In CI/CD pipelines (ADO or GitHub log formats)
- Against published Fabric workspace items with authentication 

Beyond artifact structure, Fab Inspector can also inspect:

- **Tenant and capacity configurations** — validate tenant posture against your governance policies through API operators
- **Data-based checks** — use DAX query and T-SQL query operators as rule conditions to enforce data quality, semantic model correctness, and lakehouse health

Outputs can be written as Console, JSON, HTML, ADO, or GitHub formats or combined e.g. "GitHub,JSON"

## Quick Start

### Desktop GUI (Avalonia)

![AvaloniaUI](docs/Images/FabInspector.AvaloniaUI.png)

The cross-platform `FabInspector.AvaloniaUI` desktop application lets you run inspections without the CLI. Point it at a local Fabric item folder or a Fabric workspace, choose a rules file and output format, and click **Run**. Results are written to a local folder or directly to OneLake, and can auto-open in the browser as HTML. The application also includes a tab for accessing the [community rules library](https://natvang.github.io/fab-inspector-rules-library/). See the [GUI Reference](docs/gui-reference.md) for a full walkthrough.

### CLI

Local mode:

```bash
fab-inspector -fabricitem "C:\Files\Sales.Report" -rules ".\Files\Base-rules.json" -formats Console
```

Workspace mode (with interactive auth):

```bash
fab-inspector -fabricworkspace "<workspace-guid>" -rules ".\Files\Base-rules.json" -authmethod interactive -formats Console
```

Workspace mode scoped to a Fabric item (with azurecli auth):

```bash
fab-inspector -fabricworkspace "<workspace-guid>" -fabricitem "<item-guid>" -rules ".\Files\Base-rules.json" -authmethod azurecli -formats Console
```

Show all CLI options:

```bash
fab-inspector -help
```

Show only the installed CLI version:

```bash
fab-inspector -version
```

## Releases

Release binaries for the CLI and GUI are published at: https://github.com/NatVanG/fab-inspector/releases

**Maintainers:** See the [Release Guide](docs/releasing.md) for versioning, signed release tags, and Docker publishing procedures.

### CLI Docker image

Use a version tag for a specific CLI release once it has been published, or use `latest` to follow the maintainer-selected version:

```bash
docker pull ghcr.io/natvang/fab-inspector:vX.Y.Z  # Replace vX.Y.Z with a published version tag.
docker pull ghcr.io/natvang/fab-inspector:latest
```

Public rules URLs are restricted to approved HTTPS directory scopes. The bundled configuration approves `https://raw.githubusercontent.com/NatVanG/fab-inspector-rules-library/main/rulesets/` by default. Approve additional scopes in the external `App.config` beside the application; in Docker, bind-mount that configuration read-only at `/app/App.config`. This policy is shared by the CLI, MCP server, and Avalonia UI. See [configuration and Docker run examples](docs/cli-reference.md#public-rules-url-policy).

For exact image identity in CI, pin the registry digest (`ghcr.io/natvang/fab-inspector@sha256:<digest>`).

## Documentation

| Document | Description |
|---|---|
| [Intro](docs/intro.md) | Conceptual overview of Fab Inspector and why declarative JSON rules matter |
| [Agentic Development](docs/agentic-development.md) | Rule discovery, prompt conflict handling, and agent-orchestrated inspection of Fabric items |
| [Fab Inspector Skills](docs/fab-inspector-skills.md) | Install agent skills and configure optional integrations |
| [Usage Scenarios](docs/usage-scenarios.md) | Common local, CI/CD, workspace, and hybrid validation patterns |
| [GUI Reference](docs/gui-reference.md) | Cross-platform Avalonia desktop application walkthrough |
| [CLI Reference](docs/cli-reference.md) | Full CLI parameters, auth options, and command examples |
| [Rules Guide](docs/rules-guide.md) | Rule schema and test logic |
| [Operators Overview](docs/operators-overview.md) | When to use Ric vs FabInspector operators |
| [Examples Index](docs/examples-index.md) | Catalog of rule files in ExampleRules by use case |
| [Ric Operators](docs/Ric-Operators.md) | Local/query/transformation/file-system operators |
| [FabInspector Operators](docs/FabInspector-Operators.md) | API, DAX, SQL, and DFS operators |
| [Architecture](docs/architecture.md) | Inspection engine and DI/concurrency internals |

## Base Rules

Fab Inspector ships with base rules at [Rules/Base-rules.json](Rules/Base-rules.json), focused on report visual quality checks.

To customize:

1. Copy the base rules file.
2. Edit parameter values or set `"disabled": true` on unwanted rules.
3. Point `-rules` to your customized file.

**Keep rules under review:** Consider keeping reviewed rules files locally in your repository, with a local rules catalog referencing them by relative path. Commit the catalog and rules together so updates go through code review and inspections use the versions in the checkout. Public URLs can change without notice; HTTPS and a familiar hostname do not guarantee safe or unchanged rules. See [Rules trust and reproducibility](docs/cli-reference.md#rules-trust-and-reproducibility) for guidance and a catalog example.

## Agentic Fabric development

Fab Inspector provides guardrails for development agents creating Microsoft Fabric items, for example when using the Fabric-skills plugin. Run the CLI as a stdio MCP server:

```bash
fab-inspector serve
```

Before creating items, the development agent calls `discover_rules` for the relevant Fabric item types and configured rules. The agent interprets the returned rule metadata to guide creation and alerts the user if the development prompt contradicts those rules. After creation, it calls `inspect` to execute the rules against the actual items, uses the returned results to correct failures, and repeats inspection as needed.

**The development agent orchestrates this workflow.** Fab Inspector provides discovery and inspection; it does not create Fabric items, resolve prompt conflicts, or automatically run an agent's correction loop.

See [Agentic Development](docs/agentic-development.md) for the workflow diagram, MCP examples, and suggested agent instructions.

## Agentic rule creation

Use [Fab Inspector Skills](docs/fab-inspector-skills.md) for inspection, rule creation, guardrail-first Fabric development, and CI/CD workflow setup. Always review and test AI-generated rules.

## CI/CD

Fab Inspector supports CI/CD pipeline integration:

- `-formats ADO` for Azure DevOps task commands
- `-formats GitHub` for GitHub Actions annotations/logging

Use [NatVanG/fab-inspector-cicd-example](https://github.com/NatVanG/fab-inspector-cicd-example) as the maintained exemplar sample solution for CI/CD integration. Additional tutorial and sample links are documented in [CLI Reference](docs/cli-reference.md).

## Wiki

For deep-dive guidance and advanced operator/rule examples, see the [Fab Inspector wiki](https://github.com/NatVanG/fab-inspector/wiki).

## Thanks

Thanks to [Michael Kovalsky](https://github.com/m-kovalsky), [Rui Romano](https://github.com/ruiromano), [Luke Young](https://www.linkedin.com/in/luke-young-2301/), and [David Mitchell](https://www.linkedin.com/in/davidmitchell85) for support and feedback.

## Report an Issue

Please report issues at https://github.com/NatVanG/fab-inspector/issues.
