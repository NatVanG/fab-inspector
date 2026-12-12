---
name: fab-inspector-inspection
description: "Inspect existing local or published Microsoft Fabric items with approved Fab Inspector rules, interpret results and troubleshoot coverage, including CLI use in CI."
---

# Inspect Fabric items

Fab Inspector runs deterministic JSONLogic rules against Fabric item definitions. Use this skill to inspect existing items, interpret results and identify missing coverage. Prefer the Fab Inspector MCP `inspect` tool when available; the CLI is an alternative for local work, CI/CD and troubleshooting. For creating rules, use `fab-inspector-rules-creation`; for discovering applicable rules, use `fab-inspector-rules-discovery`.

1. Determine the actual target: a local item/folder or a published item GUID and workspace GUID. Inspect only targets authorized by the user.
2. Select exactly one approved rules source: MCP `rules` or `rulesCatalogPath`. Do not choose or change organizational policy without authorization. The shipped base rules primarily cover report visuals, not every Fabric item or policy. Record any tag filter; tags match any selected value, case-insensitively.
3. Call `inspect` with the actual `fabricItem`, approved source, `verbose: true`, and appropriate `authMethod`. For published items supply `fabricWorkspaceId`. MCP supports `local`, `interactive`, and `azurecli`; remote workspaces, OneLake and remote operators need appropriate identity and permissions, even for a local item. Never ask for or display secrets or tokens in chat.
4. Interpret the returned rule results, actual and expected values, severity and item context. Report outcomes and failures with result fields **Scope**, **Source**, **Revision**, **Tags**, **Approval**, **Constraints**, **Gaps**, and **Next action**. Preserve supplied discovery values, record unknowns explicitly and put missing coverage/unexecuted checks under Gaps. Verify intended rules and parts actually ran; empty results and tool errors are not proof of compliance.
5. If MCP is unavailable or CLI output is needed for CI/CD, use the CLI with the same approved target, rules and tags. For workspace-wide CLI inspections, `-fabricworkspace` can be used without `-fabricitem`. Surface authentication and execution errors rather than reporting success.

Example MCP `inspect` arguments (use paths accessible to the server):

```json
{
  "fabricItem": "/work/project/Sales.Report",
  "rules": "/work/rules/approved.json",
  "authMethod": "local",
  "verbose": true
}
```

CLI examples:

```bash
fab-inspector -fabricitem "./Sales.Report" -rules "./rules.json" -formats "Console,JSON" -verbose true
```

```bash
fab-inspector -fabricworkspace "<workspace-guid>" -fabricitem "<item-guid>" \
  -rulescatalog "./rules-catalog.json" -authmethod azurecli -formats "Console,JSON" -verbose true
```

The separately installed CLI hosts the stdio MCP server as `fab-inspector serve`; installing this skill does not install or start it. The CLI also supports authentication methods not exposed by the MCP tools.

Read [CLI details](references/cli.md) for limitations, authentication and troubleshooting. Consult `fab-inspector -help` and the [CLI reference](https://github.com/NatVanG/fab-inspector/blob/main/docs/cli-reference.md) for the installed version; documentation on `main` can describe a newer release.
