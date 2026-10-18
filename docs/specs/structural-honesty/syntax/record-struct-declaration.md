# RecordDeclarationSyntax: Record Structs

## Scope And Inherited Contract

`SyntaxKind.RecordStructDeclaration` (`RecordDeclarationSyntax`): `record struct` declarations, including non-positional, positional, generic, partial, file-local, nested, and `readonly` forms in every valid combination and containing construct. Record classes follow their [own host mapping](record-declaration.md).

Apply the [class declaration contract](class-declaration.md) through the role mapping below. Its referenced [foundation](../foundation.md), [attachment and comment rules](../attachment-and-delimiters.md), and [global test contract](../test-contract.md) remain binding. The differences here map syntax applicability; they introduce no formatting exceptions.

| Authoritative class section | Record-struct role and ownership |
| --- | --- |
| [Syntax kind and owned layout](class-declaration.md#syntax-kind-and-owned-layout) | Substitute record struct for class at every owned boundary. The containing construct owns the declaration/first-attribute start and neighboring declaration separation. The record struct owns attribute exterior boundaries, header token boundaries, direct child starts, braces, member boundaries, and any present semicolon; child interiors retain their owners. |
| [Header, spans, and baselines](class-declaration.md#header-spans-and-baselines) | D is the first non-attribute header token's expected structural level. The header begins at the first modifier, otherwise `record`; its end and header/body/declaration spans use the class definitions. Ordinary header continuations use D + 1; base starts use D + 1; constraints use the declaration-name component's level + 1; braces and standalone semicolons use D; member starts and standalone body comments use D + 1. |
| [Header boundaries and joining](class-declaration.md#header-boundaries-and-joining) | Map the class prefix to the authored modifiers and `record struct`, and the name to the record identifier. The positional parameter list occupies the primary-constructor parameter role; authorize the same joining and attribute cooperation for this host. |
| [Base-list placement and cooperation](class-declaration.md#base-list-placement-and-cooperation) | The record struct places its direct base-list colon and supplies structural/separation context. All explicit base entries are interfaces; entry boundaries and chopping remain [base-list-owned](base-list.md). |
| [Type body and members](class-declaration.md#type-body-and-members) | The record struct owns `{`, each explicit direct member's start, `}`, and intervening boundary trivia. Apply the complete class mapping of block rules from statements to members, including empty/comment-only bodies, grouping, comments, and directive partitions. A record-struct body is not a `BlockSyntax` child. |
| [Semicolon](class-declaration.md#semicolon) | Apply to every valid semicolon-only record struct, positional or non-positional, and present optional post-brace semicolon, with declaration baseline D. Preserve the authored body/terminator form and inline versus standalone placement. |
| [Processing and right-to-left width](class-declaration.md#processing-and-right-to-left-width) | Substitute the record-struct host for the class host throughout required normalization, attribute cooperation, reconciliation, measurement, width ordering, and stopping. The primary-base-argument stage is inapplicable; skip absent components under the inherited rules. |

## Header And Direct-Owner Cooperation

Preserve modifier order, token spelling, and authored code-line separation within the complete modifier/`record struct` prefix. Width may move the identifier below that prefix; it must not introduce breaks between modifiers, before `record`, or between `record` and `struct`. Authored prefix continuations use D + 1 without accumulating levels. The name component uses D on the first header line and D + 1 when continued. Never add, remove, or replace a declaration keyword.

The record struct explicitly joins a separated positional-parameter `(` to its identifier or preceding type-parameter child with no space under [whitespace-only joining](../foundation.md#whitespace-only-boundary-joining). Apply and reapply the inherited joins before shape/width decisions and after actual child changes; protective trivia and already-inline spacing remain preserved. Do not join the identifier/`<` boundary. Attached openers inherit the preceding component's structural start; protected detached parameter openers and detached type-parameter openers use D + 1, not a previous closer's line.

The record struct authorizes the inherited body/member placement and complete remaining width sequence through direct owners: record struct → [constraint section](../constraint-sections.md)/[clause](type-parameter-constraint-clause.md), record struct → [base list](base-list.md), record struct → [positional-parameter list](parameter-list.md), and record struct → [type-parameter list](type-parameter-list.md). Base-entry chopping precedes positional-parameter chopping; identifier movement follows parameters, and type-parameter chopping remains last. Interface entries have no primary-base argument stage. Reconcile name-relative constraints, base starts fixed at D + 1, attachment, body placement, and attributes after actual changes before remeasurement.

No mapped operation grants descendant previews, member-interior rewrites, subtree indentation shifts, or compensating ancestor/sibling formatting. All-host constraint placement and independently supported children remain active. Synthesized record members have no source layout: only authored members participate in member placement and grouping; positional parameters remain parameter-list entries, not source body members.

## Test Contract

Apply the complete [class test contract](class-declaration.md#test-contract) with the above roles and valid record-struct syntax, plus the [global boundary matrix](../test-contract.md#boundary-coverage). All conditional categories apply; require one-fix composition, compilation safety, and second-pass stability.

- Cover every mapped boundary, valid host, explicit member kind, non-positional/positional/generic combination, partial/file-local/nested form, and valid modifier combination, including `readonly`. Exercise authored breaks within the modifier/`record struct` prefix without keyword changes or invented prefix breaks.
- Use only interface base entries; inherit one/two/more-than-two entry, colon, joining/barrier, and placement/chopping coverage. Exercise the width transition directly from base-entry chopping to positional parameters, with no primary-base argument stage.
- Inherit all constraint, attribute, list, body/member, semicolon, trivia, directive, configuration, width stopping, and preservation obligations. Include semicolon-only and post-brace terminators in positional and non-positional forms, continued names with bases and constraints, and positional-opener joins/protection.
- Cover positional-parameter attributes with valid `property:`, `field:`, and `param:` targets under the existing attribute/list contracts, including multiline attributes and changed parameter baselines.
- Distinguish record-struct-only start/boundary changes from composed member, nested-type, and child formatting, including children reached through otherwise unformatted syntax. Cover empty authored bodies and semicolon-only positional records without treating synthesized members as body contents or shifting delegated interiors.

## Examples

### Record-struct-owned body and member starts

Record-struct-only result; field interiors are unchanged.

Before:

```csharp
record struct Pair { public int First; public int Second; }
```

After:

```csharp
record struct Pair
{
    public int First;
    public int Second;
}
```

### Authored multi-keyword prefix separation

Record-struct-only result. Preserve both authored prefix breaks with flat continuation indentation; the fitting positional list and inline semicolon remain intact. Synthesized members require no source body.

Before:

```csharp
public readonly record
struct
Point(int X);
```

After:

```csharp
public readonly record
    struct
    Point(int X);
```
