---
status: accepted
---

# Accepted layouts for expansion, canonical shapes once expanded

> **Partial supersession:** [ADR 0002](0002-structural-layout-without-inline-spacing-normalization.md) supersedes empty-parameter-list collapse and narrows canonical shape's inline-spacing scope. The remaining decisions stay accepted; the text below is preserved as history.

Most formatters (Prettier, CSharpier) produce one unique output for any input. Structural honesty deliberately does not: the *decision* to expand a layout block leaves room for the author (a short assigned expression may stay inline or start on the next indented line), but the *shape* of an expanded block is fixed. Once a trigger requires a block to be multiline, the formatter rewrites it to its canonical shape regardless of the author's arrangement.

We chose this over a fully deterministic formatter because the author's choice to break early carries information about grouping that the formatter cannot infer, and forcing it back inline would fight the readability goal the style exists for. We chose it over a fully permissive formatter because deterministic shapes are what make the analyzer, the fixer, and idempotence tests possible.

## Clarification: leading-part placement is not part of the shape

The author's freedom also covers **where a leading part sits** when a block continues on the next line: `=` or `=>` may end the host line or begin the continuation line. Both placements are accepted layouts of the same expanded shape, and the analyzer treats them as equivalent. When the formatter has to introduce the break itself, it picks one default placement so that fix output stays deterministic; the default is stated in the relevant syntax spec.

This keeps the original intent intact: the *shape* of the expanded block (one entry per line, closing delimiter alone, continuation indentation) is still fixed. Only the position of the leading part, which carries no structural information, is left to the author.

### Exception: expression bodies after expanded constraint sections

After an expanded method constraint section, `=>` must begin the expression-body continuation line. This separates the body from the final constraint clause rather than visually attaching the arrow to that clause. This required placement overrides author choice in this case; inline constraint sections retain both placements. Body indentation and comment/directive barriers follow the [method](https://github.com/AndreiShenets/CodeAnalysis.CSharp/blob/9ad1d8145d7201661db4d1df2be1f06511b58556/docs/specs/structural-honesty/syntax/method-declaration.md) and [arrow-clause](https://github.com/AndreiShenets/CodeAnalysis.CSharp/blob/9ad1d8145d7201661db4d1df2be1f06511b58556/docs/specs/structural-honesty/syntax/arrow-expression-clause.md) contracts.

## Consequences

### Clarification: preserved grouping and authored header breaks

Accepted layouts also retain authored header line breaks and the exact number of blank lines between statements. Canonical shape fixes structural boundary spacing and indentation, not every source line: blank lines within headers and at body attachment boundaries are removed. This preserves meaningful statement grouping without allowing arbitrary gaps inside a declaration's structural boundaries. The shared rules and owning syntax specs identify those boundaries. Header continuations align rather than accumulating indentation; the method's `where` section is an explicit additional level.

Authored expansion is not accepted for every construct: [whitespace-only empty parameter lists](https://github.com/AndreiShenets/CodeAnalysis.CSharp/blob/9ad1d8145d7201661db4d1df2be1f06511b58556/docs/specs/structural-honesty/syntax/parameter-list.md#empty-lists) collapse to `()`. Nonempty parameter lists retain authored expansion but remove structural blank lines, including between parameters. Comment-containing parameterless lists retain their shape.

- The analyzer must recognize every accepted layout as compliant, not just the canonical one; tests need "already accepted, no diagnostic" cases alongside "triggered, fixed to canonical shape" cases.
- Whether a construct expands and what it expands to are separate questions; specs and glossary keep the vocabulary apart (accepted layout, trigger, canonical shape, leading-part placement).
- Idempotence holds for canonical shapes, and formatting an accepted layout must leave it unchanged, including its leading-part placement.
