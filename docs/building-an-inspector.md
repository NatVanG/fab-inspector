# Building an inspector with Ric.Core

`Ric.Core` evaluates rules over parts; it does not discover platform items,
authenticate, load catalogs, choose operators, or construct storage. A new
inspector supplies those decisions in its own composition layer. The
[consumer tests](../Ric.Core.ConsumerTests/ExternalInspectorTests.cs) are a
compiled example with no Fabric project or Azure dependency.

## Dependencies and composition

```text
Your host -> Your platform library -> Ric.Core
          -> Your operators       -> Ric.Core
          -> Ric.Operators        -> Ric.Core  (optional)
```

1. Implement `IFileSystem` for the target storage. Each root `Part` requires
   an instance; children inherit that instance and any metadata provider.
   Do not assume local paths or substitute local storage for a remote target.
2. Implement `IPartQuery`, or extend `BasePartQuery`. Return
   `PartQueryResult.FromPart`, `FromParts`, `FromValue`, or `Missing` to
   distinguish a single part, a list, a value, and no match. Resolve targets
   and select rules outside Core.
3. Optionally implement `IPartMetadataProvider` for extra annotations and
   parent metadata. The provider follows the part tree, including conversions
   invoked by operators.
4. Register your operators explicitly with `JsonLogicOperatorRegistry`.
   Operators use Json.Logic's serializer context; see the consumer test for a
   complete source-generated context and a custom operator.
5. Use the `IInspector` evaluation contract: construct a `RuleEvaluator` using
   the same storage as the query, subscribe to `MessageIssued` for diagnostics,
   and call `Evaluate(rules, query)`. Your platform adapter owns discovery and
   dispatch before evaluation; it may implement the contract itself when
   appropriate. Returned results are neutral; attach catalog or run provenance
   in your host.

## Authentication and concurrent runs

Core imposes no authentication provider. A platform may extend
`InspectionContext` with its own credentials or service clients, then push it
with `InspectionContextHolder.PushScope`. Its custom operators can require
that specific context and report a clear error if it is absent. Never put
secrets in rules, diagnostics, or source code.

Use a separate context and evaluator per concurrent run or bucket. A record
clone (`context with { }`) preserves the derived runtime type while isolating
mutable per-rule fields. Share a storage instance across buckets only when its
implementation is thread-safe. Dispose each pushed scope to restore the
previous async context.

## Verify the boundary

From the repository root:

```powershell
dotnet test .\Ric.Core.ConsumerTests\Ric.Core.ConsumerTests.csproj -c Release -f net10.0
dotnet test .\FabInspector.Tests\FabInspector.Tests.csproj -c Release -f net10.0
```

The independent tests exercise injected in-memory storage, all four query
result shapes, a custom non-Azure credential context and operator, concurrent
isolation, and patch writes. The separate Fabric suite checks existing
workflows and formats. Run the tests for every supported runtime available in
your environment.

The former `FabInspector.Core` project, assembly and namespaces were renamed
to `Ric.Core`; this is an intentional breaking API change without a shim.
Fabric-specific types now live in `FabInspector.Fabric`.
