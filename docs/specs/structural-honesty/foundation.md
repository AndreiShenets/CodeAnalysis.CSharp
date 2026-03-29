# Foundation

## Purpose

This spec defines the shared mechanics that apply to all supported structural-honesty families.

## Contract

- The formatter is exposed as one analyzer and one code fix provider under `ASCA0001`.
- Analyzer and fixer share one normalization core and must not diverge.
- Canonical style takes priority over preserving legacy local layouts for supported constructs.

## Processing Model

- Processing starts from the root or parent construct first and then flows into child constructs.
- Each construct decides whether its own trigger is met before child-specific fallback rules are applied.
- Child constructs may force parent multiline normalization when the parent family explicitly depends on multiline children.

## Trigger Model

The formatter evaluates supported constructs using the following trigger sources:

- `max_line_length`
- already-multiline children when the parent family treats multiline children as a trigger
- indentation mismatches caused by `indent_style` or `indent_size`
- explicit line-ending mismatches when `end_of_line` is configured
- canonical comment placement requirements

The formatter does not introduce separate item-count triggers for generic comma-separated block families unless a family spec explicitly says otherwise.

## Rewrite Order

For a supported construct:

1. Apply the construct's normal canonical multiline shape.
2. Apply already-triggered child formatting rules.
3. Apply accepted fallback mechanics, such as generic `<...>` splitting, last.
4. If the line is still too long after all accepted mechanics, keep the code as-is.

## Block Model

Structural honesty treats separate `(...)`, `[...]`, and `{...}` regions as blocks.

- If a block is attached to an identifier or expression, the block remains part of that identifier or expression.
- Empty blocks stay compact unless the standard trigger rule is met by internal comments.
- Single-entry blocks expand when that single entry becomes multiline.

## Leading-Part Model

Some tokens behave as leading parts of the expression they introduce rather than becoming their own independent anchor.

Included leading parts:

- `await`
- `throw`
- `new`
- `=` when it leads a declaration or assignment value on the next line
- spread `..`
- `ref`, `in`, `out`
- `ref readonly`
- prefix unary operators

Leading parts stay attached to the operand they lead.

## Comments And Directives

- Directives are preserved and formatting still applies to supported constructs around them.
- Ordinary comments are preserved and reattached to the logical construct they belong to.
- Documentation comments are preserved as-is internally.
- Comments use the indentation of the block they attach to.

Shared comment placement rules:

- a comment before the first block entry attaches to the first entry
- a comment between entries attaches to the following entry
- a trailing comment after the last entry moves to the closing token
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
