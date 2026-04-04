## Why

Structural-honesty formatting decisions need a reliable way to determine the canonical indentation level for any supported syntax node based on its path from the root and the newline rules already owned by the formatter. This change is needed now because indentation calculation is a shared prerequisite for expanding support beyond isolated formatting cases while keeping analyzer and fixer behavior deterministic.

## What Changes

- Add a structural-honesty indentation-counting syntax walker that accepts a target `SyntaxNode` and computes the expected logical indentation depth from the syntax root to that node.
- Define the walker behavior around structural-honesty newline ownership so it counts only indentation levels introduced by supported multiline layout rules, not rendered spaces or tabs.
- Add focused tests for canonical indentation counting across supported parent-child layouts, including cases where same-line constructs do not increase indentation and cases where structural-honesty newline insertion does.
- Document the walker as formatter infrastructure that other supported syntax-family rewrites can rely on when producing canonical output.

## Capabilities

### New Capabilities
- `structural-honesty-indentation-counting`: Defines how structural-honesty computes expected logical indentation depth for a syntax node from root-relative formatting context.

### Modified Capabilities
- None.

## Impact

- Structural-honesty formatter infrastructure under `src/CodeAnalysis.CSharp/`
- Structural-honesty analyzer/code-fix normalization paths that need canonical indentation decisions
- Structural-honesty test coverage under `tests/CodeAnalysis.CSharp.Tests/`
- OpenSpec artifacts describing structural-honesty formatting behavior
