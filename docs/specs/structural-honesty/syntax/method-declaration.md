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
| Method name | Direct identifier token | Spacing, authored and width-introduced continuation placement; tightly attached to an explicit-interface specifier |
| Type-parameter list | Direct child node | Start placement; `<`, entries, separators, `>` delegated |
| Parameter list | Direct child node | Start placement; internal spacing, entries, separators, `)` and chopping belong to [parameter list](parameter-list.md) |
| Constraint clauses | Each is a direct child node | Constraint-section and clause start placement; `where`/name/constraints inside each clause delegated |
| Block body | Direct `BlockSyntax` child | Start placement only; braces, statement starts, and interior gaps belong to [block](block.md) |
| Expression body | Direct `ArrowExpressionClauseSyntax` child | Clause start placement; arrow/expression boundary belongs to [arrow clause](arrow-expression-clause.md) |
| Expression-body semicolon | Direct token of the method | Attachment, boundary comments, and standalone placement |

Sibling method-like kinds (constructors, destructors, operators, conversions, local functions) are not enabled by this spec. Semicolon-only abstract/interface/partial/extern methods receive no method-owned diagnostic, including for header whitespace. Independently supported [parameter lists](parameter-list.md) in these hosts still follow their own contract.

## Terms And Shared Rules

Use [declaration header, constraint section, member body, continuation line, leading-part placement, accepted layout, and comment ownership](../../../../CONTEXT.md). Binding shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

### Header extent and indentation

The header starts at the first modifier, or the return type if there are no modifiers, after attributes. It ends at the parameter list's last token or the last constraint clause's last token. It is multiline whenever those first and last tokens are on different physical lines, including breaks in child syntax, comments, or literals. Inspecting that span does not authorize changing its child interiors.

The header's first-token line supplies the declaration indentation. Ordinary direct components starting on later lines use **one** additional indentation level. Components sharing a line add no levels; successive header continuations do not accumulate indentation.

- Modifiers, return type, explicit-interface specifier, name, and detached type-parameter/parameter lists share this continuation level.
- An expanded constraint section is one level deeper than the method-name component's line. Each clause starts on its own line; sibling clauses align and do not accumulate indentation.
- Internal child line breaks and closing delimiters do not establish a new method-body baseline. Closing-delimiter placement itself belongs to the child.
- A block-body start aligns with the header's first-token indentation. Expression continuations, including leading `=>`, are one level deeper than that first token.
- Comments take their attached component's indentation and add no levels. Multiline comment interiors remain unchanged.

## Accepted Layouts And Canonical Boundaries

### Header

Preserve authored ordinary breaks between direct header components and normalize their indentation, except between an explicit-interface specifier and the method name. Join that boundary without whitespace when only whitespace intervenes, including authored line breaks and blank lines. Treat the specifier and method name as one unit for placement: an authored or width-required break may precede the specifier, but must not separate its terminal dot from the method name. Existing comment/directive barriers still apply; specifier interiors remain delegated.

Remove blank and whitespace-only lines at header boundaries, including around boundary comments. Do not remove blank lines inside a delegated child, attributes, documentation, or exterior declaration trivia.

At comment-free same-line boundaries use:

- one space between modifiers, between a modifier and return type, and between return type and the name/explicit-interface specifier;
- no space between an explicit-interface specifier and the method name, between the name and its attached type-parameter/parameter list, or between attached type-parameter and parameter lists;
- one space before an inline constraint clause or body;
- no space before the method's semicolon.

Spacing inside child syntax remains delegated. A line the formatter breaks has no trailing whitespace. Comments prevent generic whitespace replacement from swallowing text or joining across a line comment.

### Constraint section

Treat all type-parameter constraint clauses as one section. Place the entire section below the preceding header, with each clause starting on its own line, when any of these conditions applies:

- The preceding header, from its first modifier or return type through the parameter list, spans multiple physical lines.
- The section contains more than two clauses.
- Any clause starts on a separate line from the preceding parameter list or clause.
- Right-to-left width processing reaches the constraint section and requires its expansion.

Otherwise, one or two clauses may remain inline. Count whole `where` clauses, regardless of how many constraints each clause contains. Preserve clause order and interiors. Apply the section indentation relative to the method-name line; the body retains its first-header-token baseline.

### Block-body start

A block starts below the header when the header is multiline, the block is multiline, it contains statements, relevant width is exceeded, or an included multiline comment triggers placement. The method may inspect these conditions and move the direct block child; it must not expand or reindent its interior.

Compact empty `{ }` and `{}` bodies remain compact, whether inline or already on their own line. Moving one below the header does not expand it. A block already containing separate brace lines is not collapsed. A multiline trailing comment after a compact body does not itself require moving the body; its text still contributes to relevant full-line width.

Remove blank lines between header and body while preserving boundary comments/directives. Interior brace/statement gaps belong to the block, not the method.

### Expression-body start and contextual cooperation

Both trailing and leading arrow placements are accepted unless the constraint section is expanded. After an expanded constraint section, place `=>` below the section at expression-continuation indentation, one level below the header's first token. This is required even for an authored trailing arrow and applies whether the section was already expanded or becomes expanded during formatting. An inline constraint section does not require a leading arrow.

The method places its clause child; the [arrow formatter](arrow-expression-clause.md) handles the expression within it. That formatter may inspect the enclosing method's header, first-token indentation, comments, and width. It must not assume a context-free arrow clause.

When a body break is required and the constraint section is not expanded, the default composed result keeps `=>` trailing the header and moves the expression down. Preserve an authored leading arrow. A multiline comment trailing the header requires a leading arrow after the comment. With a leading arrow, keep `=> expression` together wherever the arrow-clause comment/directive rules permit; do not move code across barriers. The method and clause must agree on these choices and reach a stable result in one fix.

### Semicolon

The expression-body semicolon belongs to the method, not to its arrow clause. Join a detached semicolon to the expression's last line when only whitespace intervenes, removing blank lines and leaving no separating space. A same-line comment before `;` stays attached to the expression. Do not join across a line comment, standalone comment, or directive: preserve its order and put a necessarily standalone semicolon at expression-continuation indentation. Remove permitted structural gaps, never comment interiors or disabled text.

## Triggers And Right-To-Left Width Processing

Triggers include multiline header/body shape, constraint-section expansion conditions, non-empty block-body attachment, relevant overlength, included multiline comments, and incorrect owned indentation, horizontal spacing, blank-line placement, EOLs, or comment placement. Same-line `//` and single-line `/* */` are not triggers by their comment kind; their text can still contribute to full-line width.

Apply owned spacing/indentation rules and the required structural placement. The [common right-to-left width rule](../foundation.md#right-to-left-width-processing) applies to methods in this sequence, rechecking the affected full source lines after each step:

1. Move the body below the header (using method/arrow cooperation for expression bodies). Body internals normalize only through their own supported kind. A compact empty body remains compact.
2. Expand the constraint section as a unit: place it below the preceding header, one clause per line, preserving clause interiors. For an expression body, require a leading arrow below the expanded section. Recheck width after applying the section's canonical shape and required body placement.
3. Chop a nonempty parameter list through its [owning kind](parameter-list.md) before moving the method name or return type. Preserve the opening parenthesis's placement: attached lists remain attached, and authored detached lists remain detached. Place each parameter on its own line one level beyond the leading indentation of the opening-parenthesis line, and place the closing parenthesis alone at that baseline. For attached lists this is the method-name line. Preserve parameter interiors. Recheck width and stop if the affected lines fit. Whitespace-only empty lists collapse to `()`; comment-containing parameterless lists follow their own contract. Already-chopped lists need no additional chopping.
4. Move the method name to a header continuation line, keeping its explicit-interface specifier, if any, with it. Keep attached lists together unless the author already separated them. Never split the specifier from the name to satisfy width; preserve unavoidable overlength after the permitted fallbacks. Recalculate newlined constraint-section indentation relative to the method-name line.
5. Move the return type to a header continuation line. Do not add a blank first line when the return type is already the header's first component.

Do not invent additional modifier splits, constraint-internal splits, or child-internal rewrites. A boundary already broken is not broken again. Stop when the relevant lines fit or no remaining permitted transformation can help. A still-overlong child or unbreakable component is an explicit limitation, not a reason for an ineffective diagnostic. A second pass must be stable.

The configured threshold is ordinary configuration, not a special test mode. Equality fits. Measure whole relevant source lines including prefixes and trailing comments, using the shared line-length convention: each tab contributes `indent_size`, and other characters count in UTF-16 code units. Width after normalized indentation matters.

## Trivia And Trigger Perimeter

For multiline detection, observe the method from the first header token through its terminating `}` or `;`, excluding all trailing trivia. A trailing comment's own line breaks do not make the method multiline. Line length is evaluated separately over the relevant full source lines, including trailing comment text.

| Region / boundary | Rule |
| --- | --- |
| Attributes, documentation, standalone comments before the first header token | Excluded from multiline-comment/body triggers; preserve attribute placement, documentation, and exterior gaps |
| Leading comment before the first header token | Apply the [shared leading-comment placement rule](../attachment-and-delimiters.md#comment-ownership) at the header start; this boundary correction does not independently relocate the body |
| Exterior gaps before/after the declaration and before the next member | Preserve; containing construct owns them |
| Inside header child syntax | Observe physical multiline shape; do not rewrite interiors |
| Between direct header parts | Normalize owned spacing/indentation and remove blank lines; preserve permitted ordinary breaks and comments; join whitespace-only breaks between explicit-interface specifier and name |
| Multiline comment trailing a header part | Keep text with preceding part; put following header part below it at continuation indentation |
| Standalone header-boundary comment | Attach to the following component and indent accordingly |
| Header end before block | Same-line comments stay with header; multiline comment places block below its final line |
| Header end before arrow clause | Same-line comments stay with header; trailing multiline comment requires a leading arrow after it |
| Comment inside block or expression | May be observed as a trigger; rewrite only through the owning child kind |
| Same-line multiline comment after `}` or `;` | Excluded from multiline triggers; contributes to relevant full-line width and remains attached to that terminator |
| Standalone multiline comment after the method | Exterior trivia, not this method's trigger |
| Expression / semicolon boundary | Method-owned, using the semicolon rules above |

Directives retain their text, order, and meaning. They do not automatically protect adjacent structural gaps. Preserve disabled text and avoid crossing directive boundaries when joining code. Include symbol-dependent tests of active branches. Do not treat multiline XML documentation, attributes, or adjacent-member trivia as part of a body's trigger merely because they fall within a Roslyn full span.

## Delegated And Excluded Behavior

- Parameter-list interiors belong to their [owning kind](parameter-list.md), including the required width-driven chopping above. Parent-requested and independent list formatting use the same internal contract. Delegation does not permit bypassing parameter chopping before method-name or return-type wrapping. Type-parameter chopping and other list-interior formatting remain delegated.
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
- Constraint sections with one, two, and three clauses; one/two inline clauses accepted when no expansion condition applies; three clauses expanded even within the width limit. Count clauses separately from constraints inside a clause.
- Whole-section expansion after multiline preceding header content, an authored break before the first clause, or a break between clauses; mixed inline/newlined clauses normalize to one clause per line below the header.
- Constraint-section width expansion as a unit, including when moving only the last clause would suffice for width; body movement that satisfies width without expanding an otherwise accepted inline section. Cover block and expression bodies, clause-interior preservation, comments/directives, and stable output.
- Simple/generic/tuple/ref/ref-readonly return types and explicit-interface implementations: move only direct starts and preserve internal bytes.
- Explicit-interface specifier/name attachment across authored breaks, blank lines, and whitespace-only lines; qualified-name continuation as a unit for width; stable unavoidable overlength; comment/directive barriers at the attachment boundary.
- Method-only observation of multiline parameter lists and return types without interior correction; composed parameter-list formatting follows its own contract. Comments/literals do not authorize a bulk shift of parameter interiors.
- Attribute and XML-doc exclusion, multiline comments inside attributes, leading/trailing exterior trivia, adjacent members, and trailing terminator comments excluded from multiline triggers but included in relevant full-line width. Leading block comments sharing their final line with the first header token require a header-start break, for both block and expression bodies.
- Compact empty, multiline empty, comment-only, and non-empty body attachment, separately from block-internal requirements.
- Semicolon attachment with whitespace, same-line/standalone comments, line-comment barriers, directives, and leading-arrow layouts.
- Required leading arrow after an expanded constraint section, correcting authored trailing arrows; cover authored, count-triggered, preceding-multiline-header, and width-triggered section expansion. Inline sections retain both placements. Keep first-header-token body indentation and existing comment/directive barriers.
- Right-to-left fallback at each stopping point: body, constraint section, parameters, name, then return type. Cover chopping that avoids name movement and chopping followed by name/return-type movement when still necessary; parameter and closing-parenthesis indentation follows the resulting opening-parenthesis line, including authored detached lists. Stop as soon as affected lines fit and the expanded parts have their canonical shape; whitespace-only empty lists stay compact; unavoidable width yields no repeated fix.
- Limits minus one/equal/plus one, full-line suffixes, normalized indentation, tabs, custom indentation, LF/CRLF/CR, inference, and representative invalid configuration fallback.
- Semicolon-only declarations and sibling kinds receive no method-owned changes; independently supported parameter-list boundaries are covered separately. Syntax must compile, even when formatting is irregular.

## Examples

### Trailing comment does not make a compact method multiline

Before:

```csharp
class C
{
    void M() { } /* first */ /* attached
       comment */
}
```

After (unchanged, no diagnostic when the relevant lines fit):

```csharp
class C
{
    void M() { } /* first */ /* attached
       comment */
}
```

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

### Explicit-interface specifier and method name stay together

Before:

```csharp
class C : System.IDisposable
{
    void System.IDisposable.
                Dispose()
    { }
}
```

After:

```csharp
class C : System.IDisposable
{
    void System.IDisposable.Dispose()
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

### Authored constraint-section break

Before:

```csharp
class C
{
    private static void M<T, T1>(T param1, T1 param2)
        where T : class where T1 : class
    { }
}
```

After:

```csharp
class C
{
    private static void M<T, T1>(T param1, T1 param2)
        where T : class
        where T1 : class
    { }
}
```

### Mixed inline and newlined constraints

Before:

```csharp
class C
{
    void M<T, U>() where T:class,new()
        where U : class
    { }
}
```

After:

```csharp
class C
{
    void M<T, U>()
        where T:class,new()
        where U : class
    { }
}
```

### Constraint section after multiline preceding header

Before:

```csharp
class C
{
    private static void
        M<T, U>() where T : class where U : class
    { }
}
```

After:

```csharp
class C
{
    private static void
        M<T, U>()
            where T : class
            where U : class
    { }
}
```

### More than two constraint clauses

Before:

```csharp
class C
{
    void M<T, U, V>() where T : class where U : class where V : class { }
}
```

After:

```csharp
class C
{
    void M<T, U, V>()
        where T : class
        where U : class
        where V : class
    { }
}
```

### Constraint placement before method-name wrapping

At `max_line_length = 50`, move the body first, then the constraint clause. The remaining header fits, so the method name stays on its original line.

Before:

```csharp
class C
{
    private static void M<T>(T param1, T param2) where T : class { }
}
```

After:

```csharp
class C
{
    private static void M<T>(T param1, T param2)
        where T : class
    { }
}
```

### Width fallback after parameter chopping

At `max_line_length = 20`, move the body, chop parameters, then move the name and return type as width still requires. The long method name and the indented second parameter remain overlong after these permitted steps. The small threshold illustrates the same processing order used for any configured maximum.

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
        MethodWithAVeryLongName(
            int first,
            int second
        )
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
