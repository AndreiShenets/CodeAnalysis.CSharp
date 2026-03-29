# EqualsValueClause Follow-Up Instructions

## Goal

Close the remaining `EqualsValueClause` test and implementation gaps without broadening scope beyond the current `=`-anchored value slice.

Work only on `EqualsValueClauseSyntax` behavior already intended by the current repository direction:

- canonical `=` anchor stays on the declaration line
- value moves below when multiline normalization is required
- unsupported leading-`=` layouts remain out of scope
- unsafe directive-adjacent scenarios remain no-op

## Primary References

- Requirements baseline: `docs/journey/REQUIREMENTS.md`
  - `FR-004` shared normalization core
  - `FR-006` deterministic and idempotent behavior
  - `FR-007` unsupported and unsafe constructs produce no diagnostic
  - `FR-008` minimal config surface and fallback behavior
  - `FR-011` full applicable test matrix per supported family
  - `FR-014` incremental syntax rollout under TDD
- Structural-honesty foundation: `docs/specs/structural-honesty/foundation.md`
  - trigger model
  - comment handling
  - indentation and explicit line-ending normalization
  - safety boundaries
- Global coverage contract: `docs/specs/structural-honesty/test-contract.md`
- Shared attachment/comment rules: `docs/specs/structural-honesty/attachment-and-delimiters.md`
- Current OpenSpec contract: `openspec/specs/structural-honesty-equals-value-clause-layout/spec.md`

## Current Code And Tests

- Rewriter entry point: `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`
  - `VisitEqualsValueClause`
  - `CanRewriteEqualsValueClause`
  - `ShouldWrapSingleLine(EqualsValueClauseSyntax)`
- Support registration: `src/CodeAnalysis.CSharp/StructuralHonesty.cs`
- Existing tests: `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.EqualsValueClause.cs`
- Config binding: `src/CodeAnalysis.CSharp/Configuration/FormattingOptionsBinder.cs`

## Known Supported Boundaries

- Supported:
  - canonical multiline `=` anchor layout
  - overflow-driven expansion from single-line to multiline
  - indentation changes driven by `indent_style` and `indent_size`
  - explicit `end_of_line` normalization
  - inferred line-ending preservation when `end_of_line` is absent or invalid
  - trivia preservation around `=` and value-leading trivia when safe
- Unsupported by design:
  - leading-`=` layout normalization
  - directive-adjacent rewrites
  - speculative rewrites outside `EqualsValueClauseSyntax`

## Remaining Test Gaps To Check And Fill

Use the global matrix from `docs/specs/structural-honesty/test-contract.md` and verify that each applicable category has at least one explicit `EqualsValueClause` test.

### 1. Config fallback tests

Add explicit tests for invalid configuration fallback, not just omitted configuration:

- invalid `indent_style` falls back to `space`
- invalid `indent_size` falls back to `4`
- invalid `max_line_length` falls back to `120`
- invalid `end_of_line` preserves inferred input line endings

These behaviors are implied by `FormattingOptionsBinder` but are not fully locked down at the `EqualsValueClause` formatter level.

### 2. Indentation-only / line-ending-only normalization coverage

`foundation.md` states that already-canonical constructs should still report when indentation or explicit line endings are wrong.

Check whether `EqualsValueClause` currently has explicit tests for:

- already-canonical layout with wrong indentation under configured indent options
- already-canonical layout with wrong explicit line endings under configured `end_of_line`

If missing, add them.

### 3. Comment-placement edge cases

Existing tests cover comment preservation, but verify whether they cover the highest-risk layouts around the value-leading trivia block:

- comment immediately after `=` on same line before wrapped value
- multi-line comment block used as the first attached trivia before the value
- stacked comments before the value where indentation must be normalized consistently

Do not invent closing-delimiter comment behavior here; that belongs to attached-block families like invocation arguments, not plain `EqualsValueClauseSyntax` itself.

### 4. Narrow no-diagnostic boundary tests

Keep the unsupported boundary explicit with tests for:

- leading-`=` layout remains unchanged and undiagnosed
- directive-adjacent scenarios remain unchanged and undiagnosed
- malformed or parser-recovery cases are ignored if practical to express safely in tests

### 5. Compilation-safety confidence

Normal code-fix tests already give framework-backed compilation safety. Add dedicated compilation-safety-only tests only if a special scenario is not naturally covered by normal fixer execution.

## Implementation Review Checklist

Before changing code, verify whether the current implementation already satisfies the missing behaviors and only lacks tests.

### Rewriter points to inspect

- `VisitEqualsValueClause`
  - confirms only trivia is rewritten when needed
  - ensures no unrelated formatting churn is introduced
- `CanRewriteEqualsValueClause`
  - keeps leading-`=` out of scope
  - blocks directive-adjacent rewrites conservatively
  - correctly distinguishes overflow-driven wrapping from already-multiline normalization
- `ShouldWrapSingleLine(EqualsValueClauseSyntax)`
  - currently uses the full containing line length from `node.SpanStart`
  - if future bugs appear around inline comments or multiple constructs on one line, review this carefully before broadening behavior

## Change Strategy

1. Start with tests only.
2. Run the `EqualsValueClause` test file and see what actually fails.
3. If failures reveal real implementation gaps, make the smallest possible rewriter change.
4. Do not broaden support to leading-`=` or new host families in this step.
5. Keep analyzer and fixer behavior shared through the existing rewriter path.

## Validation

Minimum validation after any changes:

- targeted test run for `StructuralHonestyTests.EqualsValueClause`
- full solution build
- full test run

If a code change is required, confirm idempotence still holds by keeping the canonical no-diagnostic tests green.
