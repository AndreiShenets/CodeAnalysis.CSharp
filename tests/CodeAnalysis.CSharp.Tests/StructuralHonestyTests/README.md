# Executable Formatting Contracts

Start with the [shared pattern](../../../docs/specs/structural-honesty/index.md), then inspect the relevant fixtures below. Tests express concrete accepted and fixed layouts; [source authority](../../../docs/specs/structural-honesty/index.md#sources-and-status) explains how to resolve conflicts. Use the existing analyzer/code-fix harness and [coverage matrix](../../../docs/specs/structural-honesty/test-contract.md) when adding cases.

## Find A Pattern

| Pattern | Executable examples |
| --- | --- |
| Parenthesized list interiors, empty lists, entry/comment/closer boundaries | [ParameterList](ParameterList/), [ArgumentList](ArgumentList/) |
| Declaration generics and final width fallback | [TypeParameterList](TypeParameterList/), especially `CompositionTests.cs`, `HostTests.cs`, and `TriviaTests.cs` |
| Attribute interiors, target nesting, grouping, exterior sequence and host interaction | [AttributeList](AttributeList/), especially `Tests.cs`, `TriviaTests.cs`, `WidthTests.cs`, and `MultilineHostTests.cs` |
| Base-entry count/width and primary-base attachment | [BaseList](BaseList/), [PrimaryConstructorBaseType](PrimaryConstructorBaseType/) |
| Constraint interiors and section-before-clause width order | [TypeParameterConstraintClause](TypeParameterConstraintClause/); section cases also live under their declaration hosts |
| Flat headers, body/arrow placement, terminators and ordered width | [MethodDeclaration](MethodDeclaration/), [ConstructorDeclaration](ConstructorDeclaration/), [ConstructorInitializer](ConstructorInitializer/) |
| Attribute/constraint placement without broader local-function formatting | [LocalFunction](LocalFunction/) |
| Type-host constraint/list cooperation | [ClassDeclaration](ClassDeclaration/), [StructDeclaration](StructDeclaration/), [RecordDeclaration](RecordDeclaration/), [RecordStructDeclaration](RecordStructDeclaration/) |
| Partial ref-type separation and host-relative baselines | [RefType](RefType/) |
| Braced statement entries, directive partitions, comment-only width, all hosts | [Block](Block/), especially `Tests.cs` and `AllHostsTests.cs` |
| Root entries/sections, grouping, script and EOF preservation | [CompilationUnit](CompilationUnit/) |
| Shared comment boundaries and source safety | [SharedTriviaRegressionTests.cs](SharedTriviaRegressionTests.cs), [SafetyTests.cs](SafetyTests.cs) |

Other declaration directories contain scoped host interactions. Their presence does not establish full formatting support for those hosts. Structural query/helper tests under [StructuralHonestyIndentationWalkerTests](../StructuralHonestyIndentationWalkerTests/) and [Extensions](../Extensions/) verify internal contracts; they do not replace observable formatter cases.

## Read Expectations In Context

- A fixture's options, language version, enabled owners, and current support scope matter. Preserve a delegated interior in an owner-only test; production composition may format that interior through its own supported owner.
- `CompositionTests` and host suites are important: a child's expected output may depend on settled parent placement and earlier width steps. A folder name alone does not identify every participating owner.
- Shared rules still apply to cases absent from the suite. A passing test run is not evidence that every coverage-matrix cell is represented.
- Existing tests that preserve pending boundaries remain migration fixtures for that scope, not permanent exceptions. The [coverage and migration audit](../../../docs/coverage/structural-honesty/README.md) identifies these groups and their delivery issues.
- Skipped fixtures retain their unresolved or historical status. The legacy `StructuralHonestyTests.EqualsValueClause.cs`, `StructuralHonestyTests.InvocationLike.cs`, and `docs/tests` examples are not promoted by this migration.

Keep this map as navigation. Concrete layouts belong in the test fixtures; reusable rules belong in shared contracts; pending decisions and missing cases belong in issues.
