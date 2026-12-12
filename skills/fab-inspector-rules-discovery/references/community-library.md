# Community discovery and workspace catalogs

Use the [community library's discovery contract](https://github.com/NatVanG/fab-inspector-rules-library#discovery-index-for-agents) when local rules do not cover the requested scope. Explain that community rules are reviewable starting points, not organizational policy or proof of compliance. Keep existing approved sources and the requested tags unchanged.

## Scan the index

1. Fetch `https://natvang.github.io/fab-inspector-rules-library/api/v1/index.json`. Download and filter this static JSON locally; it is not a search endpoint. Do not send workspace artifacts, code or credentials to the library.
2. Require `schemaVersion: 1`, `source.repository: "NatVanG/fab-inspector-rules-library"`, a 40-character hexadecimal `source.commitSha`, and a `rules` array. Record the repository and SHA. Report fetch, parse, invalid-metadata or unsupported-version errors as discovery failures, not zero matches. Do not invent results or silently switch revisions.
3. Match entries whose `itemTypes` array contains a requested item type. If tags were specified, also require an exact, case-insensitive match for any requested comma-separated tag, as MCP does. With no tag filter, retain all item-type matches. Apply any requested name, description or ID search locally as an additional filter. Do not broaden tags to manufacture coverage.
4. Do not treat an empty `itemTypes` array as a wildcard. Report missing item-type coverage. Entries with item type `none` can describe API/workspace checks; review their scope separately rather than automatically including them in item-type matches.
5. Separate enabled candidates from entries with `disabled: true`; disclose relevant disabled entries without enabling them. An empty match list is a coverage limitation, not evidence that no applicable rule exists. If nothing matches, report the gap rather than creating an empty catalog.

The index contains metadata, not rule expressions. Each entry supplies `id` (possibly null), `name`, `description`, `itemTypes`, `tags`, `disabled`, `rulesetPath`, and zero-based `ruleIndex`. The pair `(rulesetPath, ruleIndex)` identifies a rule even if its ID is absent or duplicated.

## Resolve and review candidates

1. Construct each source URL as `https://raw.githubusercontent.com/{repository}/{commitSha}/rulesets/{rulesetPath}` using the index's repository and SHA. Validate that `rulesetPath` is a relative path with no traversal segments, and percent-encode each path segment separately, preserving separators. Do not use GitHub `blob` URLs or replace the SHA with `main`.
2. Fetch each distinct candidate ruleset once. Require a JSON object with a `rules` array, locate candidates by `ruleIndex`, and verify their IDs when present. Report missing files, out-of-range indices or mismatches instead of guessing. A deployed index can lag repository changes; locally built indexes can reference unpublished files.
3. Review complete definitions, warnings, required parts, permissions, thresholds and other assumptions. Library examples may be AI-generated or tested only against fixtures; they do not establish production suitability.
4. Present candidate rules and source URLs with their revision, disabled status and remaining gaps. Explain that a catalog URL references the **entire ruleset**, including additional and disabled rules: filtering the index does not filter that source file. Review all rules that the selected source and tag scope could include. Obtain approval for the intended source and scope before adding it to an active catalog or using it for enforcement. Do not silently include/exclude rules or change tags; if a whole ruleset is unsuitable, propose a separately reviewed local rules file rather than claiming a URL entry selects individual rules.

## Reuse or create a catalog

1. Find an existing catalog associated with the target workspace/project, including configured paths and existing rules folders. Prefer the workspace's established location; do not assume the tool's working directory is the target project. In a multi-root workspace, ask which project owns the catalog if ambiguous.
2. Reuse an appropriate catalog when one exists. After approval, add only missing selected ruleset URLs, deduplicating by source URL and preserving existing entries, names, disabled settings and approved sources. Do not overwrite or silently repurpose an unrelated catalog.
3. If no catalog exists, create `rules-catalog.json` at the root of the workspace's existing appropriate rules folder. If no suitable folder exists, suggest a project-root `fab-inspector-rules` folder with `fab-inspector-rules\rules-catalog.json` inside it, and obtain agreement before creating the folder and catalog. Do not create files in the installed skill directory or in an unrelated repository.
4. Use this catalog shape, replacing placeholders with reviewed names and resolved public URLs; emit one `type: "url"` entry per distinct approved ruleset:

   ```json
   {
     "name": "Reviewed community starting rules",
     "ruleSets": [
       {
         "name": "<reviewed ruleset name>",
         "type": "url",
         "path": "https://raw.githubusercontent.com/NatVanG/fab-inspector-rules-library/<index-commit-sha>/rulesets/<encoded-ruleset-path>"
       }
     ]
   }
   ```

5. Validate the saved catalog as JSON and verify that its entries resolve to the reviewed rulesets. Call MCP `discover_rules` with `rulesCatalogPath` set to the local catalog path (not `rules` as well), the original item scope and tags, and suitable authentication. Review the actual returned definitions and coverage; report failures explicitly. Public URLs do not need library credentials, but remote targets or operators can still require authentication.
6. Report the catalog location, source revision, selected rulesets, tags, approval and remaining gaps. Carry that same catalog and tags into later `inspect` calls against actual artifacts; do not claim that index scanning, catalog creation or discovery ran the checks.
