# Structural Honesty Specs

Retained formatting contracts for `ASCA0001`. Start formatter work with the [formatter workflow](../../../.agents/skills/formatter-workflow/SKILL.md); use this inventory to account for unmigrated requirements. Use complete `Before` / `After` code blocks when clarifying behavior.

## Sources And Status

Human-reviewed executable tests are the primary detailed behavioral contract for migrated scope under [rollout plan #244](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/244). Installing the workflow migrates no syntax kind. Identify the exact reviewed scope and commit from its issue/PR; passing or merely committed tests do not establish acceptance.

Syntax specs and referenced shared rules retain unmigrated behavioral requirements. Before retiring any requirement, record its reviewed test/guidance home or explicit linked unresolved work in the migration issue/PR, and update the affected navigation. Shared requirements still used by unmigrated kinds remain accounted for. Surface disagreements for human reconciliation rather than silently choosing behavior from tests or implementation.

The formatter skill's [architecture reference](../../../.agents/skills/formatter-workflow/references/architecture.md) governs implementation ownership; older contextual-observation permissions do not authorize parent-based decisions or deeper-child inspection. Preserve their behavioral requirements for reconciliation during migration, not their rejected implementation shortcuts.

| Source | Authority |
| --- | --- |
| Human-reviewed executable tests | Primary detailed behavioral contract for their explicitly migrated scope |
| [Syntax specs](#syntax-specs) | Retained requirements for unmigrated syntax kinds, hosts, and interactions |
| [Shared rules](#shared-rules) | Retained cross-cutting requirements where referenced by unmigrated scope |
| [Common defaults](../../../.agents/skills/formatter-workflow/references/common-rules.md) | Agreed cross-cutting defaults; syntax-specific rules remain in their owning contracts |
| [Domain glossary](../../../GLOSSARY.md) | Agreed terminology, maintained through domain-modeling |
| Architecture decisions, when present under `docs/adr/` | Decision history and rationale |
| [Original article](https://github.com/AndreiShenets/AndreiShenets/blob/main/code-style-holy-wars/README.md) | Motivation and visual-design principles, not an exhaustive formatting contract |
| [Legacy family specs](legacy/) and legacy Roslynator tests | Historical proposals and examples; neither expectations nor diagnostic markup are binding without explicit adoption |
| Unreviewed tests and current implementation | Evidence of current behavior, not authority for new requirements |

### Confirmed Clarifications For This Iteration

The following decisions are confirmed independently of the legacy examples linked below. Confirmation does not adopt the rest of those files:

- [Assignment placement](legacy/statements/returns-yields-and-body-expressions.md): a short assigned expression may stay inline or start on an author-selected indented line; an expression that is itself multiline starts below the assignment, one indentation level beyond the host's baseline.
- [Chains](legacy/expressions/chains.md): the additional single-line expansion condition is a line longer than 80 characters with at least three structural hops. Any multiline part also requires chain expansion. `.`, `?.`, and `!.` have equivalent layout roles and lead continuation lines. A single-line initial call may stay together, but its access still counts; nested chains have independent hop counts.

Other confirmed rules are stated in the syntax and shared contracts below, including [rewrite ownership and contextual observation](foundation.md#rewrite-ownership-and-contextual-observation).

### Decision History

- [Accepted layouts and canonical shapes](../../adr/0001-accepted-layouts-with-canonical-shapes.md)
- [Structural layout without inline-spacing normalization](../../adr/0002-structural-layout-without-inline-spacing-normalization.md)
- [Explicit boundary joining before layout](../../adr/0003-explicit-boundary-joining-before-layout.md)

## Syntax Specs

Specify agreed behavior and support per Roslyn syntax kind. Kinds represented by one concrete syntax class share implementation and executable test suites under [syntax-class grouping](../../../.agents/skills/formatter-workflow/references/architecture.md#implementation-shape); each kind's requirements and migration status remain explicit. Each contract identifies its host scope, owned boundaries, delegated interiors, and approved contextual cooperation. Shared mechanics are referenced; local exceptions are explicit.

| Syntax kind | Spec |
| --- | --- |
| `CompilationUnit` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/CompilationUnit/) — approved through `d47ac14` in [#307](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/307). Revised spacing (multiline statements, always-separated classes, exempt using directives) is implemented and awaits human implementation review. Spec retired under [#271](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/271). |
| `NamespaceDeclaration` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/NamespaceDeclaration/) — approved at `c32a309` in [#316](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/316), tracked in [#178](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/178). Implementation in progress; separate human implementation review remains required. |
| `FileScopedNamespaceDeclaration` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/FileScopedNamespaceDeclaration/) — approved at `c32a309` in [#316](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/316), tracked in [#179](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/179). Implementation in progress; separate human implementation review remains required. |
| `UsingDirective` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/UsingDirective/) — direct-boundary scope approved at `442e050` in [#334](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/334), tracked in [#232](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/232). Implementation awaits separate human review. NameEquals and target interiors remain [excluded](exclusions.md#using-directives), with NameEquals work under [#330](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/330). |
| `ExternAliasDirective` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ExternAliasDirective/) — approved at `442e050` in [#334](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/334), tracked with UsingDirective in [#232](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/232). Separate syntax-class formatter; implementation awaits human review. |
| `MethodDeclaration` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/) — owner-level contract approved at `0cd076c` in [#345](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/345), tracked in [#273](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273). Spec retired; requirement accounting is in that PR. Implementation awaits separate human review. Parameter-opener joining remains [#45](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/45); broader explicit-interface normalization/offsets remain [#51](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/51). Child interiors retain their own contracts. |
| `LocalFunctionStatement` attribute-sequence placement | [syntax/local-function-statement.md](syntax/local-function-statement.md) |
| `ConstructorDeclaration` | [syntax/constructor-declaration.md](syntax/constructor-declaration.md) |
| `EnumMemberDeclaration` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/EnumMemberDeclaration/) — member-owned attribute exterior/name-placement scope approved at `d10eced` in [#348](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/348), tracked in [#181](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/181). Implementation awaits separate human review. Enum starts/separators remain EnumDeclaration-owned; value-clause interiors remain [#95](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/95). No equals-specific policy is introduced. |
| `FieldDeclaration` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/FieldDeclaration/) — field-owned modifiers, declaration-start, terminator and attribute-exterior scope approved at `10b990a` in [#347](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/347), tracked in [#182](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/182). Implementation awaits separate human review. VariableDeclaration, VariableDeclarator and EqualsValueClause interiors remain [#186](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/186), [#187](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/187) and [#95](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/95). |
| `ClassDeclaration` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ClassDeclaration/) — direct-child placement scope approved at `c92d6fa` in [#312](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/312), tracked in [#274](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/274). Implementation awaits separate human review. Spec deleted; broader completion remains [#230](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/230), and other syntax kinds retain their own contracts/tasks. |
| `StructDeclaration` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/StructDeclaration/) — owner-only scope approved at `1145955` in [#319](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/319), tracked in [#275](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/275). Implementation awaits separate human review. Spec deleted; broader completion remains [#236](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/236), and child interiors retain their owning tasks. |
| `RecordDeclaration` | [Shared record tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/RecordDeclaration/) — record-class scope approved at `f9ef371` and implementation reviewed/merged in [#321](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/321), completing [#276](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/276). The syntax-class formatter covers both record kinds; test consolidation merged in [#320](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/320). Child-width deferrals remain [#264](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264)/[#265](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/265), broader work [#237](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/237). |
| `RecordStructDeclaration` | [Shared record tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/RecordDeclaration/) — migrated scope reviewed and merged at `d791389` in [#320](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/320), using the existing shared syntax-class formatter. Spec retired under [#277](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/277); requirement accounting remains there. Child-width deferrals remain [#264](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264)/[#265](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/265); broader completion stays with [#238](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/238). |
| `BaseList` across all valid hosts | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/BaseList/) — visual contract approved at `f5929d9` in [#331](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/331), tracked in [#270](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270). Includes count/local-length/multiline/width chopping and owned joins, with declaration-owned whole-list placement. The list and colon share their current-start baseline; the extension applies entry offsets. The additional exterior-semicolon regression at `b627d25` remains pending test approval. Implementation awaits separate human review; child-interior and broader owner cooperation remain with their recorded tasks. |
| `PrimaryConstructorBaseType` across all valid hosts | [syntax/primary-constructor-base-type.md](syntax/primary-constructor-base-type.md) |
| `BaseConstructorInitializer`, `ThisConstructorInitializer` | [syntax/constructor-initializer.md](syntax/constructor-initializer.md) |
| `AttributeList` | CompilationUnit-hosted scope: [executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/), approved at `a50a4f6` in [#313](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/313); implementation awaits human review. Root/common-interior prose retired; [retained non-root requirements](syntax/attribute-list.md) cover deferred hosts and interactions under [#261](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261). |
| `ParameterList` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/), approved at `46849a1` in [#332](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/332), including empty-interior joining. Spec retired under [#264](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264); implementation awaits separate human review. Per subsequent human scope correction, legacy Method/Extension coordination remains deferred under [#273](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273)/[#131](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/131), and delegate parameter-width ordering/rebasing under [#339](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/339). |
| `TypeParameterList` | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterList/) — fixtures approved at `0e32f63` in [#329](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/329), tracked in [#265](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/265). Implementation uses only the shared `VisitTwice` path. Twelve method integrations are restored unchanged in [#345](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/345); only local-function/extension-block cases remain explicitly skipped under [#132](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/132)/[#131](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/131). The all-host contract is not claimed complete. Separate implementation review remains required. Child interiors remain with their owners, including [#335](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/335); delegate return-type/name placement remains [#336](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/336). |
| `TypeArgumentList` across eligible ordinary-code hosts | [syntax/type-argument-list.md](syntax/type-argument-list.md) |
| `GenericName` identifier/type-argument attachment | [syntax/generic-name.md](syntax/generic-name.md) |
| `InvocationExpression` supplied-type-argument cooperation | [syntax/invocation-expression.md](syntax/invocation-expression.md) |
| `ObjectCreationExpression` supplied-type-argument cooperation | [syntax/object-creation-expression.md](syntax/object-creation-expression.md) |
| `TypeParameterConstraintClause` across all hosts | [Executable tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterConstraintClause/) — approved at `743df81` and delivered in [#333](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/333), tracked in [#266](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/266). Parent-owned [constraint-section placement](constraint-sections.md) remains binding. Method-owned cases are consolidated into the reviewed MethodDeclaration suite in [#345](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/345); duplicate child-width combinations were removed after human review. Guarded-arrow cooperation is restored; the mixed all-host case still awaits [#132](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/132)/[#131](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/131). |
| `ExplicitInterfaceSpecifier` across all hosts, with host-owned following-token cooperation | [syntax/explicit-interface-specifier.md](syntax/explicit-interface-specifier.md) |
| `RefType` across all hosts | [syntax/ref-type.md](syntax/ref-type.md) |
| `ArgumentList` across all hosts | [Retained contract](syntax/argument-list.md), with its own unchanged [empty-list profile](syntax/argument-list.md#empty-lists). Migration [#259](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/259) does not automatically inherit ParameterList's empty-interior joining selection. |
| `ArrowExpressionClause` in methods and constructors | [syntax/arrow-expression-clause.md](syntax/arrow-expression-clause.md) |
| `Block` across all hosts | [syntax/block.md](syntax/block.md) |

## Shared Rules

- [foundation.md](foundation.md): processing, ownership, triggers, whitespace, configuration, and safety
- [attachment-and-delimiters.md](attachment-and-delimiters.md): hosts, attached blocks, leading parts, and comment ownership
- [constraint-sections.md](constraint-sections.md): all-host parent-owned clause starts, section chopping/placement, and child cooperation
- [test-contract.md](test-contract.md): global coverage requirements
- [exclusions.md](exclusions.md): explicitly excluded behavior

## Legacy Family Specs

Reference material only; inherited canonical-output and MVP wording does not establish current requirements.

- [legacy/expressions/](legacy/expressions/): chains, invocation-like forms, operators, object creation, patterns, switch, and query
- [legacy/declarations/](legacy/declarations/): signatures, generics, and expression bodies
- [legacy/statements/](legacy/statements/): headers, guards, returns, yields, and body expressions
