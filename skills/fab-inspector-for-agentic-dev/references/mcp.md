# Fab Inspector MCP workflow

The separately installed CLI runs the server over stdio with `fab-inspector serve`. The agent client must start it and have access to target paths. Both tools accept exactly one of `rules` and `rulesCatalogPath`; supported MCP `authMethod` values are `local`, `interactive`, and `azurecli`.

Discover rules for item types before those items exist:

```json
{
  "fabricItemTypes": ["Report", "SemanticModel"],
  "rules": "/work/rules/approved.json",
  "authMethod": "local"
}
```

Inspect the created local artifact:

```json
{
  "fabricItem": "/work/project/Sales.Report",
  "rules": "/work/rules/approved.json",
  "authMethod": "local",
  "verbose": true
}
```

For a published item, use its GUID as `fabricItem`, supply `fabricWorkspaceId`, and choose suitable non-local authentication. Remote operators or OneLake rules may need authentication even when the target item is local. `tags` is a comma-separated any-match filter, case-insensitive; preserve it between discovery and inspection.

Treat unavailable servers, unsupported auth, unresolved paths, permission errors, empty results and unmatched parts as explicit limitations. Do not retry by changing the approved rules or narrowing scope without approval. Local passing checks establish only the configured checks for the tested artifacts.

See the [agentic development guide](https://github.com/NatVanG/fab-inspector/blob/main/docs/agentic-development.md) and [MCP reference](https://github.com/NatVanG/fab-inspector/blob/main/docs/cli-reference.md#mcp-tool-examples).
