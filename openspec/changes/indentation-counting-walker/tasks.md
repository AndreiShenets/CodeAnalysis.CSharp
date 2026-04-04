## 1. Walker Infrastructure

- [ ] 1.1 Add the standalone structural-honesty indentation-counting walker in `src/CodeAnalysis.CSharp/` with a node-based production entry point and root-scoped cache lifecycle.
- [ ] 1.2 Implement the climb-then-replay ancestor traversal so repeated queries reuse cached absolute indentation counts keyed by exact `SyntaxNode` instances.
- [ ] 1.3 Keep the walker focused on logical `indentsCount` resolution only, deriving the active root from the queried node and preserving the current depth when no ownership rule adds indentation.

## 2. Indentation Ownership Rules

- [ ] 2.1 Add the shared internal structural-honesty family classifier with explicit specificity ordering, supported ownership families, and exclusions needed for indentation transitions.
- [ ] 2.2 Implement parent-child ownership rules for anchored blocks, invocation-like forms, chains, flat operators, ternaries, value anchors, headers, bodies, and other supported structural-honesty families.
- [ ] 2.3 Reuse existing canonical line and multiline helpers so first-token depth, sticky multiline handling, and closing/continuation slot behavior stay aligned with current structural-honesty infrastructure.

## 3. Direct Walker Tests

- [ ] 3.1 Add direct syntax-snippet-based walker tests covering zero-depth baselines, same-line versus newline-owning transitions, and representative supported family cases.
- [ ] 3.2 Add focused tests for sticky multiline behavior, container first-token depth, flat continuation rules, and explicit unsupported or excluded transitions that must not invent indentation.
- [ ] 3.3 Add cache-behavior tests that verify exact-node ancestor caching, short-circuit reuse on repeated queries, and safe cache reset when the queried node belongs to a different root.

## 4. Validation

- [ ] 4.1 Build the solution and fix any issues introduced by the indentation-counting walker changes.
- [ ] 4.2 Run the structural-honesty test suite, including the new direct walker coverage, and fix any failing cases.
- [ ] 4.3 Review the implementation and tests against the proposal, spec, and design so the delivered walker contract matches the adopted OpenSpec artifacts.
