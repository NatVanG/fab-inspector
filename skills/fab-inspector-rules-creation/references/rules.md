# Rule authoring reference

## Rule structure

```json
{
  "rules": [{
    "id": "CHECK_COPYJOB_JOBMODE",
    "name": "CopyJob uses Batch mode",
    "description": "Set the CopyJob jobMode to Batch.",
    "itemType": "CopyJob",
    "part": "copyjob-content.json",
    "test": [{ "var": "properties.jobMode" }, "Batch"]
  }]
}
```

`itemType` selects the Fabric type; `*` is cross-item, `json` targets JSON metadata, and `none` is used for rules without item files. Multiple types can be separated by `|`. `part` selects a file by regex or a supported abstraction such as report `Pages` or semantic-model `Tables`; each match is evaluated separately. File paths in part regexes use `:` as the normalized directory separator. Verify selectors against the actual target and installed version.

`test` has exactly two members `[logic, expected]` or three `[logic, data, expected]`. JSONLogic `var`, `map`, `filter` and comparison operators can be combined with Fab Inspector operators. Use data to supply reusable constants. Use `let` for reusable computed values, such as a remote API response, rather than repeatedly executing it.

## Operator families

- `part`, `partinfo`, `query`, and `path` navigate item content and metadata.
- Set, string, file and data operators help project deterministic failures; see [Ric operators](https://github.com/NatVanG/fab-inspector/blob/main/docs/ric-operators.md).
- `apiget`, `dfsget`, `daxquery`, `sqlquery`, and `scannerapi` access remote resources and need appropriate credentials and permissions. Consult the [Fab Inspector operators](https://github.com/NatVanG/fab-inspector/blob/main/docs/fabinspector-operators.md) for current signatures and restrictions.

Use the installed version's implementation and docs to resolve discrepancies. JSON files cannot contain comments or trailing commas. An editor schema is useful only if it matches the installed engine; do not assume an old harness schema is authoritative.

## Exercise the bundled example

Run from the skill directory with Fab Inspector installed:

```bash
fab-inspector -fabricitem "assets/pass" -rules "assets/copyjob-rule.json" -formats Console -verbose true
fab-inspector -fabricitem "assets/fail" -rules "assets/copyjob-rule.json" -formats Console -verbose true
```

The same rule must execute and pass in the first run and fail in the second. Inspect the results, not just the command exit status. These small fixtures demonstrate the inspector's expected input shape; they are not a full Fabric item-definition schema.
