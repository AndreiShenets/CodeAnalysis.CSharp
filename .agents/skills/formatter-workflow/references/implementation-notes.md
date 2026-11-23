# Formatter Implementation Notes

Mechanics of existing shared operations, within the [architecture](architecture.md) constraints. These notes grant no architectural exception; resolve conflicts with the human before dependent implementation.

## Reviewing test-driven architectural changes

Before using a failing helper test to justify architecture changes, check that the test meets the helper's contract and caller responsibilities. Separate formatting defects from internal-query failures. Test whether existing mechanisms suffice before adding state or special-case replacement handling.

## Shared mechanisms

### Context and indentation

- Use the single walker cache and syntax-kind-neutral `UpdateKey` to preserve current indentation and registered parts' immediate-parent context. Shared bookkeeping replaces a node/token in its cached-or-current immediate parent and retrieves the updated child; parentless parts remain roots.
- Extensions query indentation/leading placement; the rewriter registers replacements. It separately transfers an unchanged direct part when detachment would lose its indentation source. After parent movement, use the current child from the updated parent. Keep cache/replacement handling shared across kinds.
- Resolve **current-layout** indentation through `StructuralHonestyIndentationWalker` using structural levels, not authored whitespace widths. Keep source/offset relationships in its existing switch.
- For owned placement changes, formatters may apply contract-relative offsets for the **target layout**. Current-layout queries do not predict placement; target adjustments need not move into the walker. Trace each baseline/adjustment to its structural source and owning rule.

### Shared operations

- Before changing width context or adding exterior-width regressions, apply [width context](#width-context). Use the existing node-bounded helper for declaration decisions after parent placement and required joins. Missing parent placement stays with its owner; tests distinguish current-kind from future composed output.
- **Boundary trivia:** `ReformatBoundaryTrivia`/`ReformatLeadingTrivia` own line endings and comment reindentation. With `end_of_line` set they normalize existing and introduced breaks, keeping directive EOLs exact; otherwise new breaks come from `CreateEndOfLineTrivia` (inferred). A moved standalone comment shifts its later lines by its first line's visual delta, stopping at column 0. Build breaks through them.
- Apply changed shared-trivia normalization independently of expansion triggers. Fix common trivia rules in shared helpers, not kind-specific checks.
- Inline spacing is each owner's first `VisitTwice` step, before its layout, in analysis and fix alike. Each owner's `NormalizeInlineSpacing` names its gaps' separators through `WithOwnedInlineSpacing`; unlisted gaps stay. The spaced owner stays detached and registered with `UpdateKey`, so its own line-start and width queries go through the walker. Width measurement counts each whitespace-only gap at the separator its owner will set (`PredictInlineSeparator`), so a parent measures as if its children were already spaced.
- Use one shared whitespace-only joining operation; callers select eligibility and separator. Join before layout calculations, reapply after required moves, and resolve changed child baselines before remeasuring.
- Classify a child as multiline through `WillBeMultiline`, never its current span: a break its owner will join does not count. Owners predict from their direct parts (`IsMultilineByDirectParts`) and their own triggers; unary operands and colon suffixes report only breaks protective trivia keeps.
- Avoid `ToString()`/`ToFullString()` for formatting decisions or change detection; use kinds, tokens, trivia, spans, source lines, and explicit change tracking. If exact text is necessary, inspect the smallest region and explain why. Trivia-insensitive equivalence cannot prove unchanged formatting.

## Width context

Measure the entire relevant line: leading whitespace, preceding text, whitespace-only gaps at their predicted inline spacing (protected gaps as written), and trailing text/comments. Equality fits. Tabs count as effective `indent_size` regardless of position or `indent_style`, not tab stops; other characters count as UTF-16 units. Remeasure after owned indentation/placement changes and each width reduction.

Measurement context is not edit scope. Use the contract's full-line context to select the rightmost eligible transformation; edit only its owned boundaries. [Ownership restrictions](architecture.md#ownership) still apply: measurement does not authorize compensating for missing parent placement, including declaration separation.

For declaration-owned decisions, bound measurement by the declaration's first/last tokens, including their trivia. Include its current header, children, and body; exclude enclosing-declaration prefixes and following declarations. Attached and detached declarations use the same bounds.

Implemented parent-owned declaration separation precedes child formatting. Its absence must not cause extra child wrapping; do not compensate by recovering exterior text through ancestors, earlier snapshots, or tree reattachment.
