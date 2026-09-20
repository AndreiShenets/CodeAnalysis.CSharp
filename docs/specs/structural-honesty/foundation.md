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

## Trigger Model

The formatter evaluates supported constructs using the following trigger sources:

- `max_line_length`
- family-specific expansion conditions, such as the combined line-length and hop-count rule for [chains](legacy/expressions/chains.md)
- already-multiline children when the parent family treats multiline children as a trigger
- indentation mismatches caused by `indent_style` or `indent_size`
- explicit line-ending mismatches when `end_of_line` is configured
- canonical comment placement requirements

The formatter does not introduce separate item-count triggers for generic comma-separated block families unless a family spec explicitly says otherwise.

Line-length limits apply to the entire source line from its beginning, including leading whitespace and any text preceding the construct being considered.

## Rewrite Order

For a supported construct:

1. Apply the construct's normal canonical multiline shape.
2. Apply already-triggered child formatting rules.
3. Apply accepted fallback mechanics, such as generic `<...>` splitting, last.
4. If the line is still too long after all accepted mechanics, keep the code as-is.

## Block Model

Structural honesty treats separate `(...)`, `[...]`, and `{...}` regions as blocks.

- If a block is attached to an identifier or expression, the block remains part of that identifier or expression.
- Empty blocks stay compact unless the standard trigger rule is met by internal comments. A compact empty body `{ }` of a member is never expanded by a trigger on its header; it moves to a new line as a whole.
- Single-entry blocks expand when that single entry becomes multiline.
- Lines the formatter breaks carry no trailing whitespace.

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
- Ordinary comments are preserved and reattached to the logical construct they belong to.
- Documentation comments are preserved as-is internally.
- Comments use the indentation of the block they attach to.

Shared comment placement rules:

- a comment before the first block entry attaches to the first entry
- a standalone comment between entries attaches to the following entry
- a same-line trailing comment stays with the preceding entry, including the last entry
- a standalone comment after the last entry attaches to the closing token
- that closing-token comment is placed on its own line immediately before the closing delimiter

## Configuration

Supported inputs:

- `max_line_length`, default `120`
- `indent_style`, default `space`
- `indent_size`, default `4`
- `end_of_line`, with inferred input preservation when omitted or invalid

If a construct is already canonically shaped but indentation or explicit line endings are wrong, the formatter still reports and fixes it.

## Safety Boundaries

- Work only on finished, compiling code.
- Malformed syntax or parser recovery artifacts are unsupported.
- Generated code is skipped by standard Roslyn generated-code handling.
- Unsupported constructs emit no diagnostic and remain unchanged.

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
