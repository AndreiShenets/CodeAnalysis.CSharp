# BlockSyntax In Method And Constructor Bodies

## Syntax Kind And Owned Layout

`SyntaxKind.Block` (`BlockSyntax`), in a direct `MethodDeclarationSyntax.Body` or `ConstructorDeclarationSyntax.Body`, including static constructors. Other block hosts require their own contextual contracts. Extern/partial constructor semicolon-only forms have no block; their semicolon remains parent-owned.

The declaration owns placement of the block child. The block owns its `{` and `}` tokens, its direct statements' start placement, and the trivia between them. Statement interiors and nested expression/block contents remain delegated. Parent context may be read to obtain the first-header-token indentation; it does not authorize descendant rewrites.

Shared rules: [foundation](../foundation.md), [comments](../attachment-and-delimiters.md), [method context](method-declaration.md), [constructor context](constructor-declaration.md), and [test contract](../test-contract.md).

### Direct-child boundary contract

| Component | Ownership and applicability |
| --- | --- |
| `AttributeLists` | Empty on a valid source-parsed direct method or constructor body. Invalid attributed blocks follow the shared compiling-code safety boundary. |
| `OpenBraceToken` | The declaration places the block start; the block owns its brace token and the following interior boundary. |
| Each `Statements` entry | A direct child treated as a black box: place its first token, normalize its exterior boundary trivia, and preserve its interior. |
| `CloseBraceToken` | The block owns its placement, indentation, and preceding interior boundary. Trivia exterior to the body retains its existing ownership. |

The statement-start rule applies uniformly to every direct statement kind. A labeled statement starts at its first label identifier, an attributed local function at its first `[`, an empty statement at `;`, and a direct nested block at `{`. Empty statements count as statements. Moving a nested block's start does not authorize changing its closing brace or contents. Independently supported descendants follow their own contracts; treating a statement as a black box does not disable them.

## Accepted Layouts, Triggers, And Canonical Shape

- Compact empty `{ }` and `{}` are both accepted inline or on their own line. Header/body relocation never expands a compact empty body. Do not collapse an already multiline empty body.
- A body with statements requires `{` on its own line, each direct statement starting on its own line one level inside, and `}` on its own line. Same-line attached comments may accompany these tokens.
- A statement already on the `{` line is a violation even when `}` is on the following line.
- Braces align with the declaration header's first token, regardless of header continuation, `where` indentation, or constructor-initializer placement. For a constructor, that baseline is the first modifier, or the name without modifiers; a continued name does not create a new body baseline.
- Preserve a statement's interior text when moving its start; do not shift all descendant lines. Its own kind supplies later internal formatting.
- A comment-only body whose braces are on different lines is multiline. Multiline internal comments require the closing brace below the comment; apply the shared comment indentation rule at block-owned boundaries.
- A same-line trailing multiline comment after `}` is excluded from multiline detection and does not itself move or expand a compact empty body. Its text still contributes to relevant full-line width.
- Incorrect owned indentation, EOLs, structural gaps, or comment placement also trigger fixes. Whole-block noncanonicality is not a declaration-only diagnostic when this formatter is unavailable.

### Comment-only bodies and width

A single-line comment-only body may remain compact when the relevant full source line fits. Apply required declaration placement and structural indentation before evaluating block-internal width. If the line remains overlong, place `}` on its own line at the brace baseline. Opening-brace-attached comments remain with `{`; preserve their text, interior bytes, order, and inline spacing. The block does not split a comment or comment sequence to satisfy width.

This is an application of the [standard right-to-left width rule](../foundation.md#right-to-left-width-processing), including whole-line prefixes/suffixes, equality at the limit, and width after indentation normalization. Perform the closing-brace break even when the remaining comment line cannot fit. Once the permitted step is exhausted, unavoidable overlength produces no further diagnostic. Comment-free compact empty bodies retain their existing protection; an already multiline body never collapses.

## Blank Lines, Comments, And Directives

- Remove blank and whitespace-only lines after `{` before the first statement and after the last statement before `}`. An empty multiline body has adjacent brace lines after cleanup.
- Preserve the exact number of blank lines between direct statements. Preserve the sequence of comments in that gap rather than treating every standalone comment as a new structural edge to collapse.
- Standalone comments inside braces use statement indentation, including before `}` and in an otherwise empty body. Apply [standalone comment indentation](../foundation.md#standalone-comment-indentation) at block-owned boundaries. Remove structural gaps around such comments at the block's beginning/end.
- Same-line trailing comments remain with their preceding token/statement and retain exact interior bytes. A multiline comment attached after `{` stays there, with subsequent code below it.
- Directives retain their text, order, and meaning; disabled text remains unchanged. Directives do not shield an immediately adjacent brace-boundary gap from removal. Preserve internal statement-group gaps around directive sections.
- A directive partitions a boundary trivia sequence: remove the brace-adjacent gap, but do not reach through `#region`/`#endregion` to remove the gaps inside the region merely because it contains the first or last statement. The directive example below makes this distinction explicit.
- Broken lines carry no trailing whitespace. Apply configured indentation/EOLs only to owned boundaries.
- Preserve horizontal whitespace at boundaries remaining on the same line, including around braces and trailing comments. Never join previously separated brace/statement code lines.

## Test Contract

Applies full global matrix: Yes. Accepted/no-diagnostic, diagnostic+fix, idempotence, and compilation safety always apply. Trivia, nested/mixed, configuration, unsupported hosts, directives, and comment placement apply.

### Required cases

- Statement starts and closing brace lines, not merely block relocation.
- Constructor bodies with and without modifiers, static constructors, continued constructor names, and inline or separated initializers; braces retain the first-header-token baseline. Apply the same direct-statement, trivia, compact-body, and width contract as for methods.
- Compact empty `{ }`/`{}` preserved, multiline empty body preserved, one or multiple internal blank lines removed without collapsing braces.
- One/multiple statements, same-line statements, statements sharing `{` or `}`, and unchanged nested interiors.
- Uniform black-box starts for labeled statements, attributed local functions, empty statements, and direct nested blocks; independently supported descendants still compose through their own contracts.
- Short compact comment-only bodies and width-driven closing-brace placement; declaration relocation that satisfies width without expansion, normalized-baseline changes, full-line suffixes, threshold edges, and unavoidable overlength stable after one fix.
- Structural gaps containing standalone single-/multiline comments, including comment-only bodies and a comment immediately before `}` at statement indentation.
- Exact one/multiple inter-statement blank-line preservation, including comments between statements.
- `#region`, `#if`/`#else`, `#pragma`, `#nullable`; both conditional configurations, disabled text unchanged, no directive/code reordering.
- LF/CRLF/CR, tabs/custom indent sizes, wrong indentation style of equal character length, and second-pass stability.
- Inline spacing and comment-prefix spacing preserved, including during composed declaration/block placement; authored block-owned code-line boundaries never collapse.
- Other block hosts remain outside this contextual contract; semicolon-only methods and constructors do not invoke it.

## Examples

### Constructor body retains the declaration baseline

Before:

```csharp
class C
{
    public
        C() : base() { System.Console.WriteLine("created"); }
}
```

After:

```csharp
class C
{
    public
        C()
        : base()
    {
        System.Console.WriteLine("created");
    }
}
```

### Comment-only width expansion

With `max_line_length = 32`, the body line is 34 characters before formatting and the opening-brace/comment line is 32 afterward.

Before:

```csharp
class C
{
    void M()
    { /* 12345678901234567890 */ }
}
```

After:

```csharp
class C
{
    void M()
    { /* 12345678901234567890 */
    }
}
```

The same step applies when the comment line remains overlong at that limit.

Before:

```csharp
class C
{
    void M()
    { /* 123456789012345678901234567890 */ }
}
```

After (stable despite remaining overlength):

```csharp
class C
{
    void M()
    { /* 123456789012345678901234567890 */
    }
}
```

### Direct nested block as a black-box statement

Before:

```csharp
class C
{
    void M() { { System.Console.WriteLine("nested"); } }
}
```

After (method and direct method-body boundaries):

```csharp
class C
{
    void M()
    {
        { System.Console.WriteLine("nested"); }
    }
}
```

### Non-empty body (composed with method placement)

Before:

```csharp
class C
{
    void M() { return; }
}
```

After:

```csharp
class C
{
    void M()
    {
        return;
    }
}
```

### Statement on the opening-brace line

Before:

```csharp
class C
{
    void M()
    { return; // explanation
    }
}
```

After:

```csharp
class C
{
    void M()
    {
        return; // explanation
    }
}
```

### Structural gaps versus statement grouping

Before:

```csharp
class C
{
    void M()
    {

        // First statement.

        A();


        B();

        // End of body.

    }

    static void A() { }
    static void B() { }
}
```

After:

```csharp
class C
{
    void M()
    {
        // First statement.
        A();


        B();
        // End of body.
    }

    static void A() { }
    static void B() { }
}
```

### Directive-adjacent structural gaps

Before:

```csharp
class C
{
    void M()
    {

#region Work

        return;

#endregion

    }
}
```

After:

```csharp
class C
{
    void M()
    {
#region Work

        return;

#endregion
    }
}
```

### Code-attached multiline comment interiors remain unchanged

Before:

```csharp
class C
{
    void M() { /* multi
    line */ }
}
```

After (method and block boundaries):

```csharp
class C
{
    void M()
    { /* multi
    line */
    }
}
```
