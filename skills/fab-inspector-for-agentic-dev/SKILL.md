---
name: fab-inspector-for-agentic-dev
description: "Apply approved Fab Inspector guardrails when creating or modifying Microsoft Fabric items: discover applicable rules before authoring and inspect actual artifacts afterward."
---

# Guardrail-first Fabric development

The development agent orchestrates this workflow. Fab Inspector discovers rules and executes checks; Fabric development tools create or change items. Skills for Fabric and Fabric MCP can supply complementary authoring and schema guidance, but neither establishes approved policy.

1. If installed, follow `fab-inspector-rules-discovery` to identify applicable guardrails and consume its result handoff, then resume this workflow. Otherwise follow the bundled [standalone workflow](references/standalone.md), including source selection, community suggestions for missing coverage, and MCP/CLI limitations. Never silently replace approved policy.
2. Resolve any contradiction or ambiguity between the request and discovered constraints before proceeding with affected work. Do not silently disable rules, change policy, or reduce tags to avoid failures.
3. Create or update items using the available development tools, then follow `fab-inspector-inspection` if available: call `inspect` on actual local paths or workspace item IDs with the same approved rules source and tags. Set `verbose: true` to see passing and failing checks.
4. Correct failures where authorized and inspect again. Report outcomes and failures alongside the result fields **Scope**, **Source**, **Revision**, **Tags**, **Approval**, **Constraints**, **Gaps**, and **Next action**. Carry forward discovery values; update them only for authorized changes and mark unknowns explicitly. An empty result, authentication error, or discovery alone is not proof of compliance.

For local work, use local rules and authentication where all checks support it. If Fab Inspector MCP is unavailable, the CLI can run an inspection of existing items, but cannot replace pre-creation MCP discovery; identify that gap. If Fabric MCP or Skills for Fabric is unavailable, use trustworthy local definitions and other available tools, clearly identify unverified schema assumptions, and block only work that needs the missing capability.

Never place tokens in prompts or configuration. Request authorization before consequential Fabric changes.
