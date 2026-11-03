# Formatter Implementation Notes

Use the [formatter workflow](../SKILL.md) for behavior discussion, test preparation, implementation, and review. The [architecture reference](architecture.md) owns implementation constraints and operation-documentation conventions; [common defaults](common-rules.md) own reusable rules. The workflow's [behavior-settlement step](../SKILL.md#2-settle-expected-behavior) scopes retained specs to unmigrated requirements.

The notes below preserve existing mechanism guidance for migration. They prescribe neither a universal schedule nor exceptions to the architecture. Reconcile conflicts with the human before dependent implementation.

## Reviewing test-driven architectural changes

Before treating a failing helper test as evidence for an architectural change, verify that the test satisfies the helper's contract and caller responsibilities. Distinguish observable formatting defects from internal-query failures. Assess whether the existing mechanism can satisfy the requirement before endorsing additional state or special-case replacement handling.

## Shared mechanisms

- Preserve current-layout indentation and registered parts' immediate-parent context through the single walker cache and syntax-kind-neutral `UpdateKey`. Shared bookkeeping replaces a node or token in its cached-or-current immediate parent and retrieves the updated child; parentless parts remain roots. Layout extensions query indentation and leading placement, while the rewriter registers replacements. The rewriter still transfers an unchanged direct part separately when its indentation source would be lost on detachment. After parent-owned movement, use the current child from the updated parent; keep cache storage and replacement handling shared across syntax kinds.
- Before changing width context or adding an exterior-width regression, apply the [current full-line convention and declaration measurement bounds](#width-context). Use the existing node-bounded measurement helper for declaration-owned decisions after parent-owned placement and required joining. Keep missing parent placement with its owner; tests must distinguish current-kind output from future composed layout.
- Resolve code indentation for the **current layout** through `StructuralHonestyIndentationWalker`, using structural levels rather than authored whitespace widths. Keep current-layout source-and-offset relationships in its existing switch.
- When an owned transformation changes placement, the formatter may apply the contract's relative offset to establish indentation for the **target layout**. A current-layout query does not predict future placement; these adjustments need not move into the walker. Trace each baseline and adjustment to its structural source and owning rule.
- Use shared trivia normalization and apply its changed result independently of expansion triggers. Correct common trivia rules in the shared helper rather than adding kind-specific checks.
- Use one shared whitespace-only boundary-joining operation with caller-selected eligibility and separator. Apply eligible joins before layout calculations and reapply after required moves; resolve changed child baselines before measuring again.
- Avoid `ToString()` / `ToFullString()` for formatting decisions and change detection. Prefer syntax kinds, tokens, trivia, spans, source-line information, and explicit change tracking. When exact text is necessary, inspect the smallest relevant region and explain why. Trivia-insensitive equivalence cannot establish unchanged formatting.

## Width context

Line-length limits apply to the entire relevant source line, including leading whitespace, preceding text, preserved inline spacing, and trailing text/comments. Equality with the limit is accepted. Each tab contributes the effective configured `indent_size` to line length, regardless of its position or `indent_style`; all other characters are measured in UTF-16 code units. Each tab has this fixed width rather than advancing to a tab stop. Re-evaluate affected lines after owned indentation/line-placement changes and after each width-reduction step.

Measurement context and rewrite scope are distinct: use the owning contract's relevant full-line context to choose the rightmost eligible transformation, then change only that transformation's owned boundaries. The [ownership restrictions](architecture.md#ownership) still apply; full-line measurement does not authorize compensating for missing parent placement, including declaration separation.

For declaration-owned width decisions, bound the relevant line by the declaration's first and last tokens, including their trivia. Include current header, child, and body text within that context; exclude enclosing-declaration prefixes and following declarations. This applies equally to attached and detached declarations. Parent-owned declaration separation runs before child formatting when implemented; its absence must not cause additional child wrapping. Do not recover exterior text through ancestor traversal, earlier snapshots, or syntax-tree reattachment to compensate for that absence.
