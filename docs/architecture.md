# Inspector architecture

This document explains the inspection execution model after the Dependency Injection refactor, with emphasis on:

- Per-run `InspectionEngine` isolation
- Ambient `InspectionContext` flow through `InspectionContextHolder`
- The DI composition hook `ServiceCollectionExtensions.AddFabInspectorCore`

The isolation boundary is the inspection request or run: mutable engine and ambient context state stay isolated, while the run-level `IFabricFileSystem` is reused within that request so item-definition downloads can be cached across rulesets and parallel buckets.

`Ric.Core` evaluates supplied rules against an `IPartQuery` and an injected
`IFileSystem`. It does not choose a platform or discover input items.
`FabInspector.Fabric` owns Fabric routing, queries, storage and credential
construction. Hosts select authentication and pass a per-run token provider
to ClientLibrary.
`FabInspector.ClientLibrary` loads rule files and catalogs, orchestrates runs
and attaches provenance to neutral results. Hosts compose these components
with their operator and rendering libraries.

`IFileSystem` contains the storage and path operations used by parts and queries.
`IFabricFileSystem` extends it with Fabric item discovery and scoping. A child
part inherits its parent's file system and optional metadata policy. Fabric's
policy preserves legacy annotations and report page metadata.

## Project dependency graph

The two views together show the production project dependency graph. Each dot
marks the originating project; arrows from it point to that project's direct
`ProjectReference` dependencies. Test projects, external packages and
transitive references are not shown.

### Hosts

The shared libraries continue in the next diagram.

```mermaid
%%{init: {"flowchart": {"nodeSpacing": 60, "rankSpacing": 100}}}%%
flowchart LR
  CLI["FabInspector.CLI"]
  UI["FabInspector.AvaloniaUI"]
  Win["FabInspector.WinForm"]
  Client["FabInspector.ClientLibrary"]
  Image["FabInspector.ImageLibrary"]
  WinImage["FabInspector.WinImageLibrary"]
  FabOps["FabInspector.Operators"]
  RicOps["Ric.Operators"]

  CLI --- cliOrigin((" "))
  UI --- uiOrigin((" "))
  Win --- winOrigin((" "))
  cliOrigin --> Image & Client & FabOps & RicOps
  uiOrigin --> Client & Image & FabOps & RicOps
  winOrigin --> WinImage & Client & FabOps & RicOps

  classDef origin fill:#555,stroke:#555,padding:0px
  class cliOrigin,uiOrigin,winOrigin origin
```

### Shared libraries

```mermaid
%%{init: {"flowchart": {"nodeSpacing": 60, "rankSpacing": 100}}}%%
flowchart LR
  Client["FabInspector.ClientLibrary"]
  Image["FabInspector.ImageLibrary"]
  WinImage["FabInspector.WinImageLibrary"]
  FabOps["FabInspector.Operators"]
  RicOps["Ric.Operators"]
  Fabric["FabInspector.Fabric"]
  Core["Ric.Core"]

  Client --- clientOrigin((" "))
  Image --- imageOrigin((" "))
  WinImage --- winImageOrigin((" "))
  FabOps --- fabOpsOrigin((" "))
  Fabric --- fabricOrigin((" "))
  RicOps --- ricOpsOrigin((" "))
  clientOrigin --> Core & Fabric
  imageOrigin --> Core & Fabric
  winImageOrigin --> Core & Fabric
  fabOpsOrigin --> Core & Fabric
  fabricOrigin --> Core
  ricOpsOrigin --> Core

  classDef origin fill:#555,stroke:#555,padding:0px
  class clientOrigin,imageOrigin,winImageOrigin,fabOpsOrigin,fabricOrigin,ricOpsOrigin origin
```

`Ric.Core` has no project dependencies.

## 1. Runtime components

- `FabInspector.ClientLibrary.Hosting.ServiceCollectionExtensions.AddFabInspectorCore`
  - Registers singleton `HttpClient` and `IFabricFileSystemFactory`, and a transient `InspectionEngine`.
- `FabInspector.ClientLibrary.InspectionEngine`
  - Per-run coordinator.
  - Pushes ambient `InspectionContext` for the run.
  - Creates and reuses one `IFabricFileSystem` per run so workspace item definitions can be cached across rulesets and parallel buckets.
  - Splits rule execution into single-thread or parallel pathways.
- `Ric.Core.Inspection.InspectionContext`
  - Extensible record carrying per-rule/per-part mutable fields. `FabricInspectionContext` adds Fabric services.
- `Ric.Core.Inspection.InspectionContextHolder`
  - Single `AsyncLocal<InspectionContext?>` slot with `PushScope(...)`, `Current`, `Require(...)`.
- `FabInspector.Fabric.Inspector` dispatches rules and updates the current Fabric item.
- `Ric.Core.RuleEvaluator` implements `IInspector`, evaluating supplied rules and updating neutral traversal context fields.

## 2. DI composition and object lifetime

```mermaid
flowchart LR
  A["Host composition"] --> B{"Composition path"}
  B --> C["DI: AddFabInspectorCore"]
  C --> D["Shared HttpClient and factory"]
  B --> E["Main facade: shared HttpClient and factory"]
  D --> H["Create transient InspectionEngine"]
  E --> H
  H --> J["RunAsync or RunAndReturnResultsAsync"]
  J --> I["Resolve rulesets and create the inspection filesystem"]

  classDef single fill:#e8f5e9,stroke:#2e7d32,stroke-width:1px,color:#000
  classDef perrun fill:#fff8e1,stroke:#f9a825,stroke-width:1px,color:#000
  class D single
  class H,I,J perrun
```

Notes:

- `HttpClient` and the file-system factory are shared within each composition path.
- `InspectionEngine` is intentionally transient/per-run.
- Hosts can execute concurrent runs safely by creating separate engine instances.

## 3. End-to-end inspection run flow

```mermaid
sequenceDiagram
    participant Host
    participant Auth as FabricTokenProviderFactory
    participant Engine as InspectionEngine
    participant Holder as InspectionContextHolder
    participant Loader as RulesFileLoader/Catalog
    participant FS as IFabricFileSystem
    participant Insp as Inspector
    participant Eval as RuleEvaluator
    participant Ops as Json.Logic Operators

    Host->>Auth: CreateLazy(host-selected authentication)
    Auth-->>Host: token provider, or null for local
    Host->>Engine: RunAsync(args, tokenProvider, renderer, registries)
    Engine->>Engine: Build FabricInspectionContext\n(HttpClient, workspace/item, TokenProvider)
    Engine->>Holder: PushScope(context)
    Holder-->>Engine: IDisposable scope

    Engine->>Loader: ResolveRuleSetsAsync(...)
    Loader-->>Engine: Resolved rulesets
    Engine->>FS: Create via injected factory for inspection
    Engine->>FS: Set ScopedItemTypes from all resolved rulesets

    loop each ruleset
        Engine->>Engine: ExecuteSingleRuleSetAsync(...)
        Engine->>Insp: new Inspector(rules, registries, fileSystem)
        Engine->>Insp: Inspect()
        Insp->>Holder: read/write Current context fields
        Insp->>Eval: Evaluate selected rules and query
        Eval->>Ops: evaluate JsonLogic operators
        Ops->>Holder: Require(...) / Current
        Ops-->>Eval: operator result
        Eval-->>Insp: neutral results
        Insp-->>Engine: TestResult[]
        Engine->>Engine: Attach ruleset provenance
    end

    Engine->>Holder: Dispose run scope
    Engine-->>Host: TestRun / output stream
```

For PNG output, the field-map inspection creates a separate filesystem through
the same factory. Rules and catalog loading may separately access OneLake using
the run's token provider.

## 4. Concurrent flow and per-task ambient cloning

When `args.Parallel == true`, `InspectionEngine.ExecuteSingleRuleSetAsync(...)` chunks rules and runs buckets concurrently.

Critical detail:

- A single shared ambient context would race because `RuleEvaluator` mutates fields like `RuleName`, `Part` and `ItemPath`, while the Fabric inspector updates `FabricItem`.
- To prevent this, each parallel task creates `perTaskContext = ambient with { }` and pushes it via `InspectionContextHolder.PushScope(...)`.
- The run-level `IFabricFileSystem` is intentionally shared because its remote item-definition cache is thread-safe and should serve all buckets in the same run.

```mermaid
flowchart TB
  A["Run scope pushed once<br/>ambient context C0"] --> B{"Parallel"}
  B -- No --> C["RunSingleThreadedAsync<br/>mutates C0 safely and reuses the shared filesystem"]
  B -- Yes --> D["Chunk rules into buckets"]
  D --> E1["Task 1 clone C1 from C0<br/>PushScope C1"]
  D --> E2["Task 2 clone C2 from C0<br/>PushScope C2"]
  D --> E3["Task N clone CN from C0<br/>PushScope CN"]

  E1 --> F1["Inspector mutates C1 fields"]
  E2 --> F2["Inspector mutates C2 fields"]
  E3 --> F3["Inspector mutates CN fields"]

  FS["Shared run-level IFabricFileSystem<br/>cached definitions and workspace lookups"]
  FS --> F1
  FS --> F2
  FS --> F3

  F1 --> G["Task scope disposed"]
    F2 --> G
    F3 --> G
  G --> H["Merge bucket results"]

  classDef safe fill:#e3f2fd,stroke:#1565c0,stroke-width:1px,color:#000
  class E1,E2,E3,F1,F2,F3 safe
  class FS safe
```

## 5. Ambient context semantics

`InspectionContextHolder` behaves like a stack per async flow:

```mermaid
flowchart LR
  A["Current is null"] --> B["PushScope ctxA"]
  B --> C["Current is ctxA"]
  C --> D["PushScope ctxB"]
  D --> E["Current is ctxB"]
  E --> F["Dispose inner scope"]
  F --> G["Current restored to ctxA"]
  G --> H["Dispose outer scope"]
  H --> I["Current is null"]
```

Operational rules:

- Operators that require context call `InspectionContextHolder.Require(operatorName)` and fail fast with a clear message when missing.
- Operator progress flows through `InspectionContextHolder.ReportOperatorProgress(...)`, which formats messages using ambient `RuleName`, `Part`, and `ItemPath`.
- `RuleEvaluator` creates a neutral scope when no parent scope is supplied; Fabric operators require a Fabric context.

## 6. Mutation map (what changes during a run)

Stable for the run (typically set once by `InspectionEngine`):

- `FabricInspectionContext.HttpClient`
- `FabricInspectionContext.FabricWorkspaceId`
- `FabricInspectionContext.TokenProvider`

Mutated during traversal:

- `FabricInspectionContext.FabricItem` (updated per discovered item in workspace-scoped iteration)
- `InspectionContext.RuleName`
- `InspectionContext.PartQuery`
- `InspectionContext.Part`
- `InspectionContext.ItemPath`
- `InspectionContext.MessageReporter`

Because those mutable fields are evaluation-local, parallel paths must not share a single mutable context instance.

## 7. Compatibility path

- `Main` remains a static facade for CLI and desktop compatibility; MCP creates an engine per call.
- Each static entrypoint still constructs a fresh `InspectionEngine` per call.
- The static event (`WinMessageIssued`) is a forwarding surface from per-engine `MessageIssued` events.
- Older engine and facade entry points select a provider from `Args` via the Fabric factory. Explicit-provider calls do not store their provider in the legacy static slot. The legacy implicit rules loader and static events, counters and cleanup state remain process-wide and are not a multi-user boundary.
- First-party hosts use `FabricTokenProviderFactory.CreateLazy`: token acquisition and authentication prompts occur at first remote use. Invalid configuration or credential construction can still fail earlier.
- `CachingTokenProvider` is scoped to its credential and caches by requested scope, refreshing at `RefreshOn` or before expiry. Reuse it only within the same identity and tenant. A renewable federated assertion callback is available to library hosts; the existing fixed token cannot renew itself.
- Owned authenticated `HttpClient` instances for Fabric and Power BI API calls do not follow redirects. Fabric and Power BI API URLs and continuation links are checked before acquiring a token. For item-definition LROs, an operation ID is used to construct the polling URL on the canonical Fabric API host; if no ID is provided, the returned location is validated instead. SQL metadata-refresh polling validates the returned location. Injected clients are caller-controlled: hosts must disable automatic redirects and must not add cross-origin authentication handlers. OneLake downloads and uploads use the Azure Storage SDK's transport, not this `HttpClient` policy. SQL analytics endpoints are restricted to `*.datawarehouse.fabric.microsoft.com` on port 1433 with certificate validation.
- The previous `FabInspector.Core` assembly and namespaces were renamed to `Ric.Core`; no compatibility shim is provided for that rename.

The static facade is not suitable for concurrent multi-user isolation.

## 8. Multi-user web backend isolation model

In a multi-user web host (for example ASP.NET Core / Blazor Server), the isolation boundary is the inspection request.
Each request constructs a new `InspectionEngine` and gets its own ambient `InspectionContext` scope.

Recommended host behavior:

- Use `AddFabInspectorCore()` once at startup for process-wide registrations.
- Resolve/reuse singleton `HttpClient` from DI.
- Create a fresh `InspectionEngine` per incoming inspection request.
- Let each request build one run-level `IFabricFileSystem` so repeated rule sets and parallel buckets reuse cached workspace item definitions.
- Prefer engine instance events (`InspectionEngine.MessageIssued`) per caller/session.
- Avoid sharing engine instances across users.

### 8.1 Request lifecycle in a web backend

```mermaid
sequenceDiagram
    participant U as User Browser
    participant API as Web API Endpoint
    participant DI as ServiceProvider
    participant ENG as InspectionEngine per request
    participant FS as Shared IFabricFileSystem per request
    participant H as InspectionContextHolder
    participant INS as Inspector and Operators

    U->>API: POST inspect
    API->>DI: Resolve transient InspectionEngine
    API->>ENG: Supply request-specific token provider
    API->>ENG: RunAndReturnResultsAsync(args, tokenProvider, ...)

    ENG->>H: PushScope(request context)
    H-->>ENG: request scope token
    ENG->>FS: Create once for the run
    ENG->>FS: Reuse cached definitions for every ruleset

    ENG->>INS: Execute rules
    INS->>H: Read and mutate Current in this async flow
    INS->>FS: Read workspace items and item definitions
    INS-->>ENG: Test results

    ENG->>H: Dispose scope
    ENG-->>API: TestRun
    API-->>U: HTTP response
```

### 8.2 Concurrent users and isolation boundaries

```mermaid
flowchart LR
  subgraph SharedProcess["Shared process resources"]
    HC["Singleton HttpClient"]
  end

  subgraph ReqA["Request A User A"]
    EA["Engine A"] --> SA["PushScope Context A"] --> RA["Run rules A"] --> DA["Dispose Scope A"]
  end

  subgraph ReqB["Request B User B"]
    EB["Engine B"] --> SB["PushScope Context B"] --> RB["Run rules B"] --> DB["Dispose Scope B"]
  end

  HC --> EA
  HC --> EB

  RA -. "No shared ambient state" .- RB

  classDef shared fill:#e8f5e9,stroke:#2e7d32,stroke-width:1px,color:#000
  classDef isolated fill:#e3f2fd,stroke:#1565c0,stroke-width:1px,color:#000
  class HC shared
  class EA,SA,RA,DA,EB,SB,RB,DB isolated
```

Implications:

- Shared network plumbing (`HttpClient`) is safe and desirable.
- The shared filesystem stays request-scoped, not process-scoped, so cached item definitions do not cross user boundaries.
- Ambient inspection state is isolated by `AsyncLocal` scope per async flow.
- Parallel execution inside one request remains isolated by per-task context cloning (section 4).
- Use a separate engine, filesystem and appropriately scoped identity per request; do not use the process-wide `Main` facade for multi-user isolation. Other shared services and operator behavior must also be assessed for safe concurrent use.