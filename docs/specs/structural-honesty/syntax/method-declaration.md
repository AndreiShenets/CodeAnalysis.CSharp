# MethodDeclarationSyntax

## Syntax Kind And Owned Layout

`SyntaxKind.MethodDeclaration` (`MethodDeclarationSyntax`).

The method handles its own tokens/trivia and places direct children exposed by its syntax properties. Syntax-list entries are direct children. Contextual observation and cooperation are limited to the operations explicitly specified below, under the [shared ownership boundary](../foundation.md#rewrite-ownership-and-contextual-observation); child interiors remain delegated. There is no Roslyn node for the conceptual declaration header.

| Component | Relationship | Method-owned placement / delegated interior |
| --- | --- | --- |
| Attribute lists | Direct child nodes | Host-owned inter-list and final-list / header boundaries follow [attribute placement](#attribute-placement); the containing parent owns the first `[` start, and list interiors belong to [attribute list](attribute-list.md) |
| Modifiers | Direct tokens | Authored continuation placement; inline spacing preserved |
| Return type | Direct child node | Start placement; internal type syntax delegated, including `ref` / `readonly` boundaries governed by [ref type](ref-type.md) |
| Explicit-interface specifier | Direct child node | Start placement; name / terminal-dot boundary belongs to [explicit-interface specifier](explicit-interface-specifier.md); qualifying-name interior remains delegated |
| Method name | Direct identifier token | Authored and width-introduced continuation placement; explicit-interface continuation follows [the host-owned following-token contract](explicit-interface-specifier.md#host-owned-following-token); inline spacing and existing separation preserved |
| Type-parameter list | Direct child node | Start placement; entries, separators, `>` and final width-driven splitting belong to the [reviewed type-parameter-list contract](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterList/) |
| Parameter list | Direct child node | Start placement, including whitespace-only opener joining; entries, separators, `)` and chopping belong to [parameter-list tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/); inline spacing preserved |
| Constraint clauses | Each is a direct child node | Section and clause start placement under [constraint sections](../constraint-sections.md); internal boundaries and expansion belong to the [reviewed constraint-clause tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterConstraintClause/) |
| Block body | Direct `BlockSyntax` child | Start placement only; braces, statement starts, and interior gaps belong to [Block](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/Block/) |
| Expression body | Direct `ArrowExpressionClauseSyntax` child | Clause start placement; arrow/expression boundary belongs to [arrow-clause tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArrowExpressionClause/) |
| Terminating semicolon | Direct token of an expression-bodied or semicolon-only method | Boundary comments and authored standalone placement; standalone indentation aligns with the first header token; inline spacing preserved |

Header indentation, gaps, attributes, constraints, and width processing apply to both body-bearing and semicolon-only abstract/interface/partial/extern methods. Body placement applies only when a body exists. Sibling method-like kinds are not enabled by this spec; constructors have their [own executable contract](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorDeclaration/). [Type-parameter lists](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterList/), [parameter lists](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/), [constraint clauses](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterConstraintClause/), and [ref types](ref-type.md) follow their own contracts after method-owned placement.

## Terms And Shared Rules

Use [declaration header, constraint section, member body, continuation line, leading-part placement, accepted layout, and comment ownership](../../../../GLOSSARY.md). Binding shared rules: [foundation](../foundation.md), [attachment and delimiters](../attachment-and-delimiters.md), and [test contract](../test-contract.md).

### Header extent and indentation

The header starts at the first modifier, or the return type if there are no modifiers, after attributes. It ends at the parameter list's last token or the last constraint clause's last token. It is multiline whenever those first and last tokens are on different physical lines, including breaks in child syntax, comments, or literals. Inspecting that span does not authorize changing its child interiors.

The declaration's structural context supplies the first header token's indentation baseline. Ordinary direct components starting on later lines use **one** additional indentation level. Components sharing a line add no levels; successive header continuations do not accumulate indentation.

- Modifiers, return type, explicit-interface specifier, names without a preceding explicit-interface specifier, detached type-parameter lists, and parameter lists detached by protective trivia share this continuation level. Separately placed explicit-interface method identifiers follow [the host-owned following-token contract](explicit-interface-specifier.md#host-owned-following-token).
- Constraint-clause starts use the [shared section baseline](../constraint-sections.md#placement), independently of the method-body baseline.
- Internal child line breaks and closing delimiters do not establish a new method-body baseline. Closing-delimiter placement itself belongs to the child.
- A block-body start aligns with the header's first-token indentation. A leading `=>` is one level deeper than that first token; expression placement within the clause follows the [arrow-clause tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArrowExpressionClause/LayoutTests.cs).
- Comments take their attached component's indentation and add no levels. Apply [standalone comment indentation](../foundation.md#standalone-comment-indentation) at method-owned boundaries; code-attached trailing comments retain exact interiors.

## Accepted Layouts And Canonical Boundaries

### Attribute placement

Apply [all-host exterior attribute placement](attribute-list.md#host-owned-exterior-placement), including its sequence-wide, host-multiline, and width triggers. The host-multiline span starts at the first header token and ends at the declaration's terminating `}` or `;`.

Attribute contents and trivia before the first header token do not themselves make the header, declaration, or body multiline; they still participate in the attribute sequence's own triggers. Attribute order and exterior blank-line grouping remain preserved. The method preserves list interiors; [attribute-list normalization](attribute-list.md#canonical-boundaries) owns their changes. A short entirely inline sequence and single-line declaration remain accepted; never join authored attribute separation.

Follow [attribute parent cooperation](attribute-list.md#parent-cooperation-and-width-processing), re-evaluating separation when owned or delegated formatting changes shape. Resolve the header and list baselines before the next width decision. Moving owned starts does not shift child interiors.

### Header

Before header classification, multiline triggers, or width calculations, join a separated parameter `(` to the method name, or to the type-parameter child in a generic method, with no space under the [shared whitespace-only joining rule](../foundation.md#whitespace-only-boundary-joining). Join across blank lines; any comment, directive, disabled text, or other non-whitespace trivia protects the separation. Preserve already-inline spacing. Recalculate the list baseline after attachment; move only its start boundary, without shifting descendant lines. The method-name / type-parameter `<` boundary remains unchanged.

At other direct header boundaries, preserve authored breaks and normalize indentation, including a break between an explicit-interface specifier and the method name. Apply [the specifier's host-owned following-token contract](explicit-interface-specifier.md#host-owned-following-token) to that identifier boundary. When width introduces a break before an initially same-line specifier/name component, move them together rather than introducing a break after the terminal dot. Already-separated specifier/name components retain their separation. Specifier-owned internal normalization follows its own contract; qualifying-name interiors remain delegated.

Remove blank and whitespace-only lines at header boundaries, including around boundary comments. The method does not remove blank lines inside delegated children, including attributes, or inside documentation or exterior declaration trivia; child-owned gaps follow their own contracts.

Preserve horizontal whitespace at all boundaries remaining on the same line: modifiers, return type, specifier/name, attached lists, constraint clauses, body, comments, and semicolon. Inline spacing alone never triggers a method-owned diagnostic. A line the formatter breaks has no trailing whitespace; the introduced boundary uses the required EOL and indentation. Method-owned joining applies only at the opted-in parameter-opener boundary; delegated leading-arrow and constraint-colon joins follow their owning contracts.

### Constraint section

Apply the shared [all-host constraint-section contract](../constraint-sections.md). The preceding header ends at the parameter list. The body retains its first-header-token baseline, and an expanded section requires the leading arrow specified below. Internal clause formatting remains delegated to each clause.

### Block-body start

A block starts below the header when the header is multiline, the block is multiline, it contains statements, relevant width is exceeded after required exterior attribute splitting and remeasurement, or an included multiline comment triggers placement. Evaluate the width-only condition under [attribute parent cooperation](attribute-list.md#parent-cooperation-and-width-processing); the structural and multiline conditions remain independent of width. The method may inspect these conditions and move the direct block child; it must not expand or reindent its interior.

Compact empty `{ }` and `{}` bodies remain compact, whether inline or already on their own line. Moving one below the header does not expand it. A block already containing separate brace lines is not collapsed. A multiline trailing comment after a compact body does not itself require moving the body; its text still contributes to relevant full-line width.

After method-owned placement and indentation, comment-only body width follows the [Block width tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/Block/WidthTests.cs). Method and block operations must compose to a stable result in one fix, without unnecessary header wrapping for an overlong body line that header changes cannot shorten.

Remove blank lines between header and body while preserving boundary comments/directives. Interior brace/statement gaps belong to the block, not the method.

### Expression-body start and contextual cooperation

Both trailing and leading arrow placements are accepted unless the constraint section is expanded. After an expanded constraint section, place `=>` below the section at expression-continuation indentation, one level below the header's first token. This is required even for an authored trailing arrow and applies whether the section was already expanded or becomes expanded during formatting. An inline constraint section does not require a leading arrow.

The method places its clause child; the [arrow formatter](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArrowExpressionClause/) handles the expression within it. Clause-owned rules are host-independent, with structural context supplied through shared read-only queries rather than ancestor inspection.

When a body break is required and the constraint section is not expanded, the default composed result keeps `=>` trailing the header and moves the expression down. Preserve an authored leading arrow's placement. A multiline comment trailing the header requires a leading arrow after the comment. The [arrow-clause tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArrowExpressionClause/LayoutTests.cs) join a separated expression to an authored or required leading arrow with one space when only whitespace remains between them. Comments or directives at that boundary preserve separation. The method and clause must agree on these choices and reach a stable result in one fix.

### Semicolon

The terminating semicolon belongs to the method. It follows the expression body, or the final header component in a semicolon-only declaration. Preserve its authored line placement unless shared comment placement requires separation; preserve horizontal spacing at boundaries remaining inline. A standalone semicolon stays standalone, even at a whitespace-only boundary, and aligns with the indentation baseline of the first header token: the first modifier, or the return type when there are no modifiers. It adds no continuation level, regardless of header wrapping, constraint-section indentation, arrow placement, or expression indentation. This alignment applies only to a standalone semicolon.

Standalone boundary comments attached to the semicolon use that same declaration baseline and the shared standalone comment indentation rule. A same-line comment before `;` stays attached to the preceding code with exact interiors preserved. Preserve comment/directive order and remove permitted structural gaps without joining code or changing disabled text.

Apply the [shared trailing-multiline-comment rule](../attachment-and-delimiters.md#comment-ownership) at this boundary in both semicolon-only and expression-bodied methods: place `;` below the intervening comment sequence's final line at the first header token's baseline, even when it originally shared the comment's final line. Reconcile declaration-multiline attribute placement and, for expression bodies, the [arrow-clause comment triggers](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArrowExpressionClause/LayoutTests.cs) in the same fix.

## Triggers And Right-To-Left Width Processing

Triggers include required opener joining, attribute-sequence placement, multiline header/body shape, constraint-section expansion conditions, non-empty block-body attachment, relevant overlength, included multiline comments, and incorrect owned indentation, blank-line placement, EOLs, or comment placement. Evaluate shape and width after required joins; joining can remove a multiline header trigger and avoid unnecessary constraint expansion or body relocation. Inline spacing is preserved, not a trigger. Same-line `//` and single-line `/* */` are not triggers by their comment kind; their text can still contribute to full-line width.

Apply required joining, owned indentation, and required structural placement, preserving inline spacing. Normalize authored multiline children and reconcile parent shape and baselines before width-only attribute-interior expansion under [attribute parent cooperation](attribute-list.md#parent-cooperation-and-width-processing). Apply exterior attribute splitting before the ordinary header/body width sequence below and remeasure: sufficient attribute separation leaves a short accepted body inline. After required child moves, reapply joins and recalculate affected child baselines and body placement before further decisions. The [common right-to-left width rule](../foundation.md#right-to-left-width-processing) applies to the remaining method header/body in this sequence, rechecking the affected full source lines after each step:

1. Move the body below the header (using method/arrow cooperation for expression bodies). Body internals normalize only through their own supported kind. A compact empty body remains compact.
2. Apply the [whole-section width step](../constraint-sections.md#processing-and-width). For an expression body, require a leading arrow below the expanded section. Recheck width after section and required body placement.
3. Expand an eligible still-single-line constraint clause through its [reviewed contract](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterConstraintClause/WidthTests.cs) when its relevant full line remains overlong. Process eligible clauses right to left, rechecking after each expansion. Earlier sufficient body or section movement leaves clause interiors inline. Individual constraint interiors remain delegated. The retained [method/clause width fixtures](../../../../tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests/MethodDeclaration/ConstraintClauseWidthTests.cs) await method-owner review and implementation under [#273](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/273).
4. Chop a nonempty, not-yet-chopped parameter list through its [owning contract](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/WidthTests.cs) before moving the method name or return type. Preserve the method-established opener placement and use its [resolved structural baseline](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/HostTests.cs).
5. Move the method-name component to a header continuation line, keeping an initially same-line explicit-interface specifier with the name. Preserve authored specifier/name separation, detached type-parameter lists, and parameter-list detachment protected by trivia. Recalculate the [specifier baseline and separated dot/identifier offsets](explicit-interface-specifier.md#method-cooperation) after movement, including attached-list baselines from the identifier's resolved level. Do not introduce a split before or after the specifier's terminal dot merely to satisfy width; preserve unavoidable overlength after the permitted fallbacks. Recalculate the [constraint-section baseline](../constraint-sections.md#placement) and normalize clause-owned continuations against the changed baseline.
6. Move the whole return-type child to a header continuation line, preserving its interior regardless of syntax kind. Do not add a blank first line when the return type is already the header's first component.
7. As the final fallback, expand a still-inline type-parameter list through its [reviewed width contract](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterList/WidthTests.cs) if its relevant lines remain overlong. Preserve the method-established opener placement and recalculate list-relative indentation after name movement. Earlier header breaks remain; do not undo them after splitting the list.

Normalize already-multiline type-parameter lists before this width sequence. Width-only generic splitting must not preempt an earlier sufficient step, whether analysis starts at the method or the list. After list normalization or expansion, reconcile attribute/header separation, constraint-section expansion, body/arrow placement, parameter-opener joining, and affected list baselines before another width decision. An attached parameter list inherits the type-parameter component's start baseline, not the physical line of `>` inside it. Overlength confined to a body or trailing comment moved away from the list does not trigger generic splitting.

Likewise, apply required constraint-clause joining and multiline normalization before width-only fallbacks. Reconcile clause-induced section expansion, attribute/header separation, body/arrow placement, joins, and affected clause baselines before each subsequent width decision. Independent clause analysis must respect the same earlier method steps; it must not expand a clause for width before a sufficient body or whole-section move. Overlength confined to an unbreakable constraint or delegated interior does not justify unrelated header movement that cannot shorten that line.

Apply [generic-name attachment](generic-name.md) and required [type-argument normalization](type-argument-list.md#parent-cooperation-and-width-processing) through their direct owners before optional width processing. Supplied-type-argument width checks follow the available eligible method steps above, including whole-return-type movement; they do not preempt a sufficient method-owned move. Reconcile actual child changes with header/body/attribute/constraint placement and joins in the same fix. This authorizes direct-owner requests, not method-owned descendant edits or previews, and preserves the existing declaration type-parameter fallback order.

Apply required [explicit-interface specifier normalization](explicit-interface-specifier.md#method-cooperation) and host-owned identifier placement before width-only fallbacks. Reconcile any resulting header-shape changes, eligible joins, and affected list baselines in the same fix. Specifier normalization does not rewrite qualifying-name interiors or supply an additional width fallback.

Semicolon-only methods skip body placement and apply the remaining header steps. Their semicolon does not introduce an additional width fallback.

Do not invent additional modifier splits or child-internal rewrites beyond the owning contracts. A boundary already broken is not broken again. Stop when the relevant lines fit or no remaining permitted transformation can help. A still-overlong child or unbreakable component is an explicit limitation, not a reason for an ineffective diagnostic. A second pass must be stable.

Measure relevant full source lines under the [shared width convention](../foundation.md#trigger-model), after owned indentation normalization.

## Trivia And Trigger Perimeter

For multiline detection, observe the method from the first header token through its terminating `}` or `;`, excluding all trailing trivia. A trailing comment's own line breaks do not make the method multiline. Line length is evaluated separately over the relevant full source lines, including trailing comment text.

| Region / boundary | Rule |
| --- | --- |
| Attributes, documentation, standalone comments before the first header token | Excluded from declaration/header/body multiline triggers; apply attribute-sequence placement, delegating attribute interiors to their owner and preserving documentation and exterior grouping |
| Leading comment before the first header token | Apply the [shared leading-comment placement rule](../attachment-and-delimiters.md#comment-ownership) at the header start; this boundary correction does not independently relocate the body |
| Exterior gaps before/after the declaration and before the next member | Preserve; containing construct owns them |
| Inside header child syntax | Observe physical multiline shape; do not rewrite interiors |
| Between direct header parts | Normalize owned indentation and remove blank lines; join the whitespace-only parameter-opener boundary; preserve other authored code-line boundaries, comments, and inline spacing, including specifier/name separation |
| Multiline comment trailing a header part | Keep text with preceding part; put following header part below it at its required continuation indentation, including the explicit-interface identifier exception |
| Standalone header-boundary comment | Attach to the following component and indent accordingly |
| Header end before block | Same-line comments stay with header; multiline comment places block below its final line |
| Header end before arrow clause | Same-line comments stay with header; trailing multiline comment requires a leading arrow after it |
| Comment inside block or expression | May be observed as a trigger; rewrite only through the owning child kind |
| Same-line multiline comment after `}` or `;` | Excluded from multiline triggers; contributes to relevant full-line width and remains attached to that terminator |
| Standalone multiline comment after the method | Exterior trivia, not this method's trigger |
| Expression or final header component / semicolon boundary | Method-owned, using the semicolon rules above |

Directives retain their text, order, and meaning. They do not automatically protect adjacent structural gaps. Preserve disabled text, code-line separation, and directive boundaries. Include symbol-dependent tests of active branches. Do not treat multiline XML documentation, attributes, or adjacent-member trivia as part of a body's trigger merely because they fall within a Roslyn full span.

## Delegated And Excluded Behavior

- Parameter-list interiors and width-driven chopping follow their [owning contract](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/). Type-parameter-list interiors and final width-driven splitting follow their [reviewed contract](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterList/); individual type-parameter interiors remain delegated.
- Return-type, explicit-interface-specifier, and constraint-clause interiors. Method formatting changes only their owned exterior boundaries; [ref-type](ref-type.md), [explicit-interface-specifier](explicit-interface-specifier.md), and [constraint-clause](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterConstraintClause/) internal normalization follows their own contracts. Qualifying-name interiors remain delegated.
- Block internals; their contract is the [Block tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/Block/).
- Invocation, argument, lambda, and other expression interiors. No subtree-wide indentation shift.
- Other method-like kinds or arrow-clause hosts.

## Test Contract

Apply the [global test contract](../test-contract.md). All conditional categories apply.

### Required boundary inventory

Apply the [global boundary matrix](../test-contract.md#boundary-coverage) to every owned row above. In particular:

- Modifier/type/interface/name/list/clause boundaries, including attachment preservation during structural fixes.
- Flat ordinary header continuations, the specified explicit-interface identifier offset, detached type-parameter lists, protected detached parameter lists, sibling `where` clauses, and first-token body anchoring; no accumulated indentation.
- Parameter-opener joining after plain and generic names: removal of the only multiline trigger, avoided constraint/body moves, protected detachment, unchanged name / `<` boundary, rejoining after child moves, and recalculated list baselines without interior shifts. Apply the global joining/barrier matrix.
- Inherit the [all-host section coverage obligations](../constraint-sections.md#test-contract). Compose section placement with method attributes, block/expression bodies, and semicolon-only declarations; body movement can satisfy width without expanding an otherwise accepted inline section.
- Simple/generic/tuple/ref/ref-readonly return types and explicit-interface implementations: whole-child placement preserves interior bytes except for changes required by the child's own contract.
- Explicit-interface specifier/name separation preserved across authored breaks, blank lines, and whitespace-only lines, using [the following-token baseline](explicit-interface-specifier.md#host-owned-following-token). Cover inline and continued specifiers, inline/standalone terminal dots, dot/identifier alignment without accumulated levels, and multiline delegated names that do not reset the baseline. Initially same-line specifier/identifier continuation moves as a unit for width; separated dot/identifier offsets and attached-list baselines recalculate after whole-specifier movement. Preserve comment/directive barriers and stable unavoidable overlength without terminal-dot width splitting.
- Composed method/list/type formatting reacts to multiline parameter lists and return types. Method operations preserve child interiors; independently supported child boundaries follow their owning contracts. Comments/literals do not authorize a bulk shift of child interiors.
- [Ref-type normalization](ref-type.md): correct internal continuation indentation before and after whole-return-type movement and one-fix reconciliation of method placement after ref-type comment corrections.
- Inherit [attribute-list coverage](attribute-list.md#test-contract). Cover full-sequence separation for authored and formatting-introduced multiline declarations, including header-only and body-only breaks, block and expression bodies, and declarations with modifiers. Cover aligned list/header starts, method-owned preservation versus delegated normalization of attribute interiors, preserved order/exterior grouping, already-separated attributes, and short entirely inline sequences with single-line declarations.
- Exterior attribute width splitting precedes body/header width steps: remeasurement can retain a compact empty or short expression body inline. Normalize authored multiline children and reconcile baselines before width-only attribute-interior expansion; cover multiline attribute contents triggering sequence separation without independently making the declaration/header/body multiline.
- Attribute and XML-doc interiors, multiline comments inside attributes, leading/trailing exterior trivia, adjacent members, and trailing terminator comments excluded from multiline triggers but included in relevant full-line width. Leading block comments sharing their final line with the first header token require a header-start break, for both block and expression bodies.
- Compact empty, multiline empty, comment-only, and non-empty body attachment, separately from block-internal requirements.
- Inline semicolon spacing preserved; standalone semicolons retain a code-line boundary and align with the first header token, with and without modifiers, comments/directives, wrapped headers, and leading arrows with separated expressions. Cover configured tabs and custom-space indentation, including standalone boundary-comment alignment.
- Multiline trailing comments before `;` require separation below the final comment line in semicolon-only and expression-bodied methods. Cover a semicolon initially on the comment's final line, already-separated counterparts, mixed adjacent comment sequences, and exact code-attached comment interiors. Compose with expression placement and attribute separation in one fix; single-line block comments do not independently separate the semicolon, and multiline comments after it remain outside declaration-multiline triggers.
- Required leading arrow after an expanded constraint section, correcting authored trailing arrows; cover authored, count-triggered, preceding-multiline-header, and width-triggered section expansion. Inline sections retain both placements. Keep first-header-token body indentation and existing comment/directive barriers.
- Right-to-left fallback at each stopping point: body, constraint section, constraint-clause interiors, parameters, name, return type, then type parameters. Cover chopping that avoids name movement and chopping followed by name/return-type movement when still necessary; parameter and closing-parenthesis indentation follows the resulting opener's expected structural level, including newly attached and protected detached lists. Stop as soon as affected lines fit and the expanded parts have their canonical shape; empty parameter lists follow their [owned joining and preservation rules](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/LayoutTests.cs); unavoidable width yields no repeated fix. Width includes preserved inline whitespace.
- Constraint-clause joining and required normalization before width, body/section movement that avoids clause expansion, right-to-left eligibility for multiple clauses, and clause expansion before earlier header fallbacks. Cover first-header-token body/arrow/semicolon baselines, recalculated clause continuations after name movement, single-entry and delegated-interior multiline clauses, no ineffective header movement for an unbreakable constraint, and one-fix agreement between independent and parent-requested analysis.
- Type-parameter normalization before width and generic splitting only at the final fallback, including earlier body/constraint/parameter/name/return-type steps that avoid it. Cover preservation of earlier name movement when the final split is still needed, attached/detached opener baselines, following parameter-list start-baseline inheritance, excluded body/comment overlength after relocation, and parent-requested versus independently initiated list analysis. Reconcile attributes, constraints, block/expression bodies, and eligible joins in one fix while preserving individual entry interiors.
- Apply the global width/configuration matrix, including full-line suffixes and normalized indentation.
- Semicolon-only abstract/interface/partial/extern declarations follow the header and semicolon rules, including parent/child composition, constraints before the terminator, and width processing without a body. Include a standalone semicolon as the sole declaration-multiline trigger for attribute separation, with a fitting single-line header. Sibling kinds retain their own scope. Syntax must compile, even when formatting is irregular.

## Examples

### Semicolon-only header and terminator

Before:

```csharp
abstract class C
{
  public

 abstract ref
int

 M()
  ;
}
```

After (method and ref-type formatting):

```csharp
abstract class C
{
    public
        abstract ref
        int
        M()
    ;
}
```

### Multiline trailing comments before the semicolon

Before:

```csharp
abstract class C
{
    public abstract void M() /* explanation
        continued explanation */ ;
}
```

After:

```csharp
abstract class C
{
    public abstract void M() /* explanation
        continued explanation */
    ;
}
```

Before:

```csharp
class C
{
    int M() => 1 /* explanation
        continued explanation */;
}
```

After (method and arrow-clause formatting):

```csharp
class C
{
    int M() =>
        1 /* explanation
        continued explanation */
    ;
}
```

### A standalone semicolon makes the declaration multiline

Before:

```csharp
interface I
{
    [System.Obsolete] int M()
    ;
}
```

After (method-owned attribute placement; the header remains single-line):

```csharp
interface I
{
    [System.Obsolete]
    int M()
    ;
}
```

### Attributes above a multiline declaration

Before:

```csharp
class C
{
    [System.Obsolete] void M()
    {
        System.Console.WriteLine(1);
    }
}
```

After:

```csharp
class C
{
    [System.Obsolete]
    void M()
    {
        System.Console.WriteLine(1);
    }
}
```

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

### Header indentation and blank lines, with inline spacing preserved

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
    public   static
        void
        M (int value)
    { }
}
```

### Explicit-interface specifier and method name retain an authored break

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
    void System.IDisposable.
        Dispose()
    { }
}
```

### Joined parameter opener and where section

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
        M<T, U>(T first, U second)
            where T : class
            where U : class
    { }
}
```

### Joining removes the only multiline header trigger

Before:

```csharp
class C
{
    void M<T>

        () where T : class { }
}
```

After:

```csharp
class C
{
    void M<T>() where T : class { }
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

Block interior expansion follows the [Block tests](../../../../tests/CodeAnalysis.CSharp.Tests/Syntax/Block/).

### Standalone header comments shift with their first line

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

### Standalone semicolons align with the first header token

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

    public int P()
        => // expression
            0
        ;
}
```

After:

```csharp
class C
{
    string M() =>
        string.Empty
    ;

    string N() =>
        string.Empty // explanation
    ;

    public int P()
        => // expression
            0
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

After (method-owned boundaries only, unchanged; attribute-list normalization remains delegated):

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
