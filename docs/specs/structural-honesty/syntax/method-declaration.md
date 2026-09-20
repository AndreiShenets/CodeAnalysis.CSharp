# MethodDeclarationSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.MethodDeclaration` (`MethodDeclarationSyntax`).

The method places its direct child nodes and tokens. Reading parent/descendant context is allowed; rewriting descendant interiors is not. Syntax-list entries are direct children. There is no Roslyn node for the conceptual declaration header.

| Component | Relationship | Method-owned placement / delegated interior |
| --- | --- | --- |
| Attribute lists | Direct child nodes | Excluded; contents and exterior placement unchanged |
| Modifiers | Direct tokens | Spacing and authored continuation placement |
| Return type | Direct child node | Start placement; internal type syntax, including `ref readonly`, delegated |
| Explicit-interface specifier | Direct child node | Start placement; qualifying name and terminal dot inside it delegated |
| Method name | Direct identifier token | Spacing, authored and width-introduced continuation placement |
| Type-parameter list | Direct child node | Start placement; `<`, entries, separators, `>` delegated |
| Parameter list | Direct child node | Start placement; `(`, entries, separators, `)` and chopping delegated |
| Constraint clauses | Each is a direct child node | Clause start placement; `where`/name/constraints inside each clause delegated |
| Block body | Direct `BlockSyntax` child | Start placement only; braces, statement starts, and interior gaps belong to [block](block.md) |
| Expression body | Direct `ArrowExpressionClauseSyntax` child | Clause start placement; arrow/expression boundary belongs to [arrow clause](arrow-expression-clause.md) |
| Expression-body semicolon | Direct token of the method | Attachment, boundary comments, and standalone placement |

Sibling method-like kinds (constructors, destructors, operators, conversions, local functions) are not enabled by this spec. Semicolon-only abstract/interface/partial/extern methods are unsupported by this slice and receive no diagnostic, including for header whitespace.

## Terms And Shared Rules

Use [declaration header, member body, continuation line, leading-part placement, accepted layout, and comment ownership](../../../../CONTEXT.md). Binding shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

### Header extent and indentation

The header starts at the first modifier, or the return type if there are no modifiers, after attributes. It ends at the parameter list's last token or the last constraint clause's last token. It is multiline whenever those first and last tokens are on different physical lines, including breaks in child syntax, comments, or literals. Inspecting that span does not authorize changing its child interiors.

The header's first-token line supplies the declaration indentation. Ordinary direct components starting on later lines use **one** additional indentation level. Components sharing a line add no levels; successive header continuations do not accumulate indentation.

- Modifiers, return type, explicit-interface specifier, name, and detached type-parameter/parameter lists share this continuation level.
- A newlined `where` section is one level deeper than the method-name component's line. Sibling clauses align; they do not accumulate. An inline clause remains inline unless its boundary has another trigger.
- Internal child line breaks and closing delimiters do not establish a new method-body baseline. Closing-delimiter placement itself belongs to the child.
- A block-body start aligns with the header's first-token indentation. Expression continuations, including leading `=>`, are one level deeper than that first token.
- Comments take their attached component's indentation and add no levels. Multiline comment interiors remain unchanged.

## Accepted Layouts And Canonical Boundaries

### Header

Preserve authored ordinary breaks between direct header components and normalize their indentation. Remove blank and whitespace-only lines at those boundaries, including around boundary comments. Do not remove blank lines inside a delegated child, attributes, documentation, or exterior declaration trivia.

At comment-free same-line boundaries use:

- one space between modifiers, between a modifier and return type, and between return type and the name/explicit-interface specifier;
- no space between an explicit-interface specifier and the method name, between the name and its attached type-parameter/parameter list, or between attached type-parameter and parameter lists;
- one space before an inline constraint clause or body;
- no space before the method's semicolon.

Spacing inside child syntax remains delegated. A line the formatter breaks has no trailing whitespace. Comments prevent generic whitespace replacement from swallowing text or joining across a line comment.

### Block-body start

A block starts below the header when the header is multiline, the block is multiline, it contains statements, relevant width is exceeded, or an included multiline comment triggers placement. The method may inspect these conditions and move the direct block child; it must not expand or reindent its interior.

Compact empty `{ }` and `{}` bodies remain compact, whether inline or already on their own line. Moving one below the header does not expand it. A block already containing separate brace lines is not collapsed. A multiline trailing comment after a compact body can move the body without expanding its contents.

Remove blank lines between header and body while preserving boundary comments/directives. Interior brace/statement gaps belong to the block, not the method.

### Expression-body start and contextual cooperation

Both trailing and leading arrow placements are accepted. The method places its clause child; the [arrow formatter](arrow-expression-clause.md) handles the expression within it. That formatter may inspect the enclosing method's header, first-token indentation, comments, and width. It must not assume a context-free arrow clause.

When a body break is required, the default composed result keeps `=>` trailing the header and moves the expression down. Preserve an authored leading arrow. A multiline comment trailing the header requires a leading arrow after the comment. The method and clause must agree on these choices and reach a stable result in one fix.

### Semicolon

The expression-body semicolon belongs to the method, not to its arrow clause. Join a detached semicolon to the expression's last line when only whitespace intervenes, removing blank lines and leaving no separating space. A same-line comment before `;` stays attached to the expression. Do not join across a line comment, standalone comment, or directive: preserve its order and put a necessarily standalone semicolon at expression-continuation indentation. Remove permitted structural gaps, never comment interiors or disabled text.

## Triggers And Right-To-Left Width Processing

Triggers include multiline header/body shape, non-empty block-body attachment, relevant overlength, included multiline comments, and incorrect owned indentation, horizontal spacing, blank-line placement, EOLs, or comment placement. Same-line `//` and single-line `/* */` are not triggers by their comment kind; their text can still contribute to full-line width.

Apply owned spacing/indentation rules and the required structural placement. For width, process from right to left, rechecking the affected full source lines after each step:

1. Move the body below the header (using method/arrow cooperation for expression bodies). Body internals normalize only through their own supported kind. A compact empty body remains compact.
2. Chop parameters through their owning kind. If that kind is unsupported, skip this step and continue; its place in the sequence remains before method-name and return-type wrapping.
3. Move the method name to a header continuation line, keeping its attached lists together unless the author already separated them.
4. Move the return type to a header continuation line. Do not add a blank first line when the return type is already the header's first component.

Do not invent additional modifier splits, constraint-internal splits, or child-internal rewrites. A boundary already broken is not broken again. Stop when the relevant lines fit or no remaining permitted transformation can help. A still-overlong child or unbreakable component is an explicit limitation, not a reason for an ineffective diagnostic. A second pass must be stable.

The configured threshold is ordinary configuration, not a special test mode. Equality fits. Measure whole relevant source lines including prefixes and trailing comments, using the shared source-character convention; width after normalized indentation matters.

## Trivia And Trigger Perimeter

| Region / boundary | Rule |
| --- | --- |
| Attributes, documentation, standalone comments before the first header token | Preserve; excluded from multiline-comment/body triggers |
| Exterior gaps before/after the declaration and before the next member | Preserve; containing construct owns them |
| Inside header child syntax | Observe physical multiline shape; do not rewrite interiors |
| Between direct header parts | Normalize owned spacing/indentation and remove blank lines; preserve ordinary breaks and comments |
| Multiline comment trailing a header part | Keep text with preceding part; put following header part below it at continuation indentation |
| Standalone header-boundary comment | Attach to the following component and indent accordingly |
| Header end before block | Same-line comments stay with header; multiline comment places block below its final line |
| Header end before arrow clause | Same-line comments stay with header; trailing multiline comment requires a leading arrow after it |
| Comment inside block or expression | May be observed as a trigger; rewrite only through the owning child kind |
| Same-line multiline comment after `}` or `;` | Included trigger; remains attached to that terminator |
| Standalone multiline comment after the method | Exterior trivia, not this method's trigger |
| Expression / semicolon boundary | Method-owned, using the semicolon rules above |

Directives retain their text, order, and meaning. They do not automatically protect adjacent structural gaps. Preserve disabled text and avoid crossing directive boundaries when joining code. Include symbol-dependent tests of active branches. Do not treat multiline XML documentation, attributes, or adjacent-member trivia as part of a body's trigger merely because they fall within a Roslyn full span.

## Delegated And Excluded Behavior

- Parameter/type-parameter chopping, entry formatting, internal whitespace, and closing delimiters.
- Return-type, explicit-interface-name, and constraint-clause interiors.
- Block internals; their contract is [block.md](block.md).
- Invocation, argument, lambda, and other expression interiors. No subtree-wide indentation shift.
- Other method-like kinds or arrow-clause hosts; semicolon-only methods.

## Test Contract

Applies full global matrix: Yes. Always require accepted/no-diagnostic, diagnostic+fix, idempotence, and framework-backed compilation safety. Trivia, nested/mixed, configuration, unsupported boundaries, directives, and comment-placement cases all apply.

### Required boundary inventory

Apply the [global boundary matrix](../test-contract.md#boundary-coverage) to every owned row above. In particular:

- All modifier/type/interface/name/list/clause boundary breaks; zero/one/multiple blank lines and whitespace-only lines; same-line spacing and tight attachment.
- Flat header continuations, detached lists, sibling `where` clauses, and first-token body anchoring; no accumulated indentation.
- Simple/generic/tuple/ref/ref-readonly return types and explicit-interface implementations: move only direct starts and preserve internal bytes.
- Multiline parameter lists and return types observed without interior correction; comments/literals do not authorize a bulk shift.
- Attribute and XML-doc exclusion, multiline comments inside attributes, leading/trailing exterior trivia, adjacent members, and included trailing terminator comments.
- Compact empty, multiline empty, comment-only, and non-empty body attachment, separately from block-internal requirements.
- Semicolon attachment with whitespace, same-line/standalone comments, line-comment barriers, directives, and leading-arrow layouts.
- Right-to-left fallback at each stopping point; unsupported chopping skipped while its order before name/type wrapping is preserved; unavoidable width yields no repeated fix.
- Limits minus one/equal/plus one, full-line suffixes, normalized indentation, tabs, custom indentation, LF/CRLF/CR, inference, and representative invalid configuration fallback.
- Semicolon-only declarations and sibling kinds untouched; syntax must compile, even when formatting is irregular.

## Examples

### Header spacing and blank lines

Before:

```csharp
class C
{
    public   static

void
M (int value)

{ }
}
```

After:

```csharp
class C
{
    public static
        void
        M(int value)
    { }
}
```

### Detached list and where section

Before:

```csharp
class C
{
    public static
void
M<T, U>
(T first, U second)
where T : class
where U : class
{ }
}
```

After:

```csharp
class C
{
    public static
        void
        M<T, U>
        (T first, U second)
            where T : class
            where U : class
    { }
}
```

### Width fallback with parameter chopping deferred

At `max_line_length = 20`, body placement, name placement, and then return-type placement are needed. The parameter list is unchanged; its remaining overlength is unavoidable in this slice. The small threshold illustrates the same processing order used for any configured maximum.

Before:

```csharp
class C
{
    public static void MethodWithAVeryLongName(int first, int second) { }
}
```

After:

```csharp
class C
{
    public static
        void
        MethodWithAVeryLongName(int first, int second)
    { }
}
```

### Method-only block placement

Before:

```csharp
class C
{
    void M() { return; }
}
```

After (method-owned boundaries only):

```csharp
class C
{
    void M()
    { return; }
}
```

The eventual expanded result belongs to [block.md](block.md), not a method-only assertion.

### Header comments retain interior text

Before:

```csharp
class C
{
    public /* access */

static // lifetime
// result type
string
/* method
   explanation */
M() => string.Empty;
}
```

After (method and arrow clause):

```csharp
class C
{
    public /* access */
        static // lifetime
        // result type
        string
        /* method
   explanation */
        M() =>
        string.Empty;
}
```

### Semicolon attachment and line-comment barrier

Before:

```csharp
class C
{
    string M() =>
        string.Empty

        ;

    string N() =>
        string.Empty // explanation

        ;
}
```

After:

```csharp
class C
{
    string M() =>
        string.Empty;

    string N() =>
        string.Empty // explanation
        ;
}
```

### Excluded attribute contents and documentation

Before:

```csharp
class C
{
    [System.Obsolete(/* explanation
       continued explanation */ "Old API")]
    public void M() { }

    /// <summary>
    /// Returns an empty string.
    /// </summary>
    public string N() => string.Empty;
}
```

After (unchanged, no diagnostic):

```csharp
class C
{
    [System.Obsolete(/* explanation
       continued explanation */ "Old API")]
    public void M() { }

    /// <summary>
    /// Returns an empty string.
    /// </summary>
    public string N() => string.Empty;
}
```
