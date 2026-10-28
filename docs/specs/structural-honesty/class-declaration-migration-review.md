# ClassDeclaration #274 — test-review checkpoint

Status: **prepared, not human-approved**. Base: `53deee9` on `refactor/big-spec-refactor`.
Tracking: [#274](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/274).
This checkpoint does not retire the [class contract](syntax/class-declaration.md).

## Review scope and inherited rules

The issue's audited scope is existing constraint/list/attribute/base-child composition.
The full header/body completion remains [#230](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/230).

| Requirement / source | Prepared coverage or retained delivery |
| --- | --- |
| Declaration-start placement and adjacent-class separation | Approved CompilationUnit and `SharedRules/EntrySpacing` tests from #307; inline-section fixtures now include class gaps. |
| One/two inline clauses; count, authored-break and child-multiline section triggers | `SyntaxKinds/ClassDeclaration/LayoutTests.cs`; shared [constraint-section contract](constraint-sections.md). |
| Name-relative section baseline; siblings do not inherit constraint continuation depth | Layout/Host tests and co-located `WalkerTests.cs`. Nested and file-local partial classes are included. |
| Canonical base continuation and list-induced section placement | Layout tests; child interiors stay delegated. Full base placement/count/width composition remains #230 with #231. |
| Section before clause width; rightmost clause first; parameters before type parameters | Width tests. Semicolon-only fixtures isolate these decisions from the earlier body step and later identifier step belonging to #230. |
| Equality fits; below/at/above boundary; declaration measurement excludes namespace prefix | Width tests, using a 27-character semicolon-only declaration. |
| Attribute exterior splitting before class width; child-induced reconciliation; attribute-only breaks do not expand class header | Host tests; attribute interiors belong to parallel [#261](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261). |
| Clause-start gaps, trailing comments, standalone sibling comments, active and disabled branches | Trivia tests. Generic trivia mechanics remain in `Extensions/SyntaxTriviaExtensionsTests.cs`. |
| Parent-independent explicit inputs and preservation of noncanonical child interiors | Three direct-operation cases in `Extensions/ClassDeclarationSyntaxExtensionsTests.cs`, including class attribute-exterior placement. These are targeted checks, not architecture-enforcement infrastructure. |
| Header joins/barriers, modifier/name indentation and identifier movement | Retained class contract §§ Header Boundaries / Processing; #230. Old detached-primary-opener preservation is not adopted. |
| Body braces, member starts, member spacing, comment-only bodies, body directives, optional semicolon | Retained class contract §§ Type Body / Semicolon; #230. The newer common entry-spacing rule supersedes the old “no additional minimum” member-spacing sentence. No body expectation is approved by this checkpoint. |
| Full right-to-left body/base/argument/parameter/name/generic sequence; exhausted width | Retained class contract §§ Processing / Test Contract; #230, with children delivered through their owners. |
| Configuration binding, generic EOL/tab/size rendering | Existing binder/shared utility suites; legacy configuration fixtures retained pending detailed consolidation, not counted as passing coverage. |

## Legacy-fixture reconciliation

The five existing `StructuralHonestyTests/ClassDeclaration` suites remain skipped during this review. Their expectations are not approved merely by retaining them. No legacy fixture has been deleted; final consolidation and any additional test changes return to human review.

| Legacy suite | Review disposition |
| --- | --- |
| `Tests.cs` | Preserve fitting/aligned sections, parent-only discovery, count/mixed/sibling starts in the new Layout suite. Attribute-interior composition moves conceptually to Host. Width examples with inline bodies must be reconciled with #230's earlier body step; this checkpoint uses semicolon-only equivalents where independent. Parameter-attribute cooperation remains accounted for by #261 and the retained class contract. |
| `CompositionTests.cs` | Preserve direct-list normalization and name-relative nesting with already-correct name placement. Do not adopt malformed class names, detached primary openers, unformatted base interiors or inline member-bearing bodies as final class output. Those require #230's composed expectations. Keep clause-interior/exterior preservation in the direct-operation suite rather than treating a composed analyzer run as owner isolation. |
| `WidthTests.cs` | Preserve boundary, section/clauses/list order and declaration-bounds claims. Old root fixtures need #307's class gaps. Nested/member examples, exhausted fallback, empty parameter/type-parameter fallback and body-suffix pressure need the complete #230 sequence before final expectation review. |
| `TriviaTests.cs` | Preserve representative section-owned gap/comment/directive decisions in the new Trivia suite. Remaining generic trivia permutations require consolidation against shared utility coverage. Final-clause/body gap preservation is valid for the section operation, not a final full-class contract; the direct-operation test makes that distinction. |
| `ConfigurationTests.cs` | Keep as inventory until generic rendering/binding cases are reconciled with shared coverage. Do not enable obsolete body-exterior expectations or count blanket-skipped cases as coverage. |

## Parallel coordination

- #274 owns class section/layout decisions and class-specific calls in `VisitClassDeclaration`, `VisitClass`, `ReformatClassStructure` and `ReformatClassLists`.
- #261 owns `AttributeListSyntaxExtensions` interior policy and attribute-list traversal/width changes. Its host cooperation may touch `AttributeHostSyntaxExtensions` and the shared `VisitAttributeHost` / `ReformatAttributeHost` paths in `StructuralHonestySyntaxRewriter.cs`.
- This diff changes no production helper or rewriter. Coordinate those exact seams before implementation; retain immutable explicit context and actual-child-change reconciliation. No concrete #261 blocker is established by the prepared cases, so no child-first dependency is added.
- `Testing/Metadata/MetadataChecks.cs` now discovers the structural-baseline exclusion for classes named `WalkerTests` under `SyntaxKinds.*`; sibling migrations need no per-kind entry. Exclusions retain their reason in the metadata report.
- Native prerequisites #256/#257 are closed. #258 was closed by the maintainer as unnecessary; its historical edge/text is not an active gate and no enforcement framework is claimed.

## Approval boundary

Review the actual new test files, including direct-operation cases and the convention-based walker metadata exclusion. Passing tests establish current behavior, not human acceptance. The retained legacy inventory and broader #230 contract remain pending; this is an initial audited-scope test checkpoint, not completed migration or spec retirement. Production restructuring starts only after human authorization.
