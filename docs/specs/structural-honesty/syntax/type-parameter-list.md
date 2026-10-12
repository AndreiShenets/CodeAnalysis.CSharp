# TypeParameterListSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.TypeParameterList` (`TypeParameterListSyntax`): the same internal rules apply in every valid host, including methods, local functions, classes, structs, interfaces, records, delegates, and extension blocks. A parent's formatting support does not gate this contract.

| Component / boundary | Ownership |
| --- | --- |
| Start placement of `<` relative to preceding code | Parent-owned; the list uses the resulting placement |
| After `<` / first entry | List-owned breaks and boundary trivia |
| Each `TypeParameterSyntax` | List-owned start; interior delegated, including attributes, variance, and identifier |
| Entry / comma and comma / next entry | List-owned breaks, indentation, and boundary trivia; authored comma separation preserved |
| Last entry / `>` and position of `>` | List-owned |
| Following code and exterior trivia after `>` | Parent-owned |

Type-argument lists and other delimited lists are different syntax kinds. Apply the shared safety boundary: source must be valid and compiling.

## Terms And Shared Rules

Use the [glossary](../../../../GLOSSARY.md); type parameters are this list's block entries. Binding shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

The indentation baseline **B** is the expected structural level of `<`, expressed in whole indentation levels. An attached `<` inherits the start baseline of the preceding component, such as the declaration name or extension keyword. A detached `<` uses the declaration baseline plus one flat continuation level. Successive header breaks do not accumulate levels. Do not derive B from authored whitespace, the horizontal column of `<`, or a preceding child's closing-token line.

For an explicit-interface method, an attached `<` inherits the identifier token's level under [the following-token contract](explicit-interface-specifier.md#host-owned-following-token), not the qualifying name's start level.

Parent placement establishes the opener's expected level; correcting the opener's start belongs to the parent. Entries use **B + 1**, and `>` uses **B**. Recalculate these offsets after parent movement or attachment changes, using configured indentation. Parent-requested and independent list formatting must resolve the same structural context. Moving an entry changes only its start boundary; never shift its descendant lines as a unit.

## Accepted Layouts And Triggers

- A list is multiline exactly when its `<` and `>` tokens occur on different physical source lines. Breaks inside delegated entries, attributes, comments, or other trivia count through that delimiter span.
- Every multiline list takes the canonical shape, including a single-entry list. Preserve authored multiline shape even when it would fit inline.
- A single-line list expands for width only at the final fallback defined below. A relevant full line at or below the limit stays inline unless another owned structural correction requires a break.
- Entry count and multiline content outside the delimiter span are not expansion triggers. Comments have no additional trigger based solely on their presence or kind.
- Correct owned indentation, comment placement, structural gaps, and configured EOLs. Inline space counts alone never trigger a diagnostic.

## Canonical Boundaries

Apply the expanded shape when required by the triggers above:

- Keep the parent's opener start unchanged. The list owns no joining boundary; preserve an authored detached opener.
- Start every entry on its own line at B + 1. Place `>` at the start of its own code line at B; following exterior code remains parent-owned.
- Preserve whether a comma shares a line with its preceding entry or starts on a later line. A standalone comma uses B + 1, including at whitespace-only boundaries. The following entry starts on a separate line.
- Remove structural blank and whitespace-only lines after `<`, between entries, and before `>`, including around boundary comments and directives. Preserve the final separation between previously separated code parts.
- The type-parameter-list operation preserves delegated entry interiors exactly, including their line breaks, irregular indentation, attributes, comments, and internal blank lines. Independently owned [attribute placement and normalization](attribute-list.md) still apply within entries. Comment contents and disabled text are not structural gaps.
- Apply [shared inline-whitespace preservation](../foundation.md#indentation-and-whitespace) at all boundaries remaining inline. Replace horizontal whitespace with the required EOL and indentation when introducing a break.

## Comments And Directives

| Position | Placement |
| --- | --- |
| Same-line trailing comment after `<` | Stays with `<`, with authored spacing; takes precedence over before-first-entry ownership |
| Same-line trailing comment on an entry or comma | Stays with its owning token/entry, with authored spacing |
| Standalone comment before the first entry or between entries | Precedes the following entry at B + 1 |
| Standalone comment guarding a standalone comma | Own line before the comma at B + 1 |
| Standalone comment after the last entry, before `>` | Own line immediately before `>` at B |

Apply the shared [comment-ownership rules](../attachment-and-delimiters.md#comment-ownership), including placement below a leading comment, and [standalone comment indentation](../foundation.md#standalone-comment-indentation). Code-attached trailing comments retain exact interiors. Preserve token/comment order and separation without joining across trivia.

Apply shared [directive preservation](../foundation.md#comments-and-directives) and [configuration](../foundation.md#configuration): preserve directives exactly, including terminating EOLs, and preserve disabled text. Normalize owned existing and introduced EOLs without changing delegated contents. Directives add no indentation level; adjacent structural gaps remain removable.

## Parent Cooperation And Width Processing

When [attribute exterior placement or interior normalization](attribute-list.md#parent-cooperation-and-width-processing) makes an entry multiline, apply this list's existing multiline expansion and reconcile entry baselines before width-only attribute-interior expansion. The list owns the entry start, including its first `[`, but not inter-attribute or final-list / following-entry-code boundaries. Those remain attribute-host-owned; attribute interiors remain attribute-list-owned. No descendant lines move as a unit.

1. Apply required parent placement and normalize an authored multiline list before width-driven decisions. Its canonical shape is required independently of width.
2. Reconcile parent-required constraints, body and attribute placement, joins, and child baselines after list expansion. Each change remains with its owner. Complete this reconciliation before the next width decision.
3. Apply the parent's earlier permitted width-reduction steps, remeasuring after each step and stopping when the relevant lines fit. The [method contract](method-declaration.md#triggers-and-right-to-left-width-processing) owns the method sequence. Type-parameter splitting is the final fallback, after those earlier steps; it must not preempt a sufficient earlier parent move.
4. If a still-single-line list's relevant full line remains overlong at that final fallback, expand the list using the same canonical boundaries. Reconcile resulting parent placement and baselines before further decisions.
5. Preserve unavoidable overlength after the permitted transformations are exhausted. An already-normalized list must not produce an ineffective fix or repeated diagnostic. Composed formatting must reach a stable result in one fix.

Measure every **current full source line intersecting `<` through `>`**, after parent placement, required normalization, and each permitted width step. Apply the [shared width convention](../foundation.md#trigger-model), including indentation, prefixes, suffixes, preserved inline spacing, comments, tabs, and UTF-16 measurement. Equality fits. If earlier body movement removes the overlong suffix from the header, keep a now-short inline list; remaining overlength on unrelated body or comment lines does not expand it.

Parent-established placement and completion of earlier eligible width steps are preconditions for this final fallback, equally for independent and parent-requested formatting. Missing parent formatting neither changes the list's internal rules nor authorizes the list to preview or perform parent work. This contract does not prescribe other hosts' header or body layout. Contextual observation is limited to the current full-line measurement, structural baseline resolution, and parent/list cooperation stated here; delegated interiors remain opaque.

## Test Contract

Apply the [global test contract](../test-contract.md), including its boundary matrix. All conditional categories apply.

### Additional Required Cases

- Every valid host, with identical internal rules; include record classes and record structs, local functions, delegates, extension blocks, and semicolon-only methods. Parent support must not gate list normalization.
- One and multiple entries; short inline, authored multiline, and partially chopped lists; delimiter-span triggers originating inside entry attributes and comments. No count-only or outside-multiline trigger.
- Attached, detached, and moved opener contexts, including names on flat header continuations; expected structural baselines rather than authored whitespace or delimiter columns. Preserve opener starts and delegated interiors without subtree shifts.
- All owned gaps, standalone commas, and comment-table positions, including opener trailing comments, comments guarding commas, closing comments, and mixed comment/directive sequences. Preserve comma separation while placing the next entry on its own line.
- Exact entry-interior preservation by the type-parameter-list operation, including variance, attributes, identifiers, comments, and irregular but compiling multiline formatting. Distinguish list-kind-only results from composed results; start kind-only cases in their required parent-established layout. Compose attribute exterior and interior formatting with resulting list expansion and changed entry baselines, without transferring attribute-boundary ownership or shifting descendants.
- Width stopping at each earlier eligible parent step and at final type-parameter expansion; parameter chopping and name/return-type movement precede generic splitting. Cover a body move that leaves the list inline despite an unrelated overlong body/comment line, full-line prefix/suffix pressure that remains, and exhausted fallbacks without ineffective diagnostics.
- Canonical expansion before width; reconciliation of constraints, body, attributes, joins, and changed baselines before further width decisions. Independent and parent-requested results agree and are stable in one fix.
- Shared width/configuration permutations, active branches under relevant preprocessor-symbol variants, exact directives and disabled text, and preservation of parent-owned exterior boundaries.

## Examples

### Partial multiline list (composed method result)

Before:

```csharp
class C
{
    void M<T,
        U>() where T : class { }
}
```

After:

```csharp
class C
{
    void M<
        T,
        U
    >()
        where T : class
    { }
}
```

### Moved method name supplies B (composed result)

Before:

```csharp
class C
{
    public static void
M<T,
    U>() { }
}
```

After:

```csharp
class C
{
    public static void
        M<
            T,
            U
        >()
    { }
}
```

### Detached class opener (list-kind-only; parent-established indentation)

Before:

```csharp
class C
    <T,
U>
{ }
```

After:

```csharp
class C
    <
        T,
        U
    >
{ }
```

### Standalone comma and structural gaps (list-kind-only)

Before:

```csharp
class C<

    T

/* separator */
    , U

>
{ }
```

After:

```csharp
class C<
    T
    /* separator */
    ,
    U
>
{ }
```

### Delegated attribute interior (list-kind-only; parent-established placement)

Before:

```csharp
class C<[A(
  1)] T>
{ }

class AAttribute : System.Attribute
{
    public AAttribute(int value)
    { }
}
```

After (only the entry start and list boundaries change):

```csharp
class C<
    [A(
  1)] T
>
{ }

class AAttribute : System.Attribute
{
    public AAttribute(int value)
    { }
}
```

### Final width fallback (composed method result)

At `max_line_length = 40`, moving the body leaves a 55-character header line. Moving the name still leaves 54 characters; the empty parameter list and first-component return type supply no further earlier break. Split type parameters last. Both entry lines are 32 characters including indentation and the first comma.

Before:

```csharp
class C
{
    void M<TFirstParameterName, TSecondParameterName>() { }
}
```

After:

```csharp
class C
{
    void
        M<
            TFirstParameterName,
            TSecondParameterName
        >()
    { }
}
```

### Earlier name movement satisfies width (composed method result)

At `max_line_length = 40`, body movement reduces the 46-character line to 42 characters. Name movement leaves a 27-character continuation; stop without splitting `<T, U>`.

Before:

```csharp
class C
{
    public static void CreateValue<T, U>() { }
}
```

After:

```csharp
class C
{
    public static void
        CreateValue<T, U>()
    { }
}
```

### Earlier body movement removes suffix pressure (composed method result)

At `max_line_length = 40`, moving the body leaves a short header. The overlong comment stays with the body; its remaining width does not expand the type-parameter list.

Before:

```csharp
class C
{
    void M<T, U>() { } // This explanation exceeds the configured line length.
}
```

After:

```csharp
class C
{
    void M<T, U>()
    { } // This explanation exceeds the configured line length.
}
```
