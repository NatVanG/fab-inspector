# Release Guide

This guide is for maintainers publishing Fab Inspector releases. For release downloads and Docker usage, see the [README](../README.md#releases).

## Application releases

Before creating release tags, update `FabInspectorVersionPrefix` in [Directory.Build.props](../Directory.Build.props) and commit the change.
Run the following PowerShell commands from the repository root to read that version and create signed tags on the current commit:

```powershell
$version = ([xml](Get-Content -Raw .\Directory.Build.props)).Project.PropertyGroup.FabInspectorVersionPrefix.InnerText.Trim()

git tag -s "v$version" -m "Release CLI v$version"
git tag -s "v$version-AvaloniaUI" -m "Release Avalonia UI v$version"
git tag -s "v$version-Winform" -m "Release WinForm v$version"
```

Verify the tags, then push each tag to `origin`:

```powershell
git tag --verify "v$version"
git tag --verify "v$version-AvaloniaUI"
git tag --verify "v$version-Winform"

git push origin "v$version"
git push origin "v$version-AvaloniaUI"
git push origin "v$version-Winform"
```

The tag formats are case-sensitive and must match the release workflows:

| Application | Tag format |
|---|---|
| CLI | `v<version>` |
| Avalonia UI | `v<version>-AvaloniaUI` |
| WinForm | `v<version>-Winform` |

Pushing each signed tag triggers its corresponding `*-release.yml` workflow. The workflows derive the application
version from the tag; the CLI tag does not include a suffix.

## Skills and plugin releases

The collection is versioned independently from the CLI and `Directory.Build.props`. The root [plugin.json](../plugin.json) is the authoritative skills version. When releasing skills, update only its `version`, then synchronize and check the dependent manifests from the repository root:

```powershell
python scripts\check_skills.py --sync-versions
```

This copies the root version into `.claude-plugin/plugin.json`, both marketplace manifests, and `apm.yml`, then runs the bundle checks. Commit the synchronized manifests together; consumers read these files directly, without running a build. Running `python scripts\check_skills.py` without the flag checks for drift without rewriting files, as CI does. CI also tests synchronization with `python -m unittest discover -s scripts -p test_check_skills.py`.

Review skill guidance against the CLI/MCP version it describes; a newer `main` branch can differ from an installed release. Run the relevant .NET tests before release. Verify installs and updates with the current target clients before publishing.

## CLI Docker image

In GitHub Actions, open **Build and Publish Docker Image**, choose **Run workflow**, select the default branch, and enter the CLI Git tag as `version`:

- `publish` builds that tag and publishes its versioned image without changing `latest`. It won't overwrite an existing version tag. Only Git tags that include Docker CLI version support can be published by this workflow.
- `promote` points `latest` to the already-published version without rebuilding. To roll back, promote an older published version.
