# StructDeclarationSyntax

## Scope And Inherited Contract

`SyntaxKind.StructDeclaration` (`StructDeclarationSyntax`), including ordinary, generic, primary-constructor, partial, file-local, nested, `readonly`, and `ref` structs in every valid combination and containing construct.

Apply the [class declaration contract](class-declaration.md) through the role mapping below. Its referenced [foundation](../foundation.md), [attachment and comment rules](../attachment-and-delimiters.md), and [global test contract](../test-contract.md) remain binding. The differences here map syntax applicability; they introduce no formatting exceptions.

| Authoritative class section | Struct role and ownership |
| --- | --- |
| [Syntax kind and owned layout](class-declaration.md#syntax-kind-and-owned-layout) | Substitute struct for class at every owned boundary. The containing construct owns the declaration/first-attribute start and neighboring declaration separation. The struct owns attribute exterior boundaries, header token boundaries, direct child starts, braces, member boundaries, and any present semicolon; child interiors retain their owners. |
| [Header, spans, and baselines](class-declaration.md#header-spans-and-baselines) | D is the first non-attribute header token's expected structural level. The header begins at the first modifier, otherwise `struct`; its end and header/body/declaration spans use the class definitions. Ordinary header continuations use D + 1; base starts use D + 1; constraints use the declaration-name component's level + 1; braces and standalone semicolons use D; member starts and standalone body comments use D + 1. |
| [Header boundaries and joining](class-declaration.md#header-boundaries-and-joining) | Map the class prefix to the authored struct modifiers and `struct`, and the name to the struct identifier. Authorize the same primary-parameter joining and attribute cooperation for this host. |
| [Base-list placement and cooperation](class-declaration.md#base-list-placement-and-cooperation) | The struct places its direct base-list colon and supplies structural/separation context. All explicit base entries are interfaces; entry boundaries and chopping remain [base-list-owned](base-list.md). |
| [Type body and members](class-declaration.md#type-body-and-members) | The struct owns `{`, each direct member's start, `}`, and intervening boundary trivia. Apply the complete class mapping of block rules from statements to members, including empty/comment-only bodies, grouping, comments, and directive partitions. A struct body is not a `BlockSyntax` child. |
| [Semicolon](class-declaration.md#semicolon) | Apply to every valid semicolon-only struct and present optional post-brace semicolon, with declaration baseline D. Preserve the authored body/terminator form and inline versus standalone placement. |
| [Processing and right-to-left width](class-declaration.md#processing-and-right-to-left-width) | Substitute the struct host for the class host throughout required normalization, attribute cooperation, reconciliation, measurement, width ordering, and stopping. The primary-base-argument stage is inapplicable; skip absent components under the inherited rules. |

## Header And Direct-Owner Cooperation

Preserve modifier order, token spelling, and authored prefix code-line separation. Width may move the identifier below the complete modifier/`struct` prefix; it must not introduce breaks between modifiers or before `struct`. Authored prefix continuations use D + 1 without accumulating levels. The name component uses D on the first header line and D + 1 when continued.

The struct explicitly joins a separated primary-parameter `(` to its identifier or preceding type-parameter child with no space under [whitespace-only joining](../foundation.md#whitespace-only-boundary-joining). Apply and reapply the inherited joins before shape/width decisions and after actual child changes; protective trivia and already-inline spacing remain preserved. Do not join the identifier/`<` boundary. Attached openers inherit the preceding component's structural start; protected detached primary openers and detached type-parameter openers use D + 1, not a previous closer's line.

The struct authorizes the inherited body/member placement and complete remaining width sequence through direct owners: struct → [constraint section](../constraint-sections.md)/[clause](type-parameter-constraint-clause.md), struct → [base list](base-list.md), struct → [primary-parameter list](parameter-list.md), and struct → [type-parameter list](type-parameter-list.md). Base-entry chopping precedes primary-parameter chopping; identifier movement follows parameters, and type-parameter chopping remains last. Interface entries have no primary-base argument stage. Reconcile name-relative constraints, base starts fixed at D + 1, attachment, body placement, and attributes after actual changes before remeasurement.

No mapped operation grants descendant previews, member-interior rewrites, subtree indentation shifts, or compensating ancestor/sibling formatting. All-host constraint placement and independently supported children remain active; ordinary constructors and other members retain their own contracts.

## Test Contract

Apply the complete [class test contract](class-declaration.md#test-contract) with the above roles and valid struct syntax, plus the [global boundary matrix](../test-contract.md#boundary-coverage). All conditional categories apply; require one-fix composition, compilation safety, and second-pass stability.

- Cover every mapped boundary, valid host, member kind, ordinary/generic/primary-constructor combination, partial/file-local/nested form, and valid modifier combination, including `readonly`, `ref`, and `readonly ref`.
- Use only interface base entries; inherit one/two/more-than-two entry, colon, joining/barrier, and placement/chopping coverage. Exercise the width transition directly from base-entry chopping to primary parameters, with no primary-base argument stage.
- Inherit all constraint, attribute, list, body/member, semicolon, trivia, directive, configuration, width stopping, and preservation obligations. Include semicolon-only and post-brace terminators wherever valid, continued names with bases and constraints, primary-opener joins/protection, and preserved authored modifier/keyword separation with no invented prefix breaks.
- Distinguish struct-only start/boundary changes from composed member, nested-type, and child formatting, including children reached through otherwise unformatted syntax. Preserve delegated interiors without bulk shifts.

## Examples

### Struct-owned body and member starts

Struct-only result; field interiors are unchanged.

Before:

```csharp
struct Pair { public int First; public int Second; }
```

After:

```csharp
struct Pair
{
    public int First;
    public int Second;
}
```

### Continued name, primary attachment, and name-relative constraints

Composed struct, base-list, and constraint-section placement. The compact parameter-list interior is unchanged; the continued name does not deepen the base-list baseline.

Before:

```csharp
interface IMarker { }

struct
Box<T>
(T value) : IMarker where T : class { }
```

After:

```csharp
interface IMarker { }

struct
    Box<T>(T value)
    : IMarker
        where T : class
{ }
```
