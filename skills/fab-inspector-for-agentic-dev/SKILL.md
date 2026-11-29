---
name: fab-inspector-for-agentic-dev
description: "Apply approved Fab Inspector guardrails when creating or modifying Microsoft Fabric items: discover applicable rules before authoring and inspect actual artifacts afterward."
---

# Guardrail-first Fabric development

The development agent orchestrates this workflow. Fab Inspector discovers rules and executes checks; Fabric development tools create or change items. Skills for Fabric and Fabric MCP can supply complementary authoring and schema guidance, but neither establishes approved policy.

1. Identify intended item types, target environment, and the team's approved rules file or catalog. If the source is unknown, ask for it; do not assume base report rules cover other types.
2. Call Fab Inspector MCP `discover_rules` with exactly one of `rules` or `rulesCatalogPath`. For new items, use `fabricItemTypes`; for existing artifacts, use `fabricItem` or workspace scope as appropriate. Record the selected tags and source.
3. Read the returned rule definitions and metadata, not just their names. Compare them with the request. Explain any contradiction or ambiguity and obtain a resolution before proceeding with affected work. Do not silently disable rules, change policy, or reduce tags to avoid failures.
4. Create or update items using the available development tools, then follow `fab-inspector-inspection` if available: call `inspect` on actual local paths or workspace item IDs with the same approved rules source and tags. Set `verbose: true` to see passing and failing checks.
5. Correct failures where authorized and inspect again. Report tested items, rule source, tags, outcomes, and any failures, missing coverage or unexecuted checks. An empty result, authentication error, or discovery alone is not proof of compliance.

For local work, use local rules and authentication where all checks support it. If Fab Inspector MCP is unavailable, the CLI can run an inspection of existing items, but cannot replace pre-creation MCP discovery; identify that gap. If Fabric MCP or Skills for Fabric is unavailable, use trustworthy local definitions and other available tools, clearly identify unverified schema assumptions, and block only work that needs the missing capability.

Read [MCP workflow](references/mcp.md) for argument examples and failure handling. Never place tokens in prompts or configuration. Request authorization before consequential Fabric changes.
