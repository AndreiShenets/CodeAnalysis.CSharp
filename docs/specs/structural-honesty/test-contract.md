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

## Compilation Safety

- Every fixer scenario should use the standard framework-backed code-fix test pipeline.
- In normal code-fix tests, successful framework execution is treated as proof that the fixed code compiles.
- Additional dedicated compilation-safety tests are only required for special cases not already covered by normal fixer execution.

## Mapping Rules

- File-level test mapping is required in specs.
- Method-level mapping is optional and may be added selectively for large families.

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
