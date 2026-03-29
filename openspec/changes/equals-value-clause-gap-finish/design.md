## Context

`EqualsValueClause` is already part of the active structural-honesty surface: `StructuralHonesty.SupportedKinds` includes `SyntaxKind.EqualsValueClause`, and `StructuralHonestySyntaxRewriter.VisitEqualsValueClause` already owns the canonical host-anchor rewrite that keeps `=` on the declaration line and moves the value below it. The remaining gap is not a brand-new formatter family; it is finishing the existing value-anchor slice so the supported declaration hosts and the test matrix match the repository requirements and family docs.

The relevant constraints are stable:

- `ASCA0001` remains the single analyzer and fixer contract.
- Canonical formatting takes priority over preserving local legacy layouts.
- Unsupported or unsafe cases must remain no-diagnostic and no-fix.
- Leading-`=` layouts are part of the same value-anchor family and should be treated as accepted value-leading forms, like `await`, `throw`, and `new`.

## Goals / Non-Goals

**Goals:**
- Finish `EqualsValueClause` support for the MVP declaration-host scenarios that belong to the existing value-anchor family.
- Keep analyzer and fixer behavior aligned by continuing to rely on the shared `StructuralHonestySyntaxRewriter` path.
- Preserve the current safety boundaries for directive-adjacent trivia and generated code while adding accepted leading-`=` handling to the same value-anchor contract.
- Expand the existing `StructuralHonestyTests.EqualsValueClause.cs` coverage so the family satisfies the required matrix for supported scenarios.

**Non-Goals:**
- Adding new diagnostics, new code-fix providers, or host-specific analyzer rules.
- Broad formatter work for assignment statements, returns, initializers, or other value hosts outside `EqualsValueClause`.
- Introducing preserve-input or relaxed compatibility behavior that contradicts the canonical MVP rules.

## Decisions

### Keep `EqualsValueClause` as the single implementation entry point

The change should continue to use `VisitEqualsValueClause` plus `CanRewriteEqualsValueClause` as the ownership boundary. This keeps the analyzer and fixer on the same normalization path and avoids duplicating host-specific logic elsewhere in the analyzer or code fix provider.

Alternative considered: add parent-node-specific handling in other visitors or analyzer paths. This was rejected because it would split the contract across multiple entry points and make divergence between detection and fixing more likely.

### Classify supported hosts explicitly, not implicitly

The implementation should make the supported `EqualsValueClause` hosts explicit so the formatter only rewrites the declaration forms this slice intends to own. The expected hosts are the declaration scenarios already implied by the docs and repository notes: field, property, local, and similar declaration-backed `EqualsValueClause` forms that share the same host-anchor shape. Within those hosts, both same-line `=` and leading-`=` layouts belong to the same value-anchor contract.

Alternative considered: treat every `EqualsValueClauseSyntax` uniformly. This was rejected because the docs and requirements are family-based, not syntax-kind-maximal, and unsupported or ambiguous hosts must remain safe no-op cases until explicitly adopted.

### Preserve current safety boundaries and trivia-first rewrite order

The current implementation order is correct and should stay in place:

- reject directive-adjacent cases up front
- keep leading-`=` attached to the value it introduces instead of treating it as an unsupported detached body
- normalize the `=` token trailing trivia before moving the value
- rewrite only the trivia segments that changed

This preserves determinism, idempotence, and comment attachment while keeping the diff as small as possible.

Alternative considered: rebuild larger syntax fragments or normalize full declaration nodes. This was rejected because it increases the risk of unrelated formatting churn and trivia movement.

### Close the gap through the existing dedicated test file

`tests/CodeAnalysis.CSharp.Tests/StructuralHonestyTests.EqualsValueClause.cs` should remain the primary executable contract for this slice. New tests should extend that file to cover the missing declaration hosts and matrix categories rather than creating a parallel test structure.

The test additions should be organized around:

- canonical/no-diagnostic cases for each supported host
- diagnostic+fix cases for non-canonical same-line and malformed multiline layouts
- idempotence coverage
- configuration variants already supported by the formatter
- trivia-preservation cases
- nested or mixed-construct cases where the value contains invocation or chain formatting
- accepted leading-`=` cases alongside directive-adjacent unsupported-boundary layouts

Alternative considered: spread the coverage across unrelated family test files. This was rejected because it would make the `EqualsValueClause` contract harder to audit against the documented matrix.

## Risks / Trade-offs

- [Risk] Host classification is too narrow and leaves a documented declaration form uncovered. → Mitigation: derive the supported host list from the existing structural-honesty docs and add explicit tests for each adopted host.
- [Risk] Host classification is too broad and rewrites declaration forms the formatter does not yet own safely. → Mitigation: default ambiguous hosts to unsupported, keep no-diagnostic behavior outside the adopted host set, and expand only under explicit tests.
- [Risk] Trivia rewriting changes comment attachment or line-ending behavior in mixed multiline cases. → Mitigation: preserve the existing trivia-first algorithm and extend comment and line-ending regression tests in the dedicated `EqualsValueClause` file.
- [Risk] Single-line wrapping decisions drift from the current invocation and value-anchor width heuristics. → Mitigation: reuse the current `ShouldWrapSingleLine(EqualsValueClauseSyntax)` decision path instead of introducing a second width policy.

## Migration Plan

No runtime migration is required. The change is limited to analyzer/fixer behavior, tests, and specs within the existing package contract.

Implementation order:

1. Tighten or clarify `EqualsValueClause` host eligibility in the shared rewriter.
2. Add the missing `EqualsValueClause` tests for supported hosts and boundaries.
3. Update the related OpenSpec spec artifact to reflect the adopted host set and test obligations.
4. Build and run the relevant test suite before continuing to tasks and implementation.

Rollback is a standard code revert of the formatter and tests for this slice.

## Open Questions

- Which declaration hosts already count as accepted MVP scope for `EqualsValueClause` in this repository beyond the clearly tested field, property, and local forms?
- Should enum member value formatting stay in this slice, or remain owned by the broader object-creation-and-data-shapes family until explicitly implemented and tested?
