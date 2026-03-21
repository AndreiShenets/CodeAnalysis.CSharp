## Context

The current analyzer registers many syntax kinds directly, and the code fix independently walks ancestors with its own kind switch. That duplication exists before the rewriter has meaningful behavior, so it is a good point to establish the structural invariant that supported-node discovery belongs to one shared place.

## Goals / Non-Goals

**Goals:**
- Create one shared registry of supported syntax kinds for structural honesty.
- Support both boolean checks for support and nearest-supported-ancestor lookup for fix targeting.
- Keep the registry simple and colocated with structural-honesty orchestration code.

**Non-Goals:**
- Implement formatting logic for syntax families.
- Broaden the supported syntax list beyond already intended MVP candidates.
- Introduce a new abstraction layer unrelated to supported-node selection.

## Decisions

### Centralize supported kinds in a dedicated structural-honesty registry type
The supported syntax list should live in a dedicated shared type so the analyzer and fixer can both use the same API. This is the smallest change that removes duplication and makes later family rollout safer.

**Alternatives considered:**
- Keep duplicated lists and rely on tests: rejected because drift is a structural risk, not just a test gap.
- Put the registry inside analyzer or fixer code: rejected because one side would still own shared behavior indirectly.

### Include nearest-supported-ancestor resolution in the same shared area
The code fix needs more than raw membership checks; it also needs to identify the correct fix target from the cursor location. Keeping ancestor resolution alongside the registry avoids recreating support rules elsewhere.

**Alternatives considered:**
- Expose only raw `SyntaxKind` data and let the fixer traverse independently: rejected because it preserves duplicated support logic in another form.

## Risks / Trade-offs

- [Risk] The registry could become a dumping ground for behavior beyond support discovery. -> Mitigation: keep it focused on supported-kind membership and ancestor lookup only.
- [Risk] Future syntax additions may update registrations without updating tests. -> Mitigation: add tests that assert analyzer and fixer use the same support source.
