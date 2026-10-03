# ArrowExpressionClauseSyntax In Method Declarations

## Syntax Kind And Owned Layout

`SyntaxKind.ArrowExpressionClause` (`ArrowExpressionClauseSyntax`), limited to a `MethodDeclarationSyntax` parent.

Direct parts are the `=>` token and the expression node. The clause owns their boundary, expression start placement, and boundary comments. The method owns clause placement relative to the header and the following semicolon. These are cooperating formatters, not permission for the method to rewrite grandchildren.

The clause may inspect its containing method's header, first-token indentation, trailing comments, and width. It may inspect its expression's multiline shape, but must not rewrite that expression's interiors. Invocation arguments, lambda bodies, nested lists, and literal contents remain delegated. Other arrow hosts are unsupported by this slice.

Shared rules: [foundation](../foundation.md), [leading parts and comments](../attachment-and-delimiters.md), [method context](method-declaration.md), [test contract](../test-contract.md).

## Accepted Layouts And Triggers

- Inline `header => expression;` is accepted when the header and expression are single-line, no included multiline comment requires expansion, and the relevant line fits.
- An author may choose a trailing arrow with the expression below it, or a leading arrow with the expression beside it, except after an expanded constraint section. After an expanded section, a leading arrow is required, whether expansion is authored or introduced during formatting. Inline constraint sections retain both placements.
- The expression continuation and a leading arrow use one level relative to the method header's **first** token, independent of header wrapping or `where` indentation.
- A multiline header requires the expression below it. So does a multiline expression, included multiline comment, or applicable width trigger.
- Observe comments between the arrow and the method semicolon for multiline triggers. Exclude all trivia after the semicolon from multiline detection, including attached multiline comments; their text still contributes to relevant full-line width. Exclude attributes, XML documentation, and exterior standalone comments as specified by the method.
- Incorrect owned indentation, EOLs, blank lines, spacing, and comment placement are independent triggers. A single-line comment is not a trigger merely because it is a comment.

## Canonical Shape

1. After an expanded constraint section, place the arrow on the body continuation line below the section. Otherwise, when introducing an expression break, keep the arrow trailing the header by default and place the expression on the next permitted line.
2. A multiline comment trailing the header requires a leading arrow after the comment; the method supplies that clause placement.
3. Preserve an already-leading arrow. For both preserved and required leading arrows, if only whitespace separates the arrow from the expression, collapse the boundary, including blank lines, into `=> expression`. Apply leading-arrow comment rules to arrows moved below expanded constraint sections as well.
4. With no intervening comment, exactly one space separates the arrow and inline expression. Remove blank/whitespace-only lines at the arrow/expression boundary.
5. Do not join across a line comment, standalone comment, or directive. Keep required line breaks, order, and meaning, removing only structural gaps. A comment/directive barrier can require the expression on a later line at the same continuation indentation.
6. Moving an expression modifies its start boundary only. Do not shift its descendant lines as a unit, even if they look incorrectly indented after the move.
7. Preserve multiline-comment interiors, literal contents, and disabled text. Broken lines have no trailing whitespace; normalize owned EOLs when configured.

## Comments

Same-line trailing comments remain with their preceding part; standalone comments attach to the following part at continuation indentation. The two relocation exceptions below preserve the existing agreed arrow behavior, not a general license to relocate comments.

| Position | Single-line `//` or `/* */` | Multiline `/* */` |
| --- | --- | --- |
| Header end before clause (method-owned) | Stays with header | Requires leading arrow below comment |
| After trailing arrow | Stays with arrow; a line comment forces expression below | Expression moves below comment; comment stays after arrow |
| After leading arrow | Stays with arrow; never join through a line comment | Relocate comment before arrow line, then keep `=> expression` together |
| Before leading arrow on its line | Move comment to its own line before arrow | Same |
| Standalone between arrow and expression | Keep order, indent at continuation level | Same; interior text unchanged |
| Between expression and method semicolon | Method owns boundary; comment stays attached | Triggers expression move; method preserves comment/semicolon order |
| Same-line after method semicolon | Method owns attachment; not a comment-kind trigger | Not a multiline trigger; contributes to relevant full-line width and stays after semicolon |

The leading-arrow relocation exceptions apply to the comment directly at that boundary. They must not move code across directives or reorder a sequence of comments. Cover mixed comment sequences with stable ownership and compilation-safe fixes.

## Test Contract

Applies full global matrix: Yes. Always require accepted/no-diagnostic, diagnostic+fix, idempotence, and framework-backed compilation safety. Trivia, nested/mixed, configuration, unsupported hosts, directives, and all comment-table rows apply.

### Required cases

- Both accepted arrow placements without an expanded constraint section; inline sections and unconstrained multiline headers retain their placement choices.
- Required leading arrow after expanded constraint sections with one, two, and three clauses, including correcting an authored trailing arrow above an already-newlined expression. Cover expansion from authored clause breaks, multiline preceding header content, clause count, and width; indentation remains relative to the first header token.
- Arrow-attached single-line and multiline comments, standalone comments, and directive barriers when a trailing arrow becomes leading after section expansion. Preserve clause comments, expression interiors, and semicolon ownership.
- Arrow alone, with zero/one/multiple blank lines and whitespace-only lines; comment/directive barriers separately.
- Multiline parameter/return-type children affect header classification but their interiors stay byte-for-byte unchanged.
- Multiline invocation/lambda expressions: expression start moves, descendant indentation does not; literal/comment interiors remain unchanged.
- Every comment-table row, adjacent comment sequences, trailing semicolon comments excluded from multiline triggers but included in relevant full-line width, and excluded exterior comments.
- Same-line comment before leading arrow, correct indentation and second-pass stability.
- Relocated multiline comment interior remains unchanged.
- Explicit LF/CRLF/CR, tab and custom-space indentation, equal-length wrong-style indentation, and full-line width boundaries.
- Unsupported hosts (property, operator, local function, etc.) receive no arrow-clause diagnostic from this slice.

## Examples

### Multiline header, stable body baseline

Before:

```csharp
class C
{
    public static
        string
        M<T>()
            where T : class => string.Empty;
}
```

After:

```csharp
class C
{
    public static
        string
        M<T>()
            where T : class
        => string.Empty;
}
```

### Expanded constraint section with an arrow comment

Before:

```csharp
class C
{
    string M<T>()
        where T : class => // explanation
        string.Empty;
}
```

After:

```csharp
class C
{
    string M<T>()
        where T : class
        => // explanation
        string.Empty;
}
```

### Inline constraint section retains arrow-placement choices

Before:

```csharp
class C
{
    string M<T>() where T : class => string.Empty;

    string N<T>() where T : class =>
        string.Empty;
}
```

After (unchanged, no diagnostic):

```csharp
class C
{
    string M<T>() where T : class => string.Empty;

    string N<T>() where T : class =>
        string.Empty;
}
```

### Blank lines and an isolated leading arrow

Before:

```csharp
class C
{
    string M()

        =>

        string.Empty;
}
```

After (method and clause boundaries):

```csharp
class C
{
    string M()
        => string.Empty;
}
```

### Descendant indentation is not shifted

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

After (method and arrow-clause boundaries only):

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

The apparently unfinished invocation indentation is intentional evidence of ownership. The invocation and list kinds, not the method or arrow clause, own those interior boundaries.

### Header and trailing-arrow multiline comments

Before:

```csharp
class C
{
    string M() /* multi
    line */ => string.Empty;

    string N() => /* multi
    line */ string.Empty;
}
```

After:

```csharp
class C
{
    string M() /* multi
    line */
        => string.Empty;

    string N() => /* multi
    line */
        string.Empty;
}
```

### Leading-arrow comment relocation

Before:

```csharp
class C
{
    string M()
        => /* multi
    line */ string.Empty;

    string N()
        /* c */ => string.Empty;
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

    string N()
        /* c */
        => string.Empty;
}
```

### Comments before and after the method semicolon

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

    string N() => string.Empty; /* multi
    line */
}
```

### Single-line and standalone comment barriers

Before:

```csharp
class C
{
    string M() => // explanation

        string.Empty;

    string N() =>

        // explanation

        string.Empty;
}
```

After:

```csharp
class C
{
    string M() => // explanation
        string.Empty;

    string N() =>
        // explanation
        string.Empty;
}
```
