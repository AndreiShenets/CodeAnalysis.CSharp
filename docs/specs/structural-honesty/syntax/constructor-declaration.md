# ConstructorDeclarationSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.ConstructorDeclaration` (`ConstructorDeclarationSyntax`), covering every valid instance and static constructor declaration, including block bodies, expression bodies, extern declarations, and partial defining/implementing declarations. Apply the same boundary rules in all valid containing types, including interface static constructors, record copy constructors, and explicit constructors in types with primary constructors.

| Component | Constructor-owned placement / delegated interior |
| --- | --- |
| Attribute lists | Contents and exterior placement unchanged |
| Modifiers | Authored continuation placement; inline spacing preserved |
| Constructor name | Authored and width-introduced continuation placement |
| Parameter list | Opener placement and eligible name/opener joining; entries, separators, closer, and chopping belong to [parameter list](parameter-list.md) |
| Initializer | Placement relative to the signature; colon/keyword/list cooperation belongs to [constructor initializer](constructor-initializer.md) |
| Block body | Start placement; braces, statement starts, and interior gaps belong to [block](block.md) |
| Expression body | Clause start placement; arrow/expression boundary belongs to [arrow clause](arrow-expression-clause.md) |
| Terminating semicolon | Inline or standalone placement and boundary trivia, for expression-bodied and semicolon-only constructors |

Primary-constructor type headers and primary-base argument placement belong to type declarations. Destructor declarations have their own syntax kind. Independently supported children keep their own contracts. A constructor does not acquire a return type, type parameters, or constraint clauses.

## Terms And Shared Rules

Use [declaration header, indentation baseline, continuation line, member body, leading-part placement, and comment ownership](../../../../GLOSSARY.md). Binding shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

The header starts at the first modifier, or the constructor identifier when there are no modifiers. It ends at the initializer's last token when present, otherwise at the parameter-list closer. The preceding signature is the header through the parameter-list closer, before any initializer. Attributes and documentation are outside the header. Determine multiline shape from the normalized first-through-last-token span, including breaks in child syntax, comments, and literals.

The containing declaration supplies the first header token's structural baseline. Ordinary continued modifiers, the identifier, a protected detached parameter opener, and initializer components use **one** additional level. Successive breaks do not accumulate indentation. A continued constructor name does not add another level to the initializer. Parameter and argument interiors use their lists' separately resolved baselines.

Block starts and standalone semicolons align with the first header token. A leading arrow is one level deeper; a separately placed expression after that leading arrow is two levels deeper. An expression below a trailing arrow is one level deeper. Initializer or closing-delimiter indentation does not replace the body baseline.

## Accepted Layouts And Canonical Boundaries

### Joining before classification

Apply eligible [whitespace-only joins](../foundation.md) before indentation-dependent width or multiline calculations. Join a detached parameter opener to the constructor name with no separator. The initializer joins its leading colon/keyword with one space and keyword/opener with no separator; the arrow clause joins its leading arrow/expression with one space. Reapply newly eligible joins after required placement before further calculations.

Any intervening comment, directive, disabled text, or other non-whitespace trivia prevents joining. Blank and whitespace-only lines alone do not. Preserve already-inline horizontal whitespace. Joining changes only the participating exterior boundary; it never shifts descendant lines wholesale. Recalculate a list's expected baseline when its opener attaches or its host moves. A detached opener protected by trivia remains at ordinary header-continuation indentation.

Preserve other authored header breaks, including modifier/name separation. Do not introduce a break between name and opener for width. Remove structural blank lines at owned boundaries without joining code except at the enumerated joining boundaries. Preserve gaps inside delegated children and exterior declaration trivia.

### Initializer placement

Use the [initializer contract](constructor-initializer.md). A short single-line signature and initializer may share a line. The initializer keyword must start below the preceding signature when that signature or initializer is multiline, width processing reaches initializer placement, or a boundary comment requires separation.

When introducing this separation, move the colon with the keyword to a **leading-colon** continuation by default. Preserve an authored leading colon. Also preserve an authored trailing colon whose keyword already starts on a later line. A leading colon joins a separated keyword only at a whitespace-only boundary; a trailing colon does not. Both placements use the same ordinary continuation baseline for separately placed initializer components.

After required initializer/argument normalization, re-evaluate header shape and body placement before further width decisions. A multiline parameter list moves the initializer below the signature but does not itself expand a short initializer argument list.

### Body placement

Apply the [method block-start rules](method-declaration.md#block-body-start) using the constructor's first-header-token baseline. A multiline header/body, a nonempty body, relevant width, or an included multiline comment requires the block below the header. Compact empty bodies move intact; already-multiline empty bodies do not collapse. Block interiors normalize only through their [owning contract](block.md). Remove header/body structural gaps and preserve boundary comments/directives.

Apply the ordinary [method expression-body rules](method-declaration.md#expression-body-start-and-contextual-cooperation) and [arrow contract](arrow-expression-clause.md), with this constructor-specific section condition: **a separated initializer requires a leading arrow below it**, analogous to an expanded method constraint section. This includes a leading colon or a trailing colon with its keyword below the signature, whether authored or formatter-introduced. The arrow uses declaration baseline +1 regardless of initializer or constructor-name placement.

Without a separated initializer, ordinary method choices apply: preserve authored leading arrows, and default to a trailing arrow with the expression below when an expression break is required. A multiline header-trailing comment requires a leading arrow. Leading-arrow joining and protective trivia follow the arrow contract. Expression interiors remain delegated.

### Semicolons and bodyless forms

An expression-body semicolon, extern-constructor semicolon, or partial-defining-constructor semicolon belongs to the constructor. Preserve inline versus standalone placement and inline spacing. A standalone semicolon stays standalone at the first-header-token baseline; guarding standalone comments use that same baseline. Remove structural gaps without joining it to preceding code. Preserve comment/directive order and code-attached comment interiors.

Each partial declaration formats independently. Defining declarations do not gain an initializer or body. A static or extern constructor does not gain parameters, an initializer, or a body forbidden by the language. Existing syntax-validity boundaries apply; formatting never repairs invalid constructor forms.

## Triggers And Right-To-Left Width Processing

Apply joining first, then required indentation, placement, and already-triggered child normalization. Incorrect owned indentation, EOLs, structural gaps, and comment placement are independent triggers. Inline spacing is preserved. Multiline detection excludes attributes, documentation, exterior trivia, and all trivia after the terminating brace or semicolon; complete relevant source-line width still includes prefixes and trailing comments.

Apply the [common width rule](../foundation.md#right-to-left-width-processing) in this order:

1. Move the body below the header through block/arrow cooperation. Preserve compact empty bodies. Normalize owned body boundaries before considering changes to earlier header parts.
2. Separate the initializer from the preceding signature using the colon-placement rules above. A separated initializer requires a leading expression-body arrow; settle that placement and eligible joins before measuring again.
3. Chop a nonempty initializer argument list through its [owning contract](argument-list.md), preserving the established opener placement and argument interiors.
4. Chop a nonempty constructor parameter list through its [owning contract](parameter-list.md), preserving established opener placement and parameter interiors.
5. Move the constructor identifier below its modifiers to the ordinary continuation level. Recalculate the parameter-list baseline. The initializer stays at declaration baseline +1. Do not add a blank first line when the identifier is already the first header component.

Recheck complete affected lines and required composed placement after each step; stop as soon as they fit. Skip absent parts, empty-list chopping, and already-broken boundaries without reordering. No modifier splits, semicolon movement, opener detachment, or child-interior splitting are additional width fallbacks. Preserve unavoidable overlength when remaining transformations cannot help, without an ineffective diagnostic or repeated fix. An overlong body or argument interior does not justify changes to earlier parts that cannot shorten it.

## Comments And Delegated Boundaries

Apply the [method trivia perimeter](method-declaration.md#trivia-and-trigger-perimeter) to equivalent constructor boundaries. Standalone comments accompany the following component at its structural baseline; same-line trailing comments stay with the preceding component and preserve exact interiors. Multiline comments trailing a header component place following code below their final line. A leading comment sharing its final line with the first header token places that token below the comment without independently forcing body movement.

Comments/directives block joining but do not automatically protect adjacent structural gaps. Preserve directives exactly, including terminating EOLs against conflicting configuration, and preserve disabled text. Attribute contents/placement, XML documentation, and exterior declaration grouping stay unchanged. Observe delegated child multiline shape only for the stated triggers; rewrite interiors solely through their owning kinds.

## Test Contract

Applies full global matrix: Yes. Require accepted/no-diagnostic, diagnostic-plus-fix, one-application composition, fixed-state stability, and framework-backed compilation safety. Trivia preservation, nested/mixed constructs, configuration, unsupported boundaries, directives, and comment-placement cases all apply.

- Every ownership-table boundary: inline, authored break, blank/whitespace-only lines, wrong indentation, and comment/directive barriers. Exercise first-token baselines with and without modifiers and flat continued names/initializers.
- Instance/static constructors; block/expression/extern/partial forms; classes, structs, records, valid interface static constructors, and explicit constructors in primary-constructor types. Use compiling delegation, copy-constructor, modifier, and partial-pair combinations.
- Name/opener joins before classification, including removed body triggers, nonempty/empty lists, protected detached openers, updated parameter baselines, and joins that require subsequent width chopping.
- Both colon placements, leading default on introduced separation, preceding-signature and initializer multiline triggers, body cooperation, and unchanged initializer indentation when the constructor name wraps.
- Initializer argument normalization versus signature normalization, preserving short arguments after parameter expansion, and required leading arrows for both forms of separated initializer.
- Compact empty, multiline empty, nonempty, and comment-only blocks; statement-start black boxes and stable comment-only width behavior through the block contract.
- Inline/leading/trailing expression-body layouts; protected separated expressions, arrow comments, standalone semicolons and their guarding comments, and bodyless semicolons.
- Right-to-left width at every stopping point and combinations requiring further leftward steps; empty/static/bodyless inapplicable steps; preserved width-affecting whitespace; exhausted overlength and no additional name/opener split.
- Attribute/documentation and terminator-trivia trigger exclusions, boundary comment sequences, exact directive/EOL/disabled-text preservation, symbol-dependent active branches, and delegated literal/expression/parameter interiors.
- Tabs/custom sizes, LF/CRLF/CR, inference/configuration fallback, full-line prefixes/suffixes, UTF-16 width and limit minus one/equality/plus one. Independently initiated and parent-requested children must resolve the same structural relationships.

## Examples

### Continued constructor name and composed parameter list

Before:

```csharp
class C
{
    public
 C(
int value
) { }
}
```

After:

```csharp
class C
{
    public
        C(
            int value
        )
    { }
}
```

### Leading initializer by default, with a flat continuation baseline

Before:

```csharp
class C
{
    public
 C() : base() { }
}
```

After:

```csharp
class C
{
    public
        C()
        : base()
    { }
}
```

### Joining removes a signature multiline trigger

Before:

```csharp
class C
{
    public C
    () { }
}
```

After:

```csharp
class C
{
    public C() { }
}
```

### A separated initializer requires a leading body arrow

Before:

```csharp
class C
{
    public C()
        : base() => System.GC.KeepAlive(this);
}
```

After:

```csharp
class C
{
    public C()
        : base()
        => System.GC.KeepAlive(this);
}
```

### Bodyless standalone semicolon

Before:

```csharp
class C
{
    public extern C()

            ;
}
```

After:

```csharp
class C
{
    public extern C()
    ;
}
```
