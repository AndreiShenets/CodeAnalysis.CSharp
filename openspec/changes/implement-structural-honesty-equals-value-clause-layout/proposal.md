## Why

The structural-honesty analyzer and fixer shell already exists, but there is no implemented syntax family that proves the end-to-end workflow. `EqualsValueClauseSyntax` is the smallest useful value-anchor slice and is the right place to define the first canonical output contract together with full behavioral and configuration-aware test coverage.

## What Changes

- Add a first formatting capability for `EqualsValueClauseSyntax` under `ASCA0001`.
- Define canonical multiline `=` anchor layout, safety boundaries, and trivia-preservation expectations for this family.
- Require the first slice to ship with the full test set, including relevant configuration-variant coverage from the start.

## Capabilities

### New Capabilities
- `structural-honesty-equals-value-clause-layout`: Canonical structural-honesty analysis and fixing for multiline `EqualsValueClauseSyntax` layouts.

### Modified Capabilities

## Impact

- Affects `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs` and structural-honesty orchestration.
- Affects `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.cs` and related test helpers.
- Establishes the first reusable vertical-slice pattern for future syntax-family rollout.
