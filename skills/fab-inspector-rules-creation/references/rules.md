# Rule authoring reference

This guide and the [operator reference](operators.md) are bundled with the skill.
They cover authoring without fetching external documentation. Fabric item schemas,
live API contracts and installed-engine differences still require verification.

## Contents

- [Definition grounding and companion skills](#definition-grounding-and-companion-skills)
- [Configuration-gap review](#configuration-gap-review)
- [Rule file and properties](#rule-file-and-properties)
- [Scope and part selection](#scope-and-part-selection)
- [Selectors and exposed structures](#selectors-and-exposed-structures)
- [Tests, data mapping and expected results](#tests-data-mapping-and-expected-results)
- [Progressive authoring examples](#progressive-authoring-examples)
- [Output layout and provenance](#output-layout-and-provenance)
- [Standalone validation](#standalone-validation)

## Definition grounding and companion skills

Separate three questions: what the artifact contains, what Fabric permits, and
what the organization requires. Actual definitions establish observed state;
applicable published contracts establish format/property semantics; approved
rules establish organizational policy. A generated artifact, skill template, or
companion's assurance does not establish correctness or approval.

1. Identify the exact metadata item type, definition format/version, and relevant
   parts from representative artifacts. Distinguish decoded API definition parts
   from Git files and creation-only request properties. A creation payload is not
   evidence that the same property is available in an exported definition.
2. Check the installed skill catalog for appropriate Fabric capabilities and load
   the applicable skill using its advertised invocation name, including any
   required namespace. Read only the relevant references and reuse evidence for
   the same target/version. Do not assume a plugin version, filesystem location,
   tool prefix, or item coverage from its product name.
3. Use the skill to locate and interpret authoritative definitions, not to
   replace them. Verify relevant paths, allowed values, and omission behavior
   against the applicable [published item schemas](https://github.com/microsoft/json-schemas/tree/main/fabric/item)
   and/or Microsoft Learn definition/API documentation. Verify schema-directory
   mappings, versions and referenced schemas; coverage may be partial, and TMDL,
   SQL, YAML, and notebook content are not necessarily represented by JSON schemas.
4. When a companion is absent or lacks the specific part/version, consult those
   sources directly using available schema access and installed Microsoft Learn
   search/fetch tools. Fabric MCP documentation tools are also useful when
   available; discover their actual names rather than assuming a server prefix.
   No companion installation, authentication change, or live item access is
   authorized merely to fill a documentation gap.
5. If authoritative access is unavailable, use suitable supplied definitions or
   schemas and state their provenance and remaining uncertainty. Essential
   missing/conflicting evidence blocks the affected check, not unrelated work.
   Never invent property paths, defaults, endpoints, or model objects.
6. Translate the grounded requirement into this engine's `itemType`, `part`,
   exposed values, and JSONLogic. Fabric skills do not define Fab Inspector
   selectors, operator signatures, or inspection results.

Use capability-based routing hints, not a fixed item-type inventory:

| Knowledge needed | Capability to look for at runtime | Boundary |
|---|---|---|
| Definition/part structure for the target item | A read-oriented skill that can inspect that item's actual definition format/version | Definition reads do not imply write authorization or policy approval. |
| Semantic model details and DAX derivation | A semantic-model metadata capability; optionally `fabriciq` for business-query drafting | Model metadata is distinct from report layout; see [query grounding](operators.md#schema-grounded-query-authoring). |
| Lakehouse SQL endpoint schema and read-only query support | `sqldw-cli` (or equivalent read-only endpoint guidance) | Keep to schema/read checks; do not adopt DDL/DML workflows. |
| SQL database-specific schema guidance | `sqldb-cli` (or equivalent) | SQL schema coverage is not complete item-definition coverage. |

Resolve exact skill/tool names from the installed catalog in the current
session. Do not assume a capability is installed from product naming alone.

If a companion's workflow would require out-of-scope writes, do not enter it.
Use read-only references or published contracts instead. Rule creation never
authorizes deploying an item, editing model metadata, or changing policy just
because a companion's authoring mode expects a terminal write.

## Configuration-gap review

Offer this review before performing it: ask whether the user wants a review of
relevant defaults/configuration gaps, noting that existing Fab Inspector rules
may already cover them. Reuse an explicit request or prior answer for the current
scope; do not ask repeatedly. If declined or unanswered, skip the review and
continue the requested rule work without treating it as blocked. Grounding and
validating the requested check are still required.

If accepted, consider existing approved rules supplied or available within the
authorized scope, and focus on uncovered or uncertain settings instead of
duplicating checks. If existing coverage cannot be established, disclose that
limit rather than claiming a gap. Keep the review bounded to relevant item types
and settings. Ordinary item development continues discovering and inspecting
against existing approved rules; it does not automatically invoke this review.

- Identify material omitted, inherited, dynamically resolved, or template-chosen
  configuration. Distinguish a missing part/property from explicit null, false,
  zero, and an empty collection. Do not enumerate every optional schema field or
  assume every omission needs a rule.
- Establish documented behavior for the applicable format/API/version.
  Distinguish platform omission behavior, UI defaults, and values explicitly
  chosen by a skill example. JSON Schema `default` is an annotation, not proof
  that a validator or service inserts it. If effective state depends on workspace
  settings, expressions, execution overrides, or inaccessible live state, mark it
  unknown unless authorized evidence resolves it.
- An export may materialize defaults; it cannot always prove whether the author
  explicitly selected a value. Separate a policy about effective values from one
  requiring explicit serialized configuration, and disclose observability limits.
- Separate violations of existing approved requirements from new policy
  opportunities. Proactively suggest meaningful preferences and trade-offs, but
  ask for an organizational decision before treating them as requirements.
  Platform validity does not establish team compliance; an unapproved preference
  does not establish noncompliance.
- Do not silently change a rule's meaning, approved source, tags, or exception
  scope to make an item pass. A requested rule fix with an established requirement
  need not wait for decisions on supplemental proposals. Do not automatically
  activate a proposed rule/catalog or remediate actual artifacts.

When meaningful decisions exist, return a compact table with **setting/part/path**,
**observed state**, **documented behavior/source**, **approved requirement or
proposed preference**, **trade-off**, **approval status**, and **verification
method**. Record unknowns and evidence versions explicitly. If no material
decisions are identified, say so without inventing gaps or claiming exhaustive
coverage.

Use these generic prompts to structure bounded review discussions:

| Question | Technical evidence to verify | Output to record |
|---|---|---|
| Is this setting omitted, inherited, template-selected, or explicitly set? | Actual part/path presence, source contract version, and any runtime dependency outside exported definitions. | Observed state plus confidence/coverage limits. |
| What does the platform contract say if omitted? | Applicable schema/Learn/API text for the exact part/version. | Documented omission behavior and citation. |
| Is this already covered by approved rules? | Existing approved rule IDs, tags, and scope. | Covered vs uncovered status for the current request. |
| Is the proposal a required guardrail or a preference? | Approval status, owner, and exception process. | Approved requirement vs proposal with trade-offs. |
| Can this be validated locally, remotely, or only heuristically? | Available parts, authorized live evidence, operator/tool constraints. | Validation method and any unverified remainder. |

Illustrative only (not default policy): an Eventstream retention decision can
verify optional `eventstreamProperties.json` plus documented default behavior,
then separate "effective retention value" policy from "must be explicitly set"
policy if observability differs.

Recheck examples against the target's contracts and installed references. These
are candidate checks, not findings about artifacts that have not been inspected.

Once scope and values are approved, encode only those decisions. Prefer local
part inspection for serialized settings; use separately authorized API/query
checks for effective state unavailable locally. Report unsupported checks rather
than promising enforcement. Test the agreed pass/fail condition and relevant
missing/omitted cases. Check nested activities where applicable, and ensure an
absent part does not evade the rule by matching zero parts.

## Rule file and properties

The following CopyJob check is an example of a Fab Inspector rule, not a required
rule or a general policy for Fabric items. Adapt the scope and assertion to the
item type and requirement you are validating.

```json
{
  "rules": [{
    "id": "CHECK_COPYJOB_JOBMODE",
    "name": "CopyJob uses Batch mode",
    "description": "Set the CopyJob jobMode to Batch.",
    "logType": "error",
    "tags": ["governance"],
    "itemType": "CopyJob",
    "part": "copyjob-content\\.json$",
    "test": [{ "var": "properties.jobMode" }, "Batch"]
  }]
}
```

| Property | Meaning and authoring guidance |
|---|---|
| `id` | Use a unique, meaningful string for result identification and CI checks. |
| `name` | Required human-readable rule name. |
| `description` | Explain the returned failures and the specific corrective action. |
| `itemType` | Set explicitly. Omitting it selects the engine's legacy report default, not all Fabric items. |
| `part` | Optional selector; each matched part receives a separate test result. |
| `test` | Required two- or three-member array described below. |
| `tags` | Optional string array. Inspection tag filters match any requested tag, case-insensitively. |
| `logType` | `error` or `warning`; omitted severity defaults to warning. |
| `disabled` | Defaults to `false`; `true` skips execution. Never disable a rule to make a test pass. |
| `pathErrorWhenNoMatch` | Defaults to `false`. Requests errors for unresolved data pointers and some missing-part cases. Empty selector arrays can still yield no results; this is not a coverage guarantee. |
| `applyPatch` | Defaults to `false`. Enables an existing patch on failed tests; this can write artifact files. |
| `patch` | Legacy auto-fix configuration. Keep inspection-only guidance explicit: this skill does not cover patch-authoring workflows. |

Use strict JSON: no comments, trailing commas or duplicate property names.
A `$schema` editor reference is optional and must point to an available schema
matching the installed engine. If your repository has root `schema/` files, use
that location consistently (for example `schema/fab-inspector-rules.schema.json`
or a correct relative path from the rule file). This skill does not bundle a
complete Fabric item schema. Do not treat editor validation as proof that a
rule executed.

## Scope and part selection

Local item discovery uses `.platform` metadata, not just the folder suffix:

```json
{ "metadata": { "type": "CopyJob" } }
```

This minimal metadata helps inspection discover a fixture. It does not establish
that the fixture is deployable or satisfies the full Fabric definition contract.

| `itemType` | Scope |
|---|---|
| `Report` | PBIR report with Report-specific selectors. |
| `SemanticModel` | Semantic model with TMDL-specific selectors. |
| `CopyJob`, `Lakehouse`, `DataPipeline`, `VariableLibrary`, `Dataflow`, `SQLDatabase`, `Warehouse`, `Notebook`, `Environment` | Examples of Fabric types; verify exact metadata type spelling on the target. |
| `*` | Cross-item query over the inspection root. Use this for root-level aggregation with explicitly bounded applicability. |
| `DataPipeline|VariableLibrary` | Runs the rule independently for each matching item type; this does not create an inspection-root aggregate context. Use the property spelling `itemType`. |
| `json` | JSON metadata inspection. |
| `none` | No item-type dependency; suitable for literal/expression tests and API-only checks. |

`part` as a **rule property** iterates matches. `{ "part": ... }` inside logic
retrieves content in one test. Use the property for per-page/per-file results;
use the operator to compare several parts or return one aggregate failure list.
`{ "part": "" }` returns the current iterator part.

Regex selectors use `:` for normalized directory separators and are
case-insensitive. Escape literal dots and anchor the end for exact filenames:

```json
{ "part": "copyjob-content\\.json$" }
```

```json
{ "part": "folder1:.*:copyjob-content\\.json$" }
```

```json
{ "part": "\\.pq$" }
```

```json
{ "part": "\\.sql$" }
```

The first two JSON objects illustrate selectors, not complete rules. Folder
regexes can also match folders; inspect actual match/result shapes before using
them as JSON input.

### Report selectors

Reserved names are case-sensitive. Collection selectors return arrays inside
logic and iterate elements when used as the rule property.

| Selector | Target |
|---|---|
| `Report` | `report.json`. |
| `ReportExtensions` | Optional `reportExtensions.json`. |
| `Version` | `version.json`. |
| `PagesHeader` | `pages.json` collection header. |
| `Pages` | `page.json` files under the current part's folder context. |
| `Visuals`, `MobileVisuals`, `Bookmarks` | Corresponding `visual.json`, `mobile.json`, `bookmark.json` files in the current folder context. |
| `AllVisuals`, `AllMobileVisuals`, `AllBookmarks` | Corresponding files across the report root. |
| `BookmarksHeader` | Optional `bookmarks.json` collection header. |

At the report root, `Pages` retrieves all pages. Do not assume an `AllPages`
alias exists in every version. Likewise, do not use old `*.page.json` filename
examples without checking the actual PBIR layout.

### Semantic model selectors

| Selector | Target |
|---|---|
| `Definition` | `definition.pbism`. |
| `Database`, `Expressions`, `Model`, `Relationships`, `DataSources`, `Functions` | Correspondingly named `.tmdl` file under `definition`. |
| `Tables`, `Cultures`, `Roles`, `Perspectives` | `.tmdl` files in the corresponding folder, scoped to the current context. |

TMDL model properties are not exposed as structured JSON for rule evaluation. Only TMDL text files content and their filesystem metadata are available for inspection.

## Tests, data mapping and expected results

`test` is exactly `[logic, expected]` or `[logic, data, expected]`.
The result is compared using JSON equivalence: strings, numbers, booleans,
arrays, objects and null are not interchangeable. Array order matters; use
`equalsets` for order-independent membership.

With two members, the current part is the data context. An empty data object
in a three-member test also keeps that context. A nonempty data object creates
named bindings rather than merging all item properties into the context:

```json
[
  { "in": [{ "var": "mode" }, { "var": "allowedModes" }] },
  { "mode": "/properties/jobMode", "allowedModes": ["Batch"] },
  true
]
```

- A top-level mapping string beginning with `/` is resolved as a JSON Pointer
  against the current part. Use `/array/0/name` for an array member; JSON Pointer
  escapes `~` as `~0` and `/` as `~1`.
- `"."` maps the whole current part, for example `{ "item": "." }`.
- Other values are constants. Mapping objects are not evaluated as JSONLogic.
  Put computed bindings in `let` in the logic instead.
- A top-level literal string beginning with `/` would be interpreted as a pointer;
  wrap constants appropriately or build them in logic.
- Missing pointers may leave the named binding absent. Do not let a null/default
  value hide missing required data.
- Inside logic, `var` uses dot notation: `"properties.jobMode"`, `"items.0.name"`.
  `{ "var": "" }` accesses the current data context.

Prefer `filter` plus `map` to return identifying names, paths or records with
expected `[]`. A boolean assertion is appropriate for a single scalar, but it
usually provides less diagnostic information.

## Progressive authoring examples

The following fragments are test arrays unless a complete rule is shown.
Expression-only tests belong in an explicitly scoped `itemType: "none"` rule.

### Read the current item and iterate parts

Use `{ "var": "" }` to explore a supplied part, but replace an exploratory
expected value with the real assertion before publishing a rule.

```json
{
  "id": "PAGE_NAME",
  "name": "Page has the agreed display name",
  "description": "Rename this page to Overview.",
  "itemType": "Report",
  "part": "Pages",
  "test": [{ "var": "displayName" }, "Overview"]
}
```

This intentionally asserts the same name on every page; use it only when that
is the actual requirement, not as a general report naming policy.

### Aggregate parts and identify failures

```json
{
  "id": "MEANINGFUL_VISIBLE_PAGE_NAMES",
  "name": "Visible pages have meaningful names",
  "description": "Rename the returned visible pages instead of retaining default Page N names.",
  "itemType": "Report",
  "test": [
    {
      "map": [
        {
          "filter": [
            { "part": "Pages" },
            {
              "and": [
                { ">": [{ "strcontains": [{ "var": "displayName" }, "^Page [1-9][0-9]*$"] }, 0] },
                { "!=": [{ "var": "visibility" }, "HiddenInViewMode"] }
              ]
            }
          ]
        },
        { "var": "displayName" }
      ]
    },
    []
  ]
}
```

This example assumes those PBIR properties exist; verify them on representative
definitions. Empty input is a coverage question, not evidence of good naming.

### Inspect Fabric items beyond reports

Fab Inspector can inspect Fabric items other than reports. Set `itemType` to
the target Fabric item type, select the relevant definition file with `part`,
and write tests against properties exposed by that definition.

### Compare across item types

```json
{
  "id": "PIPELINE_LIBRARY_REFERENCES_QUALIFIED",
  "name": "Pipeline variable references resolve to the right library owner/name",
  "description": "Fix returned pipeline variable references or add matching entries in the intended VariableLibrary owner/name scope.",
  "itemType": "*",
  "test": [
    {
      "diff": [
        {
          "query": [
            { "part": "pipeline-content\\.json$" },
            { "path": "$[*].pipeline.properties.libraryVariables[*].qualifiedId" }
          ]
        },
        {
          "query": [
            { "part": "variables\\.json$" },
            { "path": "$[*].library.variables[*].qualifiedId" }
          ]
        }
      ]
    },
    []
  ]
}
```

These are illustrative payload paths, not a certified pipeline/library schema.
Resolve the qualified identity key from runtime evidence and authoritative
contracts for the target definitions; do not rely on names-only matching.
The packaged qualified-reference fixtures use synthetic normalized records to
exercise engine behavior; they are not deployable Fabric definitions or proof
that Fab Inspector parses every source format into these fields.

Do not treat an empty evaluated difference as coverage. Add explicit required
presence checks for the expected parts and expected target item coverage. A
missing part or unmatched iterator can still yield no result even when
`pathErrorWhenNoMatch: true`.

Example required-presence assertion at item scope:

```json
{
  "id": "PIPELINE_CONTENT_PART_PRESENT",
  "itemType": "DataPipeline",
  "test": [{ ">": [{ "count": [{ "part": "pipeline-content\\.json$" }] }, 0] }, true]
}
```

For root-wide checks, add a separate `itemType: "*"` rule that counts expected
target items and fails when required item types are missing from the inspected
scope.

### Bind a remote response once

```json
{
  "id": "NO_ITEMS_WITHOUT_DESCRIPTIONS",
  "name": "Workspace items have descriptions",
  "description": "Add descriptions to the returned workspace item IDs.",
  "itemType": "none",
  "test": [
    {
      "let": [
        {
          "response": { "apiget": "https://api.fabric.microsoft.com/v1/workspaces/{context-fabricworkspace}/items" }
        },
        {
          "map": [
            { "filter": [{ "var": "response.value" }, { "isnullorempty": [{ "var": "description" }] }] },
            { "var": "id" }
          ]
        }
      ]
    },
    []
  ]
}
```

Verify the endpoint, permissions, response shape and pagination behavior for the
installed version. Do not assume a collection response covers every page.
The operator reference includes DAX, SQL, DFS and scanner examples and caveats.
An empty response cannot prove that all requested resources were checked.

## Output layout and provenance

Reuse the user's existing rules/fixture layout. When there is none, use
`fab-inspector-rules/<rule-name>/` containing:

```text
rule.json
README.md
examples/
  pass/
    Example.CopyJob/
      .platform
      copyjob-content.json
  fail/
    Example.CopyJob/
      .platform
      copyjob-content.json
```

For API checks, label saved response fixtures as mocks, not deployable Fabric
items. Include a separate expression test that evaluates the mock data when
useful; it does not validate authentication or the live operator call.

The README should contain the requirement or sanitized original prompt, purpose,
scope, concise design rationale, relevant schema/API assumptions, commands,
expected pass/fail results and actual verification status. Record model/client
and tools only when known; do not invent model identity or request private
reasoning traces. Do not include credentials or sensitive prompt data.
Existing outputs are not authoritative policy or schema; reuse only reviewed,
applicable examples rather than blindly copying previously generated rules.
Record each requirement's owner and approval reference, applicability, technical
evidence/version, prerequisites, and whether it is approved or proposed. Record
exception scope/expiry when applicable and review/retirement criteria. Keep mock
projection tests, live schema discovery, and live Fab Inspector execution
evidence distinct.

For the handoff, reuse these fields: **Scope**, **Source**, **Revision**, **Tags**,
**Approval**, **Constraints**, **Gaps**, and **Next action**. Within them, connect
each agreed requirement to its rule ID, evidence/version, prerequisites, and
validation outcome. Record exception scope/expiry when applicable and the
review/retirement criterion. These are report-level details, not executable
rule properties.

Assess feasibility in the handoff: local definition check, authorized live
metadata, runtime/data evidence, or advisory heuristic. State completeness
limits. A static configuration check does not establish measured performance or
effective access-control assurance. Isolated candidate validation is allowed
without classifying the rule as approved or modifying/activating an active
rules source.

## Standalone validation and authentication

Install the CLI separately; this skill does not install it or configure MCP.
The bundled [copyjob-rule.json](../assets/copyjob-rule.json) is only an example
of a Fab Inspector rule: it checks whether a CopyJob uses Batch mode. The commands
below demonstrate validation with that example;
for your own rules, replace the rule and fixture paths with your own inputs.
Run these Bash examples from the skill directory:

```bash
fab-inspector -fabricitem "assets/pass" -rules "assets/copyjob-rule.json" -formats Console -verbose true
fab-inspector -fabricitem "assets/fail" -rules "assets/copyjob-rule.json" -formats Console -verbose true
```

The example CopyJob rule must execute once in each run,
passing first and failing second.
The CLI still requires a valid target even for `none` rules, although such rules
can use literal/supplied data rather than that target's item definitions.
For a new rule, use fixtures that differ in the
relevant condition and confirm the same rule ID actually executes on both.

Equivalent MCP arguments for a local passing fixture:

```json
{
  "fabricItem": "C:\\project\\fab-inspector-rules\\copyjob-mode\\examples\\pass",
  "rules": "C:\\project\\fab-inspector-rules\\copyjob-mode\\rule.json",
  "authMethod": "local",
  "verbose": true
}
```

Run again with `fabricItem` pointing to the failing fixture. Paths must be
absolute and accessible to the MCP server. Use the actual exposed tool schema:
provide exactly one of `rules` or `rulesCatalogPath`. `fabricItem` is required
by MCP; for item-independent rules use an empty string if supported by the
installed tool. Do not replace a local fixture path with an empty string merely
because a remote operator is present.

For authorized live execution, prefer an existing identity. If Azure CLI login
is needed, ask the user to run `az login` and wait for confirmation; never
collect tokens or secrets in chat. MCP uses `authMethod: "azurecli"`; the CLI
uses `-authmethod azurecli`. MCP also supports `local` and `interactive`; the
CLI has additional service-identity options.

| Context | CLI | MCP |
|---|---|---|
| Workspace ID | `-fabricworkspace "<workspace-guid>"` | `fabricWorkspaceId` |
| Item ID or local path | `-fabricitem "<item-guid-or-path>"` | `fabricItem` |
| Workspace URL token | `{context-fabricworkspace}` | Resolved from workspace context. |
| Item URL token | `{context-fabricitem}` | Resolved from item context. |

Ask for needed target IDs, not guessed IDs. DAX and SQL simple forms use
workspace/item context even without literal placeholders in the rule text.
For workspace-wide CLI inspection omit `-fabricitem`; for item-scoped inspection
provide the GUID. Do not pass a local folder as the semantic model/lakehouse ID.

```bash
fab-inspector -rules "rule.json" -fabricworkspace "<workspace-guid>" -authmethod azurecli -formats Console -verbose true
```

```bash
fab-inspector -rules "rule.json" -fabricworkspace "<workspace-guid>" -fabricitem "<item-guid>" -authmethod azurecli -formats Console -verbose true
```

Avoid remote parallel fan-out while validating. Scanner requests poll and may
take minutes. SQL metadata refresh and patches have side effects that require
separate authorization.

Check rule IDs, match counts, actual/expected values and execution messages, not
just exit status or summary severity counts. Some versions count results by rule
severity even when they pass; inspect each result's pass/fail outcome.
Check disabled rules, tag filters, type metadata, selectors,
data mapping and auth failures when results are absent or unexpected. Missing
tools or live access mean the corresponding checks are unverified.