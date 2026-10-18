# RecordDeclarationSyntax: Record Classes

## Scope And Inherited Contract

`SyntaxKind.RecordDeclaration` (`RecordDeclarationSyntax`): record classes written as either `record` or `record class`, including non-positional, positional, generic, partial, file-local, and nested forms in every valid combination and containing construct. Record structs follow their [own host mapping](record-struct-declaration.md).

Apply the [class declaration contract](class-declaration.md) through the role mapping below. Its referenced [foundation](../foundation.md), [attachment and comment rules](../attachment-and-delimiters.md), and [global test contract](../test-contract.md) remain binding. The differences here map syntax applicability; they introduce no formatting exceptions.

| Authoritative class section | Record-class role and ownership |
| --- | --- |
| [Syntax kind and owned layout](class-declaration.md#syntax-kind-and-owned-layout) | Substitute record class for class at every owned boundary. The containing construct owns the declaration/first-attribute start and neighboring declaration separation. The record owns attribute exterior boundaries, header token boundaries, direct child starts, braces, member boundaries, and any present semicolon; child interiors retain their owners. |
| [Header, spans, and baselines](class-declaration.md#header-spans-and-baselines) | D is the first non-attribute header token's expected structural level. The header begins at the first modifier, otherwise `record`; its end and header/body/declaration spans use the class definitions. Ordinary header continuations use D + 1; base starts use D + 1; constraints use the declaration-name component's level + 1; braces and standalone semicolons use D; member starts and standalone body comments use D + 1. |
| [Header boundaries and joining](class-declaration.md#header-boundaries-and-joining) | Map the class prefix to the authored modifiers and `record` or `record class`, and the name to the record identifier. The positional parameter list occupies the primary-constructor parameter role; authorize the same joining and attribute cooperation for this host. |
| [Base-list placement and cooperation](class-declaration.md#base-list-placement-and-cooperation) | The record places its direct base-list colon and supplies structural/separation context. Valid entries include a record-class base, with a primary-base call where valid, and interfaces. Entry interiors retain their respective owners. |
| [Type body and members](class-declaration.md#type-body-and-members) | The record owns `{`, each explicit direct member's start, `}`, and intervening boundary trivia. Apply the complete class mapping of block rules from statements to members, including empty/comment-only bodies, grouping, comments, and directive partitions. A record body is not a `BlockSyntax` child. |
| [Semicolon](class-declaration.md#semicolon) | Apply to every valid semicolon-only record, positional or non-positional, and present optional post-brace semicolon, with declaration baseline D. Preserve the authored body/terminator form and inline versus standalone placement. |
| [Processing and right-to-left width](class-declaration.md#processing-and-right-to-left-width) | Substitute the record-class host for the class host throughout required normalization, attribute cooperation, reconciliation, measurement, every applicable width stage, and stopping. Primary-base arguments retain their stage before positional parameters. |

## Header And Direct-Owner Cooperation

Preserve modifier order, token spelling, and the authored choice between `record` and `record class`; never insert or remove `class`. Preserve authored code-line separation within that prefix. Width may move the identifier below the complete prefix; it must not introduce breaks between modifiers, before `record`, or between `record` and `class`. Authored prefix continuations use D + 1 without accumulating levels. The name component uses D on the first header line and D + 1 when continued.

The record explicitly joins a separated positional-parameter `(` to its identifier or preceding type-parameter child with no space under [whitespace-only joining](../foundation.md#whitespace-only-boundary-joining). Apply and reapply the inherited joins before shape/width decisions and after actual child changes; protective trivia and already-inline spacing remain preserved. Do not join the identifier/`<` boundary. Attached openers inherit the preceding component's structural start; protected detached parameter openers and detached type-parameter openers use D + 1, not a previous closer's line.

The record authorizes the inherited body/member placement and full width sequence through direct owners: record → [constraint section](../constraint-sections.md)/[clause](type-parameter-constraint-clause.md), record → [base list](base-list.md) → [primary-base entry](primary-constructor-base-type.md) → [argument list](argument-list.md), record → [positional-parameter list](parameter-list.md), and record → [type-parameter list](type-parameter-list.md). Whole-base placement and entry chopping precede primary-base arguments; arguments precede positional parameters, then identifier movement and the final type-parameter fallback. Reconcile name-relative constraints, base starts fixed at D + 1, attachment, body placement, and attributes after actual changes before remeasurement.

No mapped operation grants descendant previews, member-interior rewrites, subtree indentation shifts, or compensating ancestor/sibling formatting. All-host constraint placement and independently supported children remain active. Synthesized record members have no source layout: only authored members participate in member placement and grouping; positional parameters remain parameter-list entries, not source body members.

## Test Contract

Apply the complete [class test contract](class-declaration.md#test-contract) with the above roles and valid record-class syntax, plus the [global boundary matrix](../test-contract.md#boundary-coverage). All conditional categories apply; require one-fix composition, compilation safety, and second-pass stability.

- Cover every mapped boundary, valid host, explicit member kind, non-positional/positional/generic combination, partial/file-local/nested form, and valid modifier combination. Exercise both `record` and `record class` without spelling conversion, authored breaks within the multi-keyword prefix, and no invented prefix breaks.
- Inherit base-list and primary-base-call coverage using valid record inheritance and interface entries, including compact calls in multiline positional headers, type/opener joining and protection, and direct-owner argument requests before positional-parameter chopping.
- Inherit all constraint, attribute, list, body/member, semicolon, trivia, directive, configuration, width stopping, and preservation obligations. Include semicolon-only and post-brace terminators in positional and non-positional forms, continued names with bases and constraints, and positional-opener joins/protection.
- Cover positional-parameter attributes with valid `property:`, `field:`, and `param:` targets under the existing attribute/list contracts, including multiline attributes and changed parameter baselines.
- Distinguish record-only start/boundary changes from composed member, nested-type, and child formatting, including children reached through otherwise unformatted syntax. Cover empty authored bodies and semicolon-only positional records without treating synthesized members as body contents or shifting delegated interiors.

## Examples

### Record-owned body and member start

Record-class-only result; the field interior is unchanged.

Before:

```csharp
record class Counter { public int Value; }
```

After:

```csharp
record class Counter
{
    public int Value;
}
```

### Positional header places a fitting base call

Composed record-class and base-list/primary-base placement. The parameter-list interior is already canonical; the fitting argument list and inline semicolon remain intact. Both authored record spellings are preserved.

Before:

```csharp
record Base(int Value);

record class Derived(
    int Value
) : Base(Value);
```

After:

```csharp
record Base(int Value);

record class Derived(
    int Value
)
    : Base(Value);
```
