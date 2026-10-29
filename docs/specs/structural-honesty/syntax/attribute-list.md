# AttributeListSyntax

## Migration Status

The active CompilationUnit-hosted [executable tests](../../../../tests/CodeAnalysis.CSharp.Tests/SyntaxKinds/AttributeList/) were human-approved at `a50a4f6` in [#313](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/313). They are the detailed behavioral authority for that scope; implementation awaits human review. The common list rule remains in [shared guidance](../../../agents/formatter-common-rules.md). This document retains other-host and deferred interaction requirements under [#261](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/261); skipped cases are not completed coverage.

## Syntax Kind And Owned Layout

`SyntaxKind.AttributeList` (`AttributeListSyntax`): one bracketed list, its optional `AttributeTargetSpecifierSyntax` child, and its separated `AttributeSyntax` entries. The same internal contract and the [host-owned exterior placement](#host-owned-exterior-placement) below apply in every valid host, including hosts without broader formatting support.

| Component / boundary | Ownership |
| --- | --- |
| First attribute-list start relative to preceding code | The containing construct places the attributed host's start; this contract does not move that start |
| Between a host's attribute lists; final list / first following non-attribute token | Attributed host owns exterior placement under this contract |
| `[` / target or first attribute | Attribute list owns child-start placement and boundary trivia |
| Target / first attribute | Attribute list owns the boundary; target identifier / colon interior remains delegated |
| Attribute entry / comma; comma / next attribute | Attribute list owns boundary trivia, placement, indentation, and whitespace-only comma joining |
| Last entry or trailing comma / `]` | Attribute list owns closing placement and boundary trivia |
| Attribute names and argument-list interiors | Delegated; moving an entry changes only its start boundary |
| Remaining host components and exterior trivia outside its attribute sequence | Their respective owners |

Apply to valid attributed declarations and members (including enum members and accessors), local functions, parameters, type parameters, parenthesized lambdas, and compilation-unit assembly/module attributes. This includes parameters of otherwise unformatted hosts, such as indexers, and attributes on extension type parameters and receivers. A syntax property or parser acceptance alone does not establish a valid attributed host; apply the shared compiling-source safety boundary.

The target is a direct child of the list, not part of its first attribute. Attribute arguments are `AttributeArgumentListSyntax`; ordinary invocation argument-list rules do not apply merely because both forms use parentheses.

## Terms And Shared Rules

Use the [glossary](../../../../GLOSSARY.md). Binding shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

The exterior baseline **H** is the attributed host's structural start level, established by its containing construct. All its attribute-list starts and its first non-attribute token use H when placed on separate lines. The internal baseline **B** of each list is its resolved opener level; exterior placement establishes B = H. Inline columns, authored whitespace, previous closers, and descendant continuation lines do not establish new levels.

For an expanded parameter or type-parameter list, its entry-start contract supplies H for an attributed entry. For an inline host without broader parent formatting, retain its current parent-established start and resolve its structural level rather than inventing parent movement or horizontal alignment.

## Host-Owned Exterior Placement

Consider only the attribute lists belonging to one host. They form a single exterior placement sequence; lists on adjacent declarations or nested children are separate sequences.

Split the entire sequence when any condition holds:

- The span from its first `[` through the first following non-attribute token crosses physical lines. Breaks inside lists, delegated attributes, target specifiers, comments, or the final list / following-token boundary all count.
- The attributed host is multiline from its first non-attribute token through its last token, excluding exterior leading/trailing trivia. Apply this trigger to every valid attributed host, including hosts without broader formatting. Breaks in headers, bodies, initializers, delegated children, comments, or literals within that span count; reconcile breaks introduced by actual child formatting in the same fix.
- A relevant current full source line exceeds `max_line_length` and exterior splitting is an applicable width-reduction step.

Compilation-unit assembly/module attribute exterior placement is an exception governed by the [reviewed root tests](../../../../tests/CodeAnalysis.CSharp.Tests/SyntaxKinds/CompilationUnit/): the root places every list on its own line at level 0 and requires a blank line before the following member. The conditional splitting and accepted compact exterior forms here apply to other hosts. Attribute-list interiors remain child-owned; apply required root placement before interior width decisions. EOF is not attributed code and introduces no final-newline requirement; the root tests own EOF-comment placement and file-edge preservation.

In split form, start every subsequent list and the first following non-attribute token on separate code lines at H. Thus each list's closing `]` is separated from the next list or attributed code. Keep the first list's parent-established start. Trailing comments remain attached under the shared rules; following code starts below them where required. Once triggered, split the whole sequence even if one introduced break would already satisfy width.

Preserve attribute/list order, list partitioning, authored exterior blank-line grouping, and authored code-line separation. Never merge or subdivide lists. A short entirely inline sequence on a single-line host remains accepted; correct owned indentation, comments, and configured EOLs independently of width.

Attribute-only multiline content does not make the remaining host, declaration header, or body multiline and does not independently require moving a compact body.

These are host-owned operations even when the rest of that host has no formatter. The list formatter does not edit siblings or following host tokens. This contract authorizes observation of the host's own attribute sequence, its following-token boundary, its non-attribute token span for multiline classification, relevant full lines, and the structural baseline needed for these operations; it does not authorize broader ancestor/sibling inspection, rewriting delegated interiors, or previews of another owner's formatting.

## Accepted Layouts And Triggers

- A list is multiline exactly when `[` and `]` occur on different physical source lines; delegated code, comment, literal, and target-interior breaks count.
- Every multiline list takes the [canonical boundaries](#canonical-boundaries), including a single-entry list. Preserve authored multiline shape even when it fits inline.
- A single-line list remains compact unless effective overlength under [width processing](#parent-cooperation-and-width-processing), or a required owned-boundary correction, requires expansion. Entry count alone is not a trigger.
- Exterior sequence splitting does not itself expand the interiors of otherwise short single-line lists.
- Correct owned indentation, comment placement, structural gaps, and configured EOLs. Preserve already-inline horizontal whitespace. Separated entry/comma boundaries join with no separator under the [common list rule](../../../agents/formatter-common-rules.md#structural-layout).

## Canonical Boundaries

Keep the host-established `[` start. In an expanded list:

| Target placement | Target start | Attribute-entry and standalone-comma indentation |
| --- | --- | --- |
| No target | Not applicable | B + 1 |
| Target shares `[` line | Preserve inline placement | B + 1 |
| Target starts on an authored later line | B + 1 | B + 2 |

Start each attribute on its own line, after the target when present, at the table's entry level. Preserve whether the target shares `[`'s line or is separated; do not introduce target detachment for width. Target identifier/colon interiors remain delegated even when multiline. Place `]` on its own code line at B, independent of target placement.

Join each separated comma to its preceding entry with no separator across whitespace-only trivia. Preserve already-inline spacing. Non-whitespace trivia protects separation; a protected standalone comma uses entry indentation, and the next attribute starts on its own line. Preserve existing trailing commas without adding or removing punctuation. A protected standalone trailing comma uses the same entry level before the separately placed `]`. Retain authored multiline list shape after joining.

Remove blank and whitespace-only structural lines at all owned interior boundaries: after `[`, around a separated target, between target and first attribute, between entries, around commas, and before `]`, including gaps around boundary comments/directives. Retain required breaks between separated code parts. Delegated interiors, comment contents, directive contents/EOLs, and disabled text are not removable structural gaps. Exterior grouping between distinct attribute lists remains preserved.

## Comments, Configuration, And Preservation

| Position | Placement |
| --- | --- |
| Same-line trailing comment after `[` | Stays with `[`, with authored spacing; takes precedence over first-entry attachment |
| Same-line trailing comment on target, attribute, comma, or `]` | Stays with that token/child, with exact code-attached comment interiors |
| Standalone comment before target | Precedes target at its structural level |
| Standalone comment before first attribute or between entries | Precedes the following entry at its entry level |
| Standalone comment guarding a standalone comma | Own line before comma at entry level |
| Standalone comment after the last entry, before `]` | Own line immediately before `]` at B |
| Standalone exterior comment before the next list or attributed code | Precedes that following part at H |

Apply shared [comment ownership](../attachment-and-delimiters.md#comment-ownership), [standalone comment indentation](../foundation.md#standalone-comment-indentation), [directive preservation](../foundation.md#comments-and-directives), and [configuration](../foundation.md#configuration). Shared comment-placement corrections can make a list or its exterior sequence multiline; reconcile their required shapes afterward. Comments/directives add no indentation levels. Preserve directives and their EOLs exactly, disabled text, and documentation interiors.

No attribute-specific configuration is introduced. Moving a list, target, entry, or following host part changes only its owned start boundary; it never shifts descendant interiors as a unit. Independently supported descendants retain their own formatting contracts.

## Parent Cooperation And Width Processing

1. Apply available containing-parent placement, required joins (including entry/comma joins), and owned indentation/trivia normalization. Normalize already-multiline attribute lists and reconcile required exterior splitting and baselines before width-only decisions.
2. At an attributed host, apply width-triggered whole-sequence exterior splitting **before** its ordinary header/body width fallbacks. Recheck affected full lines after splitting. A sufficient split leaves the host header/body and short list interiors unchanged by width processing.
3. Apply any still-required existing host width steps under their owning contracts. Required host or child changes must reconcile exterior splitting, structural baselines, and supported containing-list normalization before another width decision.
4. Expand a still-single-line attribute list only if its relevant full line remains overlong and expansion is an applicable reduction. Use the same canonical boundaries; process eligible lists right-to-left, remeasuring and stopping when relevant lines fit. Preserve target placement and delegated attribute interiors.
5. Reconcile resulting placement and baselines with their owners in the same fix. Newly multiline parameter/type-parameter entries require their containing lists' existing canonical shapes; those lists continue to own entry starts, not attribute interiors. Recalculate B and target/entry offsets after actual parent movement.

For exterior width, measure current full lines intersecting the first `[` through the first following non-attribute token (or final `]` without following code). For internal width, measure current full lines intersecting the list's `[` through `]`. Apply the [shared width convention](../foundation.md#trigger-model), including normalized indentation, prefixes, suffixes, preserved spacing, trailing comments, tabs, and UTF-16 units; equality fits. Unrelated lines and missing parent placement do not justify compensating attribute transformations.

Parent-requested and independently initiated formatting must respect this order and converge in one fix. Missing broader host formatting does not disable these explicitly specified exterior operations or authorize additional header/body rules. Do not preview parent or child formatting; cooperate through their actual changes. Apply the shared exhausted-width rule: retain unavoidable overlength without ineffective fixes, repeated diagnostics, or unapproved child-interior splits.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply.

### Additional Required Cases

- Every valid host family in the scope, including compilation-unit assembly/module attributes with and without following members, accessors, enum members, indexer/extension parameters, attributed type parameters, and parenthesized lambdas. Exercise independently supported attributes through hosts without broader formatting; do not use parser-only or invalid attribute targets as fixtures.
- Each ownership-table boundary: kind-only list interiors versus host exterior operations and composed results. Preserve first-list starts, list partition/order, unrelated host components, neighboring declarations, documentation, and exterior grouping.
- One/multiple lists and one/multiple entries; accepted short inline layouts; authored partial multiline layouts; existing inter-list/final-header separation; internal child/comment/literal/target breaks that trigger both list and exterior shapes. No entry-count-only expansion or compact-list expansion merely because sibling lists split.
- Untargeted, inline-target, and author-separated-target lists; return, assembly/module, and other valid targets; B + 1 versus B + 2 entries, flat sibling baselines, closing B, and recalculation after actual parent placement. Target identifier/colon and attribute name/argument interiors remain delegated.
- Every internal gap class, inter-entry gap removal, whitespace-only joining of separated/trailing commas, opener comments, target comments, standalone comma guards, closing comments, and exterior list/header comments. Preserve protected comma separation, authored multiline list shape, and target placement.
- Width-driven exterior splitting before host body/header movement; a sufficient split leaves compact bodies and list interiors inline. Split the whole sequence, not merely enough suffix lists to fit. Remaining overlength expands eligible list interiors after parent cooperation, with right-to-left stopping and no ineffective repeated fixes.
- Every attributed host family: authored and child-formatting-introduced multiline hosts, including applicable header-only, body-only, initializer-only, comment/literal-only, and terminator-only breaks. Cover compact counterparts, header/body shape unchanged by attribute-only expansion, and reconciliation after supported parameter, generic, constraint, initializer, block, and arrow changes. Compilation-unit coverage must distinguish sequence/following-token breaks from unrelated member-interior and using/extern breaks.
- Parameters/type parameters: new internal attribute breaks trigger containing-list expansion, which changes H/B and requires child reindentation without bulk shifts. Include generic methods and non-method hosts, independent versus parent-requested discovery, and already-parent-placed fixtures for kind-only coverage.
- Inherit shared configuration, full-line width, trivia/directive, compilation, generated-code, and fixed-state coverage. Include symbol-dependent active branches and unchanged delegated literal/comment contents; attribute arguments do not acquire invocation-argument formatting.

## Examples

### Multiline host separates its attributes

Before:

```csharp
[System.Obsolete] struct S
{
    void M() { return; }
}
```

After (composed host exterior placement, method, and block formatting):

```csharp
[System.Obsolete]
struct S
{
    void M()
    {
        return;
    }
}
```

### Compact targeted list remains compact

Before:

```csharp
class C
{
    [return: System.Diagnostics.CodeAnalysis.MaybeNull] public string M() => null;
}
```

After:

```csharp
class C
{
    [return: System.Diagnostics.CodeAnalysis.MaybeNull] public string M() => null;
}
```

### Interior normalization and whole-sequence exterior splitting

Before:

```csharp
class C
{
    [System.Obsolete][
        System.CLSCompliant(false)] public void M() { }
}
```

After (composed attribute-list and host placement):

```csharp
class C
{
    [System.Obsolete]
    [
        System.CLSCompliant(false)
    ]
    public void M() { }
}
```

### Target placement determines entry indentation

The host has already separated its attribute and header. Only list-owned boundaries change; the target's identifier/colon interior is preserved.

Before:

```csharp
class C
{
    [return: System.Diagnostics.CodeAnalysis.MaybeNull
    ]
    public string M() => null;
}
```

After:

```csharp
class C
{
    [return:
        System.Diagnostics.CodeAnalysis.MaybeNull
    ]
    public string M() => null;
}
```

Before:

```csharp
class C
{
    [
    return: System.Diagnostics.CodeAnalysis.MaybeNull]
    public string M() => null;
}
```

After:

```csharp
class C
{
    [
        return:
            System.Diagnostics.CodeAnalysis.MaybeNull
    ]
    public string M() => null;
}
```

### Width-driven exterior splitting avoids a body break

With `max_line_length = 50`, the original attributed method line is 63 UTF-16 units. Its separated method line is 45; all lines then fit. No list-interior or body expansion is required.

Before:

```csharp
class C
{
    [System.Obsolete] public void ExecuteWithDetailedName() { }
}
```

After:

```csharp
class C
{
    [System.Obsolete]
    public void ExecuteWithDetailedName() { }
}
```

### Parameter exterior placement at the entry baseline

The containing parameter list is already expanded and has established the entry baseline. Attribute placement adds no continuation level to the parameter's remaining code.

Before:

```csharp
using System.Runtime.InteropServices;

class C
{
    void M(
        [In]
        [Out] ref int value
    )
    { }
}
```

After:

```csharp
using System.Runtime.InteropServices;

class C
{
    void M(
        [In]
        [Out]
        ref int value
    )
    { }
}
```

### Opener comments, gap removal, and comma joining

The host-established exterior placement is already split. Opener comment attachment takes precedence over first-entry attachment; interior gaps are removed and whitespace-separated commas join their entries.

Before:

```csharp
class C
{
    [/* compatibility */ System.Obsolete

    ,

    System.CLSCompliant(false)

    ]
    public void M() { }
}
```

After:

```csharp
class C
{
    [/* compatibility */
        System.Obsolete,
        System.CLSCompliant(false)
    ]
    public void M() { }
}
```
