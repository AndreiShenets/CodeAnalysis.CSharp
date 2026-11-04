# Formatter architecture

## Ownership

- Syntax-class extensions own triggers, formatting decisions/action ordering, and edits for their node's own tokens/trivia and immediate-child placement. Direct list entries count as immediate children. Child interiors belong to their own formatters.
- **Child formatting:** parent extensions establish immediate-child placement; ordinary rewriter traversal invokes each child's formatter. Each child owns its normalization and width decisions using neutral current-layout context. Parent extensions must not invoke child formatting operations directly or indirectly, including through the child's owning extension or chopping/expansion flags. Repair missing context/child support at its owning seam; historical cooperation/width-request prose grants no exception.
- Formatting extensions operate on the supplied syntax snapshot and explicit inputs, returning replacement syntax/change information without registering replacements or changing traversal state. Each syntax-class formatter owns its interior normalization/width pipeline.
- Extensions may receive `StructuralHonestyIndentationWalker` for indentation, contextual leading-placement queries, and read-only candidate-width queries. Candidate measurement reuses the available immediate-parent context without registering replacements. Cached syntax counterparts remain private to the walker. Extensions must not inspect deeper descendant structure, visit children, or receive the rewriter or traversal callbacks.
- **Inspection exceptions:** parent/ancestor inspection and parent-type branching require strong justification and explicit human approval before implementation. Present the concrete case, explain why existing explicit inputs or neutral context queries are insufficient, and identify the smallest required observation scope. Approval applies only to that scope; extending it requires review.
- The rewriter owns traversal/scheduling, neutral context, replacement registration, and change tracking. Shared walker bookkeeping preserves structural levels and current immediate-parent context across registered replacements; extensions query that context without maintaining it themselves.
- Scheduling means visitor traversal and applying results, not syntax-specific formatting pipelines. Do not grow the rewriter with per-kind normalization/width-order loops or special child-exclusion traversal; keep each syntax class's formatting composition in its own extension and reuse traversal plumbing.
- Width-exceeded decisions and syntax-specific width-measurement policy belong in extensions; passing a precomputed trigger boolean from the rewriter does not satisfy the separation.
- Establish owned layout and child-start baselines before ordinary child traversal. If actual child changes require a different order or reconciliation, explain the concrete dependency and obtain review before adding orchestration; keep each child's interior rules with its own formatter.
- Newly migrated formatting owners default to the rewriter's shared `VisitTwice` schedule: format owned layout, visit children, then reconcile owned layout. Analysis skips reconciliation and stops below a changed owner. Invisible wrappers remain traversal-only; leave unapproved legacy visitors unchanged. Different schedules require a concrete kind-specific reason; this does not authorize convergence loops, a phase protocol, or a final context interface.

## Implementation shape

- **Syntax-class grouping:** behavior and support are defined per `SyntaxKind`; implementation, test organization, and delivery are grouped by concrete Roslyn `*Syntax` class. Cover kinds represented by the same class together with one formatter and one suite: `RecordDeclarationSyntax`, for example, represents both `RecordDeclaration` and `RecordStructDeclaration`.
- Cover shared behavior once, with representative coverage for each supported kind and cases for distinct kind-specific behavior or registration/dispatch. Record deferred or unsupported scope explicitly. Sharing a base class alone does not combine different concrete syntax classes.
- Start with one extension file per concrete syntax class under `src/CodeAnalysis.CSharp/Extensions/`, with the formatting entry point and its local helpers together. Split only for an actual readability need.
- Discover and reuse existing shared operations before adding another. Shared mechanics do not determine which syntax boundaries are eligible for them. Extend helpers for concrete behavior, with focused coverage and affected-caller verification. Similar short local logic alone does not require extraction.
- **Indentation diagnosis:** trace the actual failing Verify case: queried part → leading status → indentation source → offset → result. Check the relation against [common rules](common-rules.md#structural-layout) and existing context queries before changing shared context/cache mechanisms. Isolated probes supplement this trace, rather than replace it.
- Preserve readable existing code where it meets the design; migration is not a mandate to rewrite functioning logic. Consult the retained [implementation notes](implementation-notes.md#shared-mechanisms) when working on existing mechanisms, within these ownership constraints.

## Operation documentation

Write comments as production-ready explanations of intentional current behavior. Omit migration status, implementation history, review checkpoints, and temporary-work narration; keep that context in issues or design documents instead.

Keep operation-specific explanations in useful example-first XML comments on syntax-related methods, including private helpers. Explain purpose, observation/edit boundaries, non-obvious preservation, and required context/options. Trivial wrappers and configuration/test plumbing need no boilerplate.

Show the operation's own effect: complete `Before` / `After` examples for transformations, both outcomes for predicates, or input/result examples for queries. Include an unchanged example when comments, directives, or other barriers prevent a transformation, identifying the barrier and result. Update examples with behavior changes.

## Enforcement

Dependency/source checks must detect forbidden access, traversal dependencies, and formatting policy left in the rewriter, including relevant indirect helper paths. Isolation checks allow owned exterior-trivia changes while preserving child interiors and detect hidden parent dependence under equivalent explicit inputs. Shared-helper allowances require narrow review, not a blanket exemption.

Enforcement applies to explicitly migrated scope and grows with it. Discover which checks actually exist; report missing prerequisites rather than presenting planned checks as implemented. State coverage limits: text matching alone is incomplete, runtime cases do not prove all source constraints, and metadata checks do not enforce formatter ownership.

Keep architecture failures separate from output failures. Neither legacy behavior nor an output test authorizes bypassing these principles. Present a concrete conflict to the human before changing a principle or adding an exception; record the exact approved scope. Legacy observation permissions are not renewed exceptions under this architecture.

Review briefs must distinguish human decisions from the implementer's interpretation. For a claimed architectural exception, include the exact human approval, source, and approved scope. Reviewers verify that evidence; approval of tests or a general implementation request does not establish an exception.

Review the complete visitor-to-extension call sequence, including indirect helper calls, against the agreed ownership and ordering. Moving a pipeline behind a helper or into a parent extension does not establish correct ownership; passing behavior tests does not establish it either. Keep kind-specific decisions and deferred legacy work in the migration issue/PR.
