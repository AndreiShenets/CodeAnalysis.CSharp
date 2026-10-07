# Formatter Implementation Conventions

Use the [specs](../specs/structural-honesty/index.md) to determine behavior and ownership.

## Structure

- Group syntax-formatting extensions by Roslyn syntax kind. Compose host and child formatting through these kind-specific operations; keep cross-cutting operations in shared helpers.
- Compose the rewriter from these operations. It owns traversal, context, result application, indentation-cache updates, and change tracking; extensions own detailed syntax transformations.
- A kind-specific `Visit*` method operates on the supplied node's direct children and tokens. Treat children without an implemented formatter as opaque: place their owned exterior boundaries while preserving their interiors. Format child kinds through their own `Visit*` methods rather than dispatching on child subtypes inside the host visit.
- Any exception to direct-child observation or child-specific traversal requires an explicit, agreed justification in the owning contract. The method/arrow cooperation specified in the method and arrow contracts is such an exception: required body placement and expression normalization must settle before the next method-width decision. This does not enable other child kinds.

## Ownership and results

- At host/child boundaries, keep each side's edits in its kind-specific operation and compose them in the rewriter; shared trivia helpers may observe both sides.
- Observing a descendant does not authorize rewriting its interior or enabling additional child formatting.
- Return `(Node, Changed)` or the equivalent trivia result. Extensions do not mutate rewriter state.
- Preserve cached indentation context before resolving indentation in a replacement subtree that retains the same baseline.

## Shared mechanisms

- Resolve code indentation for both nodes and tokens through `StructuralHonestyIndentationWalker`, using structural levels rather than authored whitespace widths.
- Keep indentation source-and-offset relationships in the walker's existing switch. Helpers may identify source nodes or tokens; resolve their levels through the same walker. During review, trace each baseline to its structural source to catch parallel indentation calculations.
- Use shared trivia normalization and apply its changed result independently of expansion triggers. Correct common trivia rules in the shared helper rather than adding kind-specific checks.
- Avoid `ToString()` / `ToFullString()` for formatting decisions and change detection. Prefer syntax kinds, tokens, trivia, spans, source-line information, and explicit change tracking. When exact text is necessary, inspect the smallest relevant region and explain why. Trivia-insensitive equivalence cannot establish unchanged formatting.
