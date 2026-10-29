# Formatter architecture

## Ownership

- Syntax-kind extensions own triggers, formatting decisions/action ordering, and edits for their node's own tokens/trivia and immediate-child placement. Direct list entries count as immediate children. Child interiors belong to their own formatters.
- Formatting extensions are pure functions of the supplied syntax snapshot and explicit immutable inputs: return replacement syntax/change information without mutating external state. Each syntax kind owns its interior normalization/width pipeline.
- Extensions must not inspect ancestors or branch on parent types, inspect deeper descendant structure, visit children, or receive the rewriter, mutable traversal caches, or traversal callbacks.
- The rewriter owns traversal/scheduling, neutral context, indentation/cache maintenance, immutable-replacement bookkeeping, and change tracking. Extensions accept explicit immutable inputs and return a node with a changed flag where useful.
- Scheduling means visitor traversal and applying results, not syntax-specific formatting pipelines. Do not grow the rewriter with per-kind normalization/width-order loops or special child-exclusion traversal; keep each kind's formatting composition in its own pure extension and reuse traversal plumbing.
- Neither extensions nor the rewriter may inspect parents to make formatting decisions. Width-exceeded decisions and syntax-specific width-measurement policy belong in extensions; passing a precomputed trigger boolean from the rewriter does not satisfy the separation. Establish neutral inputs without relocating ancestor inspection.
- Scheduling may differ by syntax kind. No universal pass count, convergence loop, phase protocol, or final context interface is preapproved.

### Accepted CompilationUnit / AttributeList boundary

- The root visitor applies `ReformatLayout`, then returns `base.VisitCompilationUnit(node)` (accepted at `3c19080`). Root layout owns direct-entry placement and gaps; ordinary traversal reaches child formatters.
- AttributeList follows the same parent-first order: apply its pure formatter to establish list layout and trivia alignment, then call `base.VisitAttributeList` to visit individual attributes and supported descendants at those established baselines.
- CompilationUnit does not compose attribute interiors, either in its visitor or its extension. AttributeList owns normalization followed by width measurement of its actual replacement. A root-placed list occupies its own line, so its syntax and exterior trivia supply the measurement scope.
- Nonroot attribute-host migration is deferred. Keep its explicit legacy context-aware width scheduling and `_deferAttributeWidth` until those hosts migrate; those paths do not define the migrated root contract.

## Implementation shape

- Start with one file per syntax kind under `src/CodeAnalysis.CSharp/Extensions/`, with the formatting entry point and its local helpers together. Split only for an actual readability need.
- Discover and reuse existing shared operations before adding another. Shared mechanics do not determine which syntax boundaries are eligible for them. Extend helpers for concrete behavior, with focused coverage and affected-caller verification. Similar short local logic alone does not require extraction.
- Preserve readable existing code where it meets the design; migration is not a mandate to rewrite functioning logic. Consult the retained [implementation notes](../specs/formatter-implementation.md#shared-mechanisms) when working on existing mechanisms, within these ownership constraints.

## Operation documentation

Keep operation-specific explanations in useful example-first XML comments on syntax-related methods, including private helpers. Explain purpose, observation/edit boundaries, non-obvious preservation, and required context/options. Trivial wrappers and configuration/test plumbing need no boilerplate.

Show the operation's own effect: complete `Before` / `After` examples for transformations, both outcomes for predicates, or input/result examples for queries. Include an unchanged example when comments, directives, or other barriers prevent a transformation, identifying the barrier and result. Update examples with behavior changes.

## Enforcement

Dependency/source checks must detect forbidden access, traversal dependencies, and formatting policy left in the rewriter, including relevant indirect helper paths. Isolation checks allow owned exterior-trivia changes while preserving child interiors and detect hidden parent dependence under equivalent explicit inputs. Shared-helper allowances require narrow review, not a blanket exemption.

Enforcement applies to explicitly migrated scope and grows with it. Discover which checks actually exist; report missing prerequisites rather than presenting planned checks as implemented. State coverage limits: text matching alone is incomplete, runtime cases do not prove all source constraints, and metadata checks do not enforce formatter ownership.

Keep architecture failures separate from output failures. Neither legacy behavior nor an output test authorizes bypassing these principles. Present a concrete conflict to the human before changing a principle or adding an exception; record the exact approved scope. Legacy observation permissions are not renewed exceptions under this architecture.
