# Foundation

Retained requirements follow [source authority](index.md#sources-and-status). For implementation, apply the skill's [architecture reference](../../../.agents/skills/formatter-workflow/references/architecture.md); historical observation permissions below do not authorize ancestor-based decisions or deeper-child inspection. Reconcile the required behavior within those constraints during migration.

## Contract

- The formatter is exposed as one analyzer and one code fix provider under `ASCA0001`.
- Analyzer and fixer share one normalization core and must not diverge.
- Once a trigger is met, a supported construct takes its canonical shape by correcting indentation and adding required line breaks. Preserve previously separated code parts except where an owning syntax spec explicitly requires moving a part onto another code line.
- Preserve authored code-line boundaries and horizontal whitespace between parts remaining on the same line. Do not normalize inline space counts. [Whitespace-only boundary joining](#whitespace-only-boundary-joining) defines the exceptions selected by owning syntax contracts.

## Processing Model

- Formatting rules apply to code structure: each construct is evaluated within its own structural scope, including nested constructs. Counts of structural elements are not counts of matching characters in source text.
- Process parents before children. Apply available parent-owned placement, including required header/body breaks, before child formatting and width checks. A parent with otherwise unspecified or unimplemented formatting still applies independently authorized all-host placement below; its other boundaries retain their layout, and traversal reaches independently supported descendants.
- Apply opted-in whitespace-only boundary joins before header classification, multiline triggers, or width calculations. Reapply those joins after required child moves, and resolve any changed child baseline before making further layout decisions.
- Each construct decides whether its own trigger is met before child-specific fallback rules are applied.
- Child constructs may force parent multiline normalization when the parent family explicitly depends on multiline children.

### All-host default

Kind-owned formatting applies in every valid host by default, using the same shared algorithms. A host restriction requires an explicitly agreed behavioral exception in the owning contract; missing parent formatting or implementation scheduling alone is not an exception. Independently supported descendants remain reachable through parents without their own formatter.

Host-specific placement, joining, width sequences, and contextual observation still require the owning contracts' authorization. Applying a child's rules in another host does not introduce unrelated parent transformations.

The [all-host constraint-section contract](constraint-sections.md) authorizes parent-owned clause-start placement independently of broader host formatting. Clause interiors remain child-owned; other host boundaries require their own contracts.

The [attribute-list executable contract](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AttributeList/) supplies the reviewed list-interior rules; [retained host-owned exterior requirements](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/360#issuecomment-6636919265) apply even when the host's other formatting is unspecified or unimplemented. The containing parent owns the first list's start; the attribute host owns inter-list and final-list / following-code boundaries. This authorization does not extend to other host boundaries or attribute-entry interiors.

[Generic-name attachment](syntax/generic-name.md) and [type-argument formatting](syntax/type-argument-list.md) retain all-host behavior through otherwise unformatted parents. Their [direct-owner cooperation requirements](syntax/type-argument-list.md#owner-to-owner-cooperation) include value-argument-before-type-argument width ordering and reconciliation. Historical child-request wording is not implementation permission under the architecture; reconcile it in [#242](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/242). This does not enable other enclosing-kind boundaries; excluded using-directive child interiors and documentation interiors remain protected.

### Rewrite ownership and contextual observation

- Each syntax-class formatter handles its node's own tokens/trivia and the boundaries of direct children exposed by its syntax properties. Syntax-list entries are direct children; a list wrapper is not an intervening node. Child interiors belong to their own syntax-class formatters.
- Follow the [architecture's ownership constraints](../../../.agents/skills/formatter-workflow/references/architecture.md#ownership) for observation and cooperation. Historical ancestor/sibling observation and child-request permissions do not authorize rejected implementation shortcuts. Retain their required behavioral results for reconciliation with the human; a general requirement to classify multiline shape or measure line length is not permission to traverse outside the formatter's scope.
- Missing ancestor or sibling formatting does not expand a formatter's responsibility. Format within the current construct's contract without simulating missing ancestor formatting or introducing compensating child transformations. Declaration separation belongs to the containing construct: a neighboring class member left on the same line must not trigger method-header or method-body wrapping.
- Moving a child changes its owned start boundary, not every line in its subtree. Do not shift descendant indentation as a unit. Child formatters handle their own direct children when visited.
- Comments, directives, literal contents, and disabled text inside a delegated child are not incidental whitespace to normalize.
- Specs distinguish the result of currently supported kinds from eventual composed results. Do not diagnose a delegated interior that the active formatter cannot fix.

## Trigger Model

The formatter evaluates supported constructs using the following trigger sources:

- `max_line_length`
- kind-specific expansion conditions, such as the confirmed [chain condition](#confirmed-layout-decisions)
- already-multiline children when the parent family treats multiline children as a trigger
- indentation mismatches caused by `indent_style` or `indent_size`
- explicit line-ending mismatches when `end_of_line` is configured
- canonical comment placement requirements
- structural blank-line and code-placement mismatches at owned boundaries

The formatter does not introduce separate item-count triggers for generic comma-separated block families unless a family spec explicitly says otherwise.

Apply the formatter skill's [width-context rules](../../../.agents/skills/formatter-workflow/references/implementation-notes.md#width-context) for full-line measurement, tab/UTF-16 width, and declaration measurement bounds. Measurement context does not expand rewrite ownership or authorize compensation for missing parent placement.

## Confirmed Layout Decisions

These decisions were confirmed independently of the [archived family proposals](https://github.com/AndreiShenets/CodeAnalysis.CSharp/tree/6c5c07542a047709f2cacdd5658781ad96f1f655/docs/specs/structural-honesty/legacy); they do not adopt the rest of those examples or prove implementation.

- **Assignment placement:** a short assigned expression may stay inline or start on an author-selected indented line; an expression that is itself multiline starts below the assignment, one indentation level beyond the host's baseline. Owned applicability remains with [EqualsValueClause #95](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/95) and [assignment-class coordination #96](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/96).
- **Chains:** the additional single-line expansion condition is a line longer than 80 characters with at least three structural hops. Any multiline part also requires chain expansion. `.`, `?.`, and `!.` have equivalent layout roles and lead continuation lines. A single-line initial call may stay together, but its access still counts; nested chains have independent hop counts. Concrete ownership and remaining behavior are coordinated in [#111](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/111), [#112](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/112), [#113](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/113), and [#109](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/109).

## Rewrite Order

For a supported construct:

1. Apply opted-in [whitespace-only boundary joins](#whitespace-only-boundary-joining), then classify the resulting shape.
2. Apply the construct's normal canonical multiline shape.
3. Apply already-triggered child formatting rules. Reconcile required joins, baselines, and parent placement after child moves before further decisions.
4. Apply accepted fallback mechanics, such as [type-parameter-list splitting](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterList/WidthTests.cs), last.
5. If the line is still too long after all accepted mechanics, keep the code as-is.

### Right-to-left width processing

For every supported construct, when a line exceeds the configured limit, apply permitted width-reduction steps starting with the rightmost eligible structural part, then proceed left only as needed.

- Apply required line placement and indentation before deciding which additional width-driven breaks are needed. Preserved inline spacing contributes to width; do not normalize it to make a line fit.
- Recheck the affected full source lines after each step. Stop introducing width-driven breaks as soon as those lines fit.
- The owning syntax spec identifies eligible parts and permitted transformations as an application of this shared order. Attachment, leading-part, and rewrite-ownership rules still apply; right-to-left processing does not permit arbitrary token splits or descendant rewrites.
- Skip inapplicable steps, such as chopping an empty parameter list, without reordering the remaining steps. Required child formatting must precede fallbacks to its left; delegated ownership does not make that step optional. Already-broken boundaries are not broken again.
- If no remaining permitted transformation can help, preserve the unavoidable overlong line without an ineffective fix or repeated diagnostic.

This order governs width-reduction choices within a construct's structural scope. Parent-first traversal and required child normalization still follow the processing model above.

[Attribute exterior placement and host cooperation](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/360#issuecomment-6636919265) precede ordinary host header/body width fallbacks. Normalize authored multiline children and reconcile parent shape and structural baselines before width-only attribute-interior expansion; remeasure after exterior separation before applying remaining host width steps. Each owner changes only its own boundaries, without ancestor/child previews or subtree shifts.

The approved [method width tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/WidthTests.cs) and [constructor width tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorDeclaration/WidthTests.cs) govern their selected width steps. Constructor child-interior/width composition remains outside the owner-only migration, with [requirement accounting and retained fixtures under #272](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/272#issuecomment-6609043474). The approved [class](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ClassDeclaration/WidthTests.cs) and [struct width tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/StructDeclaration/WidthTests.cs) govern their migrated scopes; class composition accounting is in [#358](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/358), and broader struct work in [#236](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/236). The approved [shared record width tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/RecordDeclaration/WidthTests.cs) govern the migrated scope for both record kinds; retained child-width requirements and broader completion remain tracked in [#237](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/237)/[#238](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/238), rather than inferred complete from closed list migrations.

## Block Model

Apply the [attached-block rules](attachment-and-delimiters.md#attached-block-rules). Compact member bodies move intact; their header cannot trigger interior expansion. [Block tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/Block/LayoutTests.cs) and [parameter-list tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/LayoutTests.cs) specify their empty-interior rules.

## Indentation And Whitespace

- Resolve code indentation baselines from structural and attachment relationships as whole indentation levels, then render those levels using `indent_style` and `indent_size`. Parent formatting establishes the expected indentation before child formatting applies its relative offsets. Correct indentation at each construct's owned boundaries; children use the resolved parent level rather than measuring authored whitespace.
- Ordinary continuation parts at the same structural level use one shared continuation indentation. Successive line breaks do not accumulate indentation.
- Extra indentation comes from nested structure or an explicit section rule. Declaration and child contracts define their baselines, including [all-host constraint sections](constraint-sections.md#placement), [method bodies](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/MethodDeclaration/HostTests.cs), and [constructor-owned body placement](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorDeclaration/LayoutTests.cs).
- Preserve authored code-line boundaries, even when the code would fit inline, except at opted-in [joining boundaries](#whitespace-only-boundary-joining). Remove intervening blank or whitespace-only lines within headers and at structural body boundaries, but retain a break between previously separated code parts at other boundaries. The owning kind must enumerate its boundaries.
- Apply the [common statement/declaration spacing rule](../../../.agents/skills/formatter-workflow/references/common-rules.md#structural-layout): require a blank line when either adjacent entry is multiline, preserving larger authored gaps. Spacing between declarations belongs to their containing construct, not to either declaration.
- These are general defaults, applied only at boundaries owned by a supported kind. They do not authorize normalization inside unsupported/delegated children.
- Preserve horizontal whitespace between parts remaining on the same physical line, including tabs, attachment boundaries, punctuation, and comment prefixes. Missing or excess inline spaces are not formatting violations except for syntax-owned exceptions: [arrow-clause tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArrowExpressionClause/LayoutTests.cs) require one space at an otherwise trivia-free arrow/expression boundary. Existing whitespace and other trivia remain unchanged by that spacing operation. When a boundary requires a new line, replace its horizontal whitespace with the required line break and indentation rather than retaining trailing whitespace.
- Preserve same-line trailing-comment spacing, including after an opening delimiter. Comment ownership and required standalone placement still apply; they do not impose a count of inline spaces.
- Comments and directives are not whitespace. Preserve comment text and order while correcting owned indentation and structural gaps, applying [standalone comment indentation](#standalone-comment-indentation) where required. Preserve directive formatting exactly as specified below. Join separated code only at opted-in whitespace-only boundaries. Never join across protective trivia.
- Blank lines inside comment/literal contents or disabled text are not removable structural gaps. Preserved inter-statement gaps retain their count; this rule does not introduce a cleanup pass for their whitespace contents.

### Whitespace-only boundary joining

Each owning syntax contract explicitly selects the boundaries that join. At a selected boundary containing a line break, replace the entire separating trivia with the specified spacing only when it consists exclusively of whitespace and line endings. Join across any number of blank or whitespace-only lines. Any comment, directive, disabled text, or other trivia prevents joining. Preserve all horizontal whitespace at boundaries already inline.

| Selected boundary | Spacing when joined | Owning contract |
| --- | --- | --- |
| Leading `=>` / expression | One space | [Arrow-clause tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ArrowExpressionClause/LayoutTests.cs), independently of host |
| Preceding part / lone `=` or assignment operator | One space | [Common rules](../../../.agents/skills/formatter-workflow/references/common-rules.md#joining); [AssignmentExpression](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AssignmentExpression/LayoutTests.cs) and `=` / value clause hosts |
| Lone `=` or assignment operator / value, after a protected preceding boundary | One space | [Common rules](../../../.agents/skills/formatter-workflow/references/common-rules.md#joining); [AssignmentExpression](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/AssignmentExpression/LayoutTests.cs) and [EqualsValueClause](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/EqualsValueClause/LayoutTests.cs) |
| Leading initializer `:` / `base` or `this` | One space | [Deferred joining delivery #45](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/45); outside the reviewed initializer-owned placement/attachment migration |
| Leading constraint-clause `:` / first constraint | One space | [Reviewed constraint-clause layout tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/TypeParameterConstraintClause/LayoutTests.cs) |
| Leading base-list `:` / first base entry | One space | [Base-list tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/BaseList/) |
| Method name, or its type-parameter child, / parameter `(` | No space | Deferred under [#45](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/45), outside the reviewed MethodDeclaration migration |
| Constructor name / parameter `(` | No space | [Deferred joining delivery #45](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/45); outside the reviewed constructor-owned placement migration |
| Class name, or its type-parameter child, / primary-parameter `(` | No space | [Class declaration tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ClassDeclaration/LayoutTests.cs) |
| Struct or record name, or its type-parameter child, / primary-parameter `(` | No space | [Struct declaration tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/StructDeclaration/LayoutTests.cs) and [shared record tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/RecordDeclaration/LayoutTests.cs) |
| Empty parameter-list `(` / `)` interior, in every host | No space | [ParameterList executable contract](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ParameterList/LayoutTests.cs); other list classes retain their own profiles |
| Initializer `base` or `this` / argument `(` | No space | [ConstructorInitializer executable contract](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorInitializer/LayoutTests.cs), including [join-induced argument-width integration](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/ConstructorInitializer/WidthTests.cs) |
| Primary-base type / argument `(` | No space | [Primary-constructor base-type tests](../../../tests/CodeAnalysis.CSharp.Tests/Syntax/PrimaryConstructorBaseType/) |
| Generic-name identifier / type-argument `<` | No space | [Generic name](syntax/generic-name.md#attachment-and-baselines) |
| Separated interior token boundaries of an unprotected omitted-only type-argument list | No space | [Type-argument list](syntax/type-argument-list.md#omitted-only-lists); the complete interior must qualify |

Trailing `=>`, initializer `:`, and base-list `:` do not join a separated operand. Method-name and class/struct/record-name / type-parameter `<` boundaries remain unchanged. Other parameter-list hosts do not acquire opener joining from the shared list contract.

Joining precedes header, multiline, and width calculations and can remove a multiline trigger. Reapply selected joins after required child moves before further decisions. When an opener becomes attached, recalculate the child's structural baseline from that attachment. Joining changes only the selected boundary; do not shift descendant lines as a unit.

### Multiline classification

A layout block is multiline whenever its start line differs from its end line. The reason for the intervening line break does not change this classification: code, comments, and literal contents all contribute to the block's physical line span.

For example, the invocation below is multiline even though its only argument is the single-line expression `1`:

```csharp
var result = Calculate(/* explanation
    continued explanation */ 1);
```

The multiline invocation therefore follows the multiline block rules, including starting below the assignment. Exact comment placement follows the comment ownership rules.

## Leading-Part Model

Apply the [leading-part rules](attachment-and-delimiters.md#leading-parts), including placement choices and the boundaries eligible for joining.

## Comments And Directives

- Preserve every directive exactly, including leading and trailing whitespace, contents, order, and its terminating EOL, even when configured `end_of_line` differs. Formatting still applies to supported constructs around directives.
- Directives do not automatically protect adjacent blank lines: structural boundary gaps may be removed without moving directives across code, changing directive meaning, or editing disabled text. Directive lines do not add continuation levels.
- Documentation comments are preserved as-is internally.
- Preserve ordinary comments using the shared [comment-ownership rules](attachment-and-delimiters.md#comment-ownership) and the standalone indentation rule below.

### Standalone comment indentation

At owned boundaries, when a standalone ordinary comment's first-line indentation moves by a signed delta of visual columns, shift the leading whitespace of every subsequent nonblank line by the same delta. Deindentation stops at column zero. Preserve all text after each line's leading indentation, including non-leading tabs. Preserve exact internal line endings and empty or whitespace-only lines.

Each tab contributes the effective `indent_size` visual columns. Write shifted prefixes using the configured `indent_style`: spaces in space mode; whole tabs plus a space remainder in tab mode. When the first-line visual indentation is unchanged, preserve every interior byte even if the exterior prefix changes indentation style; interior indentation alone is not a violation.

Adjacent comments sharing a line with a preceding standalone comment move by that comment's delta, including a multiline comment whose first line shares the preceding comment's final line. An explicit line break between comments starts a new independently indented sequence. Preserve their order and same-line spacing. Same-line trailing comments attached to code retain their exact interior bytes even when the owning code moves. This rule does not authorize changes inside delegated children, XML documentation, disabled text, or literals.

## Configuration

Supported inputs:

- `max_line_length`, default `120`
- `indent_style`, default `space`
- `indent_size`, default `4`
- `end_of_line`, with inferred input preservation when omitted or invalid

Missing, invalid, zero, negative, overflowing, or `unset` numeric values fall back to their defaults (`indent_size=tab` also falls back to 4). Styles are case-insensitive; invalid `indent_style` falls back to spaces. In tab mode, one indentation level is one tab. Explicit `end_of_line` accepts LF, CR, or CRLF; otherwise new breaks use the syntax tree's first line ending, or LF when none exists.

If a construct is already canonically shaped but indentation or explicit line endings are wrong, the formatter still reports and fixes it.

Normalize existing as well as introduced line endings at owned boundaries when configured, except directive-terminating EOLs, which remain exact. This does not authorize replacing line endings inside delegated children, comment/literal contents, or disabled text. Tests must distinguish actual tabs/spaces, not just equal whitespace lengths.

## Safety Boundaries

- Work only on finished, compiling code.
- Malformed syntax or parser recovery artifacts are unsupported.
- Generated code is skipped by standard Roslyn generated-code handling.
- Constructs without broader formatting retain their layout at unimplemented boundaries and emit no diagnostic for those boundaries. Independently authorized host placement and supported children follow their contracts under the [all-host default](#all-host-default).

## Test Expectations

Apply the [global test contract](test-contract.md); syntax specs declare applicability and additional required cases.
