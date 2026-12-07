# Bundled operator reference

Use this with the [authoring guide](rules.md). Signatures below describe positional
JSON arrays; parameter names are explanatory, not named JSON arguments. A
single-argument operator usually accepts either the value or `[value]`.
Examples are expressions, not complete rule files unless stated otherwise.
Check installed-version behavior before relying on an operator's edge cases.

## Standard JSONLogic

| Operators | Form and behavior |
|---|---|
| `var` | `{"var": "a.b"}` or `{"var": ["a.b", default]}`; empty path returns current context. Array indices use dot notation. Missing values normally return null/default. |
| `missing` | `{"missing": ["a", "b"]}` returns missing property names. |
| `missing_some` | `{"missing_some": [minimum, ["a", "b"]]}` returns missing names when fewer than the minimum exist. |
| `==`, `!=` | Loose comparisons can coerce types. |
| `===`, `!==` | Strict comparisons; prefer for explicit type-sensitive checks. |
| `<`, `<=`, `>`, `>=` | Compare two values; `<` and `<=` also support `[lower, value, upper]`. |
| `!`, `!!` | Negation and conversion to boolean. |
| `and`, `or` | Short-circuit; return an operand, not necessarily a boolean. |
| `if`, `?:` | `[condition, then, else]`; `if` supports additional condition/result pairs and a final fallback. |
| `+`, `-`, `*`, `/`, `%` | Arithmetic. Unary `+` converts to a number; unary `-` negates. |
| `min`, `max` | Minimum/maximum of numeric operands. |
| `cat` | Concatenates strings. |
| `substr` | `[string, start, length?]`; negative positions count from the end, negative length omits trailing characters. |
| `in` | `[needle, haystack]`; membership in an array or substring containment in a string. |
| `merge` | Combines arrays; scalar operands become array members. |
| `map` | `[arrayExpression, projection]`; evaluates projection for each member. |
| `filter` | `[arrayExpression, predicate]`; retains matching members. |
| `reduce` | `[arrayExpression, reducer, initial]`; reducer uses `current` and `accumulator`. |
| `all`, `some`, `none` | `[arrayExpression, predicate]`; assert every, any or no matching member. JSONLogic `all` on an empty array is false; `none` on an empty array is true. |
| `log` | Diagnostic logging expression; not a substitute for asserting a result. |

JSONLogic falsy values include null, false, zero, empty strings and empty arrays.
The string `"0"` is truthy. Use an explicit presence/size assertion when absence
must fail. Within `map`, `filter` and quantifiers, `var` refers to each member,
not automatically the outer object. Use `query` or restructure the expression
when an outer value is needed.

```json
{
  "reduce": [
    { "var": "items" },
    { "+": [{ "var": "accumulator" }, { "var": "current.quantity" }] },
    0
  ]
}
```

## Navigation and variables

| Operator | Signature | Result |
|---|---|---|
| `part` | `[selector]` | Parsed part content; collection/regex matches may return arrays. `""` selects the current part. |
| `partinfo` | `[selector]` | Metadata object or array, not file content. |
| `query` | `[input, expression]` | Evaluates expression with input's result as the data context. |
| `path` | `[JSONPath]` | Array of matches using JsonPath.Net/RFC 9535-style syntax. |
| `drillvar` | `[path, default?]` | Nested value; `>` permits navigation into stringified JSON. Verify version-specific parsing. |
| `let` | `[bindingsObject, body]` | Body evaluated with named computed values available through `var`. |

```json
{ "query": [{ "part": "Report" }, { "var": "themeCollection.baseTheme.name" }] }
```

```json
{ "query": [{ "var": "response" }, { "path": "$.value[*].displayName" }] }
```

Do not feed an array-returning regex selector directly to an object-only `var`
path. Use `map`, `path`, or select a known array member.
`path` returning `["Batch"]` is different from scalar `"Batch"`.

`partinfo` uses lowercase metadata keys:

```json
{
  "filesystemname": "copyjob-content.json",
  "filesystempath": "C:\\project\\Example.CopyJob\\copyjob-content.json",
  "partfilesystemtype": "File",
  "filesize": 120,
  "filecount": 1
}
```

Do not assume `name`, `fileSize` or `isDirectory` aliases. Folder sizes/counts
aggregate descendants. Use `{ "partinfo": "" }` for current-part metadata.

In the current implementation, `let` bindings evaluate in declaration order;
later bindings can reference earlier ones. The body retains original object
properties, with bindings shadowing duplicate names. Older versions can differ;
nested `let` expressions make dependencies explicit when compatibility matters.

```json
{
  "let": [
    { "names": { "path": "$.items[*].name" } },
    {
      "let": [
        { "uniqueNames": { "distinct": [{ "var": "names" }] } },
        { "count": [{ "var": "uniqueNames" }] }
      ]
    }
  ]
}
```

Place an expensive API call in a binding outside a per-item `map`/`filter`
to avoid issuing that call once per member.

## Sets, strings and data

Set operators compare JSON values deeply and remove duplicates.

| Operator | Signature | Result |
|---|---|---|
| `diff` | `[leftArray, rightArray]` | Members of left absent from right. |
| `intersection`, `intersect` | `[leftArray, rightArray]` | Members common to both; `intersect` is an alias. |
| `union` | `[leftArray, rightArray]` | Members present in either. |
| `symdiff` | `[leftArray, rightArray]` | Members present in exactly one. |
| `equalsets` | `[leftArray, rightArray]` | Boolean membership equality, ignoring order/duplicates. |
| `strcontains` | `[string, regex]` | Integer regex match count, **not a boolean**. |
| `strsplit` | `[string, delimiter]` | Array of string segments. |
| `strjoin` | `[array, separator]` | Joined string. |
| `regexextract` | `[string, regex, groupIndex?]` | Array of matches; optional .NET capture-group index, default full match. |
| `tostring` | `[value]` | String representation. |
| `count` | `[array]` | Element count. |
| `torecord` | `[key1, value1, key2, value2, ...]` | Object; requires alternating key/value pairs. |
| `distinct` | `[array]` | Array with deep-equal duplicates removed. |
| `keys`, `values` | `[object]` | Property names or values as arrays. |
| `typeof` | `[value]` | `null`, `string`, `number`, `boolean`, `array` or `object` as a string. |
| `hasprop` | `[object, key]` | Boolean property existence; presence is different from a non-null value. |
| `isnullorempty` | `[value]` | Boolean falsiness check; also true for false and zero, not just null/empty strings. |
| `coalesce` | `[first, next, ...]` | First non-null result; does not replace false, zero or empty strings. |
| `slice` | `[array, start, end?]` | Subarray; end is exclusive, negative indices count from the end. |

```json
{ ">": [{ "strcontains": [{ "var": "description" }, "\\bTODO\\b"] }, 0] }
```

```json
{ "torecord": ["name", { "var": "name" }, "reason", "Missing description"] }
```

An empty failure array must not hide an empty source collection or missing
required values. Add a separate presence/count rule where needed.

## Files, time and layout

| Operator | Signature | Result and caveats |
|---|---|---|
| `filesize` | `[pathOrPartInfo]` | File/folder bytes. Supply a real filesystem path or one metadata object, not a regex string or array of parsed parts. |
| `filetextsearchcount` | `[pathOrPartInfo, regex]` | Match count in raw file content. |
| `fromyamlfile` | `[pathOrPartInfo]` | YAML parsed to JSON; multiple documents yield an array. |
| `now` | `[offset?, unit?]` | UTC ISO 8601 date/time; default unit days. Units: seconds, minutes, hours, days, months, years. |
| `datediff` | `[date1, date2, unit?]` | Numeric difference, positive when date2 is later. Units: seconds, minutes, hours, days (default). |
| `rectoverlap` | `[rectangles, margin?]` | Names of overlapping rectangles; optional pixel expansion margin defaults to zero. |

```json
{ "<=": [{ "filesize": [{ "partinfo": "" }] }, 1000000] }
```

```json
{ "filetextsearchcount": [{ "partinfo": "" }, "SELECT\\s+\\*"] }
```

```json
{ "datediff": [{ "var": "createdDate" }, { "now": [] }, "days"] }
```

Time-dependent rules are not reproducible with a moving clock; document the
reference time and boundary expectations or use fixed dates in fixtures.

Rectangles have `name`, `x`, `y`, `width`, `height`; geometry values should match
the engine's numeric requirements. Project the actual PBIR geometry into these
fields rather than passing entire visual definitions:

```json
{
  "rectoverlap": [
    [
      { "name": "A", "x": 0, "y": 0, "width": 20, "height": 20 },
      { "name": "B", "x": 10, "y": 10, "width": 20, "height": 20 }
    ],
    0
  ]
}
```

## Remote operators

All require authenticated inspection context, even when local artifacts are the
input. Never run them merely to explore an unknown endpoint or identity.
Verify contracts using available Fabric MCP `docs_item_definitions`,
`docs_platform_api_spec` and `docs_item_api_spec` tools, or supplied authoritative
documentation. Tool names vary by server. Missing documentation must be disclosed,
not compensated for by inventing endpoints.

### `apiget`

Form: `{"apiget": url}` or `{"apiget": [urlTemplate, parameter1, ...]}`.
Returns parsed Fabric/Power BI REST response JSON. Context tokens resolve from
inspection IDs; other placeholder values are positional in appearance order.
Parameter count must match the remaining placeholders.

```json
{
  "apiget": [
    "https://api.fabric.microsoft.com/v1/workspaces/{context-fabricworkspace}/items?type={type}&recursive={recursive}",
    "Lakehouse",
    "true"
  ]
}
```

Permissions/scopes depend on the endpoint. A list-items rule typically needs
workspace access and an appropriate workspace read scope; verify the exact
current endpoint requirements. Power BI service principal calls can additionally
require the tenant setting allowing service principals to use Power BI APIs.
Check pagination and collection completeness before asserting estate-wide results.

### `dfsget`

Form: `{"dfsget": [urlTemplate, parameter1, ...]}` or a simple URL string.
The URL must be HTTPS with a host ending in `.dfs.fabric.microsoft.com`.
Returns parsed JSON, or raw text when the body is not JSON.

```json
{
  "dfsget": [
    "https://onelake.dfs.fabric.microsoft.com/{context-fabricworkspace}/{context-fabricitem}/Files/{folder}/{file}",
    "Config",
    "settings.json"
  ]
}
```

Requires an Entra identity permitted to read the target OneLake item/path.
A text response cannot be queried as a JSON object without suitable parsing.

### `daxquery`

Form: `[query, workspaceId?, semanticModelId?, includeNulls?, impersonatedUserName?]`
or a simple query string. Omitted IDs use inspection workspace/item context;
`includeNulls` defaults to false. Optional impersonation affects RLS evaluation
and requires the corresponding authorization.

```json
{ "daxquery": "EVALUATE ROW(\"Count\", COUNTROWS('Sales'))" }
```

Returns the **ExecuteQueries response envelope**, not just scalar values.
Project its rows explicitly, for example with
`{"query": [responseExpression, {"path": "$.results[*].tables[*].rows[*]"}]}`.
Inspect actual column keys and API error fields before asserting results.

Requires semantic model Read and Build permissions, the tenant Execute Queries
setting, and suitable Dataset read scopes for delegated calls. Service principal
and RLS/SSO restrictions must be checked for the target model.

### `sqlquery`

Form: `[query, workspaceId?, lakehouseId?, refreshMetadata?, recreateTables?]`
or a simple query string. This targets a **Lakehouse SQL endpoint**, not an
arbitrary SQL database connection. Omitted IDs use inspection context.
Both booleans default to false; recreation is meaningful only with refresh.

```json
{ "sqlquery": "SELECT TOP (5) [Country] FROM [dbo].[Customers] FOR JSON PATH" }
```

The engine resolves the SQL endpoint through the Lakehouse REST API, queries with
ADO.NET and returns parsed JSON. It appends `FOR JSON PATH` if absent. Only
single SELECT-style queries are permitted; semicolons, SQL comments and
schema-changing statements are rejected. Do not work around these restrictions.

Requires Lakehouse read access/scopes for endpoint discovery and SQL object read
permissions. Refresh/recreation changes endpoint metadata and requires separate
authorization; leave both off for inspection-only checks.

### `scannerapi`

Form: `[workspaceIds, lineage?, datasourceDetails?, datasetSchema?,
datasetExpressions?, getArtifactUsers?]`.
The first operand is a GUID string, comma-separated GUIDs, or an array of GUIDs;
empty string uses inspection workspace context. Wrap multiple workspace IDs
as the first operand, not as separate positional flags:

```json
{ "scannerapi": [["<workspace-guid-1>", "<workspace-guid-2>"], true, true, true, true, false] }
```

```json
{ "scannerapi": "" }
```

Initiates an admin metadata scan with POST, polls status and GETs the result.
Returns the scan response JSON, not a list of item names. Polling can take about
five minutes; avoid `-parallel true`. This is not a simple GET-only operation.

Requires Fabric admin authorization or an appropriately configured service
principal for the admin scanner API. Delegated calls need suitable Tenant read
scopes; service-principal admin API settings and application-permission
restrictions differ from ordinary workspace API calls. Request only needed scan
flags and do not expose returned user/data-source metadata unnecessarily.

For every live operator, report target resources, identity/permission requirements,
side effects and verification status. A saved response can validate local
projection logic, but cannot prove the live call, permissions or full coverage.
