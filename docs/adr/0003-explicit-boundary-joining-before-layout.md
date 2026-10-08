---
status: accepted
---

# Explicit boundary joining before layout

Preserving every authored code-line boundary can detach an opening parenthesis from its name and make a declaration appear multiline solely because of that detachment. We accept narrowly scoped whitespace-only joins before multiline and width calculations, rather than preserving these artificial triggers or introducing general code-line collapsing. This partially supersedes the code-line-preservation decision in [ADR 0002](0002-structural-layout-without-inline-spacing-normalization.md).

The permitted boundaries are leading arrow/expression and leading constructor-initializer colon/keyword, joined with one space; method or constructor name/parameter opener (including the generic method's type-parameter-list boundary) and initializer keyword/argument opener, joined with no space. Every intervening comment, directive, disabled region, or other non-whitespace trivia protects separation. Already-inline spacing remains unchanged. Trailing arrows and trailing colons retain their separately placed operands.

Use one shared joining mechanism with syntax-kind-owned eligibility and separator selection. Resolve structural baselines and triggers from the joined result, and repeat applicable joining after required part movement before subsequent calculations. The remaining preservation rules, direct-child ownership, and opaque descendant interiors remain in force. Binding behavior is stated in the shared foundation and owning syntax contracts.
