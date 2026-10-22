# Attachment And Delimiters

## Role Model

Use the [glossary's host, attached block, and leading part](../../../GLOSSARY.md#blocks-and-their-parts) roles. Hosts own outer placement; the relevant pattern establishes structural baselines. Declaration hosts place [constraint sections](constraint-sections.md) and [attribute sequences](sequences.md) independently of their broader formatting.

### Attached blocks

Each delimited `(...)`, `[...]`, `{...}`, or `<...>` region is a layout block. A region attached to an identifier or expression remains part of it across line breaks; an identifier followed by successive call/access blocks remains one attached form. Splitting does not turn an attached region into a separate body.

The [list profiles](delimited-lists.md) own internal entry and closing-delimiter layout. The host owns the opener's outer placement, including explicitly selected joins. Resolve the attached opener's baseline from its preceding component's structural start, not the source column or the last line of a multiline closer. Recalculate after actual attachment or placement changes.

Compact empty interiors move intact; authored multiline empties follow their profile without automatic collapse. A single multiline entry makes its containing list multiline. Braced body interiors use the distinct [body profile](bodies-and-containers.md).

### Leading parts

Leading parts belong to the block they introduce, rather than forming independent bodies. `await`, `return`, and `yield return`, including combined `return await`, stay in that block's beginning: multiline formatting introduces neither a break after them nor a separate indentation level for the following expression.

Assignments, arrows, initializer/base/constraint colons, `throw`, `new`, spread `..`, ref/in/out prefixes, and unary prefixes map their exact boundaries through the applicable pattern. Leading-part terminology alone does not authorize a new join or placement rule.

Preserve authored leading/trailing placement where accepted. [Leading-part profiles](leading-parts.md) and [sequences](sequences.md) define required positions and formatter-introduced defaults. A trailing arrow, initializer colon, or base-list colon does not join a separated operand. Joining uses the [foundation's whitespace-only operation](foundation.md#whitespace-only-boundary-joining).

## Guarded Boundaries

At an eligible joining boundary, any non-whitespace trivia protects separation. Preserve code/comment order and attachment. Apply comment placement even if following code currently shares a multiline guard's final line. Guarding trivia adds no indentation level: use the following component's pattern baseline. In particular, a protected expression below a leading arrow gains a level; a constructor-initializer keyword remains at the flat initializer continuation level.

## Comment Ownership

- Same-line trailing comments stay with their preceding token or entry, including opening delimiters and the last entry. Preserve their spacing and exact interiors.
- Standalone comments before/between entries accompany the following entry. Opening-delimiter trailing ownership takes precedence over this association.
- A standalone comment guarding standalone punctuation precedes it on its own line at the punctuation's required baseline. Preserve comment/token order and code-line separation. A following entry still starts separately where the expanded profile requires it.
- A leading comment precedes its following construct. If its final line also contains that construct's first token, place the construct below the comment at its structural baseline. Preserve comment text and exterior grouping; this correction is independent of the construct's multiline classification.
- A multiline ordinary comment trailing code requires following code below the intervening comment sequence's final line, at that code's required baseline. Preserve same-line comment grouping. A single-line block comment alone does not force separation.
- Standalone comments after the last list entry attach to the closing delimiter, immediately before it on their own line at the closer's baseline. Braced-body comments instead remain at entry indentation, including before `}`.

Apply [standalone-comment indentation](foundation.md#standalone-comment-indentation) and the relevant boundary's grouping policy. Comments and blank lines add no indentation levels; directives and disabled text retain the [foundation's exact preservation](foundation.md#comments-and-directives).
