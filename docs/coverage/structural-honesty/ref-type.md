# Ref-Type Coverage Audit

Implementation ticket: [#43](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/43). Binding behavior: [ref type](../../specs/structural-honesty/syntax/ref-type.md) and the [global matrix](../../specs/structural-honesty/test-contract.md#boundary-coverage).

Paths below are relative to `tests/CodeAnalysis.CSharp.Tests/`. Bare filenames share the preceding file's directory in that cell.

| Contract dimension | Test location |
| --- | --- |
| Independent discovery, supported-ancestor absorption, semicolon-only method exterior preservation | `StructuralHonestyTests/RefType/Tests.cs`, `HostTests.cs` |
| Ref and ref-readonly in methods, local functions, delegates, properties, indexers, explicit lambdas, ref fields, locals, for initializers, foreach, scoped wrappers, nested/top-level hosts | `StructuralHonestyTests/RefType/HostTests.cs` |
| All authored internal break combinations; no joining, width splitting, or multiline-child splitting | `StructuralHonestyTests/RefType/HostTests.cs`, `ConfigurationTests.cs`, `Extensions/RefTypeSyntaxExtensionsTests.cs` |
| Both owned boundaries: ordinary breaks, single/multiple/whitespace-only gaps, inline incidental spacing, shared comment ownership | `StructuralHonestyTests/RefType/TriviaTests.cs` |
| Standalone comment deltas, saturation, tab remainders, unchanged visual widths, adjacent sequences, exact interior EOLs and blank lines | `StructuralHonestyTests/RefType/TriviaTests.cs`; shared mechanism regressions in `Extensions/SyntaxTriviaExtensionsTests.cs` |
| Directive text/prefix/order/terminating EOL preservation, removable neighboring gaps, active and disabled branches | `StructuralHonestyTests/RefType/TriviaTests.cs` |
| Tabs, custom sizes, representative invalid-setting fallbacks, configured/inferred LF/CRLF/CR, protected interior EOLs | `StructuralHonestyTests/RefType/ConfigurationTests.cs`; existing shared option-binding tests |
| Width edges and exhausted fallback; normalized indentation, tabs/mixed spacing, full-line context and UTF-16 content without ref-internal wrapping | `StructuralHonestyTests/RefType/ConfigurationTests.cs`, `CompositionTests.cs` |
| Declaration-first, inline-prefix, already-continued and successive-continuation levels; local/foreach/nested/scoped baselines; separated and inline scoped-for parts before/after detached ref replacement; cache replacement/query order | `StructuralHonestyIndentationWalkerTests/RefType/Tests.cs` |
| Exact delegated generic/tuple/qualified/array/nullable interiors: direct ownership assertions and framework-backed fixes; parent-owned exterior boundaries | `Extensions/RefTypeSyntaxExtensionsTests.cs`, `StructuralHonestyTests/RefType/OwnershipTests.cs`, `HostTests.cs` |
| Delegated generic interior directives, mixed terminating EOLs, and disabled text under both symbol configurations | `StructuralHonestyTests/RefType/OwnershipTests.cs` |
| Other ref-bearing syntax remains outside this contract | `StructuralHonestyTests/RefType/HostTests.cs` |
| Method-only ref interior preservation and whole-return-type movement | `Extensions/MethodDeclarationSyntaxExtensionsTests.cs` |
| Composed attributes, constraints, block/expression placement, leading-arrow joining/barriers, list chopping, indentation-aware width stopping and whole-child movement | `StructuralHonestyTests/RefType/CompositionTests.cs`, `Tests.cs`, existing `StructuralHonestyTests/MethodDeclaration/Header/Tests.cs` |
| Original ref regression inputs, comments, malformed formatting, authored breaks, width stopping/movement and inferred/configured EOLs | `StructuralHonestyTests/MethodDeclaration/Header/Tests.cs` (composed expectations retained) |

Analyzer/fixer scenarios use the framework-backed pipeline for compilation and fixed-state diagnostic checks. New fixes explicitly require one incremental/fix-all application. Direct kind-operation assertions isolate ownership rather than establishing a second formatter pipeline.

No new behavior is asserted for unformatted parents or delegated interiors. The existing unrelated legacy/unspecified skips are unchanged.
