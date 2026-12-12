# CLI inspection details

## Rules and targets

`-rules` accepts a local JSON file, an anonymous direct HTTPS `.json` URL, or an authenticated OneLake DFS URL. Generic HTTPS rules downloads reject URL credentials and query strings; use trusted sources. `-rulescatalog` accepts a local or authenticated OneLake catalog, not a generic HTTPS catalog. Supply exactly one. A catalog can reference multiple rulesets.

For workspace inspection, `-fabricworkspace` is a workspace GUID; an optional `-fabricitem` is an item GUID. Without a workspace, `-fabricitem` identifies a local item or parent folder. PBIR-legacy and PBIX are not supported as report inputs. `-pbip` and `-pbipreport` are deprecated.

## Authentication

- `local`: local files without remote operations.
- `interactive`: browser sign-in.
- `azurecli`: an existing `az login`; `-tenantid` can select the tenant.
- `clientsecret`, `certificate`, `federatedtoken`, and `managedidentity`: supported CLI authentication for appropriate environments. Use approved secret storage or workload identity rather than embedding secrets in commands, logs or files. The MCP tools do not expose these additional methods.

Validate tenant, workload permissions and access to rules and target items independently. Never paste tokens into agent prompts. A GitHub Actions OIDC request token is not itself a federated identity token; follow the CI provider's OIDC exchange instructions.

## Output and troubleshooting

`-formats` supports `Console`, `JSON`, `HTML`, `PNG`, `ADO`, and `GitHub`. `ADO` is exclusive; GitHub annotations can be combined with other outputs. `-verbose true` includes passing results. `-output` selects a local directory or authenticated OneLake location; `-overwriteoutput` defaults to false. `-parallel true` can increase remote throttling; avoid it with long-running `scannerapi` polling.

Check `fab-inspector -help`, installed version, exact rules source, target paths, item types, `part` selectors, tags, permissions, and output location. If no rules or parts match, say coverage is missing rather than claiming success. Never narrow tags or disable rules just to make a run pass.
