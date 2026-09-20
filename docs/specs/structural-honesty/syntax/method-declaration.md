# MethodDeclarationSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.MethodDeclaration` (`MethodDeclarationSyntax`). Rewriter path: `StructuralHonestySyntaxRewriter.VisitMethodDeclaration`.

This kind owns the *placement* of its direct children, that is, which line each of them starts on and how the header and the body meet:

- the boundary between the declaration header and the block body `{ ... }`
- the boundary between the declaration header and the expression body `=> expression;`
- the lines on which `{`, each statement, and `}` start
- the placement of `=>` and of the expression it introduces
- comments at those boundaries

It does **not** own the internals of its children. The following are separate syntax kinds and are formatted, if at all, by their own specs:

| Child | Kind | Status |
| --- | --- | --- |
| Attribute lists | `AttributeList` | Out of scope for this kind; never formatted here and excluded from the header (see below) |
| Parameter list internals (splitting parameters, closing `)`) | `ParameterList` | Not implemented yet; left as authored |
| Type parameter list internals | `TypeParameterList` | Not implemented yet; left as authored |
| `where` clause placement and internals | `TypeParameterConstraintClause` | Not implemented yet; left as authored, same-line and own-line both accepted |
| Statement internals | statement kinds | Not implemented yet; only the line a statement *starts* on is owned here |
| Expression internals (invocations, lambdas, chains) | expression kinds | Not implemented yet; only the line the expression *starts* on is owned here |
| Documentation comments | trivia | Out of scope |

Sibling kinds with the same body shape (constructor, destructor, operator, conversion operator, local function) are separate slices and are not covered by this spec.

## Terms

From the [glossary](../../../../CONTEXT.md): declaration header, member body, compact empty body, leading part, leading-part placement, trigger, accepted layout, canonical shape, continuation line, comment ownership.

Shared rules referenced: [trigger model and multiline classification](../foundation.md#trigger-model), [comment ownership](../attachment-and-delimiters.md#comment-ownership), [leading parts](../attachment-and-delimiters.md#leading-parts), [configuration](../foundation.md#configuration), [test contract](../test-contract.md).

### Declaration header

The header starts at the first token after the attribute lists (the first modifier, or the return type when there are no modifiers) and ends at the last token before the body: the closing `)` of the parameter list, or the last constraint of the last `where` clause.

Attribute lists are not part of the header. An attribute on its own line does not make the header multiline.

The header is **multiline** when its first and last tokens are on different lines, for any reason: a `where` clause on its own line, a parameter list split across lines, or a multiline `/* */` comment inside it.

## Accepted Layouts

### Block body

```csharp
class Sample
{
    void A() { }

    void B() {}

    void C()
    { }

    void D()
    {
    }

    void E()
    {
        Do();
    }

    void F<T>(T value)
        where T : class
    { }

    void G<T>(T value) where T : class
    {
        Do();
    }

    static void Do() { }
}
```

- A compact empty body `{ }` or `{}` is accepted on the header's last line or on its own line. It is never expanded and never collapsed.
- An empty body already written as `{` and `}` on separate lines is accepted.
- A non-empty body has `{` alone on its line, every statement starting on its own line, and `}` alone on its line.
- `where` clauses may share the header line or have their own lines; this kind does not change them.

### Expression body

```csharp
class Sample
{
    string A() => string.Empty;

    string B() =>
        string.Empty;

    string C()
        => string.Empty;

    string D<T>() where T : class => string.Empty;

    string E<T>()
        where T : class =>
        string.Empty;

    string F<T>()
        where T : class
        => string.Empty;

    string G(
        int first,
        int second
    ) =>
        string.Empty;

    string H(
        int first,
        int second
    )
        => string.Empty;
}
```

- `header => expression;` on one line is accepted when the header is single-line, the expression is single-line, no multiline comment is involved, and the line fits within `max_line_length`.
- When the expression starts on the next line, both leading-part placements are accepted: `=>` ending the header line (trailing arrow), or `=>` beginning the continuation line (leading arrow). Exactly one space separates `=>` from the expression on the leading-arrow line.
- The continuation line is indented one level relative to the header's first line.

## Triggers

The body must start on a new line when any of the following holds:

1. the header is multiline
2. the body itself is multiline (for a block body: `{` and `}` on different lines; for an expression body: the expression, or any comment between `=>` and `;`, spans more than one line)
3. the line carrying the header end exceeds `max_line_length`
4. a multiline `/* */` comment appears anywhere in the declaration, including after `}` or `;`

A block body must additionally expand (statements on their own lines, `}` alone) when it contains at least one statement.

Indentation mismatches on `{`, `}`, `=>`, or the expression's continuation line are triggers on their own, per the shared [trigger model](../foundation.md#trigger-model).

Same-line `//` or `/* */` comments are never triggers.

## Canonical Shape

### Block body

- When a trigger requires the body on a new line, `{` moves to its own line at the header's indentation. A compact empty body moves as a whole (`{ }` stays `{ }`).
- When the body contains statements: `{` alone on its line, each statement starts on its own line indented one level, `}` alone on its line at the header's indentation. Statement internals are untouched.
- A body that was already `{` / `}` on separate lines stays that way; empty bodies are never collapsed.

### Expression body

- When a trigger requires the expression on a new line and the formatter introduces the break itself, it uses the **trailing arrow**: `=>` stays at the end of the header line and the expression starts on the next line, indented one level.
- Exception: when the header's last token is followed by a multiline `/* */` comment on the same line, the formatter uses the **leading arrow** instead, placing `=>` on the line after the comment.
- If the author already placed `=>` at the beginning of a line, the leading-arrow form is kept.
- `=>` alone on a line with the expression on the following line is collapsed into `=> expression` on one line.
- Whitespace around a leading `=>` is normalized to exactly one space between `=>` and the expression.

### Whitespace

Lines the formatter breaks carry no trailing whitespace.

## Comments

`//` and single-line `/* */` comments follow [comment ownership](../attachment-and-delimiters.md#comment-ownership): they stay glued to the token they share a line with and are never a trigger. Multiline `/* */` comments are triggers (see above); the comment stays where it is and only the canonical line breaks are inserted around it, with the two exceptions listed at the end of this section. Comment text, including the interior lines of a multiline comment, is never modified.

Standalone comments on their own line at a boundary are indented like the token that follows them and are otherwise left alone.

| Position | Same-line `//` or `/* */` | Multiline `/* */` |
| --- | --- | --- |
| Header end, before `{` | Glued to the header; not a trigger | Trigger; `{` moves to the next line after the comment |
| After `{` on the same line | Glued to `{`; not a trigger | Trigger; body is multiline, `}` on its own line |
| Standalone before `}` | Accepted, indented at statement level | Same |
| After `}` on the same line | Glued to `}`; not a trigger | Trigger; body expands, comment stays after `}` |
| Header end, before `=>` | Glued to the header; not a trigger | Trigger; leading arrow on the line after the comment |
| After `=>` on the same line (trailing arrow) | Glued to `=>`; not a trigger | Trigger; expression moves to the next line, comment stays after `=>` |
| After `=>` on the same line (leading arrow) | Glued to `=>`; not a trigger | Trigger; comment moves **before** the arrow line (exception 1) |
| Before a leading `=>` on the same line | Pushed to its own line before the arrow (exception 2) | Same |
| Standalone between `=>` and the expression | Accepted at continuation indentation | Same |
| Between the expression and `;` | Glued to the expression; not a trigger | Trigger; expression moves to the next line, comment stays |
| After `;` on the same line | Glued to `;`; not a trigger | Trigger; expression moves to the next line, comment stays |

Exceptions:

1. A multiline `/* */` comment directly after a **leading** `=>` is relocated to the lines before the arrow, at continuation indentation, so that `=> expression` stays together. Its text is not modified.
2. A same-line comment placed **before** a leading `=>` is pushed to its own line before the arrow, at continuation indentation.

## Not Implemented Yet

- Parameter list splitting and closing-delimiter placement (`ParameterList`)
- `where` clause placement when the header is too long (`TypeParameterConstraintClause`)
- Statement and expression internals; when the expression is a multiline lambda or invocation whose own shape is not yet canonical, this kind still moves it to the next line and leaves its internals for the corresponding kind
- Sibling method-like kinds

## Test Contract

Applies full global matrix: Yes

### Always Required
- canonical/no-diagnostic
- non-canonical/diagnostic+fix
- idempotence
- framework-backed post-fix compilation safety

### Conditionally Applicable
- Trivia preservation: Applies
- Nested/mixed: Applies (expression body containing a multiline child already in canonical shape)
- Configuration variants: Applies (`max_line_length`, `indent_size`, `indent_style`, `end_of_line`)
- Unsupported boundary: Applies (attribute on its own line; `;`-bodied abstract, interface, `partial`, `extern` methods receive no diagnostic)
- Directive handling: Applies
- Comment-placement edge cases: Applies (every row of the comments table)

### Test files

- `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests/MethodDeclaration/Body/Tests.cs`
- `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests/MethodDeclaration/ExpressionBody/Tests.cs`
- `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyIndentationWalkerTests/MethodDeclaration/`

### Existing tests whose expectations change

Body:

- `Fix_when_partially_formatted_open_brace_on_new_line*` (5): `M()` followed by `{ }` on its own line is an accepted layout; become no-diagnostic tests.
- `Fix_when_max_length_exceeded*` (5): the fix moves `{ }` to the next line as a compact empty body instead of expanding it.
- `Fix_if_not_empty*` (5): the fix puts `Do();` on its own line between `{` and `}`.
- `Not_diagnostic_if_empty_with_*_on_new_line(s)` (2) and `No_diagnostic_if_close_brace_trailing_comment_with_*_on_new_line(s)` (2): the header is multiline, so `{ }` moves to the next line; become fix tests.
- All fix tests: trailing whitespace is no longer present in the expected output.

Expression body:

- `No_diagnostic_for_canonical_expression_body_with_*_on_new_line(s)` (2) and `..._with_single_line_comment_with_*_on_new_line(s)` (2): the header is multiline, so the expression moves to the next line after a trailing `=>`; become fix tests.
- `Fix_when_leading_arrow_and_expression_with_leading_multiline_comment*` (10): the relocated comment keeps its interior lines unchanged.
- All fix tests: trailing whitespace is no longer present in the expected output.

### Additional Required Cases

- attribute on its own line above a single-line declaration: no diagnostic
- statement on the `{` line with `}` on the next line: diagnostic
- same-line comment before a leading `=>`: diagnostic, idempotent fix
- `=>` alone on a line: collapsed
- multiline comment after `;`: triggers expression move
- compact empty body with a multiline parameter list: `{ }` moves to the line after `)`

## Examples

### Non-empty body on one line

Before:

```csharp
class C
{
    void M() { Do(); }

    static void Do() { }
}
```

After:

```csharp
class C
{
    void M()
    {
        Do();
    }

    static void Do() { }
}
```

### Statement on the open-brace line

Before:

```csharp
class C
{
    void M()
    { Do(); // c
    }

    static void Do() { }
}
```

After:

```csharp
class C
{
    void M()
    {
        Do(); // c
    }

    static void Do() { }
}
```

### Multiline header with a compact empty body

Before:

```csharp
class C
{
    void M<T>(T value)
        where T : class { }
}
```

After:

```csharp
class C
{
    void M<T>(T value)
        where T : class
    { }
}
```

### Header exceeding the line length (`max_line_length = 50`)

Before:

```csharp
class C
{
    private static void M<T>(T param1, T param2) { }
}
```

After:

```csharp
class C
{
    private static void M<T>(T param1, T param2)
    { }
}
```

### Empty body on its own line is accepted

No diagnostic:

```csharp
class C
{
    void M()
    { }

    void N() // comment
    { }
}
```

### Attribute on its own line does not make the header multiline

No diagnostic:

```csharp
class C
{
    [System.Obsolete]
    static string M() => string.Empty;

    [System.Obsolete]
    static void N() { }
}
```

### Multiline comment after the header, block body

Before:

```csharp
class C
{
    void M() /* multi
    line */ { }
}
```

After:

```csharp
class C
{
    void M() /* multi
    line */
    { }
}
```

### Multiline comment inside an empty body

Before:

```csharp
class C
{
    void M() { /* multi
    line */ }
}
```

After:

```csharp
class C
{
    void M()
    { /* multi
    line */
    }
}
```

### Multiline comment after the close brace

Before:

```csharp
class C
{
    void M() { Do(); } /* multi
    line */

    static void Do() { }
}
```

After:

```csharp
class C
{
    void M()
    {
        Do();
    } /* multi
    line */

    static void Do() { }
}
```

### Expression body exceeding the line length (`max_line_length = 50`)

Before:

```csharp
class C
{
    private static string MethodUnderTest() => string.Empty;
}
```

After:

```csharp
class C
{
    private static string MethodUnderTest() =>
        string.Empty;
}
```

### Multiline header with an expression body

Before:

```csharp
class C
{
    string M<T>()
        where T : class => string.Empty;
}
```

After:

```csharp
class C
{
    string M<T>()
        where T : class =>
        string.Empty;
}
```

### Multiline parameter list with an expression body

Before:

```csharp
class C
{
    string M(
        int first,
        int second
    ) => string.Empty;
}
```

After:

```csharp
class C
{
    string M(
        int first,
        int second
    ) =>
        string.Empty;
}
```

### Multiline expression already in canonical shape

Before:

```csharp
class C
{
    string M() => Get(
        1
    );

    static string Get(int value) => string.Empty;
}
```

After:

```csharp
class C
{
    string M() =>
        Get(
            1
        );

    static string Get(int value) => string.Empty;
}
```

Indentation of the invocation's own lines belongs to the invocation kind; it is shown here in its canonical shape for clarity.

### Multiline comment after the header, expression body

Before:

```csharp
class C
{
    string M() /* multi
    line */ => string.Empty;
}
```

After:

```csharp
class C
{
    string M() /* multi
    line */
        => string.Empty;
}
```

### Multiline comment after a trailing arrow

Before:

```csharp
class C
{
    string M() => /* multi
    line */ string.Empty;
}
```

After:

```csharp
class C
{
    string M() => /* multi
    line */
        string.Empty;
}
```

### Multiline comment after a leading arrow (exception 1)

Before:

```csharp
class C
{
    string M()
        => /* multi
    line */ string.Empty;
}
```

After:

```csharp
class C
{
    string M()
        /* multi
    line */
        => string.Empty;
}
```

### Same-line comment before a leading arrow (exception 2)

Before:

```csharp
class C
{
    string M()
        /* c */ => string.Empty;
}
```

After:

```csharp
class C
{
    string M()
        /* c */
        => string.Empty;
}
```

### Arrow alone on a line

Before:

```csharp
class C
{
    string M()
        =>
        string.Empty;
}
```

After:

```csharp
class C
{
    string M()
        => string.Empty;
}
```

### Multiline comment after the expression or after the semicolon

Before:

```csharp
class C
{
    string M() => string.Empty /* multi
    line */;

    string N() => string.Empty; /* multi
    line */
}
```

After:

```csharp
class C
{
    string M() =>
        string.Empty /* multi
    line */;

    string N() =>
        string.Empty; /* multi
    line */
}
```

### Wrong indentation of the continuation line

Before:

```csharp
class C
{
    string M() =>
string.Empty;

    string N()
=> string.Empty;
}
```

After:

```csharp
class C
{
    string M() =>
        string.Empty;

    string N()
        => string.Empty;
}
```

### Same-line comments are accepted everywhere

No diagnostic:

```csharp
class Sample
{
    void A() /* c */ { }

    void B() { /* c */ }

    void C() { } // c

    void D<T>(T value) /* c */ where T : class { }

    string E() /* c */ => string.Empty;

    string F() => /* c */ string.Empty;

    string G() => string.Empty /* c */;

    string H() => string.Empty; // c

    string I() => // c
        string.Empty;

    string J() // c
        => string.Empty;

    string K() =>
        // c
        string.Empty;

    string L()
        // c
        => string.Empty;
}
```
