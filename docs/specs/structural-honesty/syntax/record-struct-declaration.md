# RecordDeclarationSyntax: Record Structs

## Scope And Inherited Contract

`SyntaxKind.RecordStructDeclaration` (`RecordDeclarationSyntax`): `record struct` declarations, including non-positional, positional, generic, partial, file-local, nested, and `readonly` forms in every valid combination and containing construct. Record classes follow their [reviewed executable contract](../../../../tests/CodeAnalysis.CSharp.Tests/SyntaxKinds/RecordDeclaration/).

The role mapping below retains this kind's requirements under [#277](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/277). The approved [class tests](../../../../tests/CodeAnalysis.CSharp.Tests/SyntaxKinds/ClassDeclaration/) illustrate shared placement patterns; they do not approve or complete the record-struct migration. The [foundation](../foundation.md), [attachment and comment rules](../attachment-and-delimiters.md), and [global test contract](../test-contract.md) remain binding.

| Component | Record-struct role and ownership |
| --- | --- |
| Syntax kind and owned layout | The containing construct owns the declaration/first-attribute start and neighboring declaration separation. The record struct owns attribute exterior boundaries, header token boundaries, direct child starts, braces, member boundaries, and any present semicolon; child interiors retain their owners. |
| Header, spans, and baselines | D is the first non-attribute header token's expected structural level. The header runs from the first modifier, otherwise `record`, through the last constraint, base list, positional-parameter list, type-parameter list or identifier, in that order of presence. The body span runs from `{` through `}`; the non-attribute declaration ends at its final token. Exterior trivia is excluded from these spans. Ordinary header continuations use D + 1; base starts use D + 1; constraints use the declaration-name component's level + 1; braces and standalone semicolons use D; member starts and standalone body comments use D + 1. |
| Header boundaries and joining | The prefix is the authored modifiers and `record struct`, and the name is the record identifier. Apply positional-parameter joining below and [attribute exterior placement](attribute-list.md#host-owned-exterior-placement). |
| Base-list placement and cooperation | The record struct places its direct base-list colon and supplies structural/separation context. All explicit base entries are interfaces; entry boundaries and chopping remain [base-list-owned](base-list.md). |
| Type body and members | The record struct owns `{`, each explicit direct member's start, `}`, and intervening boundary trivia. Apply the [block rules](block.md) with direct members in place of statements, including empty/comment-only bodies, grouping, comments, and directive partitions. A record-struct body is not a `BlockSyntax` child. |
| Semicolon | Apply to every valid semicolon-only record struct and present optional post-brace semicolon, with declaration baseline D. Preserve the authored body/terminator form and inline versus standalone placement. |
| Processing and right-to-left width | After required layout and attribute exterior placement, apply body placement, whole-section placement, clause expansion, base placement, base-entry chopping, positional-parameter chopping, identifier movement, then type-parameter chopping; remeasure and stop when lines fit. Skip absent components. Interface entries have no primary-base-argument stage. |

## Header And Direct-Owner Cooperation

Preserve modifier order, token spelling, and authored code-line separation within the complete modifier/`record struct` prefix. Width may move the identifier below that prefix; it must not introduce breaks between modifiers, before `record`, or between `record` and `struct`. Authored prefix continuations use D + 1 without accumulating levels. The name component uses D on the first header line and D + 1 when continued. Never add, remove, or replace a declaration keyword.

The record struct explicitly joins a separated positional-parameter `(` to its identifier or preceding type-parameter child with no space under [whitespace-only joining](../foundation.md#whitespace-only-boundary-joining). Apply and reapply the inherited joins before shape/width decisions and after actual child changes; protective trivia and already-inline spacing remain preserved. Do not join the identifier/`<` boundary. Attached openers inherit the preceding component's structural start; protected detached parameter openers and detached type-parameter openers use D + 1, not a previous closer's line.

The record struct authorizes the inherited body/member placement and complete remaining width sequence through direct owners: record struct → [constraint section](../constraint-sections.md)/[clause](type-parameter-constraint-clause.md), record struct → [base list](base-list.md), record struct → [positional-parameter list](parameter-list.md), and record struct → [type-parameter list](type-parameter-list.md). Base-entry chopping precedes positional-parameter chopping; identifier movement follows parameters, and type-parameter chopping remains last. Interface entries have no primary-base argument stage. Reconcile name-relative constraints, base starts fixed at D + 1, attachment, body placement, and attributes after actual changes before remeasurement.

No mapped operation grants descendant previews, member-interior rewrites, subtree indentation shifts, or compensating ancestor/sibling formatting. All-host constraint placement and independently supported children remain active. Synthesized record members have no source layout: only authored members participate in member placement and grouping; positional parameters remain parameter-list entries, not source body members.

## Test Contract

Cover the roles above with valid record-struct syntax and the [global boundary matrix](../test-contract.md#boundary-coverage). All conditional categories apply; require one-fix composition, compilation safety, and second-pass stability.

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
