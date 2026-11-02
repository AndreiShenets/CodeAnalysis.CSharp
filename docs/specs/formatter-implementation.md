# Formatter Implementation Notes

Use the [formatter workflow](../../.agents/skills/formatter-workflow/SKILL.md) for behavior discussion, test preparation, implementation, and review. The skill's [architecture reference](../../.agents/skills/formatter-workflow/references/architecture.md) owns implementation constraints and operation-documentation conventions; [common defaults](../agents/formatter-common-rules.md) own reusable rules. [Source authority](structural-honesty/index.md#sources-and-status) scopes retained specs to unmigrated requirements.

The notes below preserve existing mechanism guidance for migration. They prescribe neither a universal schedule nor exceptions to the architecture. Reconcile conflicts with the human before dependent implementation.

## Reviewing test-driven architectural changes

Before treating a failing helper test as evidence for an architectural change, verify that the test satisfies the helper's contract and caller responsibilities. Distinguish observable formatting defects from internal-query failures. Assess whether the existing mechanism can satisfy the requirement before endorsing additional state or special-case replacement handling.

## Shared mechanisms

- Preserve current-layout indentation through the existing cache and syntax-kind-neutral `UpdateKey`. The rewriter transfers an unchanged direct part separately when its indentation source would be lost on detachment, before visiting the replacement. Recalculate changed baselines in the updated parent context; keep cache storage and replacement handling shared across syntax kinds.
- Before changing width context or adding an exterior-width regression, apply the [current full-line convention and declaration measurement bounds](structural-honesty/foundation.md#trigger-model). Use the existing node-bounded measurement helper for declaration-owned decisions after parent-owned placement and required joining. Keep missing parent placement with its owner; tests must distinguish current-kind output from future composed layout.
- Resolve code indentation for the **current layout** through `StructuralHonestyIndentationWalker`, using structural levels rather than authored whitespace widths. Keep current-layout source-and-offset relationships in its existing switch.
- When an owned transformation changes placement, the formatter may apply the contract's relative offset to establish indentation for the **target layout**. A current-layout query does not predict future placement; these adjustments need not move into the walker. Trace each baseline and adjustment to its structural source and owning rule.
- Use shared trivia normalization and apply its changed result independently of expansion triggers. Correct common trivia rules in the shared helper rather than adding kind-specific checks.
- Use one shared whitespace-only boundary-joining operation with caller-selected eligibility and separator. Apply eligible joins before layout calculations and reapply after required moves; resolve changed child baselines before measuring again.
- Avoid `ToString()` / `ToFullString()` for formatting decisions and change detection. Prefer syntax kinds, tokens, trivia, spans, source-line information, and explicit change tracking. When exact text is necessary, inspect the smallest relevant region and explain why. Trivia-insensitive equivalence cannot establish unchanged formatting.
