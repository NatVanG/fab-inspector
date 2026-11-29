# Fab Inspector Skills

Fab Inspector Skills is a collection of reusable agent instructions:

| Skill | Purpose |
|---|---|
| `fab-inspector-inspection` | Inspect existing items and interpret results, using MCP first or the CLI for CI/CD and local fallback. |
| `fab-inspector-rules-creation` | Author and validate JSONLogic rules. |
| `fab-inspector-for-agentic-dev` | Coordinate rule discovery before creating or modifying Fabric items and inspection afterward. |

Inspection and rule creation are the primary task skills. Agentic development orchestrates discovery and inspection and can use the inspection skill when installed; each skill remains usable independently. Skills are instructions, not executable checks. The plugin does **not** install the CLI, register MCP servers, install Skills for Fabric, configure authentication, or select organizational rules. The CLI hosts the Fab Inspector MCP server; it is not a separate competing server dependency. Installation commands below become available from the GitHub repository after these files are published to its default branch.

## Install

Use a current client that supports agent skills and the relevant plugin or package format. Restart the client after installation. Review the source and your organization's policies before installing an agent plugin.

### GitHub Copilot CLI

In an interactive Copilot CLI session:

```text
/plugin marketplace add NatVanG/fab-inspector
/plugin install fab-inspector-skills@fab-inspector-collection
```

The bundle installs all three skills. Check `/skills` or `copilot skill list`; use `/plugin update fab-inspector-skills@fab-inspector-collection` to update. To remove the plugin use `/plugin uninstall fab-inspector-skills@fab-inspector-collection`, then, if no longer needed, `/plugin marketplace remove fab-inspector-collection`. See the [Copilot CLI plugin reference](https://docs.github.com/en/copilot/reference/copilot-cli-reference/cli-plugin-reference) for current syntax and scope.

### Claude Code

From a terminal:

```bash
claude plugin marketplace add NatVanG/fab-inspector
claude plugin install fab-inspector-skills@fab-inspector-collection
```

The bundle contains all three skills. Restart Claude Code and check its plugin/skill list. To update or remove it:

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

1. Install the [Fab Inspector CLI](../README.md#releases). To use its MCP tools, configure your client to start `fab-inspector serve` over stdio; see [agentic development](agentic-development.md). Verify the client discovers `discover_rules` and `inspect`. The server runs with the client's filesystem access and environment.
2. Install an appropriate [Fabric MCP server](https://learn.microsoft.com/en-us/rest/api/fabric/articles/mcp-servers/pro-dev-local/get-started-local) separately for Fabric documentation or live operations. Local and remote variants have different tools and setup.
3. Install [Skills for Fabric](https://github.com/microsoft/skills-for-fabric) for complementary Fabric authoring guidance; its Fabric and Power BI bundles are separate.

The user must separately choose approved rules, authenticate, and grant the necessary workspace and workload permissions. Prefer existing Azure CLI authentication where appropriate; do not put credentials in configuration or prompts. Local CLI inspection can work without Fabric MCP or Skills for Fabric. If a capability is unavailable, the agent should disclose unverified checks and stop only work requiring that capability.

For example, after installing the CLI, inspect local items without an MCP server:

```bash
fab-inspector -fabricitem "./Sales.Report" -rules "./rules.json" -formats "Console,JSON" -verbose true
```

For connected authoring, discover applicable rules for the intended item types, resolve prompt-policy conflicts, create the item using authorized Fabric tools, and inspect the actual artifact with the same rules and tag scope. See [agentic development](agentic-development.md). Check that results contain the expected rules and parts: no results do not prove compliance.

## Maintenance and provenance

The collection is versioned independently from the CLI: update `version` consistently in `plugin.json`, `.claude-plugin/plugin.json`, both marketplace manifests, and `apm.yml` when releasing skills. Review skill guidance against the CLI/MCP version it describes; a newer `main` branch can differ from an installed release. Run `python3 scripts/check_skills.py` and the relevant .NET tests before release. Verify installs and updates with the current target clients before publishing.

The skills adapt material from the MIT-licensed [Fab Inspector test harness](https://github.com/NatVanG/fab-inspector-test-harness/tree/f651610a319d09d8710ef0549ab52bb1b32a7dc8/.ai-assets/skills) by Nat Van Gulck. Each skill includes the applicable MIT notice. Harness schemas were not ported as authoritative schemas; review against the engine before adopting them.
