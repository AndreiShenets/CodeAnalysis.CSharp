---
status: accepted
---

# Accepted layouts for expansion, canonical shapes once expanded

Most formatters (Prettier, CSharpier) produce one unique output for any input. Structural honesty deliberately does not: the *decision* to expand a layout block leaves room for the author (a short assigned expression may stay inline or start on the next indented line), but the *shape* of an expanded block is fixed. Once a trigger requires a block to be multiline, the formatter rewrites it to its canonical shape regardless of the author's arrangement.

We chose this over a fully deterministic formatter because the author's choice to break early carries information about grouping that the formatter cannot infer, and forcing it back inline would fight the readability goal the style exists for. We chose it over a fully permissive formatter because deterministic shapes are what make the analyzer, the fixer, and idempotence tests possible.

## Consequences

- The analyzer must recognize every accepted layout as compliant, not just the canonical one; tests need "already accepted, no diagnostic" cases alongside "triggered, fixed to canonical shape" cases.
- Whether a construct expands and what it expands to are separate questions; specs and glossary keep the vocabulary apart (accepted layout, trigger, canonical shape).
- Idempotence holds for canonical shapes, and formatting an accepted layout must leave it unchanged.
