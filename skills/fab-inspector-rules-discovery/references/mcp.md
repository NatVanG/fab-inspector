# Fab Inspector MCP discovery workflow

The separately installed CLI runs the server over stdio with `fab-inspector serve`. The agent client must start it and have access to target paths. `discover_rules` accepts exactly one of `rules` and `rulesCatalogPath`; supported MCP `authMethod` values are `local`, `interactive`, and `azurecli`.

Discover rules for item types before those items exist:

```json
{
  "fabricItemTypes": ["Report", "SemanticModel"],
  "rules": "/work/rules/approved.json",
  "authMethod": "local"
}
```

Discover rules for an existing local artifact using a catalog and tag filter:

```json
{
  "fabricItem": "/work/project/Sales.Report",
  "rulesCatalogPath": "/work/rules/approved-catalog.json",
  "authMethod": "local",
  "tags": "governance,performance"
}
```

For a published item, use its GUID as `fabricItem`, supply `fabricWorkspaceId`, and choose suitable non-local authentication. To discover across a workspace, supply `fabricWorkspaceId` without `fabricItem`. OneLake-hosted rules need appropriate authentication even when the target item is local. `tags` is a comma-separated any-match filter, case-insensitive; preserve it between discovery and inspection.

The response contains matching, non-disabled rule metadata, including `ruleId`, `name`, `description`, `severity`, `itemTypes`, `tags`, `ruleSetName`, `sourcePath`, `test`, `partScope`, `inclusionReason`, and `guidanceSummary`. Interpret the test's `logic`, `data` and `expected` values as constraints, not executed results.

Treat unavailable servers, unsupported auth, unresolved paths, permission errors and empty results as explicit limitations. Do not retry by changing the approved rules or narrowing scope without approval. Inspect actual artifacts afterward with the same rules source and tags; discovery does not execute checks.

See the [agentic development guide](https://github.com/NatVanG/fab-inspector/blob/main/docs/agentic-development.md) and [MCP reference](https://github.com/NatVanG/fab-inspector/blob/main/docs/cli-reference.md#mcp-tool-examples).
