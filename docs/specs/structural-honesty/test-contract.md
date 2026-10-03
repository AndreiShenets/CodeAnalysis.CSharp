# Test Contract

## Purpose

This spec defines the global coverage contract for all structural-honesty formatter families.

## Global Rules

- The full global matrix is defined once here.
- Family specs reference this contract and declare applicability plus family-specific additions.
- Each applicable category needs at least one explicit example.
- If one example cannot adequately cover the category, multiple examples are required.

## Always Required

- canonical or no-diagnostic coverage
- non-canonical diagnostic-and-fix coverage
- idempotence coverage
- framework-backed post-fix compilation safety for every fixer scenario

## Conditionally Applicable

Each family spec must explicitly classify the following as `Applies`, `Does not apply`, or `Not implemented yet`.

- trivia preservation
- nested or mixed constructs
- configuration variants
- unsupported-boundary behavior
- directive handling
- comment-placement edge cases

## Boundary Coverage

For each supported kind, enumerate direct child/token boundaries and state their owner, accepted placement, normalization, and delegated interiors. Coverage must distinguish observation of a descendant from permission to change it.

For every applicable boundary, cover equivalence classes rather than only ordinary examples:

- no break, an ordinary authored break, one blank line, multiple blank lines, and whitespace-only lines;
- correct and incorrect indentation, including tabs versus equal-length spaces and non-default indentation sizes;
- exact preservation of comment-free inline spacing and attachment boundaries, including absent/excess spaces and tabs;
- same-line `//`, single-line `/* */`, multiline `/* */`, standalone comments, and combinations where ownership matters;
- exact preservation of same-line trailing-comment spacing, including opening-delimiter comments; preserve token/entry ownership and comment interiors;
- directives and disabled text; conditional branches exercised under both relevant symbol configurations;
- declaration-leading/trailing trivia, documentation, attributes, and adjacent sibling constructs;
- delegated child interiors preserved exactly, including malformed *formatting* of otherwise compiling syntax, literal contents, and multiline-comment interiors;
- nested/mixed results labeled as current-kind-only or composed with other supported kinds;
- owned existing and introduced EOLs for LF, CRLF, and CR, with inference and invalid-setting fallback;
- width at limit minus one, exactly the limit, and limit plus one; normalized indentation, tabs contributing `indent_size` with default and non-default sizes, mixed tabs/spaces and tabs outside indentation, UTF-16 measurement of other characters, full-line prefixes/suffixes, and exhausted fallback with no ineffective diagnostic.

For constructs with multiple eligible width-reduction steps, cover the [common right-to-left order](foundation.md#right-to-left-width-processing): a rightmost step that makes the affected lines fit without changing earlier parts, continued movement left when needed, and inapplicable steps skipped without reordering the remaining steps. Required child formatting must be reflected in composed expectations before fallbacks to its left.

Each applicable class needs accepted/no-diagnostic and/or diagnostic-plus-fix cases as appropriate, plus second-pass stability and framework-backed compilation safety. Include representative interactions (for example, a blank-line gap containing a directive or comment), not merely isolated happy paths. A boundary excluded from a kind still needs a preservation/no-diagnostic test; it must not silently disappear from the inventory.

Owned indentation and line placement require fixes; cover inline-spacing preservation as required by the owning syntax spec, rather than requiring standalone spacing-only no-diagnostic cases globally. Cover retained code-line separation at whitespace-only boundaries as well as comment/directive barriers, including after comment relocation. Removing structural blank lines must never remove the final break between separated code parts. Test explicit part-movement exceptions in their owning syntax kind, including both qualifying cases and preservation when a precondition is absent. Preserved blank-line counts between statements and between declarations must not be mistaken for gaps to trim. Configuration behavior inherited from the shared binder should be tested there once, with representative syntax-kind integration cases.

## Compilation Safety

- Every fixer scenario should use the standard framework-backed code-fix test pipeline.
- In normal code-fix tests, successful framework execution is treated as proof that the fixed code compiles.
- Additional dedicated compilation-safety tests are only required for special cases not already covered by normal fixer execution.

## Mapping Rules

- File-level test mapping is required in the coverage audit or implementation ticket, separate from prescriptive syntax specs.
- Test-method-level mapping is optional and may be added selectively for large families in that audit or ticket.
- Syntax specs state desired behavior, ownership, examples, and coverage obligations. Keep implementation entry points, ticket/status references, defect history, and migration instructions in the index, coverage audit, or implementation ticket.

## Family Section Shape

Each family spec should include a `Test Contract` section using this shape:

```md
## Test Contract

Applies full global matrix: Yes

### Always Required
- canonical/no-diagnostic
- non-canonical/diagnostic+fix
- idempotence
- framework-backed post-fix compilation safety

### Conditionally Applicable
- Trivia preservation: Applies
- Nested/mixed: Applies
- Configuration variants: Applies
- Unsupported boundary: Applies
- Directive handling: Applies
- Comment-placement edge cases: Applies

### Additional Required Cases
- Family-specific cases go here
```
