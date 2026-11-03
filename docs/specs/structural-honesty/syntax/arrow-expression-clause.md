# ArrowExpressionClauseSyntax In Method And Constructor Declarations

## Syntax Kind And Owned Layout

`SyntaxKind.ArrowExpressionClause` (`ArrowExpressionClauseSyntax`), in a `MethodDeclarationSyntax` or `ConstructorDeclarationSyntax` parent, including static constructors with expression bodies.

Direct parts are the `=>` token and the expression node. The clause owns their boundary, expression start placement, and boundary comments. The declaration owns clause placement relative to the header and the following semicolon. These are cooperating formatters, not permission for the declaration to rewrite grandchildren. Extern/partial constructor semicolon-only forms have no arrow clause; their semicolon remains parent-owned.

The clause may inspect its containing declaration's header, first-token indentation, trailing comments, and width, including constructor-initializer placement. It may inspect its expression's multiline shape, but must not rewrite that expression's interiors. Invocation arguments, lambda bodies, nested lists, and literal contents remain delegated. Other arrow hosts are outside this contextual contract.

Shared rules: [foundation](../foundation.md), [leading parts and comments](../attachment-and-delimiters.md), [constraint-section placement](../constraint-sections.md), [reviewed method context](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/), [constructor-owned placement](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorDeclaration/LayoutTests.cs), [test contract](../test-contract.md). The all-host section contract does not extend this arrow contract to other hosts.

## Accepted Layouts And Triggers

- Inline `header => expression;` is accepted when the header and expression are single-line, no included multiline comment requires expansion, and the relevant line fits.
- An author may choose a trailing arrow with the expression below it, or a leading arrow, except after an expanded method constraint section or a separated constructor initializer. In either case a leading arrow is required, whether separation is authored or introduced during formatting. A separated initializer includes a leading colon and an authored trailing colon with `base` or `this` on a later line. Inline constraint sections and constructor headers without a separated initializer retain both arrow placements.
- Apply leading-arrow joining under the canonical-shape rules before classification and width, and reapply after required child moves.
- A leading arrow uses one level relative to the declaration header's **first** token, independent of header wrapping, `where` indentation, or initializer placement. For a constructor, that token is the first modifier, or the name without modifiers. An expression on a later line uses one additional level below that leading arrow (two levels below the first header token). A separated expression after a trailing arrow uses one level below the first header token. An expression sharing the arrow's line adds no indentation level.
- A multiline header requires the expression below it. So does a multiline expression, included multiline comment, or applicable width trigger. Evaluate width-only body placement after the host's [exterior attribute splitting and remeasurement](attribute-list.md#parent-cooperation-and-width-processing), including independently initiated clause formatting; a sufficient attribute split leaves an otherwise accepted inline body unchanged.
- Observe comments between the arrow and the declaration semicolon for multiline triggers. Exclude all trivia after the semicolon from multiline detection, including attached multiline comments; their text still contributes to relevant full-line width. Exclude attributes, XML documentation, and exterior standalone comments as specified by the parent.
- Incorrect owned indentation, EOLs, structural blank lines, and comment placement are independent triggers. Inline spacing is preserved, not a trigger. A single-line comment is not a trigger merely because it is a comment.

## Canonical Shape

1. After an expanded method constraint section or a separated constructor initializer, place the arrow on the body continuation line below it, at declaration baseline +1. Otherwise, when introducing an expression break, keep the arrow trailing the header by default and place the expression on the next permitted line.
2. A multiline comment trailing the header requires a leading arrow after the comment; the declaration supplies that clause placement.
3. Preserve an already-leading arrow. Join its separated expression with one space under the [shared joining rule](../foundation.md#whitespace-only-boundary-joining), whether the arrow was authored or moved below the header. Behind protective trivia, the expression starts one level below it. An initially same-line arrow/expression pair moves together. A trailing arrow does not join a separated expression.
4. Preserve horizontal spacing between an already-inline arrow and expression. Remove blank/whitespace-only lines at the arrow/expression boundary. Retain the final break unless rule 3 requires joining.
5. Preserve code/comment order and protective trivia. Additional separation required by a barrier uses the indentation associated with the arrow's placement.
6. Moving an expression modifies its start boundary only. Do not shift its descendant lines as a unit, even if they look incorrectly indented after the move.
7. Apply [standalone comment indentation](../foundation.md#standalone-comment-indentation) at clause-owned boundaries. Preserve code-attached trailing-comment interiors, literal contents, and disabled text. Broken lines have no trailing whitespace; normalize owned EOLs when configured.

Reconcile required clause placement, joining, and expression indentation after each parent width step before the next decision. A constructor-initializer or parameter-list move can require a leading arrow even when an earlier body-width step accepted a trailing arrow. Preserve the ordinary method rules when no constructor initializer is separated.

## Comments

Same-line trailing comments remain with their preceding part; standalone comments attach to the following part at continuation indentation. Comments after the arrow stay after it, including when a trailing arrow becomes leading. A comment before a leading arrow on its line is placed on its own line before the arrow, following the shared leading-comment placement rule.

| Position | Single-line `//` or `/* */` | Multiline `/* */` |
| --- | --- | --- |
| Header end before clause (parent-owned) | Stays with header | Requires leading arrow below comment |
| After trailing arrow | Stays with arrow; a line comment forces expression below | Expression moves below comment; comment stays after arrow |
| After leading arrow | Stays with arrow; preserve expression line placement | Comment stays after arrow; expression starts below the comment, one level below the arrow |
| Before leading arrow on its line | Move comment to its own line before arrow | Same |
| Standalone between arrow and expression | Keep order, indent at the expression's continuation level | Same; apply shared standalone comment indentation |
| Between expression and declaration semicolon | Parent owns boundary; comment stays attached | Triggers expression move; parent preserves comment/semicolon order |
| Same-line after declaration semicolon | Parent owns attachment; not a comment-kind trigger | Not a multiline trigger; contributes to relevant full-line width and stays after semicolon |

Do not move comments across the arrow or move code across directives. Preserve the order of mixed adjacent comments; multiline comments followed by an inline block comment or line comment remain together after the arrow. Cover mixed comment sequences with stable ownership and compilation-safe fixes.

## Test Contract

Apply the [global test contract](../test-contract.md). All conditional categories and comment-table rows apply.

### Required cases

- Both accepted arrow placements without an expanded constraint section; inline sections and unconstrained multiline headers retain their placement choices.
- Constructor hosts with and without modifiers, static constructors, and both arrow placements without a separated initializer. Required leading arrows after leading-colon initializers and after trailing-colon initializers with separately placed `base` or `this`; include separation introduced by each applicable parent width step. Constructor body baselines remain relative to the first modifier or name, not a continued name or initializer. Parent-owned standalone semicolons use the declaration baseline.
- Required leading arrow after expanded method constraint sections with one, two, and three clauses, including correcting an authored trailing arrow above an already-newlined expression. Exercise the [shared section triggers](../constraint-sections.md#placement) with [method-owned arrow placement](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/HostTests.cs); indentation remains relative to the first header token.
- Authored and required leading arrows joined to a separated expression across whitespace-only boundaries, with and without constraints or constructor initializers. Cover comment/directive/disabled-text/other-trivia barriers, structural gaps, and multiline expressions whose interiors remain unchanged. Joining precedes shape and width calculations and is reapplied after required child moves.
- Arrow-attached single-line and multiline comments, standalone comments, and directive barriers when a trailing arrow becomes leading after section expansion. Preserve clause comments, expression interiors, and semicolon ownership.
- Arrow alone, with zero/one/multiple blank lines and whitespace-only lines; join the expression to a leading arrow with one space when only whitespace and line endings remain between them. Otherwise retain separation and indent the expression one level below the leading arrow. Trailing arrows retain separation. Preserve authored inline spacing.
- Multiline parameter/return-type children affect header classification; the arrow-clause operation preserves their interiors, while independently supported kinds format them in composed results.
- Multiline invocation/lambda expressions: expression start moves without shifting descendant lines as a unit; independently supported descendants apply their own rules. Literal/comment interiors remain unchanged.
- Every comment-table row, adjacent comment sequences, trailing semicolon comments excluded from multiline triggers but included in relevant full-line width, and excluded exterior comments.
- Same-line comment before leading arrow, correct indentation and second-pass stability.
- Multiline comments attached to leading arrows remain after them, with exact interiors preserved and the expression below the comment. Cover accepted layouts, an expression initially on the comment's final line, and mixed adjacent comments. Standalone boundary comments follow the shared indentation rule.
- Explicit LF/CRLF/CR, tab and custom-space indentation, equal-length wrong-style indentation, and full-line width boundaries.
- Preserve parent-owned boundaries outside the named declaration contexts; independently supported descendants retain their own contracts.

## Examples

### Separated constructor initializers require leading arrows

Before:

```csharp
class C
{
    C()
        : base() => System.Console.WriteLine("created");

    C(int value) :
        base() => System.Console.WriteLine(value);
}
```

After:

```csharp
class C
{
    C()
        : base()
        => System.Console.WriteLine("created");

    C(int value) :
        base()
        => System.Console.WriteLine(value);
}
```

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

### Trailing lone arrow moved below constraints

Before:

```csharp
class C
{
    string M<T>()
        where T : class =>
        string.Empty;
}
```

After:

```csharp
class C
{
    string M<T>()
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

This kind-only result demonstrates ownership. In a composed result, the independently supported [argument list](argument-list.md) corrects its entries and closer using the moved expression's baseline; the method and arrow clause do not shift those descendant lines themselves.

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

### Comments retain their side of a leading arrow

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
        => /* multi
    line */
            string.Empty;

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
    line */
    ;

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
