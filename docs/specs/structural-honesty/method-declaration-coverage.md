# Method Declaration Coverage Audit And Implementation Checklist

## Status And Authority

This is the documentation-session audit for [issue #2](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/2), not a test-run report. No implementation or executable test changes were made during the session. Current tests are evidence of existing expectations, not authority over the revised specs.

Binding behavior: [method](syntax/method-declaration.md), [method-hosted arrow clause](syntax/arrow-expression-clause.md), [future method-body block](syntax/block.md), and the [global test contract](test-contract.md). Earlier decisions about accumulated indentation and preserving structural blank lines were superseded during the session; do not recover them from old examples.

The inventory covers boundaries rather than claiming exhaustive enumeration of every possible trivia sequence. Each owned boundary needs explicit treatment of the global equivalence classes and representative interactions. A delegated boundary needs preservation coverage, not silently omitted expectations.

## Audited Files

Paths below are relative to `tests/CodeAnalysis.CSharp.Tests/`:

| File | Evidence / gap |
| --- | --- |
| `StructuralHonestyTests/MethodDeclaration/Body/Tests.cs` | Extensive variants of headers/body comments; stale compact-body expansion, statement placement, and trailing whitespace expectations |
| `StructuralHonestyTests/MethodDeclaration/ExpressionBody/Tests.cs` | Broad multiline-comment coverage; stale multiline-header acceptance and multiline-comment interior trimming |
| `StructuralHonestyIndentationWalkerTests/MethodDeclaration/Tests.cs` | Narrow indentation coverage; the top-level-method case is actually a local function |
| `StructuralHonestyIndentationWalkerTests/MethodDeclaration/Body/Tests.cs` | No systematic blank-line/comment/directive/configuration matrix |
| `StructuralHonestyIndentationWalkerTests/MethodDeclaration/ExpressionBody/Tests.cs` | No systematic blank-line/comment/directive/configuration matrix |
| `Testing/CSharpTestExtensions.EditorConfig.cs` | Configuration helpers exist; method-specific integration coverage does not exercise all options |

The original audit found no systematic method cases for arbitrary modifier/type/name breaks, whitespace-only lines, attributes/XML docs, directives, ref return types, explicit-interface implementations, or unsupported semicolon-bodied methods. Parameter/constraint header variants are not substitutes for those cases.

## Observed Expectation Conflicts

The existing suites expect expansion of compact empty bodies, accept some multiline-header expression bodies inline, retain trailing whitespace in fixes, and trim interior lines of relocated multiline comments. They also mix method placement with descendant body formatting. These conflict with the revised behavioral contracts.

Known regression areas are a statement sharing the opening-brace line (B13), non-idempotent leading-arrow comment placement (E09), multiline-comment interior mutation (E15), and attribute-based header misclassification (H11). The implementation tickets contain the test-family migration instructions and assignment to the method/arrow or block work.

## Boundary Inventory

| Boundary | Owner / delivery | Required distinctions |
| --- | --- | --- |
| Declaration exterior, attributes, documentation | Container/attribute/trivia; preserved by #2 | Before/after member gaps, adjacent members, multiline attribute comments, XML docs, exterior ordinary comments |
| Modifier to modifier / return type | Method, #2 | Inline spacing, authored breaks, flat continuation indentation, blank/whitespace-only lines, comments/directives |
| Return type to explicit-interface specifier/name | Method, #2 | Simple and multiline types, `ref`/`ref readonly` interiors preserved, authored and width-introduced name breaks |
| Explicit-interface specifier to name | Method boundary, #2 | Tight inline attachment and authored split; qualifying name/dot interiors unchanged |
| Name to type-parameter/parameter list; list to list | Method start placement, #2 | Tight inline attachment, detached lists at flat header-continuation level; no internal reformatting |
| Within return types/lists/constraints | Future child kinds | Physical span observed, interior whitespace/comments/literals unchanged by #2 |
| Header to/between constraint clauses | Method, #2 | Inline and newlined forms; sibling alignment; section +1 relative to method-name line, no body-baseline change |
| Header to block | Method, #2 | Compact/multiline empty, comment-only, non-empty; first-header-token baseline; structural gaps |
| Braces to statements / statement to statement | Future block ticket | Interior edge cleanup, same-line starts, exact statement-group blank-line preservation, no statement-internal shifts |
| Header to arrow clause | Method, #2 | Both leading-part placements, multiline-header forcing, header-comment exception, shared contextual baseline |
| Arrow to expression | Arrow clause, #2 | Inline/continuation forms, isolated arrow collapse, blank lines, every comment-table row and directive barrier |
| Inside expression | Future expression kinds | Invocation/lambda/literal child interiors unchanged, including relative indentation that appears irregular after start movement |
| Expression to method semicolon | Method, #2 | Tight whitespace-only join, line/standalone comment and directive barriers, standalone indentation |
| Terminator to same-line trailing comment | Owning boundary, #2 observes | Single-line versus multiline comment; retain attachment; distinguish exterior next-line comment |

For each applicable row, cover no break, one ordinary break, one and multiple blank lines, whitespace-only lines, indentation/style mismatch, and appropriate comment/directive classes. Include mixtures: for example, blank lines surrounding a multiline boundary comment or a directive between expression and semicolon. Require full compilable Before/After fixtures and second-pass stability.

## Width And Configuration

- Width order: body, future parameter chopping, name, return type. Verify each stopping point, skipped-but-reserved chopping, and exhausted fallback without repeat diagnostics.
- Width equality is accepted; cover limit minus one/equal/plus one. Include full-line prefixes, trailing comments, and width changes caused by normalized indentation.
- Measure source UTF-16 units, with tabs counting one unit. Do not accidentally change to visual-column measurement.
- Indentation: spaces, tabs, non-default size, and equal-length whitespace using the wrong style.
- Owned existing and introduced line endings: LF, CRLF, CR; omitted/invalid setting inference. Preserve delegated/comment/literal/disabled interiors.
- Shared configuration defaults and invalid-setting behavior need representative integration coverage; binder-specific checks belong in their own suite.

The audit also identified gaps in full-line suffix measurement, existing EOL normalization, and distinguishing tabs from equal-length spaces. The ticket records the relevant implementation evidence. This session did not execute repository tests or certify a failure count.

## Delivery Boundaries

Issue #2 includes method-hosted arrow support, not a universal arrow formatter. Other hosts and semicolon-only methods require unsupported/no-diagnostic fixtures. Block-internal expectations belong to [issue #4](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/4). Parameter/type-parameter, constraint, return-type, invocation, and lambda interiors remain future work; correctly preserve them now.

Do not claim global canonical formatting from a method-only or method+arrow fixture. Label composed examples explicitly, and retain both ownership-isolation and integration tests as more kinds become supported.
