## Context

The current analyzer registers many syntax kinds directly, and the code fix independently walks ancestors with its own kind switch. That duplication exists before the rewriter has meaningful behavior, so it is a good point to establish the structural invariant that supported-node discovery belongs to one shared place.

## Goals / Non-Goals

**Goals:**
- Create one shared support source of supported syntax kinds for structural honesty.
- Keep the shared support source simple and colocated with structural-honesty orchestration code.
- Ensure analyzer and fixer consume the same supported-kind data.

**Non-Goals:**
- Implement formatting logic for syntax families.
- Broaden the supported syntax list beyond already intended MVP candidates.
- Introduce a new abstraction layer unrelated to supported-node selection.

## Decisions

### Centralize supported kinds on `StructuralHonesty`
The supported syntax list should live on `StructuralHonesty` so the analyzer and fixer can both use the same API surface without introducing another top-level type yet. This is the smallest change that removes duplication and keeps support discovery colocated with the existing orchestration entry points.

**Alternatives considered:**
- Keep duplicated lists and rely on tests: rejected because drift is a structural risk, not just a test gap.
- Introduce a separate registry type immediately: rejected because the current implementation can stay smaller while still providing one shared support source.
- Put the shared list inside analyzer or fixer code: rejected because one side would still own shared behavior indirectly.

### Keep fixer targeting aligned with the shared supported kinds
The code fix still needs to identify the correct fix target from the cursor location, but it can do that by walking ancestors while consulting the shared supported-kind list on `StructuralHonesty`. This keeps the supported-node contract shared even though ancestor traversal remains inline in the fixer.

**Alternatives considered:**
- Move traversal into a separate shared ancestor-resolution API now: deferred because the current implementation only needs shared supported kinds to remove duplication.

## Risks / Trade-offs

- [Risk] `StructuralHonesty` could accumulate too many responsibilities over time. -> Mitigation: keep the shared support API focused on supported kinds only, and extract a dedicated type later if behavior grows.
- [Risk] Future syntax additions may update one consumer incorrectly. -> Mitigation: keep both consumers wired to the same `SupportedKinds` property.
