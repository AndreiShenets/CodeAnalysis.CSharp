# Common formatting rules

Cross-cutting defaults only. Syntax-specific triggers, boundaries, offsets, and exceptions belong in their [behavioral contracts](../specs/structural-honesty/index.md#sources-and-status); ownership follows [formatter architecture](formatter-architecture.md).

## Defaults

- **Preservation:** retain inline spacing and authored breaks except selected transformations.
- **Protected content:** preserve literal contents, documentation, directives, and disabled text. Ordinary-comment indentation may change through agreed shared operations.
- **Hosts:** supported formatting applies across valid hosts unless explicitly excluded. Scope exclusions to their named boundaries.

## Structural layout

- Use structural baselines, never authored whitespace columns. Successive breaks and guarding trivia add no indentation levels.
- Attached blocks share the preceding component's structural baseline. Ordinary entries use baseline +1; closers use baseline. Apply the owning contract's offsets for continuations and sections.
- Trailing comments stay with their token/entry, including openers. Standalone comments between entries accompany the following entry.
- Remove only permitted structural gaps; preserve protected content, code/comment order, and contract-defined grouping.

## Joining

- Join only explicitly selected whitespace-only boundaries using their specified separator. Non-whitespace trivia protects separation.
- Apply eligible joins before multiline classification and width decisions. Reconcile required joins and changed baselines after child moves.

## Width

- Apply required placement, indentation, joins, and child normalization before measuring.
- Apply eligible reductions right to left, remeasuring after each; stop when lines fit. This is a behavioral order, not a traversal schedule.
- Accept unavoidable overlength after exhausting agreed reductions.
