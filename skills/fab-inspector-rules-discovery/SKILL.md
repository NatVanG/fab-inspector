---
name: fab-inspector-rules-discovery
description: "Discover and interpret Fab Inspector rules for Microsoft Fabric item types, local artifacts or published items. Use to identify approved guardrails, find community-library candidates when local coverage is missing, create URL-based rules catalogs, or resolve prompt-policy conflicts before authoring or inspection."
---

# Discover applicable Fabric rules

Use Fab Inspector MCP `discover_rules` to retrieve approved rule definitions without executing checks or changing Fabric items. Fabric authoring tools and schema guidance do not establish approved policy.

1. Identify the intended item types or existing artifacts, target environment, requested tags, and the team's approved rules file or catalog. Check the workspace's configuration and existing rules/catalog folders; ask about an unknown approved source. Do not assume base report rules cover other types.
2. Select the source before calling MCP:
   - If an approved source exists, keep it and proceed to discovery.
   - If no source is available, suggest the community library as a starting point and follow [community discovery and catalog setup](references/community-library.md). Review candidates and obtain source/scope approval before creating or updating an active catalog. If no candidates are approved, report the gap; do not call MCP without a source.
3. If MCP is available, call `discover_rules` with exactly one of `rules` or `rulesCatalogPath`. For new items, use `fabricItemTypes`; for existing artifacts, use `fabricItem` or workspace scope as appropriate. Use server-accessible paths and suitable authentication. If successful discovery leaves full or partial coverage gaps, offer the community workflow for the uncovered scope without replacing approved policy. After an approved catalog update, rediscover with the original scope and tags. Tool/authentication errors are execution limitations, not missing coverage.
4. Read the returned definitions and metadata, not just rule names: consider severity, item types, part scope, inclusion reason, guidance, and the test's logic, data and expected value. Compare these constraints with the request. Explain any contradiction or ambiguity and obtain a resolution before proceeding with affected work. Do not silently disable rules, change policy, or reduce tags to avoid failures.
5. Return the handoff below to the user or calling workflow. Do not invoke the calling orchestration skill or start authoring/inspection as part of discovery. Recommend inspection of actual artifacts with the same approved source and tags as a next action; discovery alone is not proof of compliance.

If Fab Inspector MCP is unavailable, community index scanning and candidate review can still proceed, but label MCP applicability unverified. The CLI can inspect existing items but cannot replace pre-creation MCP discovery; identify that gap. Prefer local rules and authentication where supported. Never place tokens in prompts or configuration.

## Result handoff

Use these fields in a compact summary: **Scope** (item types/targets), **Source** (rules file/catalog), **Revision** (known revision or unknown), **Tags** (filter or none), **Approval** (approved, proposed or unresolved), **Constraints** (relevant rules/conflicts), **Gaps** (uncovered scope and unexecuted checks), and **Next action**. Record unknowns explicitly; do not infer approval or successful execution.

Read [MCP discovery workflow](references/mcp.md) for arguments, examples and failure handling.
