# GitHub Actions CLI-download workflow

## Baseline and installer dependencies

Base the implementation on the [example workflow](https://github.com/NatVanG/fab-inspector-cicd-example/blob/main/.github/workflows/fab-inspector-cli-download.yml) and its [installer actions](https://github.com/NatVanG/fab-inspector-cicd-example/tree/main/.github/actions). Review upstream before adopting it; `main` can change.

The source workflow uses `workflow_dispatch`, runner/version inputs, checkout, conditional installation, and CLI inspection of `./src` with a local rules file and `-formats GitHub`. It does not publish Fabric items.

Choose one installer strategy:

- Reference the public composite action as `NatVanG/fab-inspector-cicd-example/.github/actions/download-fab-inspector-linux@<reviewed-commit-sha>` (or the Windows/macOS equivalent). A complete SHA pins the installer code, not the CLI release selected by its `version` input. Obtain approval for this external action dependency.
- Vendor the corresponding action directory into the target repository's `.github/actions/`, including **both** `action.yml` and its `download.sh` or `download.ps1`. Preserve upstream license notices when copying source. Check out the repository before referencing `./.github/actions/...`; copying only the workflow or action metadata leaves missing dependencies.

The reviewed installers download from `NatVanG/fab-inspector` releases. They resolve `latest` through the GitHub releases API or use the supplied tag. They extract the archive, find `fab-inspector` or `FabInspCLI`, copy its **entire containing directory** to a runner-temporary directory and append that directory to `GITHUB_PATH`. Do not copy only the executable or assume `GITHUB_PATH` affects the current step. The reviewed scripts do not verify an independent checksum; do not claim that pinning an installer or release verifies the downloaded binary's integrity.

## Runner selection

| Runner | Installer directory suffix | Release archive | Additional baseline setup |
|---|---|---|---|
| `ubuntu-latest` | `linux` | `linux-x64-FabInspCLI.zip` | Bash, curl and unzip |
| `windows-latest` | `windows` | `win-x64-FabInspCLI.zip` | PowerShell installer; Bash is available on GitHub-hosted Windows for the example's CLI step |
| `macos-latest` | `macos` | `osx-arm64-FabInspCLI.zip` or `osx-x64-FabInspCLI.zip`, selected with `uname -m` | `actions/setup-dotnet@v5` with `dotnet-version: 10.0.x` before installation in the reviewed example |

Verify the chosen release's requirements; do not assume future releases or self-hosted runners match this table. The Linux/Windows actions are x64-specific. Check archive and executable naming, runtime requirements and shell availability before adding other architectures.

When retaining the three-runner selector, use the same resolved runner value in `runs-on` and **every** OS-dependent `if`, including runtime setup. The original `if: inputs.runner == ...` conditions work for manual inputs but skip all installers on `push`/`pull_request`, where that input is absent. Use expressions such as `if: (inputs.runner || 'ubuntu-latest') == 'ubuntu-latest'`, and equivalent Windows/macOS conditions. With a fixed runner, include only its installer and omit the selector.

## Minimal local-validation starting point

Adapt this manual Linux example only after confirming the paths and approving the external action. The installer action's `main` reference and the CLI's `latest` version are mutable; replace them with a reviewed commit SHA and verified release tag for a reproducible gate. Review and pin other third-party actions to approved full SHAs where repository policy requires it.

```yaml
name: Fab Inspector validation

on:
  workflow_dispatch:
    inputs:
      version:
        description: Fab Inspector release tag or latest
        required: false
        default: latest

permissions:
  contents: read

jobs:
  inspect:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v5
      - name: Install Fab Inspector
        uses: NatVanG/fab-inspector-cicd-example/.github/actions/download-fab-inspector-linux@main
        with:
          version: ${{ inputs.version || 'latest' }}
      - name: Verify installation and inputs
        shell: bash
        run: |
          set -euo pipefail
          fab-inspector -help
          test -d "./src"
          test -f "./fab-inspector-rules/rules-catalog.json"
      - name: Inspect local Fabric definitions
        shell: bash
        run: |
          set -euo pipefail
          fab-inspector \
            -fabricitem "./src" \
            -rulescatalog "./fab-inspector-rules/rules-catalog.json" \
            -authmethod local \
            -formats GitHub \
            -verbose true
```

For a single approved rules file, replace `-rulescatalog` with `-rules` and update the path preflight; never supply both. Add `-tags "<approved,scope>"` only if a tag filter was selected. Public HTTPS `.json` URLs are accepted for individual rules files and catalog `type: "url"` entries; the catalog itself must be local or on OneLake, not a generic HTTPS catalog URL. For remote inputs, replace local file preflights with suitable access checks rather than asserting the URLs are local files.

Add `pull_request` and/or `push` only for the agreed branches. Preserve event-safe version/runner defaults, and include rule/catalog and workflow/action changes in any path filters, not only artifact changes. Consider referenced external rules when choosing scheduled/manual revalidation: an external policy change alone cannot trigger a path-filtered repository workflow. Never execute untrusted PR code with deployment credentials via `pull_request_target`.

## Results, gates and authentication

- Keep the inspection step's failing exit code. With GitHub output, the CLI's completion event sets exit status 1 when errors were reported; warning-only results do not automatically fail. Confirm the selected release's behavior with known fixtures and agree on any stricter severity policy rather than changing rule severities silently.
- Test missing rules, malformed JSON and unmatched parts as well as pass/fail fixtures. Do not assume every exception produces the completion event or a nonzero exit. If using a JSON guard, verify the installed release's output shape and assert expected targets/rule IDs and nonempty executed checks, not just file existence. Surface authentication and execution errors explicitly.
- For retained evidence, request `-formats "GitHub,JSON"` and an explicit `-output` folder. Add an approved artifact-upload action with `if: always()` if requested; ensure absent expected output is reported and review results for sensitive item data before uploading. Do not mask the inspection step's status.
- For local definitions without remote operators, `-authmethod local` needs no Fabric identity. For authenticated runs, inspect operator permissions even when artifacts are local. Use approved secret-store references such as `FABRIC_CLIENT_ID`, `FABRIC_TENANT_ID` and `FABRIC_CLIENT_SECRET` with `-authmethod clientsecret` only when that method is authorized. Do not put secret values in YAML, command arguments, output artifacts or chat.
- Prefer approved workload federation where available, but verify the actual identity exchange and CLI support rather than inventing token plumbing. Grant `id-token: write` only to jobs that need it. Keep privileged jobs separate from untrusted local PR validation.
- If an existing deployment job should be gated, wire its `needs` to the inspection job and preserve its success condition. Do not add a deployment implementation or dispatch it merely to demonstrate the skill.

Consult the [Fab Inspector CLI reference](https://github.com/NatVanG/fab-inspector/blob/main/docs/cli-reference.md) and the selected release's `-help`; `main` documentation may describe a newer release.
