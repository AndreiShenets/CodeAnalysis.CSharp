# Formatter architecture

## Ownership

- **Syntax-class extensions** own triggers, action order, normalization/width policy, and edits to their node's tokens/trivia and immediate-child placement. Direct list entries are immediate children; their interiors have separate owners.
- **Child formatting:** ordinary rewriter traversal invokes each child's formatter. Parent extensions place children but never execute their formatting, directly or through helpers, owning extensions, or chopping/expansion flags. Repair missing context/support at its owning seam; historical cooperation/width-request prose grants no exception.
- Extensions use the supplied snapshot and explicit inputs, returning replacement syntax/change information. They neither register replacements nor change traversal state.
- Extensions may query `StructuralHonestyIndentationWalker` for indentation, leading placement, and read-only candidate width in available immediate-parent context. Cached counterparts stay private; measurement registers nothing. Extensions must not inspect deeper descendants, visit children, or receive the rewriter/traversal callbacks.
- **Levels:** visitor entry points take the walker and read the levels they need from the original node; the rewriter passes no levels. Inner steps and shared primitives take explicit levels, because they also run on detached candidates or receive a caller-chosen baseline.
- **Prediction queries:** in its first pass, a parent may ask a direct child whether it will be multiline after its own formatting at its current position (`WillBeMultiline`). Each supported owner answers from its own layout rules, including its width steps, and asks only its direct children through the shared dispatcher; other kinds keep their breaks, so they answer from their current span or any direct child's prediction (a cast or `!` over an expanding chain is multiline). Queries are read-only and run on original or registered children, never detached intermediate snapshots. An owner uses the same predicate for its own decision.
- **Inspection exceptions:** parent/ancestor inspection and parent-type branching need strong justification and explicit human approval before implementation. Show the concrete case, why explicit inputs or neutral queries are insufficient, and the smallest observation scope. Extending approved scope requires review.
- **The rewriter** owns traversal/scheduling, neutral context, replacement registration, and change tracking. It also owns the parser-diagnostics guard: nodes containing them never reach extensions, so extensions add no `ContainsDiagnostics` checks. Shared walker bookkeeping preserves structural levels and current immediate-parent context across replacements; extensions query rather than maintain it.
- Scheduling traverses visitors and applies results. Syntax-specific pipelines and width decisions stay in extensions—not rewriter per-kind loops, child-exclusion traversal, or precomputed trigger booleans.

### Traversal

Establish owned layout and child-start baselines before visiting children. Newly migrated owners default to shared `VisitTwice`: owned layout → child traversal → owned reconciliation. Analysis skips reconciliation and stops below a changed owner. Invisible wrappers are traversal-only; leave unapproved legacy visitors unchanged.

A different order or reconciliation needs a concrete kind-specific dependency and review before orchestration changes. Child interior rules remain with their formatter. This permits no convergence loops, phase protocol, or final context interface.

## Implementation shape

- **Syntax-class grouping:** define behavior/support per `SyntaxKind`; group implementation, tests, and delivery by concrete Roslyn `*Syntax` class. Use one formatter/suite for all its kinds: `RecordDeclarationSyntax` covers `RecordDeclaration` and `RecordStructDeclaration`. A shared base class does not combine concrete classes.
- Cover shared behavior once, representing each supported kind plus distinct behavior or registration/dispatch. Record deferred/unsupported scope.
- Start with one extension file per class in `src/CodeAnalysis.CSharp/Extensions/`, keeping its entry point and local helpers together. Split only for readability.
- Reuse shared operations before adding more. Callers still select eligible boundaries. Extend helpers for concrete behavior with focused tests and affected-caller checks; similar short local logic alone needs no extraction.
- **Indentation diagnosis:** trace the actual failing Verify case: queried part → leading status → source → offset → result. Check [common rules](common-rules.md#structural-layout) and context queries before changing shared context/cache mechanisms. Isolated probes supplement, not replace, this trace.
- Preserve readable code that fits the design. For existing mechanisms, consult [implementation notes](implementation-notes.md#shared-mechanisms) within these ownership constraints.

## Operation documentation

Explain intentional current behavior in production-ready comments. Keep migration status, history, review checkpoints, and temporary-work narration in issues/design docs.

Use example-first XML comments on syntax-related methods, including private helpers. Explain purpose, observation/edit boundaries, non-obvious preservation, and required context/options. Trivial wrappers and configuration/test plumbing need no boilerplate.

Show the operation's own effect: complete Before/After examples for transformations, both predicate outcomes, or query input/results. When barriers prevent a transformation, include an unchanged example identifying the barrier. Update examples with behavior.

## Enforcement

Dependency/source checks must detect forbidden access, traversal dependencies, and rewriter formatting policy, including indirect helper paths. Isolation checks preserve child interiors while allowing owned exterior trivia, and detect hidden parent dependence under equivalent explicit inputs. Shared-helper allowances need narrow review, not blanket exemption.

Enforcement grows with explicitly migrated scope. Identify existing checks and missing prerequisites; never present planned checks as integrated. State limits: text matching is incomplete, runtime cases do not prove all source constraints, and metadata does not enforce ownership.

Separate architecture failures from output failures. Legacy behavior grants no exception; output tests neither establish ownership nor grant exceptions. Before changing a principle or adding an exception, present the conflict to the human and record approved scope. Legacy observation permissions are not renewed exceptions.

For each claimed architectural exception, quote the human's approval, cite its source, and state its scope. Reviewers verify the source rather than the implementer's interpretation. Test approval or "implement it" alone grants no exception.

Review the full visitor-to-extension call sequence, including helpers, against agreed ownership/order. Hiding a pipeline in a helper or parent extension does not establish ownership. Keep kind-specific decisions and deferred legacy work in the migration issue/PR.
