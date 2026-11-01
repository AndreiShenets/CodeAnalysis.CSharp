# ClassDeclarationSyntax

## Migration Status

[Executable tests](../../../../tests/CodeAnalysis.CSharp.Tests/SyntaxKinds/ClassDeclaration/) approved at `c92d6fa` in [#312](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/312) govern the selected scope of [#274](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/274): class-owned header continuations and primary-parameter attachment, attribute/base/constraint placement, direct-member starts and spacing, structural baselines, and the covered attribute/section/base width stopping points. Child interiors retain their owners. Implementation requires separate human review.

The prose below remains for **unmigrated interactions and mapped hosts**, including structs and records that reference these sections. It does not override the approved class fixtures or the [common defaults](../../../agents/formatter-common-rules.md). Broader class completion remains [#230](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/230); child-owned transformations remain with their syntax-kind tasks. The remaining width fallbacks, body/trivia variants and all-host coverage are not claimed complete by the selected test suite.

## Syntax Kind And Owned Layout

`SyntaxKind.ClassDeclaration` (`ClassDeclarationSyntax`), including ordinary, generic, primary-constructor, partial, file-local, and nested classes wherever the source is valid. The [struct](struct-declaration.md), [record-class](record-declaration.md), and [record-struct](record-struct-declaration.md) contracts map the rules below to their own host boundaries and applicable components; independently specified children retain their all-host contracts.

| Component / boundary | Class-owned placement / delegated interior |
| --- | --- |
| Declaration start, including the first attribute list | Containing construct owns placement and separation from neighboring declarations |
| Attribute lists | Class owns inter-list and final-list/header boundaries under [attribute exterior placement](attribute-list.md#host-owned-exterior-placement); list interiors remain delegated |
| Modifiers, `class`, identifier | Class-owned token boundaries, authored continuations, and eligible identifier movement |
| Type-parameter list | Class places `<`; entries, separators, and closer belong to [type-parameter list](type-parameter-list.md) |
| Primary-constructor parameter list | Class places `(` and joins eligible separation; interiors belong to [parameter list](parameter-list.md) |
| Base list | Class places the direct child's colon start and supplies placement context; colon/entry/separator boundaries belong to [base list](base-list.md) |
| Constraint clauses | Class places the section and clause starts under [constraint sections](../constraint-sections.md); interiors belong to [constraint clause](type-parameter-constraint-clause.md) |
| `{`, direct members, `}` | Class owns both braces, each member's start, and intervening boundary trivia; member interiors remain delegated |
| Present semicolon | Class owns its boundary, whether it replaces the braced body or follows `}` |

A class's braced type body is not a `BlockSyntax` child. Each member-list entry is a direct child. Placing a member changes its start, not all lines in its subtree; independently supported member and descendant formatters apply through their own operations.

Shared rules: [foundation](../foundation.md), [attachment and comments](../attachment-and-delimiters.md), and [test contract](../test-contract.md). Use the [glossary](../../../../GLOSSARY.md), including the distinction between expansion, chopping, and intact-child placement.

## Header, Spans, And Baselines

The declaration baseline **D** is the first non-attribute header token's expected structural level, supplied by the containing construct. The header begins at the first modifier, or `class` without modifiers. It ends at the last constraint token, otherwise the last base-list token, primary-parameter closer, type-parameter closer, or identifier, in that order of presence.

Classify the header by that first-through-last token span after eligible joining. Physical breaks inside direct children, comments, and literals count. Attributes and trivia preceding the first header token are outside this span. The body span is `{` through `}`; the declaration's non-attribute span ends at its last present `;`, otherwise `}`. Exterior trailing comments do not make those spans multiline; their text still participates in relevant full-line width.

| Component starting on a later code line | Baseline |
| --- | --- |
| Ordinary header parts: modifiers, `class`, identifier, detached `<`, protected detached primary-parameter `(` | D + 1; successive breaks do not add levels |
| Leading base-list colon and separated base entries | D + 1, independently of class-name continuation |
| Constraint-clause starts | Declaration-name component's level + 1 under the shared section contract |
| Body braces and standalone semicolon | D |
| Direct member starts and standalone body comments | D + 1 |

Attached list openers inherit their preceding component's structural start level under their child contracts. An attached primary-parameter list after `>` inherits the type-parameter component's start, not its closer's line. Closing delimiters never establish a new class-body baseline.

## Header Boundaries And Joining

Join a separated primary-parameter `(` to the identifier or preceding type-parameter child with no space under [whitespace-only joining](../foundation.md#whitespace-only-boundary-joining). Join before classifying shape or width, and reapply after actual child changes. Recalculate the list baseline after attachment; preserve already-inline spacing and protective trivia. The identifier/`<` boundary does not join.

At other direct header boundaries, preserve authored code-line separation, correct owned indentation/EOLs/comments, and remove structural blank lines under the shared rules. Preserve inline spacing and delegated interiors. Width may move the identifier below the modifier/`class` prefix; it introduces no split between modifiers or before `class`. Authored breaks at those boundaries remain accepted with ordinary continuation indentation.

Apply [attribute exterior placement and cooperation](attribute-list.md#host-owned-exterior-placement) to the complete non-attribute declaration span defined above. Attribute-only multiline content does not itself make the header/body multiline. The containing construct owns the first list's start; attribute sequence grouping and documentation interiors remain preserved.

## Base-List Placement And Cooperation

A fitting single-line base list may remain beside a single-line preceding header. Preserve an authored leading colon and a trailing colon whose first entry already starts on a later line. When introducing separation, place the colon on a leading continuation line at D + 1.

Require the base entries below the preceding header when that header or the base list is multiline, a shared comment rule requires separation, or width processing reaches base-list placement. The preceding header ends at the primary-parameter closer, otherwise the type-parameter closer or identifier. Preserve an authored trailing colon in this separated form; the base-list operation owns first-entry placement below it. Keep an already-separated base list separated.

Placement and chopping are distinct operations. A fitting one- or two-entry list whose colon and entries occupy one continuation line may stay together. The [base-list contract](base-list.md) owns count, multiline, and width chopping, including chopping after a trailing-colon/first-entry break. A multiline class prefix alone does not chop an otherwise single-line base list or its primary-base arguments.

The class supplies the base list's structural context and requested separation, places its colon boundary, and reconciles actual child changes. Leading-colon/first-entry joining belongs to the base list; type/argument-opener joining belongs to [primary-constructor base type](primary-constructor-base-type.md). Reapply eligible child joins and settle their baselines before the next shape or width decision.

Apply the [constraint-section contract](../constraint-sections.md) after base placement and reconcile it after actual header changes. Base-list continuations stay at D + 1 even when a continued class name makes constraint starts D + 2. Clause interiors and individual base-type interiors remain delegated.

## Type Body And Members

Place `{` below the header at D when the header is multiline, the body is multiline, the body contains members, an included boundary comment requires separation, or the eligible body-width step requires it. A compact empty body moves intact. Preserve an already-separated body; remove structural gaps between header and body while preserving comments and directives.

For the class-owned braced interior, apply the [block canonical-shape and comment-only-body rules](block.md#accepted-layouts-triggers-and-canonical-shape) and [block boundary-trivia rules](block.md#blank-lines-comments-and-directives), substituting **direct member** for **direct statement**, and class ownership for the block-owned braces and entry boundaries. In particular:

- Every direct member starts on its own line at D + 1; a member-bearing body's `}` starts on its own line at D.
- An attributed member starts at its first `[`. Nested classes and every other member kind receive the same start placement; their own interiors remain delegated.
- Apply the [common entry-spacing defaults](../../../agents/formatter-common-rules.md#structural-layout), preserving larger authored gaps. The approved class member fixture proves blank-line insertion around a multiline member. Remove structural gaps at the body's beginning/end using the referenced directive-partition and comment rules.
- Compact comment-free empty braces stay compact, and authored multiline empty braces do not collapse. Comment-only bodies follow the referenced block rules after class-owned body placement; header relocation precedes body-internal width decisions.
- Standalone interior comments use member indentation, including before `}`. Same-line trailing comments retain their attachment; documentation interiors and disabled text remain exact.

This mapping does not grant the class permission to rewrite a member's interior, to shift descendant indentation as a unit, or to format sibling declarations owned by an unformatted container.

## Semicolon

Apply the [method semicolon placement and comment policy](method-declaration.md#semicolon), mapping its declaration baseline to D. This applies both to a semicolon-only class and to a present optional semicolon following a braced class body. Preserve authored inline versus standalone placement; a standalone semicolon and its guarding comments use D. A multiline header alone does not detach an inline semicolon, and semicolon movement is not a width fallback. Preserve all body and terminator tokens; never convert between semicolon-only and braced forms.

## Processing And Right-To-Left Width

Apply required joins, owned indentation, base placement, count/multiline chopping, constraint-section placement, type-body/member placement, and already-triggered child normalization before width-only decisions. Reconcile actual child changes with class attributes, header/body shape, joins, and structural baselines. Apply [attribute exterior width placement](attribute-list.md#parent-cooperation-and-width-processing) before the ordinary class sequence.

Use [declaration-bounded full-line measurement](../foundation.md#trigger-model) and the [shared stopping rules](../foundation.md#right-to-left-width-processing). While a relevant line remains overlong, apply these eligible steps in order:

| Step | Operation and owner |
| --- | --- |
| 1 | Class moves the braced body below the header, preserving compact empty braces. Normalize class-owned body boundaries before moving left. Semicolon-only classes skip this step. |
| 2 | Class chops/places the whole constraint section, then eligible clause owners expand still-overlong clauses right to left. Reconcile section/body placement after each change. |
| 3 | Class separates the base list from the preceding header, preserving an authored trailing colon. |
| 4 | Base-list owner chops its entries; entry/type interiors remain delegated. |
| 5 | Base-list owner requests eligible primary-base formatting through its direct entry; the primary-base owner requests argument chopping through its direct argument list. |
| 6 | Class requests chopping of a nonempty primary-constructor parameter list. |
| 7 | Class moves its identifier component to D + 1, preserving attachment and authored separation of its following lists. Recalculate name-relative constraints and list baselines. |
| 8 | Class requests type-parameter chopping as the final fallback under the type-parameter-list contract. |

After each actual change, reconcile required layout, reapply eligible joins, recalculate changed baselines, and remeasure before continuing. Stop additional width breaks when the affected lines fit. Skip absent components, empty-list chopping, and already-performed steps without reordering. Required base-list count or multiline chopping is not postponed to step 4.

The cooperation path is class → base list → primary-base entry → argument list. Each owner edits only its own boundaries and direct-child starts. The class may observe a direct child's physical span and results and request its contracted operation; this authorizes no descendant previews, direct class edits inside base entries, or extra type-name splitting. Independent and parent-requested formatting must respect the same earlier eligible steps and reach a stable result in one fix.

[Supplied-type-argument cooperation](type-argument-list.md#parent-cooperation-and-width-processing) additionally passes through base-entry/type/name owners to their lists. Required generic-name attachment and list normalization precede optional width steps; width-only supplied-type-argument chopping follows the available eligible class sequence, including base placement/chopping and primary-base value arguments. Reconcile actual child-induced multiline shape with class/base/constraint/body placement before further decisions. This preserves declaration type-parameter ordering and grants no direct class edits inside type arguments.

Keep unavoidable overlength when no permitted transformation can help. Overlength confined to a body, delegated interior, or detached trailing comment does not justify earlier header changes that cannot shorten that line. Preserve previous breaks after later chopping makes lines shorter.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply; require one-fix composition and second-pass stability.

- Every ownership-table boundary and every valid class host; ordinary/generic/primary-constructor combinations, nested and partial classes, modifiers, file-local applicability, braced and semicolon-only forms, and optional post-brace semicolons.
- Inline and authored-continued headers, detached type parameters, joined/protected primary parameters, no invented prefix splits, and distinct declaration/name/list/constraint/body baselines. Exercise continued names with both bases and constraints.
- Base lists with one, two, and more than two entries; fitting intact continuations, trailing-colon chopping, partial entry splits, multiline base types/arguments, both colon positions, joins/barriers, and unchanged delegated type interiors.
- Class-only member-start/body changes versus composed member, nested-class, attribute, list, and expression formatting. Include members with unsupported interiors to prove no subtree shifts or compensating ancestor work.
- Nonempty, compact empty, multiline empty, and comment-only bodies; exact inter-member grouping, brace-adjacent cleanup, member attributes/documentation, final interior comments, and directive-partitioned gaps.
- Inherit constraint-section, list, attribute, braced-body, and semicolon coverage for the mapped boundaries; include interaction with trailing terminator comments, multiline comments, directives, active-symbol variants, and preserved disabled text.
- Each width stopping point and its interactions: body before constraints; section before clauses; base placement before entry chopping; entry chopping before primary-base arguments; arguments before primary parameters; parameters before identifier movement; generics last. Use at most two base entries when isolating a width-only base-chopping case, so the count trigger does not preempt it.
- Required count/multiline normalization before width, joining that removes a multiline trigger, changed parent baselines before child measurement, exhausted steps, and overlong body/child lines that must not cause unrelated header wrapping. Render the same structural mappings with configured tabs/custom sizes/EOLs.

## Examples

### Class-owned member starts

Before:

```csharp
class C { int first; int second; }
```

After:

```csharp
class C
{
    int first;
    int second;
}
```

### Multiline primary header places a fitting base call

The parameter-list interior is already canonical. Class placement and base-list/primary-base cooperation leave the short argument list intact.

Before:

```csharp
class Base(int value) { }

class Derived(
    int value
) : Base(value) { }
```

After:

```csharp
class Base(int value) { }

class Derived(
    int value
)
    : Base(value)
{ }
```

### Continued names retain distinct section baselines

Before:

```csharp
class Base { }

class
C<T> : Base where T : class { }
```

After (composed class and constraint-section placement):

```csharp
class Base { }

class
    C<T>
    : Base
        where T : class
{ }
```

### Width-only base-entry chopping

With `max_line_length = 40`, the base list is already separated and has only two entries. Its line exceeds the limit; entry chopping suffices without changing either type interior.

Before:

```csharp
interface IFirstLongContractName { }
interface ISecondLongContractName { }

class C
    : IFirstLongContractName, ISecondLongContractName
{ }
```

After:

```csharp
interface IFirstLongContractName { }
interface ISecondLongContractName { }

class C
    : IFirstLongContractName,
    ISecondLongContractName
{ }
```

### Body and semicolon keep the declaration baseline

Before:

```csharp
class
    C { }
        ;
```

After:

```csharp
class
    C
{ }
;
```
