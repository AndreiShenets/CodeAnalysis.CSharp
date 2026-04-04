## Context

Structural-honesty formatting is moving beyond isolated rewrite cases into families that need one shared answer for indentation depth. The repository already separates logical formatting intent from rendered trivia: `StructuralHonesty` binds `.editorconfig` options once, the analyzer and code fix share the same rewriter pipeline, and canonical behavior is expected to be deterministic and idempotent. What is still missing is a reusable way to ask, for any target `SyntaxNode`, how many logical indentation levels should apply before converting that depth into spaces or tabs.

This change is infrastructure, not a new end-user formatting mode. The walker needs to fit the existing Roslyn-first architecture, stay independent from rendered indentation width, and remain safe while the supported structural-honesty surface is still expanding. The spec also makes cache behavior part of the contract, so the design must support repeated queries on the same tree without recomputing the full ancestor path each time.

This change only delivers the walker and direct walker tests. Wiring the walker into `StructuralHonestySyntaxRewriter` is intentionally deferred to a later change so the node-to-depth contract can be implemented and validated in isolation.

## Goals / Non-Goals

**Goals:**
- Add one reusable indentation-counting component that computes absolute logical indentation depth for a queried `SyntaxNode`.
- Keep indentation ownership aligned with canonical structural-honesty layout rules instead of deriving depth from existing trivia width.
- Make the component efficient for repeated queries by caching ancestor results per syntax root.
- Define clear extension points so future structural-honesty syntax families can contribute indentation rules without duplicating traversal logic.
- Cover the walker with direct syntax-snippet-based tests that validate its contract independently from formatter integration.

**Non-Goals:**
- Rendering spaces, tabs, or final trivia text inside the walker itself.
- Expanding the supported structural-honesty syntax surface beyond what existing family rules already own.
- Introducing a second analyzer or fixer pipeline that can drift from `ASCA0001` behavior.
- Treating unsupported syntax as implicitly supported through heuristic indentation guesses.
- Integrating the walker into `StructuralHonestySyntaxRewriter` as part of this change.

## Decisions

### Add a dedicated standalone walker with one node-based production endpoint

The repository should gain a dedicated component whose single job is to resolve `indentsCount` for a target node by walking its ancestor path toward the active syntax root. The walker should live in its own internal type/file next to `StructuralHonestySyntaxRewriter`, expose a single production endpoint that returns `int`, and accept the queried node plus `CancellationToken` per call. The public contract remains node-only even when the implementation needs token-sensitive anchor checks internally.

Rationale:
- It keeps indentation logic reusable across formatter families instead of burying it inside one visitor.
- It matches the spec requirement that callers ask for a node result, not for token text.
- It keeps the first implementation scoped to one tested infrastructure component without forcing immediate formatter integration.

Alternative considered: compute indentation opportunistically inside each rewrite path. Rejected because it would duplicate ancestor traversal, make cross-family behavior drift more likely, and turn indentation into an incidental side effect of trivia editing.

### Seed the walker with an initial root and keep cache state root-scoped

The walker should be constructed with an initial root only. That root becomes the first active root and the baseline cache seed. On each query, the walker still derives the active root from the passed node as required by the spec. If the node belongs to a different root, the walker should discard the current cache, switch to the newly derived root, and continue.

Rationale:
- It preserves the spec rule that callers never pass the root explicitly.
- It makes lifecycle and cache invalidation explicit without introducing formatter-integration concerns.
- It allows the walker to seed the root depth immediately while remaining safe across root changes.

Alternative considered: cache by span, kind, or structurally equivalent path segments. Rejected because those keys are less reliable after rewrites and would make correctness depend on assumptions outside Roslyn node identity.

### Use exact-node identity caching with a two-phase climb-then-replay algorithm

The cache should use exact `SyntaxNode` identity as the key, include the current root explicitly at depth `0`, populate lazily, and store the absolute indentation count for every visited ancestor on the resolved path. To answer a query, the walker should climb from the target node to the nearest cached ancestor, buffer the uncached segment, then replay that segment downward iteratively to compute and cache exact absolute depths.

Rationale:
- It directly implements the ancestor-based caching rules in the spec.
- Explicit reference-identity keys make the cache contract concrete instead of relying on implicit equality behavior.
- Climb-then-replay is simple, iterative, and guarantees every newly visited ancestor is cached in order.

Alternative considered: recursive recomputation or partial endpoint-only caching. Rejected because both approaches obscure cache behavior and leave less predictable reuse for later queries.

### Express indentation as incremental parent-child ownership decisions

The walker should not special-case whole end-to-end shapes. Instead, it should evaluate each ancestor-to-child step and ask whether the canonical structural-honesty layout gives that child its own indentation-owning slot, keeps it on the same slot as the parent anchor, or uses a special shared slot such as a closing delimiter or flat operator continuation. The final `indentsCount` is the sum of those step decisions.

Rationale:
- This matches the requirements language, which is written in terms of parent-child transitions and owned slots.
- It scales better as more syntax families are added, because each family only needs to describe its local ownership rules.
- It cleanly supports container nodes whose own first-token depth differs from the depth of their contained entries.

Alternative considered: maintain one large switch that assigns a final indentation depth for each supported node kind directly. Rejected because it would be brittle, hard to extend, and unable to reuse cached ancestor decisions effectively.

### Dispatch through a shared internal family classifier, with one owning family per transition

The walker should classify each evaluated parent-child transition through a shared internal structural-honesty family map that is broader than `StructuralHonesty.SupportedKinds`. The classifier should use richer structural predicates than syntax kind alone, include both supported ownership families and explicit exclusions, and resolve every transition to exactly one owning family. When multiple families appear plausible, the more-specific family should win before generic container or body families. Family-specific ownership checks can then stay in focused helpers inside the walker.

Rationale:
- It keeps the main traversal logic small while preserving explicit ownership rules.
- It prevents indentation-family classification from drifting away from broader structural-honesty capability boundaries.
- It distinguishes direct diagnostic entry points from the wider set of ancestor transitions and exclusions needed to compute indentation correctly.

Alternative considered: centralize all ownership logic in one method. Rejected because the spec surface is already too broad for one monolithic dispatcher to stay readable or safe.

### Preserve accumulated depth when no rule adds ownership

The walker must always return an `int`. When an evaluated transition does not match a rule that adds structural ownership, the fallback is to preserve the current accumulated depth unchanged rather than inventing an extra level. Missing or incorrect cases are expected to be exposed by direct walker tests.

Rationale:
- It avoids guessing extra indentation where the implementation has not established ownership.
- It is the least destructive fallback for a node-to-depth helper that must always return a number.
- It keeps correctness pressure on tests instead of hiding mistakes behind fabricated indentation.

Alternative considered: applying a conservative default `+1`. Rejected because it invents structure and can produce larger downstream formatting errors than preserving the current depth.

### Base each node result on the canonical line of its first syntax token

For a queried `SyntaxNode`, the reported depth should correspond to the canonical line containing that node's first syntax token. Deeper internal lines remain the responsibility of child nodes or deeper slot owners. Comments and directives should follow the slot they canonically attach to, not become independent indentation owners.

Rationale:
- This satisfies the first-token rule in the spec and prevents container nodes from incorrectly reporting child-entry depth.
- It keeps node results stable even when the node spans multiple lines.
- It allows preserved trivia to inherit meaningful indentation without letting trivia drive structural ownership.

Alternative considered: return the deepest line within the node span or an averaged body depth. Rejected because both approaches would be ambiguous and would make ancestor-based caching much less predictable.

### Reuse existing helper infrastructure and keep non-walker slot resolution outside the walker

The walker should reuse the repository's existing line and multiline helper layer wherever possible and only add narrowly missing helper operations needed for indentation rules. It should not introduce a parallel walker-specific helper abstraction. Comment and directive slot resolution remain outside the walker itself; surrounding formatting code is responsible for mapping preserved trivia to owning canonical slots before using walker results.

Rationale:
- It keeps canonical line logic centralized instead of duplicating infrastructure.
- It keeps the walker focused on node-to-depth computation.
- It makes the walker fit the current repository architecture instead of creating a second helper stack.

Alternative considered: build a walker-specific helper layer that owns both line logic and trivia-slot mapping. Rejected because it broadens the component beyond its agreed boundary and duplicates existing infrastructure.

## Risks / Trade-offs

- [Risk] The first walker implementation becomes a second unsupported-syntax registry hidden in code. -> Mitigation: keep family helpers aligned with existing structural-honesty capability boundaries and default unknown transitions to no added indentation.
- [Risk] Caching by exact node identity becomes stale after rewrites if reused across roots. -> Mitigation: tie cache lifetime to the active root and clear it immediately when the queried node resolves to a different root.
- [Risk] Special cases for comments, directives, closing delimiters, and flat continuations make ownership rules harder to audit. -> Mitigation: keep these as explicit helper paths with dedicated tests instead of folding them into generic fallback logic.
- [Risk] The walker and renderer could diverge if later code bypasses logical depth and manipulates raw indentation strings directly. -> Mitigation: route future structural-honesty indentation emission through the shared walker result and cover integration points with formatter tests.
- [Risk] The family classifier grows into an ad hoc matrix that is hard to review. -> Mitigation: keep the shared classifier explicit about supported families, exclusions, and specificity ordering, and validate the agreed families with direct walker tests.

## Assumptions

- The walker is internal formatter infrastructure and does not need a new public API surface outside the existing analyzer/fixer implementation.
- Existing `.editorconfig` indentation options remain responsible only for converting logical depth into rendered trivia.
- The supported syntax surface will continue to grow incrementally, so unsupported transitions must stay safe no-op decisions until explicitly adopted.
- Direct walker tests are the primary validation mechanism for this change; formatter integration will be validated separately when the walker is adopted.

## Migration Plan

No product or package migration is required. This is internal infrastructure that will be consumed by future structural-honesty rewrites.

Suggested implementation order:

1. Introduce the standalone walker type and its root-scoped ancestor cache in `src/CodeAnalysis.CSharp/`.
2. Add the shared internal family classifier, specificity ordering, focused family helpers, and explicit exclusions.
3. Add direct syntax-snippet-based walker tests that validate zero-depth, family transitions, sticky multiline handling, exact-node caching, and root changes.
4. Integrate the walker into structural-honesty formatting paths in a later change.

Rollback is a normal code revert of the walker and dependent formatter/test changes.

## Open Questions

- Should the shared internal family classifier live as a simple enum-plus-predicate layer, or will the final capability count justify a richer registry structure while still preserving the same design boundaries?
