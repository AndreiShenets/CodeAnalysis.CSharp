# Structural Honesty Contracts

Start formatter work with the [formatter workflow](../../../.agents/skills/formatter-workflow/SKILL.md). This page maps `ASCA0001` contracts, not implementation progress. Exact approvals, deferred requirements, and delivery history belong in the linked issues and PRs under [rollout #244](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/244).

## Sources And Status

| Source | Authority |
| --- | --- |
| Human-reviewed executable tests | Detailed behavioral contract for their explicitly reviewed scope; a committed or passing test alone is not approval |
| [Retained syntax requirements](#syntax-specs) and [shared rules](#shared-rules) | Unmigrated requirements until they have reviewed durable homes or explicit linked unresolved work |
| [Common defaults](../../../.agents/skills/formatter-workflow/references/common-rules.md) | Agreed cross-cutting defaults; syntax-specific exceptions stay with their owning contracts |
| [Architecture reference](../../../.agents/skills/formatter-workflow/references/architecture.md) | Implementation ownership; historical child requests or contextual-observation prose grants no exception |
| [Glossary](../../../GLOSSARY.md) | Agreed terminology, not a behavioral contract |
| [Original article](https://github.com/AndreiShenets/AndreiShenets/blob/main/code-style-holy-wars/README.md) and historical proposals | Motivation and examples, not approval of output or diagnostic markup |
| Unreviewed tests and current implementation | Evidence of current behavior, not authority for new requirements |

Preserve requirements outside each reviewed scope, including shared requirements still used elsewhere. Resolve disagreements with the human before changing expectations. Missing parent support does not expand a child's ownership. Use complete Before/After code blocks for behavior discussion.

## Executable Contracts

Suites are grouped by [concrete syntax class](../../../.agents/skills/formatter-workflow/references/architecture.md#implementation-shape), with explicit coverage for each represented kind. These links identify reviewed scope, not full-kind or all-host completion. Consult the owner for exact approvals and retained coverage.

| Syntax class (without `Syntax`) | Executable suite | Scope and requirement accounting |
| --- | --- | --- |
| CompilationUnit | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/CompilationUnit/) | Direct entries and spacing: [#271](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/271) |
| NamespaceDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/NamespaceDeclaration/) | Direct placement, delegated name interiors: [#178](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/178) |
| FileScopedNamespaceDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/FileScopedNamespaceDeclaration/) | Direct placement, delegated name interiors: [#179](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/179) |
| UsingDirective | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/UsingDirective/) | Direct boundaries: [#232](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/232); [interior exclusions](exclusions.md#using-directives), NameEquals [#330](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/330) |
| ExternAliasDirective | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ExternAliasDirective/) | Separate concrete owner under [#232](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/232) |
| MethodDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/) | Owned header/body placement: [#273](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273); joins [#45](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/45), broader specifier cooperation [#51](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/51) |
| ExplicitInterfaceSpecifier | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ExplicitInterfaceSpecifier/) | Name/terminal-dot boundary and host following-token baselines: [#51](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/51); method and attached-list composition stays in the respective host/list suites; name interiors [#78](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/78)/[#79](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/79)/[#242](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/242) |
| InterfaceDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/InterfaceDeclaration/) | Selected declaration scope: [#128](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/128) |
| DelegateDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/DelegateDeclaration/) | Selected declaration scope: [#35](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/35); ownership/retained interactions [#359](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/359) |
| EnumDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/EnumDeclaration/) | Enum-owned layout: [#180](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/180) |
| ConstructorDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorDeclaration/) | Owned placement and retained composition: [#272](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/272); missing joins [#45](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/45) |
| EnumMemberDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/EnumMemberDeclaration/) | Attribute exterior/name placement: [#181](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/181); value interiors [#95](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/95) |
| FieldDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/FieldDeclaration/) | Field-owned boundaries: [#182](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/182); child owners [#186](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/186), [#187](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/187), [#95](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/95) |
| ClassDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ClassDeclaration/) | Owned declaration scope: [#274](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/274); retained composition accounting [#358](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/358) |
| ExtensionBlockDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ExtensionBlockDeclaration/) | Owned header, section, body and member placement: [#131](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/131) |
| StructDeclaration | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/StructDeclaration/) | Owned declaration scope: [#275](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/275); broader completion [#236](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/236) |
| RecordDeclaration | [Shared tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/RecordDeclaration/) | Record class/struct scopes: [#276](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/276)/[#277](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/277); broader completion [#237](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/237)/[#238](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/238) |
| BaseList | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/BaseList/) | Owned entry boundaries, joins, and width: [#270](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/270) |
| PrimaryConstructorBaseType | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/PrimaryConstructorBaseType/) | Attachment/argument-width scope and retained broader cooperation: [#269](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/269) |
| ConstructorInitializer | [Shared tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorInitializer/) | Base/this kinds: [#267](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/267)/[#268](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/268); leading-colon/keyword joining remains [#45](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/45) |
| AttributeList | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/) | List interiors: [#261](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261); [retained host exteriors and concrete owners](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/360#issuecomment-6636919265), not all-host delivery |
| ParameterList | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/) | List-owned layout: [#264](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264); host-deferral accounting [#361](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/361), specifier [#51](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/51) |
| TypeParameterList | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterList/) | List interiors: [#265](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/265); local host [#132](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/132); entry interiors [#335](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/335) |
| TypeParameterConstraintClause | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterConstraintClause/) | Clause interiors: [#266](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/266); parent-owned [section contract](constraint-sections.md), retained host [#132](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/132) |
| RefType | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/RefType/) | Owned ref/readonly/type boundaries and regression accounting: [#263](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/263) |
| ArgumentList | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArgumentList/) | List-owned boundaries/width: [#259](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/259) |
| ArrowExpressionClause | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArrowExpressionClause/) | Host-independent clause interiors: [#260](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/260); whole-clause placement stays host-owned |
| Block | [Tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/Block/) | Braces/direct statements and retained mixed-owner requirements: [#262](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/262); body-start placement stays host-owned |

## Syntax Specs

These files retain unmigrated requirements, not current implementation descriptions or new Markdown publication tasks. Do not infer a complete-kind contract from a narrow cooperation rule.

| Retained contract | Scope and owner |
| --- | --- |
| [GenericName](syntax/generic-name.md) | Identifier/opener attachment: [#242](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/242), remaining discussion [#77](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/77) |
| [TypeArgumentList](syntax/type-argument-list.md) | Supplied/omitted list profiles and [invocation](syntax/type-argument-list.md#invocation-cooperation)/[explicit creation](syntax/type-argument-list.md#object-creation-cooperation) cooperation: [#242](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/242); broader owners [#109](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/109)/[#134](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/134) |

The using-host source conflict remains with [#242](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/242); its closed-unmerged PR #243 does not establish target delivery or override the [using-interior exclusion](exclusions.md#using-directives). Historical child-formatting requests retain behavioral ordering requirements, not permission to bypass the architecture.

## Shared Rules

- [Foundation](foundation.md): processing, ownership, triggers, joining eligibility, configuration, safety, and [confirmed assignment/chain decisions](foundation.md#confirmed-layout-decisions).
- [Attachment and delimiters](attachment-and-delimiters.md): host/child boundaries, attached blocks, leading parts, and comment ownership.
- [Constraint sections](constraint-sections.md): parent-owned clause starts, section placement, and width ordering.
- [Test contract](test-contract.md): retained coverage dimensions; shared mechanics are covered at shared seams, not replayed per syntax boundary.
- [Exclusions](exclusions.md): explicitly protected contexts and unsupported source.

## Historical Material

[Backlog conversion #300](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/300#issuecomment-6642150937) records document retirement and unresolved-owner mappings. The [pre-cleanup index](https://github.com/AndreiShenets/CodeAnalysis.CSharp/blob/6c5c07542a047709f2cacdd5658781ad96f1f655/docs/specs/structural-honesty/index.md) preserves approval/delivery checkpoints; [archived family proposals](https://github.com/AndreiShenets/CodeAnalysis.CSharp/tree/6c5c07542a047709f2cacdd5658781ad96f1f655/docs/specs/structural-honesty/legacy) preserve every old example without presenting them as active contracts. Only explicitly adopted decisions carry authority. Withdrawn migrations #278–#299 are not delivered work.

The former ADR files are available in [decision history](https://github.com/AndreiShenets/CodeAnalysis.CSharp/tree/18f7166b117c15b6a3030c20f11d86705191898b/docs/adr), not at deleted working-tree paths. Current behavior and architecture follow the sources above.
