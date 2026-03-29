## Why

The repository already supports `EqualsValueClause` rewriting, but the current implementation and tests do not yet close the documented value-anchor contract across declaration hosts and edge-case coverage. This change is needed to align the codebase with the structural-honesty requirements, the family specs, and the explicit repository TODOs around finishing `EqualsValueClause` support.

## What Changes

- Finish `EqualsValueClause` behavior for the supported declaration-host scenarios that belong to the current MVP value-anchor family, including leading-`=` layouts as accepted value-leading forms.
- Close the missing test coverage for `EqualsValueClause` so the family satisfies the required analyzer, fixer, idempotence, configuration, trivia, nested, unsupported-boundary, and compilation-safety matrix where applicable.
- Document the intended value-anchor scope for this slice in OpenSpec artifacts so implementation, specs, and tasks stay aligned with the existing structural-honesty docs and current code state.

## Capabilities

### New Capabilities
- None.

### Modified Capabilities
- `structural-honesty-equals-value-clause-layout`: Tighten the MVP requirements for `EqualsValueClause` declaration hosts, canonical multiline layout, leading-`=` value-leading behavior, supported boundaries, and the required test matrix for finishing this family.

## Impact

- `src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs`
- `src/CodeAnalysis.CSharp/StructuralHonesty.cs`
- `tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.EqualsValueClause.cs`
- Structural-honesty docs and OpenSpec artifacts related to value-anchor behavior
