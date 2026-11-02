# ParameterListSyntax

Migration [#264](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264): the [human-agreed empty-list correction](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/264#issuecomment-6582648826) is reflected below. [Prepared executable tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/LayoutTests.cs) in [PR #332](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/332) still await human test-diff review; the migration is not complete.

## Syntax Kind And Owned Layout

`SyntaxKind.ParameterList` (`ParameterListSyntax`): parenthesized parameter lists, with the same internal rules for every host.

This includes methods (including semicolon-only declarations), constructors, destructors, operators, conversions, local functions, delegates, primary constructors, parenthesized lambdas, anonymous methods with parameter lists, and extension blocks. A parent need not have its own formatting rules for its parameter list to follow this contract.

| Component / boundary | Ownership |
| --- | --- |
| Placement of `(` relative to preceding code | Parent-owned, including any parent-required joining; the list uses the resulting placement |
| After `(` and before the first parameter | List-owned breaks and comment placement; inline spacing preserved |
| Each parameter | List-owned start placement; parameter interiors delegated |
| Parameter / comma and comma / next parameter | List-owned indentation, breaks, and boundary trivia; inline spacing and authored comma separation preserved |
| Before `)` and the position of `)` | List-owned |
| Following code and exterior trivia after `)` | Parent-owned |

Bracketed parameter lists, type-parameter lists, function-pointer parameter lists, and argument lists are different syntax kinds. A simple lambda has no parenthesized parameter-list node. An anonymous method with an omitted list must not acquire one.

## Terms And Shared Rules

Use [layout block, multiline block, block entry, continuation line, closing delimiter, and comment ownership](../../../../GLOSSARY.md). Parameters are this list's block entries. Binding shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

The indentation baseline is the **expected structural indentation level of `(`**, established by parent formatting before list normalization. Use the resolved parent level and the continuation offset required by the opener's placement. Do not measure authored leading whitespace or the horizontal column occupied by `(`. Render the baseline and list-relative offsets using the configured indentation rules.

An attached opener shares its preceding component's indentation baseline. In a method, class, struct, or record header, this is the identifier token or its type-parameter list; in a constructor header, it is the constructor name. An explicit-interface method uses the identifier's resolved level under [the following-token contract](explicit-interface-specifier.md#host-owned-following-token), not the qualifying name's start level. Use the preceding component's start level, not the line of a closing token inside its delegated interior. A detached opener retained in these headers uses the header-continuation level, one level below the declaration baseline. Successive header breaks do not add further levels.

Opener joining belongs to the [method](method-declaration.md#header), [constructor](constructor-declaration.md#joining-before-classification), [class](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ClassDeclaration/LayoutTests.cs), [struct](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/StructDeclaration/LayoutTests.cs), or [shared record formatter](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/RecordDeclaration/LayoutTests.cs), under the shared joining/processing rules. The list does not introduce joining in other hosts.

Parent-owned indentation corrections belong to the parent formatter. The list applies only its relative offsets: parameters use the opener's resolved level plus one, and `)` uses the opener's resolved level. Independent list analysis must resolve the same expected structural context as parent-requested formatting.

## Accepted Layouts And Triggers

A nonempty list requires chopping when:

- The applicable maximum line length is exceeded.
- Its opening and closing parentheses are on different physical lines.

Physical line breaks inside parameters, comments, or literals count toward the second condition. The presence of a comment alone introduces no additional chopping trigger. Parameter count and multiline content elsewhere in the parent are not independent chopping triggers.

Short single-line nonempty lists remain single-line. A short authored multiline nonempty list retains its multiline shape and takes the canonical layout. Incorrect owned indentation, structural gaps, and line endings are corrected without inventing an additional expansion condition. Inline spacing alone never triggers a list-owned diagnostic.

Measure every whole source line intersecting the opening-through-closing-parenthesis span using the shared line-length convention, including shared prefixes, suffixes, comments, and normalized indentation. Equality fits. Each tab contributes `indent_size`; other characters count in UTF-16 code units.

### Empty lists

Select the complete `(` / `)` interior of an empty `ParameterListSyntax` for the [shared empty-list joining pattern](../../../../.agents/skills/formatter-workflow/references/common-rules.md#joining), in every host. A whitespace-only multiline interior joins with no separator. Preserve whitespace inside an already-single-line empty list. Width alone does not expand an empty list.

A comment, directive, disabled text, or other non-whitespace trivia protects the empty interior from joining. Retain its authored single-line or multiline shape while correcting owned indentation and structural gaps; a retained multiline closer uses the opener's expected structural baseline. Preserve directives and disabled text. Opener placement relative to preceding code remains parent-owned. Other list syntax classes follow their own empty-list contracts.

## Canonical Boundaries

### Single-line spacing preservation

Apply the [shared inline-whitespace rule](../foundation.md#indentation-and-whitespace) after `(`, before `)`, and around commas and comments, including replacement with EOL/indentation when a boundary breaks.

The parameter-list operation preserves parameter interiors, including spacing between a parameter's type and name. Independently owned [attribute placement and normalization](attribute-list.md) still apply within parameters.

### Expanded shape

- Use the parent's placement of `(` after any required joining.
- Start each parameter on a separate line, one indentation level beyond the baseline.
- Place `)` on its own line at the opener's expected structural baseline, including any required header-continuation level.
- Sibling parameters align without accumulating indentation. A parameter's descendant lines are not shifted as a unit.
- Remove structural blank and whitespace-only lines after `(`, between parameters, and before `)`, including gaps around boundary comments and directives where their contents can be preserved.
- The parameter-list operation preserves line breaks and blank lines inside parameter interiors; independently supported children follow their own contracts. Preserve comment/literal contents and disabled text.

### Comma line placement and barriers

Preserve whether a comma shares a line with the preceding parameter or starts on a later line. A standalone comma uses parameter indentation, including at whitespace-only boundaries. Preserve same-line horizontal whitespace around the comma and any inline block comment.

A standalone comment guarding a standalone comma precedes it on its own line at parameter indentation, using the [shared punctuation-comment rule](../attachment-and-delimiters.md#comment-ownership) and standalone comment indentation.

Do not join code lines, with or without a line comment, standalone comment, or directive. Preserve code/comment order. The next parameter still starts on its own line in an expanded list, including after a standalone comma. Preserve all code tokens and their order.

## Comments And Directives

| Position | Placement |
| --- | --- |
| Same-line trailing comment after `(` | Stays with `(` with its authored spacing; does not move with the first parameter |
| Same-line trailing comment on a parameter or comma | Stays with its owning token/entry with its authored spacing |
| Standalone comment before the first parameter | Accompanies the first parameter at parameter indentation |
| Standalone comment between parameters | Accompanies the following parameter at parameter indentation |
| Standalone comment guarding a standalone comma | Own line before the comma at parameter indentation |
| Standalone comment after the last parameter and before `)` | Own line immediately before `)`, aligned with `)` |
| Standalone comment in a parameterless multiline list | Accompanies `)` at closing-parenthesis indentation |

Opening-parenthesis trailing trivia takes precedence over the general before-first-entry association. A line comment trailing `(` remains there and requires subsequent code on a later line. Apply [standalone comment indentation](../foundation.md#standalone-comment-indentation) at list-owned boundaries; code-attached trailing comments retain exact interiors.

Comments are not independent expansion triggers. Their physical line breaks and width still contribute to the ordinary triggers. Directives retain exact formatting, including their terminating EOL, under the [shared directive-preservation rule](../foundation.md#comments-and-directives); disabled text is preserved. Apply formatting to active syntax under the relevant preprocessor symbols.

## Parent Cooperation And Width Processing

A parent can request parameter-list reformatting when its width processing reaches the list. Parent-requested and independently initiated formatting use the same internal normalization contract; the parent does not supply an alternative parameter layout.

Recalculate the list baseline after parent-owned joining or movement. The [method](method-declaration.md#triggers-and-right-to-left-width-processing) and [constructor](constructor-declaration.md#triggers-and-right-to-left-width-processing) contracts, with the struct and record mappings above, specify when to request chopping. For classes, follow the approved [width stopping points](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ClassDeclaration/WidthTests.cs); remaining parameter-chopping cooperation belongs to [#230](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/230). Opener placement in every host remains parent-owned.

When [attribute exterior placement or interior normalization](attribute-list.md#parent-cooperation-and-width-processing) makes a parameter multiline, chop this list and reconcile entry baselines before width-only attribute-interior expansion. The list owns the parameter start, including its first `[`, but neither inter-attribute boundaries nor the final-list / following-parameter-code boundary. Attribute-host and attribute-list operations retain those boundaries; never shift parameter descendants as a unit.

Recheck affected lines after each permitted transformation. Preserve unavoidable overlength when a parameter interior or other unbreakable content still exceeds the limit. An already-normalized list must not produce another ineffective change or diagnostic.

Independent width processing chops a nonempty list when full-line width exceeds the limit because of a shared prefix or suffix, even under an unsupported parent and even when that exterior text remains overlong afterward. Preserve parent-owned text; once the list is normalized, remaining exterior overlength produces no further list diagnostic.

## Delegated And Excluded Behavior

- Formatting inside an individual parameter: attributes, modifiers, type, name, default value, and descendant syntax. Delegation does not disable the independently owned [attribute contract](attribute-list.md).
- Parent header, body, constraints, suffixes, and exterior declaration trivia.
- Other list syntax kinds and adding or removing parameter-list syntax.
- Malformed syntax, missing tokens, and parser recovery artifacts, as specified by the shared safety boundaries.

## Test Contract

Apply the [global test contract](../test-contract.md). All conditional categories apply.

### Required coverage

- Every owned boundary: authored breaks, zero/one/multiple blank lines, and whitespace-only lines corrected without joining code. Cover inline spacing only incidentally as required by the [shared boundary contract](../test-contract.md#boundary-coverage); indentation and whitespace affecting width still require coverage.
- The same internal rules across all hosts, including independently formatted lists under parents whose own layout is unsupported.
- Opening parenthesis attached to preceding code, on a continuation containing other header tokens, and first on its own line; parameter and closing-parenthesis indentation follows its resolved structural level. Cover parent indentation correction and required joining before list normalization, protected detachment in method, constructor, class, struct, and record headers, unchanged detachment in other hosts, and the same relative levels rendered with configured spaces or tabs.
- Zero, one, and multiple parameters; short single-line and authored multiline lists; partial chopping normalized to one parameter per line; no count-only expansion.
- Empty-list single-line spacing preserved; whitespace-only multiline interiors joined without a separator; comment-containing and directive-containing parameterless lists protected from joining and normalized at owned boundaries.
- No inter-parameter grouping blank lines; structural gaps around comments removed, with standalone comments shifted by the shared indentation rule.
- Standalone commas retain their line placement at whitespace-only and comment/directive boundaries; guarding standalone comments align with commas using shared comment indentation, with the next parameter on a separate line. Cover inline block-comment preservation, with surrounding inline spacing covered incidentally in structural fixtures.
- Every comment-table position, mixed comment sequences, opener-attached comments, authored trailing-comment spacing, and closing-comment indentation.
- Exact preservation of parameter interiors by the parameter-list operation, including attributes, modifiers, types, defaults, multiline literals, comments, and their internal indentation and blank lines. Composed attribute formatting follows its own contract; cover attribute-induced multiline parameters, resulting list expansion, and baseline reconciliation without transferring interior ownership or shifting descendants.
- Physical multiline triggers inside parameter interiors; comments alone and multiline parent content alone do not trigger list expansion.
- Width below/equal/above the limit; full-line prefixes/suffixes, tabs, custom indentation, parent width requests, and unavoidable overlength with a stable second pass, including chopping under an unsupported parent when a shared trailing comment remains overlong.
- Parent/list composition: earlier parent width steps can satisfy width; required list chopping precedes later parent steps; baseline changes recalculate list indentation.
- LF/CRLF/CR, configured and inferred endings, equal-length wrong-style indentation, directives under relevant symbol configurations, and disabled-text preservation.
- Exterior list trivia and unrelated syntax kinds preserved.

## Examples

### Single-line spacing and trailing comments are preserved

Before:

```csharp
class C
{
    void M(  /* first */  int    first  /* note */  ,  int second  ) { }
}
```

After (unchanged, no diagnostic):

```csharp
class C
{
    void M(  /* first */  int    first  /* note */  ,  int second  ) { }
}
```

### Expanded list, structural gaps, and standalone comma preservation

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
        int first
        ,
        int second,
        int third
    )
    { }
}
```

### Standalone comment guarding a comma

Before:

```csharp
class C
{
    void M(
        int first
/* separator */
        , int second
    )
    { }
}
```

After:

```csharp
class C
{
    void M(
        int first
        /* separator */
        ,
        int second
    )
    { }
}
```

### Shared trailing-comment width under an unsupported parent

With `max_line_length = 40`, the full source line exceeds the limit even though the parameter-list text alone fits.

Before:

```csharp
delegate void D(int first, int second); // This explanation remains longer than the configured maximum.
```

After (stable on the second pass despite the overlong suffix):

```csharp
delegate void D(
    int first,
    int second
); // This explanation remains longer than the configured maximum.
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
    void M(/* first parameter */
        int first,
        int second
    )
    { }
}
```

### Header continuation supplies the opener's structural baseline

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

### Parent joins an unprotected opening parenthesis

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
    void M(
        int first,
        int second
    )
    { }
}
```

### Protected detached opening parenthesis retains its baseline

Before:

```csharp
class C
{
    void M // parameters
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
    void M // parameters
        (
            int first,
            int second
        )
    { }
}
```

### Whitespace-only multiline empty list joins its parentheses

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
