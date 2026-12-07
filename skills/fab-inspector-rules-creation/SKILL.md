---
name: fab-inspector-rules-creation
description: "Create, explain, debug, and validate Fab Inspector JSONLogic rules for Microsoft Fabric items and API responses, including item scope, parts, operators, and pass/fail examples."
---

# Create Fab Inspector rules

Rules are deterministic tests, not a substitute for Fabric schema validation or organizational policy. Clarify the intended check, applicable item types, permitted data sources, and desired failure message before authoring.

1. Inspect representative item definitions and current Fab Inspector documentation. When available, use Fabric MCP documentation tools to ground item definitions and API contracts. If unavailable, work from supplied local examples and label schema/API assumptions unverified; do not invent paths or endpoints.
2. Write a JSON object with a `rules` array. Use unique, meaningful rule IDs and names, an actionable description, appropriate `itemType` and `part`, and a `test`. A test is `[logic, expected]` or `[logic, data, expected]`. Read the bundled [authoring guide](references/rules.md) for properties, selectors, data mapping, walkthroughs, output layout and validation. Read the bundled [operator reference](references/operators.md) for JSONLogic and custom operator signatures, result shapes and remote permissions. These references do not require network access or companion skills.
3. Prefer a deterministic result that identifies offending items with `[]` as the expected result when practical. The user's request to author or fix a rule authorizes the necessary local rule and fixture edits within that scope; do not ask for redundant permission. Obtain separate authorization for remediation changes to Fabric artifacts, policy changes beyond the request, or consequential remote operations. Do not silently disable or weaken an existing rule.
4. Create representative passing and failing inputs when feasible, respecting the user's project layout. Local Fabric item fixtures need correct type metadata and definitions. Follow `fab-inspector-inspection` if available, or the bundled guide's standalone instructions: run both against the rule with Fab Inspector MCP `inspect`, or use the CLI if MCP is unavailable, using `verbose: true` or `-verbose true`. Confirm the intended rule actually executed and that the passing and failing outcomes differ; zero results are missing coverage, not a pass.
5. For remote operators, explain needed authentication, permissions, target resources and side effects before execution. If live access or suitable fixtures are unavailable, report the rule or checks as unverified. Do not claim a live API rule was validated using only a local mock.

The included [CopyJob example](assets/copyjob-rule.json) and its [passing](assets/pass/Example.CopyJob/copyjob-content.json) and [failing](assets/fail/Example.CopyJob/copyjob-content.json) fixtures demonstrate local testing. Use absolute paths accessible to the server if invoking MCP. Do not copy fixture credentials or real workspace IDs into rule files.

For full and version-specific details see the [rules guide](https://github.com/NatVanG/fab-inspector/blob/main/docs/rules-guide.md), [operators overview](https://github.com/NatVanG/fab-inspector/blob/main/docs/operators-overview.md), and [examples index](https://github.com/NatVanG/fab-inspector/blob/main/docs/examples-index.md). The installed CLI may differ from documentation on `main`.

For additional rule examples, browse the [Fab Inspector rules library](https://github.com/NatVanG/fab-inspector-rules-library). Community rules are starting points to review and validate, not approved organizational policy.
