# Test Contract

This matrix retains coverage requirements for unmigrated scope under [source authority](index.md#sources-and-status). Use the [formatter workflow](../../../.agents/skills/formatter-workflow/SKILL.md#3-prepare-the-test-diff) for test preparation/review and migrated coverage guidance. Account for these requirements during migration rather than applying the old spec-writing procedure to new work.

The dimensions below are a requirement inventory, not a per-kind fixture matrix. Reuse reviewed configuration, width, and trivia coverage at shared seams. Syntax-class fixtures prove distinct owned choices, baselines, and preservation, with preformatted child interiors; do not replay shared permutations or unreviewed composed output. Record a durable home or explicit unresolved owner for each applicable claim during retirement.

## Global Rules

- Each formatter test must exercise agreed behavior. For unmigrated scope, consult the syntax spec and referenced shared rules; resolve unspecified expectations through the workflow before asserting them. Current implementation and legacy examples do not establish requirements.
- Syntax specs inherit this matrix, declare conditional applicability, and add kind-specific coverage dimensions. Each applicable category needs explicit examples sufficient to cover its distinct cases.

## Always Required

- canonical or no-diagnostic coverage
- non-canonical diagnostic-and-fix coverage
- idempotence coverage
- compilation safety for every fixer scenario

## Conditionally Applicable

Each syntax spec must explicitly classify the following as `Applies`, `Does not apply`, or `Not implemented yet`.

- trivia preservation
- nested or mixed constructs
- configuration variants
- unsupported-boundary behavior
- directive handling
- comment-placement edge cases

## Boundary Coverage

For each supported kind, enumerate direct child/token boundaries and state their owner, accepted placement, normalization, and delegated interiors. Coverage must distinguish observation of a descendant from permission to change it.

[Inline spacing](../../../.agents/skills/formatter-workflow/references/common-rules.md#inline-spacing) mechanics (eligibility, tabs and mixed whitespace, cross-line and protected gaps) are covered once by the shared helper's unit tests. Each owner's suite proves its own boundaries' separators in one `Fix_` case with missing and excess spaces, plus a `No_diagnostic_` case where the separators are already correct; it does not repeat the shared mechanics per boundary. Indentation, code-line breaks, and whitespace affecting width decisions still require coverage.

For every applicable boundary, cover equivalence classes rather than only ordinary examples:

- no break, an ordinary authored break, one blank line, multiple blank lines, and whitespace-only lines;
- correct and incorrect indentation, including tabs versus equal-length spaces and non-default indentation sizes;
- attachment boundaries and authored detached placement;
- same-line `//`, single-line `/* */`, multiline `/* */`, standalone comments, and combinations where ownership matters;
- token/entry ownership and comment interiors, including opening-delimiter comments;
- standalone comments guarding standalone punctuation: the owning syntax contract's punctuation baseline, shared comment indentation, preserved comment/token order and code-line separation, and a following entry's required separate line;
- [standalone comment indentation](foundation.md#standalone-comment-indentation): positive/negative visual deltas, column-zero saturation, mixed tabs/spaces and space remainders, unchanged visual indentation with exterior style correction, exact internal LF/CRLF/CR (including mixed endings) and blank-line preservation, non-leading tabs, adjacent comments sharing a line, and code-attached trailing-comment interiors preserved when code moves;
- directives preserved exactly, including leading/trailing whitespace, contents/order, and terminating LF/CRLF/CR even with a different configured EOL; removable adjacent structural gaps, protected disabled text, and conditional branches exercised under both relevant symbol configurations;
- declaration-leading/trailing trivia, documentation, attributes, and adjacent sibling constructs;
- delegated child interiors preserved exactly by the current-kind operation, including malformed *formatting* of otherwise compiling syntax, literal contents, and multiline-comment interiors; composed results include independently supported descendants' own transformations;
- nested/mixed results labeled as current-kind-only or composed with other supported kinds;
- owned existing and introduced EOLs for LF, CRLF, and CR, with inference and invalid-setting fallback;
- width at limit minus one, exactly the limit, and limit plus one; normalized indentation, tabs contributing `indent_size` with default and non-default sizes, mixed tabs/spaces and tabs outside indentation, UTF-16 measurement of other characters, full-line prefixes/suffixes within the [owning measurement context](foundation.md#trigger-model), and exhausted fallback with no ineffective diagnostic.

For constructs with multiple eligible width-reduction steps, cover the [common right-to-left order](foundation.md#right-to-left-width-processing): a rightmost step that makes the affected lines fit without changing earlier parts, continued movement left when needed, and inapplicable steps skipped without reordering the remaining steps. Required child formatting must be reflected in composed expectations before fallbacks to its left.

Each applicable class needs accepted/no-diagnostic and/or diagnostic-plus-fix cases as appropriate, plus second-pass stability and compilation safety. Include representative interactions (for example, a blank-line gap containing a directive or comment), not merely isolated happy paths. A boundary excluded from a kind still needs a preservation/no-diagnostic test; it must not silently disappear from the inventory.

Owned indentation and line placement require fixes. Cover retained code-line separation at whitespace-only boundaries as well as comment/directive barriers. Removing structural blank lines must retain the final break except at explicitly permitted joining boundaries. Test these joins before multiline and width calculations, including removed triggers, recalculated child baselines, newly introduced leading parts, and protection by every non-whitespace trivia category. Test explicit part-movement exceptions in their owning syntax kind, including both qualifying cases and preservation when a precondition is absent. Preserved blank-line counts between statements and between declarations must not be mistaken for gaps to trim. Include representative interactions between configuration behavior and syntax-specific formatting.

At [guarded joining boundaries](attachment-and-delimiters.md#guarded-boundaries), cover following code initially sharing a multiline comment's final line, mixed same-line comment sequences, separation below those comments at the code's normal structural baseline, and already-inline single-line block comments that require no new separation.

## Compilation Safety

Formatting valid source must produce source that compiles under the same language version, references, and compilation options.

Retained contracts state which dimensions apply. New behavior is agreed in its issue and reviewed tests, not a new Markdown syntax spec or copied family template.
