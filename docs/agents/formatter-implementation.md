# Formatter Implementation Conventions

Use the [specs](../specs/structural-honesty/index.md) to determine behavior and ownership.

## Requirements and autonomy

- Ground formatting behavior in agreed requirements; choose implementation details autonomously when they preserve that behavior.
- Apply the [all-host default](../specs/structural-honesty/foundation.md#all-host-default) when selecting registrations, traversal gates, and test hosts.
- During spec discussions, inherit binding shared trivia, configuration, and safety rules by reference. Ask only about unresolved behavior, kind-specific applicability differences, or proposed exceptions; settled shared rules need no fresh confirmation.
- Before implementing behavior for an unspecified syntax kind or an unspecified interaction (including between specified kinds), check existing contracts. If an observable decision remains unresolved, present the smallest concrete example and obtain agreement before implementing it.
- Tests and architectural workarounds are not sources of new requirements. Resolve missing behavior with the user rather than choosing output to accommodate the current implementation.
- When an existing test asserts unspecified behavior, preserve it as skipped. State the unresolved decision in the skip reason and require reviewing its expectations and removing the skip once behavior is agreed and implemented. Do not skip regressions in already-agreed behavior merely to make checks pass.
- A parent's rules may be unspecified or unimplemented. Keep that missing work with its owner: descendants continue within their own scope rather than simulating or compensating for missing ancestor or sibling formatting.

## Structure

- Group syntax-formatting extensions by Roslyn syntax kind. Compose host and child formatting through these kind-specific operations; keep cross-cutting operations in shared helpers.
- Compose the rewriter from these operations. It owns traversal, context, result application, indentation-cache updates, and change tracking; extensions own detailed syntax transformations.
- Syntax is a tree. A kind-specific formatter's default scope is the supplied node's own tokens/trivia and, at most, the direct children exposed by its syntax properties, including list entries. Place child boundaries as specified; leave child interiors to their own formatters. Shared traversal reaches supported descendants through unformatted nodes without granting a kind-specific formatter deeper access.
- Treat access outside that scope as a design smell, including ancestor/sibling observation, inspection through a direct child into deeper structure, and previews of another owner's formatting. Before introducing an exception, present a compelling reason and concrete example, obtain explicit user approval, and record its exact scope in the owning contract. Convenience, current tests, and incomplete formatter coverage are insufficient reasons.
- Apply only the contextual cooperation explicitly defined by the owning contracts: [methods](../specs/structural-honesty/syntax/method-declaration.md) and [constructors](../specs/structural-honesty/syntax/constructor-declaration.md) settle required child placement, joining, and normalization before the next width decision. An approved exception does not authorize similar exceptions elsewhere.

### Expansion ownership

Keep scheduling separate from expansion decisions:

| Responsibility | Implementation owner |
| --- | --- |
| Establish context and structural baselines; schedule each contracted width step | Host orchestration |
| Decide whether a syntax node needs internal expansion | That node's visitor, shared across hosts |
| Decide whether a constraint section needs expansion and place its clause starts | Shared section processing, scheduled by the host |
| Transform owned boundaries after an expansion decision | The owner's syntax-formatting operation |

- Roslyn represents the constraint section as a collection of clause nodes, without a section node or visitor. Use shared section processing for its decisions; this representation does not justify duplicating section-width predicates in declaration visitors. Each clause visitor separately owns its internal expansion.
- Expose required normalization separately from the ordered width step. Required normalization can expand authored multiline syntax and correct trivia; it must not initiate the deferred width fallback. After actual edits, reconcile host placement and affected baselines before measuring the next part in the current snapshot.
- A low-level transformation may accept `expandForWidth` from its owning visitor. Host-specific wrappers that accept `expandForWidth: false` for normalization and `true` after a host-computed child/section-width check duplicate that owner's policy. Replace those wrappers and predicates with shared normalization and owner-controlled width processing, rather than renaming the flag or moving the same host decision behind another wrapper.
- When adapting another host, reuse the shared section/list/clause processing at its contracted step. Verify fitting sections and clauses, required multiline normalization, width stopping after earlier moves, right-to-left sibling processing, changed baselines, and one-fix stability through the existing formatter tests. Apply the [shared measurement bounds](../specs/structural-honesty/foundation.md#trigger-model).

## Ownership and results

- At host/child boundaries, keep each side's edits in its kind-specific operation and compose them in the rewriter; shared trivia helpers may observe both sides.
- Observing a descendant does not authorize rewriting its interior or enabling additional child formatting.
- Return `(Node, Changed)` or the equivalent trivia result. Extensions do not mutate rewriter state.
- Preserve current-layout indentation through the existing cache and syntax-kind-neutral `UpdateKey`. The rewriter transfers an unchanged direct part separately when its indentation source would be lost on detachment, before visiting the replacement. Recalculate changed baselines in the updated parent context; keep cache storage and replacement handling shared across syntax kinds.

## Method documentation

- When adding or changing syntax-related methods, maintain XML documentation explaining their purpose, observation or edit boundaries, and non-obvious preservation behavior. This applies regardless of accessibility, including private and protected helpers, whether or not they are extension methods. Focus on meaningful syntax behavior; trivial wrappers and configuration/test plumbing need no boilerplate.
- Include concrete `Before` / `After` examples for transformations, both `true` and `false` cases for predicates, or input/result examples for syntax queries. Show the method's own effect, stating any required context, indentation, or options.
- When comments, directives, or other barriers prevent a transformation, include a representative unchanged `Before` / `After` example alongside the transforming case, identifying the barrier and the unchanged result (such as `Changed = false`).
- Keep examples aligned with actual method behavior and update them when that behavior changes.

## Formatter tests

- Verify formatting behavior through the existing analyzer and code-fix before/after helpers. Use the standard `No_diagnostic_`, `Diagnostic_`, and `Fix_` cases; direct extension calls, `Changed` assertions, and node-identity assertions do not replace the framework-backed formatting scenario.
- Successful framework execution supplies post-fix compilation and fixed-state diagnostic checks. Use the existing fix-iteration configuration for one-fix requirements; add separate compilation checks only for cases that the normal pipeline cannot verify.
- Keep direct assertions for query and helper contracts distinct from formatter behavior. Specs define expected behavior and ownership, not internal-call test seams or assertion styles.
- Test shared configuration binding once at its existing seam, with representative syntax-specific integration cases.

### Reviewing test-driven architectural changes

Before treating a failing helper test as evidence for an architectural change, verify that the test satisfies the helper's contract and caller responsibilities. Distinguish observable formatting defects from internal-query failures. Assess whether the existing mechanism can satisfy the requirement before endorsing additional state or special-case replacement handling.

## Shared mechanisms

- Before changing width context or adding an exterior-width regression, apply the [current full-line convention and declaration measurement bounds](../specs/structural-honesty/foundation.md#trigger-model). Use the existing node-bounded measurement helper for declaration-owned decisions after parent-owned placement and required joining. Keep missing parent placement with its owner; tests must distinguish current-kind output from future composed layout.
- Resolve code indentation for the **current layout** through `StructuralHonestyIndentationWalker`, using structural levels rather than authored whitespace widths. Keep current-layout source-and-offset relationships in its existing switch.
- When an owned transformation changes placement, the formatter may apply the contract's relative offset to establish indentation for the **target layout**. A current-layout query does not predict future placement; these adjustments need not move into the walker. Trace each baseline and adjustment to its structural source and owning rule.
- Use shared trivia normalization and apply its changed result independently of expansion triggers. Correct common trivia rules in the shared helper rather than adding kind-specific checks.
- Use one shared whitespace-only boundary-joining operation with caller-selected eligibility and separator. Apply eligible joins before layout calculations and reapply after required moves; resolve changed child baselines before measuring again.
- Avoid `ToString()` / `ToFullString()` for formatting decisions and change detection. Prefer syntax kinds, tokens, trivia, spans, source-line information, and explicit change tracking. When exact text is necessary, inspect the smallest relevant region and explain why. Trivia-insensitive equivalence cannot establish unchanged formatting.
