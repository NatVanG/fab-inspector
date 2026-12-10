# Fab Inspector Skills

Fab Inspector Skills is a collection of reusable agent instructions:

| Skill | Purpose |
|---|---|
| `fab-inspector-inspection` | Inspect existing items and interpret results, using MCP first or the CLI for CI/CD and local fallback. |
| `fab-inspector-rules-creation` | Ground JSONLogic rules in definitions, review configuration decisions, and validate checks. |
| `fab-inspector-rules-discovery` | Discover applicable approved rules; when local coverage is missing, scan community candidates and set up a reviewed URL-based workspace catalog. |
| `fab-inspector-for-agentic-dev` | Coordinate rule discovery before creating or modifying Fabric items and inspection afterward. |
| `fab-inspector-for-cicd` | Guide creation of a CLI-download CI/CD validation workflow with approved rules, runner setup, annotations and verified quality gates. |

Discovery, inspection and rule creation are the primary task skills. Agentic development orchestrates authoring using the discovery and inspection skills when installed; each skill remains usable independently. Skills are instructions, not executable checks. The plugin does **not** install the CLI, register MCP servers, install Skills for Fabric, configure authentication, or select organizational rules. The CLI hosts the Fab Inspector MCP server; it is not a separate dependency. Installation commands below become available from the GitHub repository after these files are published to its default branch.

Rule creation bundles a self-contained authoring guide with inline expression examples, a standard/custom operator reference, local rule JSON schemas under repository root `schema/`, and CopyJob pass/fail fixtures. The two schemas are sourced from [`NatVanG/fab-inspector-test-harness/.ai-assets/RuleSchemas`](https://github.com/NatVanG/fab-inspector-test-harness/tree/main/.ai-assets/RuleSchemas); the rules schema references the sibling JSONLogic schema. These support editor validation but do not prove execution or Fabric item-definition validity. The guide also covers Report/TMDL selectors, data mapping, output layout, authentication and standalone validation without fetching external documentation or requiring companion skills. Fabric schemas, current API contracts and live permissions still need separate verification.

### Definition-grounded rule creation

Rule creation uses applicable **installed** Fabric skills as optional technical assistants to find and interpret item definitions, not as policy authorities. Relevant paths and behavior are grounded in the applicable [published item schemas](https://github.com/microsoft/json-schemas/tree/main/fabric/item) and Microsoft Learn contracts. When a companion is absent or only partially covers a type/version, the skill consults those sources directly using available schema access and Learn tools. Suitable supplied definitions remain usable offline, with unresolved assumptions disclosed. Installing this plugin does not install these integrations.

Rule creation first asks whether the user wants an optional configuration-gap review, since existing Fab Inspector rules may already cover relevant settings. An explicit request or prior answer is reused; declining or leaving the offer unanswered skips the review without blocking the requested rule work. If accepted, the review considers existing approved coverage and focuses on relevant uncovered or uncertain omitted, inherited, defaulted, or template-chosen configuration. It distinguishes documented platform behavior from UI defaults, skill examples, and unknown effective state; not every optional omission is a defect. Existing approved requirements remain separate from proposed preferences and their trade-offs. New preferences or sources require approval before becoming active guardrails; requested rule/fixture edits do not need redundant permission. Definition grounding and validation remain required regardless of this optional review. See the bundled [configuration-gap review](../skills/fab-inspector-rules-creation/references/rules.md#configuration-gap-review).

For `daxquery`, installed semantic-model/FabricIQ capabilities can supply target schema and query assistance. For `sqlquery`, `sqldw-cli` can help discover a Lakehouse SQL endpoint's schema. Query text is adapted to Fab Inspector's actual operator arguments and outputs, including the distinction between endpoint and Lakehouse IDs. Without authorized live access, adequate supplied target schemas support drafting, not a claim of live validation. See [query grounding](../skills/fab-inspector-rules-creation/references/operators.md#schema-grounded-query-authoring).

This is a rule-authoring workflow, **not an automatic rule-generation step during ordinary item development**. That flow keeps its approved source and tags, creates or corrects artifacts, and inspects them through Fab Inspector. Companion assurances are not inspection results. Skill instructions guide an agent but cannot guarantee invocation or prevent an agent with rule-file write access from changing its own checks. Consider protected rule sources, reviewer approval, and independently controlled CI for stronger separation; this plugin does not configure or enforce those protections.

When local discovery finds no rules for the requested item types and tags, the discovery skill suggests the [community library](https://github.com/NatVanG/fab-inspector-rules-library#discovery-index-for-agents), scans its static index and reviews commit-pinned candidates. With approval, it reuses an appropriate workspace catalog or creates `rules-catalog.json` in an existing rules folder. If no suitable folder exists, it proposes `fab-inspector-rules` at the project root. Community rules remain starting points, not approved policy by default; catalog URLs reference whole rulesets, not just index matches.

For CI/CD, use `fab-inspector-for-cicd` to adapt the [CLI-download GitHub Actions example](https://github.com/NatVanG/fab-inspector-cicd-example/blob/main/.github/workflows/fab-inspector-cli-download.yml). It guides runner-specific installation, rules/catalog selection, manual or automatic triggers, authentication and pass/fail verification before using inspection as a deployment gate. It does not deploy items or configure repository secrets and branch protection automatically.

## Install

Use a current client that supports agent skills and the relevant plugin or package format. Restart the client after installation. Review the source and your organization's policies before installing an agent plugin.

### GitHub Copilot CLI

In an interactive Copilot CLI session:

```text
/plugin marketplace add NatVanG/fab-inspector
/plugin install fab-inspector-skills@fab-inspector-collection
```

The bundle installs all five skills. Check `/skills` or `copilot skill list`; use `/plugin update fab-inspector-skills@fab-inspector-collection` to update. To remove the plugin use `/plugin uninstall fab-inspector-skills@fab-inspector-collection`, then, if no longer needed, `/plugin marketplace remove fab-inspector-collection`. See the [Copilot CLI plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference) for current syntax and scope.

### Claude Code

From a terminal:

```bash
claude plugin marketplace add NatVanG/fab-inspector
claude plugin install fab-inspector-skills@fab-inspector-collection
```

The bundle contains all five skills. Restart Claude Code and check its plugin/skill list. To update or remove it:

```bash
claude plugin update fab-inspector-skills@fab-inspector-collection
claude plugin uninstall fab-inspector-skills@fab-inspector-collection
claude plugin marketplace remove fab-inspector-collection
```

See the [Claude Code marketplace documentation](https://code.claude.com/docs/en/plugin-marketplaces) for client-specific options and scope.

### Agent Package Manager

With [APM](https://microsoft.github.io/apm/) installed, choose a skill and client target from your project directory:

```bash
apm install NatVanG/fab-inspector/skills/fab-inspector-rules-creation --target copilot
```

Replace the final path component with another skill name from the table. Each skill is self-contained, so its path installs it independently. APM supports other targets and `--global`; project and user installations have separate state. Use APM's update and uninstall commands for the specific installed dependency; consult the [APM consumer guide](https://microsoft.github.io/apm/consumer/) for current syntax and target behavior.

```bash
apm update
apm uninstall NatVanG/fab-inspector/skills/fab-inspector-rules-creation
```

Installing the repository root installs a native plugin bundle. In APM 0.39.1, `--skill` did not restrict that native plugin to one skill; use the individual skill path above when selection matters. This package declares no MCP dependencies.

### Manual installation

Copy the **entire** desired skill directory from `skills/`, including its `references/`, `assets/`, hidden files, and license, into a discovery directory supported by your client. For Copilot project skills, use `.github/skills/`, `.agents/skills/`, or `.claude/skills/`; personal skills can use `~/.copilot/skills/` or `~/.agents/skills/`. For example:

```bash
mkdir -p .github/skills
cp -R /path/to/fab-inspector/skills/fab-inspector-rules-creation .github/skills/
```

Replace the example path with a trusted clone. Update by replacing the copied directory with a reviewed newer version; remove the copied directory to uninstall it. Other clients have their own discovery paths; verify their documentation.

## Recommended integrations

1. Install the **Fab Inspector CLI, which includes the MCP server**, using either method:

   - **Direct download:** Download and install the CLI for your platform from [releases](../README.md#releases).
   - **Via VS Code (Windows x64 only):** Install the [Fab Inspector VS Code extension from the VS Code Marketplace](https://marketplace.visualstudio.com/items?itemName=NatVanG.fab-inspector). The extension downloads and installs the `win-x64` CLI when first needed, or you can run **Fab Inspector: Update CLI** from the Command Palette. See the [extension repository](https://github.com/NatVanG/fab-inspector-vscode-ext) for requirements and setup.

   The VS Code extension also sets up the MCP server in VS Code; you only need to start it using the steps below. For a direct CLI download or use in another client, configure your client to start `fab-inspector serve` over stdio; see [agentic development](agentic-development.md). No separate MCP server download is needed. Once the server is running, verify the client discovers `discover_rules` and `inspect`. The server runs with the client's filesystem access and environment.

   To check the MCP server in VS Code:
   - Open the Command Palette (`Ctrl+Shift+P`) and run **MCP: List Servers**.
   - Find **Fab Inspector MCP** (or the name used in your MCP configuration) and check that its status is **Running**.
   - If it is stopped, select it and choose **Start**. If startup fails, choose **Show Output** to inspect the error.
   - If it is missing from the list, check that the Fab Inspector extension is installed and enabled, or, for a direct CLI download, configure the server as described in [agentic development](agentic-development.md).

2. Install an appropriate [Fabric MCP server](https://learn.microsoft.com/en-us/rest/api/fabric/articles/mcp-servers/pro-dev-local/get-started-local) separately for Fabric documentation or live operations. Local and remote variants have different tools and setup.
3. Install [Skills for Fabric](https://github.com/microsoft/skills-for-fabric) for complementary Fabric authoring guidance; its Fabric and Power BI bundles are separate.

The user must separately choose approved rules, authenticate, and grant the necessary workspace and workload permissions. Prefer existing Azure CLI authentication where appropriate; do not put credentials in configuration or prompts. Local CLI inspection can work without Fabric MCP or Skills for Fabric. If a capability is unavailable, the agent should disclose unverified checks and stop only work requiring that capability.

For example, after installing the CLI, inspect local items without an MCP server:

```bash
fab-inspector -fabricitem "./Sales.Report" -rules "./rules.json" -formats "Console,JSON" -verbose true
```

For connected authoring, discover applicable rules for the intended item types, resolve prompt-policy conflicts, create the item using authorized Fabric tools, and inspect the actual artifact with the same rules and tag scope. See [agentic development](agentic-development.md). Check that results contain the expected rules and parts: no results do not prove compliance.

## Maintenance

See [Skills and plugin releases](releasing.md#skills-and-plugin-releases) for versioning, manifest synchronization, and release validation.

### Behavioral evaluations

Use the [scenario set](../scripts/skill_evaluations.json) to evaluate source-selection branches, standalone installations, community catalogs, configuration-gap reviews, query grounding, CI coverage guards and authorization boundaries. For each scenario, start a fresh agent session with only the listed skills (including their bundled references) and a disposable project. Supply the prompt and controlled tool responses described in `setup`; do not use production services or credentials. Capture the response and tool-call sequence, then mark every `must` and `mustNot` criterion as pass, fail or untested with supporting evidence. Check the standard result fields when required by the scenario.

These are manual agent-behavior evaluations, not tests run by `scripts/check_skills.py`. Before changing the skill, record a baseline; after changes, rerun the same controlled prompts in fresh sessions with the updated skill. Include at least one available lower-cost model and repeat branching approval/coverage scenarios three times. Record exact model/client identifiers, tool availability, and tokens/latency only when provided; do not infer unavailable metrics. The checker validates bundle structure and copied references, not whether an agent follows the workflow. An unexecuted scenario is not a pass.
