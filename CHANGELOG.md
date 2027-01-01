# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [4.3.1] - Unreleased

### Changed
- Updated Azure SDK dependencies: `Azure.Core` to 1.65.1 and `Azure.Storage.Files.DataLake` to 12.28.1.
- Updated `Microsoft.Extensions.Hosting` and `Microsoft.Extensions.DependencyInjection.Abstractions` to 10.0.16, and `ModelContextProtocol` to 1.4.2.
- Updated `JsonLogic` to 6.2.0, `JsonPatch.Net` to 5.1.1, `JsonPath.Net` to 3.2.1, and `Yaml2JsonNode` to 3.1.0.
- Updated Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, and Avalonia.Fonts.Inter to 12.2.2; Avalonia.Controls.WebView to 12.1.2; and AvaloniaUI.DiagnosticsSupport to 2.2.3.
- Updated SkiaSharp and SkiaSharp.NativeAssets.Linux.NoDependencies to 3.119.4, and System.Drawing.Common and System.Configuration.ConfigurationManager to 10.0.16.
- Updated test dependencies: Microsoft.NET.Test.Sdk to 18.13.0, NUnit to 4.6.1, NUnit3TestAdapter to 6.4.0, NUnit.Analyzers to 4.16.0, and coverlet.collector to 10.1.1.

### Fixed
- `slice` no longer returns the wrong elements when an index doesn't fit in a 32-bit integer. Such an index is now limited to the array's bounds, as in JavaScript ([#59](https://github.com/NatVanG/fab-inspector/issues/59)).

### Security
- Updated `YamlDotNet` to 18.1.2 to address [GHSA-r5w3-c3gf-w53h](https://github.com/advisories/GHSA-r5w3-c3gf-w53h), a stack-exhaustion vulnerability when processing malicious YAML.

## [4.3.0] - 2026-12-17

### Added
- Added the `fromyaml` JSONLogic operator to parse YAML text from another operator or a literal string into JSON, available in the CLI/MCP and both desktop apps. Supports single and multiple YAML documents, returns `null` for empty input, and reports invalid YAML or non-string input as errors.
- Added a standalone `-version` CLI option that prints only the installed version as `vMAJOR.MINOR.PATCH`, without requiring inspection parameters or authentication.

### Changed
- Reorganized CLI help into grouped options with clearer usage, common examples, defaults, output formats, authentication requirements, environment variables, and rules trust guidance.
- Help flags are now accepted anywhere in the argument list, with `-h` joining `-help`, `--help`, and `/?`. Help ignores other arguments and exits without starting an inspection or the MCP server.
- Expanded CLI, operator, and MCP setup documentation, including client configuration examples and guidance for secure credentials and rules sources.

## [4.2.0] - 2026-12-14

### Breaking
- Renamed the `FabInspector.Core` project, assembly, and namespaces to `Ric.Core` without a compatibility shim. Fabric-specific types have moved to `FabInspector.Fabric`.
- Public HTTPS rules downloads now require approved directory scopes in an external `App.config` beside the application. Missing policies and empty allowlists block public downloads; local files and authenticated OneLake loading are unchanged.

### Added
- Added support for renewable federated assertions for library hosts.
- Shared URL-directory allowlist enforcement for CLI/MCP and Avalonia, including validation before every redirect. Native release packages and Docker publications retain the external configuration; Docker deployments can mount `/app/App.config` read-only.
- The bundled configuration approves `https://raw.githubusercontent.com/NatVanG/fab-inspector-rules-library/main/rulesets/` by default.

### Changed
- Separated Fabric routing, item queries, storage, and credential construction into `FabInspector.Fabric`; rule loading and catalog orchestration remain in `FabInspector.ClientLibrary`.
- The Avalonia desktop app now reuses its interactive authentication provider across runs in the current app session, avoiding repeated sign-in prompts when the cached token remains valid. Local runs remain unauthenticated, and credentials are not persisted across app restarts.

## [4.1.0] - 2026-12-14

### Added
- Support for anonymous HTTPS `.json` rules files and catalog ruleset URLs, with URL validation, a strict 10 MB payload limit, bounded redirects, download timeouts, and progress messages. Local and authenticated OneLake loading remain unchanged.
- The framework-dependent CLI now runs on the [.NET 11 runtime](https://dotnet.microsoft.com/download/dotnet/11.0) when .NET 10 is not installed (`RollForward=Major`). It still targets .NET 10 (LTS) and prefers the .NET 10 runtime when present.

### Changed
- Updated CLI, MCP, and GUI guidance for public HTTPS rules sources; the Avalonia UI no longer selects base rules by default.
- CI now runs the test suite on both .NET 10 and .NET 11, and checks that the published CLI runs a real inspection in a container that has only the .NET 11 runtime.
- `global.json` now rolls forward to the newest installed SDK (`latestMajor`, minimum 10.0.100), so the .NET 11 SDK is used when available. With the .NET 11 SDK the test project also targets `net11.0`; with only the .NET 10 SDK it builds `net10.0` as before.

### Fixed
- Preserved the Community Library browser session when switching Avalonia UI tabs.
- Embedded the Fab Inspector icon in the Avalonia UI Windows executable so Windows Explorer displays the application icon.

## [4.0.1] - 2026-11-18

### Changed
- Upgraded `Microsoft.Data.SqlClient` from 6.1.7 to 7.1.2, removing its mandatory Azure/MSAL broker dependencies to reduce platform release sizes, particularly on Linux. The `sqlquery` operator continues to authenticate using an application-supplied Microsoft Entra access token.
- Removed the direct `System.Security.Cryptography.Pkcs` override following the SqlClient upgrade.

### Fixed
- Updated the upstream JSON Logic test-suite URL to its new location.

[4.0.1]: https://github.com/NatVanG/fab-inspector/compare/v4.0.0...v4.0.1

## [4.0.0] - 2026-10-27

### Breaking
- The CLI now requires the [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0). .NET 8 reaches end of support on November 10, 2026.

### Changed
- Upgraded all projects from .NET 8 to .NET 10 (LTS), ahead of .NET 8 end of support on November 10, 2026. The framework-dependent CLI builds now require the .NET 10 runtime; the WinForms and Avalonia UI builds remain self-contained.
- Docker image now uses the `mcr.microsoft.com/dotnet/runtime:10.0` and `sdk:10.0` base images, and CI/CD workflows build with the .NET 10 SDK. Release archives are renamed from `portable-net8.0` to `portable-net10.0`.
- Added `global.json` pinning the .NET 10 SDK.
- Certificate credentials with a password now load via `X509CertificateLoader.LoadPkcs12FromFile` (replacing the obsolete `X509Certificate2` constructor, SYSLIB0057).

### Security
- Bumped `Microsoft.Data.SqlClient` to 6.1.7 and pinned `System.Security.Cryptography.Pkcs` 10.0.14 to override a vulnerable transitive dependency (GHSA-846f-f764-76mx, GHSA-2fmv-rv2c-59x7).

[4.0.0]: https://github.com/NatVanG/fab-inspector/compare/v3.5.0...v4.0.0

## [3.5.0] - 2026-07-22

### Added
- Rule tags filtering: new `-tags` CLI option and `tags` MCP tool parameter to run only rules containing any matching tag (case-insensitive); an empty value runs all applicable rules. Matched tags are now surfaced in JSON and HTML output.
- `fabricItemTypes` parameter for `discover_rules`, allowing rule discovery to filter by one or more Fabric item types without resolving a concrete item.

### Changed
- `DiscoverRules` now exposes an async `DiscoverRulesAsync` method and propagates the active tags filter through the inspection engine and output context.
- Updated CLI, operators, examples, intro, and usage-scenarios documentation, including a corrected CI/CD pipeline reference link.

[3.5.0]: https://github.com/NatVanG/fab-inspector/compare/v3.4.0...v3.5.0

## [3.4.0] - 2026-06-29

### Added
- Avalonia UI desktop project with macOS support, alongside macOS support for CLI builds.
- New `discover_rules` MCP tool with enhanced rule applicability filtering and a `rulesCatalogPath` parameter for `Inspect`/`DiscoverRules`.
- New example rules for union operations, variable library validation, workspace naming conventions, report structure checks, and themeable properties.
- Set intersect operator and corresponding rule.

### Changed
- Refactored `MainWindow` layout to use a `TabControl` for Inputs and Outputs sections.
- Refactored `Inspect` and `DiscoverRules` methods to include input validation.
- Refactored `ExampleRules` structure and updated documentation references.
- Revamped documentation structure and accuracy; clarified output formats, rules parameters, and authentication usage with OneLake URLs.

### Fixed
- Avalonia UI build issues and resolution of relative static file paths.
- `FileTextSearchCountRule` now works on non-local files, not just local ones.
- Cross-platform tests now resolve assets and paths correctly.
- Case sensitivity in documentation paths.
- Markdown links and operator name mismatch (renamed `intersect` to `intersection`).

### Removed
- Authentication requirement checks for rules in CLI argument parsing.
- README/Docs link check step from the CI workflow.
- Unnecessary timeout values in scanner API rules.

[3.4.0]: https://github.com/NatVanG/fab-inspector/compare/v3.3.0...v3.4.0
