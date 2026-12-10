# Standalone guardrail workflow

Use this fallback only when the discovery or inspection companion skill is unavailable. Keep essential steps local to this installation; external documentation supplies additional context, not a prerequisite for following the workflow.

## Select and discover rules

1. Identify the intended item types or actual artifacts, requested tags and approved rules source from the user's request and project configuration. Ask about an unknown approved source; do not assume report rules cover every type.
2. With an approved source and Fab Inspector MCP available, call `discover_rules` using exactly one of `rules` (rules file) or `rulesCatalogPath` (catalog). Supply `fabricItemTypes` for planned items, `fabricItem` for a local path, or `fabricWorkspaceId` with an optional item GUID for published scope. Use paths accessible to the server. MCP authentication methods are `local`, `interactive` and `azurecli`; remote sources/targets require appropriate identity and permissions.
3. Read rule definitions, tests, severity, part scope and guidance. Resolve prompt-policy conflicts before affected work. Preserve approved source and tags; comma-separated tags match any exact value case-insensitively. Treat tool/authentication errors as execution limitations, not missing policy.
4. If no source exists or successful discovery leaves full or partial coverage gaps, suggest scanning the community index below. Do not silently replace approved sources. If no candidate is approved, report the gap instead of calling MCP without a source.

## Community starting points

1. Fetch `https://natvang.github.io/fab-inspector-rules-library/api/v1/index.json` and filter locally; do not upload project content. Require `schemaVersion: 1`, repository `NatVanG/fab-inspector-rules-library`, a 40-character hexadecimal `source.commitSha` and a `rules` array. Report fetch/parse/version errors rather than claiming no matches.
2. Filter entries by requested `itemTypes` and, if supplied, any exact case-insensitive requested tag. Missing item types are not a wildcard; review `none` API/workspace checks separately. Disclose disabled candidates without enabling them. Preserve the requested scope and report gaps.
3. For each distinct candidate source, fetch `https://raw.githubusercontent.com/{repository}/{commitSha}/rulesets/{rulesetPath}` at the index's SHA. Require a relative path without traversal and encode each path segment separately. Require a ruleset object with a `rules` array; locate candidates by zero-based `ruleIndex` and verify IDs when present. Report missing files, invalid indices and mismatches.
4. Review full definitions, warnings, parts, permissions and assumptions. Explain that a catalog URL includes the entire ruleset, not just index matches, and review other rules it could include. Obtain approval for source and scope; fixture-tested community examples do not establish production suitability. If the full ruleset is unsuitable, propose a reviewed local subset instead.
5. Reuse an appropriate workspace catalog, preserving existing entries and disabled settings and avoiding duplicate URLs. If none exists, use the established rules folder; otherwise propose a project-root `fab-inspector-rules` folder with `rules-catalog.json` at its root and obtain agreement before creating it. Resolve ambiguous project ownership first. Do not create an empty catalog when nothing matches.
6. Write valid JSON with this shape, substituting reviewed names and resolved URLs:

   ```json
   {
     "name": "Reviewed community starting rules",
     "ruleSets": [
       {
         "name": "<reviewed ruleset>",
         "type": "url",
         "path": "https://raw.githubusercontent.com/NatVanG/fab-inspector-rules-library/<index-sha>/rulesets/<encoded-path>"
       }
     ]
   }
   ```

7. Verify saved JSON and source resolution. With MCP available, rediscover using `rulesCatalogPath`, the original item scope and tags. Without MCP, report applicability as unverified even if scanning/review succeeded. Capture **Scope**, **Source**, **Revision**, **Tags**, **Approval**, **Constraints**, **Gaps**, and **Next action**; mark unknowns explicitly.

## Inspect actual artifacts

After authorized authoring, call MCP `inspect` with the actual `fabricItem`, exactly one approved rules source, unchanged tags, suitable authentication and `verbose: true`. Supply `fabricWorkspaceId` for published targets.

If MCP is unavailable, the separately installed CLI can inspect existing local artifacts:

```bash
fab-inspector -fabricitem "<actual-local-path>" -rulescatalog "<approved-local-catalog>" -authmethod local -formats "Console,JSON" -verbose true
```

Use `-rules` instead for a single rules file, never both. Add `-tags "<approved-tags>"` when filtered. Local authentication works only where rules/operators need no remote access. The CLI does not replace pre-creation MCP discovery. Verify intended rules and parts ran; report actual results, execution errors and missing coverage, not just the process exit code. Fix authorized failures and inspect again without weakening policy.
