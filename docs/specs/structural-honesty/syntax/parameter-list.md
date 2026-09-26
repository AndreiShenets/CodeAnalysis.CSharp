# ParameterListSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.ParameterList` (`ParameterListSyntax`): parenthesized parameter lists, with the same internal rules for every host.

This includes methods (including semicolon-only declarations), constructors, destructors, operators, conversions, local functions, delegates, primary constructors, parenthesized lambdas, anonymous methods with parameter lists, and extension blocks. A parent need not have its own formatting rules for its parameter list to follow this contract.

| Component / boundary | Ownership |
| --- | --- |
| Placement of `(` relative to preceding code | Parent-owned; the list preserves that placement |
| After `(` and before the first parameter | List-owned spacing, breaks, and comment placement |
| Each parameter | List-owned start placement; parameter interiors delegated |
| Parameter / comma and comma / next parameter | List-owned spacing, attachment, breaks, and boundary trivia |
| Before `)` and the position of `)` | List-owned |
| Following code and exterior trivia after `)` | Parent-owned |

Bracketed parameter lists, type-parameter lists, function-pointer parameter lists, and argument lists are different syntax kinds. A simple lambda has no parenthesized parameter-list node. An anonymous method with an omitted list must not acquire one.

## Terms And Shared Rules

Use [layout block, multiline block, block entry, continuation line, closing delimiter, and comment ownership](../../../../CONTEXT.md). Parameters are this list's block entries. Binding shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

The indentation baseline is the **leading indentation of the line containing `(`**, not the column occupied by `(`. This applies whether the parent places `(` after a name or as the first token on its line. Tabs and spaces follow the configured indentation rules.

## Accepted Layouts And Triggers

A nonempty list expands when:

- The applicable maximum line length is exceeded.
- Its opening and closing parentheses are on different physical lines.

Physical line breaks inside parameters, comments, or literals count toward the second condition. The presence of a comment alone introduces no additional expansion trigger. Parameter count and multiline content elsewhere in the parent are not independent list-expansion triggers.

Short single-line nonempty lists remain single-line. A short authored multiline nonempty list retains its multiline shape and takes the canonical layout. Incorrect owned spacing, indentation, structural gaps, and line endings are corrected without inventing an additional expansion condition.

Measure relevant whole source lines using the shared line-length convention, including prefixes, suffixes, comments, and normalized indentation. Equality fits. Each tab contributes `indent_size`; other characters count in UTF-16 code units.

### Empty lists

An empty list with only whitespace between its parentheses is always `()`. Collapse authored multiline and blank-line forms as well. Width does not expand a whitespace-only empty list.

A parameterless list containing a comment is not subject to that collapse: preserve its single-line or multiline shape while normalizing owned boundaries. Directives and disabled text likewise must not be discarded or crossed to produce `()`.

## Canonical Boundaries

### Single-line spacing

At comment-free boundaries:

- No space after `(` or before `)`.
- No space before a comma.
- One space after a comma before the next parameter.

Same-line trailing comments use the [shared one-space prefix](../foundation.md#indentation-and-whitespace), including comments trailing `(`. Preserve comment contents and ordering. A separating space remains between an inline block comment and a following parameter; no optional space is inserted between a comment and a following comma or closing parenthesis.

Parameter interiors remain unchanged: for example, spacing between a parameter's type and name is not list-owned.

### Expanded shape

- Preserve the parent's placement of `(`.
- Start each parameter on a separate line, one indentation level beyond the baseline.
- Place `)` on its own line at the baseline. Its indentation is not derived from a different line containing an earlier parent token.
- Sibling parameters align without accumulating indentation. A parameter's descendant lines are not shifted as a unit.
- Remove structural blank and whitespace-only lines after `(`, between parameters, and before `)`, including gaps around boundary comments and directives where their contents can be preserved.
- Preserve line breaks and blank lines inside parameter interiors, comments, literals, and disabled text.
- Remove trailing whitespace on lines broken by the formatter; normalize owned line endings according to configuration.

### Commas and barriers

Attach a detached comma to the preceding parameter when only whitespace intervenes, removing the intervening breaks and spaces. A same-line block comment before a comma remains before it; normalize surrounding whitespace without moving the comma across that comment.

Do not join across a line comment, standalone comment, or directive. Preserve code/comment order. A necessarily standalone comma uses parameter indentation; the next parameter still starts on its own line in an expanded list. Preserve all code tokens and their order.

## Comments And Directives

| Position | Placement |
| --- | --- |
| Same-line trailing comment after `(` | Stays with `(`, preceded by one space; does not move with the first parameter |
| Same-line trailing comment on a parameter or comma | Stays with its owning token/entry, preceded by one space |
| Standalone comment before the first parameter | Accompanies the first parameter at parameter indentation |
| Standalone comment between parameters | Accompanies the following parameter at parameter indentation |
| Standalone comment after the last parameter and before `)` | Own line immediately before `)`, aligned with `)` |
| Standalone comment in a parameterless multiline list | Accompanies `)` at closing-parenthesis indentation |

Opening-parenthesis trailing trivia takes precedence over the general before-first-entry association. A line comment trailing `(` remains there and requires subsequent code on a later line. Multiline-comment interiors are preserved exactly.

Comments are not independent expansion triggers. Their physical line breaks and width still contribute to the ordinary triggers. Directives retain their contents, order, and meaning; disabled text is preserved. Apply formatting to active syntax under the relevant preprocessor symbols.

## Parent Cooperation And Width Processing

A parent can request parameter-list reformatting when its width processing reaches the list. Parent-requested and independently initiated formatting use the same internal normalization contract; the parent does not supply an alternative parameter layout.

The parent's placement of `(` supplies the baseline. Recalculate list indentation if that placement changes. For [methods](method-declaration.md#triggers-and-right-to-left-width-processing), parameter chopping occurs after body and constraint-section width steps and before method-name or return-type movement. An authored detached opening parenthesis remains detached.

Recheck affected lines after each permitted transformation. Preserve unavoidable overlength when a parameter interior or other unbreakable content still exceeds the limit. An already-normalized list must not produce another ineffective change or diagnostic.

## Delegated And Excluded Behavior

- Formatting inside an individual parameter: attributes, modifiers, type, name, default value, and descendant syntax.
- Parent header, body, constraints, suffixes, and exterior declaration trivia.
- Other list syntax kinds and adding or removing parameter-list syntax.
- Malformed syntax, missing tokens, and parser recovery artifacts, as specified by the shared safety boundaries.

## Test Contract

Applies full global matrix: Yes. Always require canonical/no-diagnostic, diagnostic-plus-fix, idempotence, and framework-backed compilation safety.

- Trivia preservation: Applies.
- Nested/mixed constructs: Applies.
- Configuration variants: Applies.
- Unsupported boundaries: Applies.
- Directive handling: Applies.
- Comment-placement edge cases: Applies.

### Required coverage

- Every owned boundary: absent/excess spaces, authored breaks, zero/one/multiple blank lines, and whitespace-only lines.
- The same internal rules across all hosts, including independently formatted lists under parents whose own layout is unsupported.
- Opening parenthesis attached to preceding code, on a continuation containing other header tokens, and first on its own line; parameter and closing-parenthesis indentation follows its actual line baseline.
- Zero, one, and multiple parameters; short single-line and authored multiline lists; partial chopping normalized to one parameter per line; no count-only expansion.
- Whitespace-only empty-list collapse, including authored multiline forms; comment-containing and directive-containing parameterless lists preserved appropriately.
- No inter-parameter grouping blank lines; structural gaps around comments removed without editing their interiors.
- Whitespace-only detached comma attachment; inline block comments before commas; line-comment, standalone-comment, and directive barriers requiring standalone commas.
- Every comment-table position, mixed comment sequences, opener-attached comments, exact one-space trailing-comment prefixes, and closing-comment indentation.
- Exact preservation of parameter interiors, including attributes, modifiers, types, defaults, multiline literals, comments, and their internal indentation and blank lines.
- Physical multiline triggers inside parameter interiors; comments alone and multiline parent content alone do not trigger list expansion.
- Width below/equal/above the limit; full-line prefixes/suffixes, tabs, custom indentation, parent width requests, and unavoidable overlength with a stable second pass.
- Parent/list composition: earlier parent width steps can satisfy width; required list chopping precedes later parent steps; baseline changes recalculate list indentation.
- LF/CRLF/CR, configured and inferred endings, equal-length wrong-style indentation, directives under relevant symbol configurations, and disabled-text preservation.
- Exterior list trivia and unrelated syntax kinds preserved.

## Examples

### Single-line spacing and trailing comments

Before:

```csharp
class C
{
    void M(  /* first */  int    first  /* note */  ,  int second  ) { }
}
```

After:

```csharp
class C
{
    void M( /* first */ int    first /* note */, int second) { }
}
```

### Expanded list, structural gaps, and comma attachment

Before:

```csharp
class C
{
    void M(

        int first
        , int second,

        int third

    )
    { }
}
```

After:

```csharp
class C
{
    void M(
        int first,
        int second,
        int third
    )
    { }
}
```

### Opening-parenthesis comment stays with its token

Before:

```csharp
class C
{
    void M(/* first parameter */ int first,
        int second)
    { }
}
```

After:

```csharp
class C
{
    void M( /* first parameter */
        int first,
        int second
    )
    { }
}
```

### Opening-parenthesis line supplies the baseline

Before:

```csharp
class C
{
    public
        void M(
            int first,
            int second
            )
    { }
}
```

After:

```csharp
class C
{
    public
        void M(
            int first,
            int second
        )
    { }
}
```

### Detached opening parenthesis

Before:

```csharp
class C
{
    void M
        (
    int first,
    int second
    )
    { }
}
```

After:

```csharp
class C
{
    void M
        (
            int first,
            int second
        )
    { }
}
```

### Whitespace-only empty list collapses

Before:

```csharp
class C
{
    void M(

    )
    { }
}
```

After:

```csharp
class C
{
    void M()
    { }
}
```

### Comment-containing empty list does not collapse

Before:

```csharp
class C
{
    void M(
        /* reserved */
    )
    { }
}
```

After:

```csharp
class C
{
    void M(
    /* reserved */
    )
    { }
}
```

### Line-comment barrier before a comma

Before:

```csharp
class C
{
    void M(
        int first // explanation
        , int second)
    { }
}
```

After:

```csharp
class C
{
    void M(
        int first // explanation
        ,
        int second
    )
    { }
}
```

### Standalone comment belongs to the closing parenthesis

Before:

```csharp
class C
{
    void M(
        int first,
        int second
        // End of parameters.
    )
    { }
}
```

After:

```csharp
class C
{
    void M(
        int first,
        int second
    // End of parameters.
    )
    { }
}
```
