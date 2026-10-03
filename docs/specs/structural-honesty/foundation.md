# Foundation

## Purpose

This spec defines the shared mechanics that apply to all supported structural-honesty families.

## Contract

- The formatter is exposed as one analyzer and one code fix provider under `ASCA0001`.
- Analyzer and fixer share one normalization core and must not diverge.
- Once a trigger is met, a supported construct takes its canonical shape; author-selected line breaks survive only within accepted layouts.

## Processing Model

- Formatting rules apply to code structure: each construct is evaluated within its own structural scope, including nested constructs. Counts of structural elements are not counts of matching characters in source text.
- Processing starts from the root or parent construct first and then flows into child constructs.
- Each construct decides whether its own trigger is met before child-specific fallback rules are applied.
- Child constructs may force parent multiline normalization when the parent family explicitly depends on multiline children.

### Rewrite ownership and contextual observation

- Each syntax-kind formatter places its direct child nodes and tokens. Syntax-list entries are direct children; a list wrapper is not an intervening node.
- A formatter may inspect parent context and descendant shape to evaluate triggers. Observation does not grant permission to rewrite descendant interiors.
- Moving a child changes its owned start boundary, not every line in its subtree. Do not shift descendant indentation as a unit. Child formatters handle their own direct children when visited.
- Comments, directives, literal contents, and disabled text inside a delegated child are not incidental whitespace to normalize.
- Specs distinguish the result of currently supported kinds from eventual composed results. Do not diagnose a delegated interior that the active formatter cannot fix.

## Trigger Model

The formatter evaluates supported constructs using the following trigger sources:

- `max_line_length`
- family-specific expansion conditions, such as the combined line-length and hop-count rule for [chains](legacy/expressions/chains.md)
- already-multiline children when the parent family treats multiline children as a trigger
- indentation mismatches caused by `indent_style` or `indent_size`
- explicit line-ending mismatches when `end_of_line` is configured
- canonical comment placement requirements
- owned whitespace, blank-line, and attachment-spacing mismatches

The formatter does not introduce separate item-count triggers for generic comma-separated block families unless a family spec explicitly says otherwise.

Line-length limits apply to the entire relevant source line, including leading whitespace, preceding text, and trailing text/comments. Equality with the limit is accepted. Each tab contributes the effective configured `indent_size` to line length, regardless of its position or `indent_style`; all other characters are measured in UTF-16 code units. Each tab has this fixed width rather than advancing to a tab stop. Re-evaluate affected lines after owned indentation/spacing changes and after each width-reduction step.

## Rewrite Order

For a supported construct:

1. Apply the construct's normal canonical multiline shape.
2. Apply already-triggered child formatting rules.
3. Apply accepted fallback mechanics, such as generic `<...>` splitting, last.
4. If the line is still too long after all accepted mechanics, keep the code as-is.

### Right-to-left width processing

For every supported construct, when a line exceeds the configured limit, apply permitted width-reduction steps starting with the rightmost eligible structural part, then proceed left only as needed.

- Apply required shape, spacing, and indentation rules before deciding which additional width-driven breaks are needed.
- Recheck the affected full source lines after each step. Stop introducing width-driven breaks as soon as those lines fit.
- The owning syntax spec identifies eligible parts and permitted transformations as an application of this shared order. Attachment, leading-part, and rewrite-ownership rules still apply; right-to-left processing does not permit arbitrary token splits or descendant rewrites.
- Skip inapplicable steps, such as chopping an empty parameter list, without reordering the remaining steps. Required child formatting must precede fallbacks to its left; delegated ownership does not make that step optional. Already-broken boundaries are not broken again.
- If no remaining permitted transformation can help, preserve the unavoidable overlong line without an ineffective fix or repeated diagnostic.

This order governs width-reduction choices within a construct's structural scope. Parent-first traversal and required child normalization still follow the processing model above.

For example, [method declarations](syntax/method-declaration.md#triggers-and-right-to-left-width-processing) apply the common rule to body placement, constraint-section expansion, parameter chopping, method-name placement, and finally return-type placement.

## Block Model

Structural honesty treats separate `(...)`, `[...]`, and `{...}` regions as blocks.

- If a block is attached to an identifier or expression, the block remains part of that identifier or expression.
- Empty blocks stay compact unless the standard trigger rule is met by internal comments. A compact empty body `{ }` of a member is never expanded by a trigger on its header; it moves to a new line as a whole.
- [Parameter lists](syntax/parameter-list.md) collapse whitespace-only empty interiors to `()` even when authored multiline. Comments alone do not trigger parameter-list expansion, and comment-containing parameterless lists are not collapsed.
- Single-entry blocks expand when that single entry becomes multiline.
- Lines the formatter breaks carry no trailing whitespace.

## Indentation And Whitespace

- Ordinary continuation parts at the same structural level use one shared continuation indentation. Successive line breaks do not accumulate indentation.
- Extra indentation comes from nested structure or an explicit section rule. A method's own-line `where` section is one level below its method-name component; it does not change the body baseline.
- A method's block-body start aligns with the first header token; an expression continuation is one level deeper. Attributes are excluded from that baseline.
- Preserve permitted ordinary authored line breaks, but remove intervening blank or whitespace-only lines within headers and at structural body boundaries. The owning kind must enumerate its boundaries.
- Preserve the exact number of authored blank lines between statements. Spacing between declarations belongs to their containing construct, not to either declaration.
- These are general defaults, applied only at boundaries owned by a supported kind. They do not authorize normalization inside unsupported/delegated children.
- Normalize comment-free owned horizontal boundaries to one separating space, or no space for tight attachments such as a method name and its type-parameter/parameter lists. Syntax specs identify the attachment boundaries. Do not insert an optional space before a semicolon.
- Precede a same-line trailing comment with exactly one space at an owned boundary, including after an opening delimiter. This is a shared rule, not a parameter-list-specific convention; preserve comment contents and apply the owning syntax spec's rules for following code.
- Comments and directives are not whitespace. Their text and order are preserved while permitted whitespace around them is normalized. Do not join code across a line comment or directive.
- Blank lines inside comment/literal contents or disabled text are not removable structural gaps. Preserved inter-statement gaps retain their count; this rule does not introduce a cleanup pass for their whitespace contents.

### Multiline classification

A layout block is multiline whenever its start line differs from its end line. The reason for the intervening line break does not change this classification: code, comments, and literal contents all contribute to the block's physical line span.

For example, the invocation below is multiline even though its only argument is the single-line expression `1`:

```csharp
var result = Calculate(/* explanation
    continued explanation */ 1);
```

The multiline invocation therefore follows the multiline block rules, including starting below the assignment. Exact comment placement follows the comment ownership rules.

## Leading-Part Model

Some tokens behave as leading parts of the expression they introduce rather than becoming their own independent anchor.

Included leading parts:

- `await`
- `return`
- `yield return`
- `throw`
- `new`
- `=` when it leads a declaration or assignment value on the next line
- `=>` when it leads an expression body on the next line
- spread `..`
- `ref`, `in`, `out`
- `ref readonly`
- prefix unary operators

Leading parts stay attached to the operand they lead.

In particular, multiline formatting does not introduce a line break after `await`, `return`, or `yield return`. They participate in the beginning of the following layout block rather than adding a separate nesting level.

## Comments And Directives

- Directives are preserved and formatting still applies to supported constructs around them.
- Directives do not automatically protect adjacent blank lines: structural boundary gaps may be removed without moving directives across code, changing directive meaning, or editing disabled text. Directive lines do not add continuation levels.
- Ordinary comments are preserved and reattached to the logical construct they belong to.
- Documentation comments are preserved as-is internally.
- Comments use the indentation of the block they attach to.
- A leading comment precedes its following construct rather than sharing its final line with that construct's first token. Place the construct below the comment at its indentation baseline, preserving comment text and exterior gaps. This [shared comment-placement rule](attachment-and-delimiters.md#comment-ownership) is independent of multiline classification and applies at owned boundaries across supported syntax kinds.

Shared comment placement rules:

- a comment before the first block entry attaches to the first entry, except opening-delimiter trailing comments retained by the owning syntax spec
- a standalone comment between entries attaches to the following entry
- a same-line trailing comment stays with its owning token or preceding entry, including the last entry; in a parameter list, a comment trailing `(` stays with `(`
- a standalone comment after the last entry attaches to the closing token
- that closing-token comment is placed on its own line immediately before the closing delimiter

A method-body block explicitly keeps standalone comments inside its braces at statement indentation, including a comment before `}`. This overrides the generic closing-token indentation rule for that body kind. See [block bodies](syntax/block.md).

## Configuration

Supported inputs:

- `max_line_length`, default `120`
- `indent_style`, default `space`
- `indent_size`, default `4`
- `end_of_line`, with inferred input preservation when omitted or invalid

Missing, invalid, zero, negative, overflowing, or `unset` numeric values fall back to their defaults (`indent_size=tab` also falls back to 4). Styles are case-insensitive; invalid `indent_style` falls back to spaces. In tab mode, one indentation level is one tab. Explicit `end_of_line` accepts LF, CR, or CRLF; otherwise new breaks use the syntax tree's first line ending, or LF when none exists.

If a construct is already canonically shaped but indentation or explicit line endings are wrong, the formatter still reports and fixes it.

Normalize existing as well as introduced line endings at owned boundaries when configured. This does not authorize replacing line endings inside delegated children, comment/literal contents, or disabled text. Tests must distinguish actual tabs/spaces, not just equal whitespace lengths.

## Safety Boundaries

- Work only on finished, compiling code.
- Malformed syntax or parser recovery artifacts are unsupported.
- Generated code is skipped by standard Roslyn generated-code handling.
- Unsupported constructs' own layout emits no diagnostic and remains unchanged. Independently supported children, such as parameter lists, follow their own syntax specs.

## Test Expectations

Each supported family should be covered by the applicable matrix of:

- analyzer detection
- code fix output
- idempotence
- trivia preservation
- nested and mixed scenarios
- configuration variants
- unsupported-boundary coverage
- post-fix compilation safety
