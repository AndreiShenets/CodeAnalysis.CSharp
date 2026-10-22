# Leading Parts And Attachment Variants

Apply [foundation](foundation.md) and [attachment and delimiters](attachment-and-delimiters.md) for general leading-part roles, joining mechanics, indentation, preservation, and guarded boundaries. The variants below select owned boundaries and placement; they do not transfer child interiors to their enclosing owner.

## Expression-Body Arrows

This contextual profile applies only to `ArrowExpressionClause` in method and constructor declarations, including static constructors. Other arrow hosts do not acquire it from the all-host constraint-section contract. The clause owns `=>` / expression start and its boundary trivia. The declaration owns header / clause placement and the following semicolon; a semicolon-only constructor has no arrow clause.

Let **D** be the declaration header's first non-attribute token's structural level: first modifier or the unmodified header start, not a continued name, constraint, or initializer.

| Placement | Required level and joining |
| --- | --- |
| Leading arrow below header | Arrow at D +1; whitespace-only separated expression joins with one space |
| Expression separated behind a guarded leading arrow | Expression at D +2 |
| Trailing arrow with separated expression | Expression at D +1; no arrow / expression joining |
| Expression sharing arrow line | No additional indentation level |

An inline body is accepted when header/expression are single-line, no included multiline comment requires expansion, and relevant width fits. Preserve authored leading/trailing arrow choices except for these required declaration-owned leading-arrow placements:

- After an expanded method constraint section.
- After a separated constructor initializer: either a leading colon or a trailing colon whose keyword is below the signature.
- Below a multiline comment trailing the header.

A multiline header, multiline expression, included multiline comment, or eligible width trigger requires the expression below the header. Otherwise, a newly introduced expression break defaults to a trailing arrow; an already-leading arrow remains leading. A same-line arrow/expression pair moves together. Reapply eligible leading-arrow joining after actual moves, including when a previously trailing arrow becomes leading; behind a guard use D +2. A single-line comment has no presence-only expansion trigger.

For multiline classification, include comments between arrow and declaration semicolon. Exclude trivia after the semicolon from multiline triggers, even attached multiline comments; suffix text still contributes to relevant full-line width. Attributes, documentation, and exterior standalone comments do not enter header/body multiline classification. Evaluate width-only body placement after [attribute exterior splitting and remeasurement](sequences.md#attribute-width-order).

Apply shared gap/comment rules at arrow / expression. Comments after the arrow remain after it when it moves; never move them across the arrow. A multiline trailing comment requires following expression code below its final line at the table's level. Standalone comments accompany the expression at that level; a leading comment sharing the arrow's line precedes the arrow on its own line. Preserve mixed same-line comment sequences and semicolon ownership.

Reconcile clause placement, joining, and expression baseline after each actual parent step before further width. A later initializer/parameter move can require a leading arrow even if an earlier body step accepted a trailing one. Header/body width steps and semicolon placement remain under [declarations](declarations.md).

## Constructor Initializers

Apply the same profile to `BaseConstructorInitializer` and `ThisConstructorInitializer`, preserving target keyword and arguments.

| Boundary | Owner |
| --- | --- |
| Signature / initializer colon; initializer / body or semicolon | Constructor declaration |
| Colon / keyword; keyword / argument opener | Initializer |
| Argument interior/separators/closer | [Argument list](delimited-lists.md) |

A short single-line initializer may remain inline on a single-line signature. Preserve an authored leading colon or a trailing colon with its keyword already below the signature. Constructor-owned placement requires the keyword below the signature when that signature or initializer is multiline, width reaches initializer placement, or a boundary comment requires separation. Newly introduced separation defaults to a leading colon.

Before shape/width decisions, and after required moves, join a **leading** colon / separated keyword with one space and keyword / separated argument opener with no space at eligible whitespace-only boundaries. A trailing colon never joins a separated keyword. The initializer's multiline span runs from colon through argument-list closer after joining; arguments/comments/literals within that span count.

Let **D** be the constructor declaration baseline. Separately placed colon, keyword, and protected detached argument opener all use **D +1**: this is a flat component sequence, not nested continuations. An attached opener uses the keyword's structural start level. An inline keyword inherits the resolved header-component level; a keyword below the signature uses D +1. Recalculate argument-list B after actual movement or joining.

Same-line comments remain after their colon/keyword; standalone comments precede the following component at its level. Comments before the colon belong to the constructor; comments after it belong to the initializer and do not cross it to enable a join. Argument-opener comments belong to the argument list.

Width never introduces keyword / opener separation. Request argument chopping only after eligible constructor-owned body and initializer placement steps under [declarations](declarations.md); then reconcile resulting required body/arrow placement before earlier fallbacks. Either separated-initializer form requires the [leading-arrow profile](#expression-body-arrows); body and semicolon edits remain constructor-owned.

## Primary-Base Attachment

Apply to every valid `PrimaryConstructorBaseType` in classes and record classes. The base list places the whole entry. The entry owns only type / argument-opener joining, placement, and trivia; type interiors, argument interiors, and following commas/exterior code retain their respective owners.

Join a whitespace-only separated type / `(` boundary with **no space** before classification/width and after actual movement. Let **E** be the base-list-established structural start of the entry's type. An attached opener uses **E**, even when the type's final token is on a descendant continuation line. A protected detached opener uses **E +1**, unlike the initializer's flat component baseline. Recalculate argument-list B after actual attachment/entry changes. Standalone boundary comments precede the opener at its level; trailing comments remain with the type.

Width/count never introduces a type / opener split or a delegated type-name split. The [argument-list delimiter span](delimited-lists.md#triggers-and-measurement), not multiline header/base-entry shape or protected opener detachment, decides required argument chopping.

Apply [base width order](sequences.md#base-width-order): request a nonempty argument-list width step through this entry only after earlier declaration/base steps and before later primary-parameter/name/type-parameter fallbacks. Normalize required type/argument children first, reconcile actual entry/parent changes, and reapply attachment before further width. [Value arguments precede supplied type arguments](delimited-lists.md#supplied-type-width-order) in a generic base type. Earlier sufficient steps leave later lists compact.

## Generic-Name Attachment

Apply to generic type and method names in every valid ordinary-code context, including through otherwise unformatted parents, subject to [protected using/documentation contexts](delimited-lists.md#scope-and-profiles). The enclosing owner places the whole name and following exterior code; `GenericName` owns identifier / `<`, and [supplied-type lists](delimited-lists.md) own their interiors.

Join a whitespace-only separated identifier / `<` boundary with **no space** before classification/width and after actual movement. Let **N** be the name's expected structural start level: an inline name shares the code-leading structural level of its starting line; a line-leading name uses the enclosing owner's established level. An attached `<` uses **N**. A protected detached `<` uses **N +1**, even when the name already occupies a declaration continuation. This internal continuation differs from a detached declaration type-parameter component.

Trailing comments remain with the identifier; standalone boundary comments precede the opener at its level. Shared comment placement can separate code initially sharing a multiline guard's final line. No width or multiline-child trigger introduces identifier / opener separation; the generic name has no width fallback. Resolve actual attachment before child decisions and reconcile actual shape changes with enclosing owners under [supplied-type width order](delimited-lists.md#supplied-type-width-order).

## Partial Separation

Ref types and explicit-interface specifiers preserve authored **partial** separation rather than expanding every direct part when one is multiline. Correct owned indentation, structural gaps, comments, and EOLs, retaining final code-line separation. Neither profile joins code lines or adds a break for width alone; multiline delegated interiors do not independently introduce a boundary break. Shared comment-required separation changes only the affected boundary, not every part.

### Ref types

Apply `RefType` internal rules in every valid host: method/local-function/delegate returns, property/indexer types, explicit lambda returns, ref fields/locals (including `for` initializers), and `foreach` types, including inside `scoped` wrappers. Parameter modifiers, function-pointer modifiers, ref expressions, and `ref struct` modifiers are different syntax.

The parent owns whole-`ref` placement and all following exterior code. Ref type owns `ref` / optional `readonly` and last keyword / underlying type start. The underlying type interior remains delegated.

Line-leading `readonly` and type starts use the **host's ordinary continuation level**, not one level beyond the current `ref`. Thus they use host baseline +1 when `ref` starts the host or follows inline host text, and align with `ref` when it already occupies that continuation. A `scoped` wrapper adds no level; nested hosts establish their own baselines. Recalculate this level after parent movement.

Preserve every authored internal break combination, including partial separation. Standalone boundary comments accompany the following part at the same continuation level; trailing keyword comments retain ownership. A multiline trailing comment places only the following part below its final line. Width supplies no internal split, including after indentation correction; a parent may move the whole ref type under its own contract.

### Explicit-interface specifiers

Apply in every valid host, including without broader host formatting:

| Host | Following direct host token |
| --- | --- |
| Method, property, event | Identifier |
| Indexer | `this` |
| Operator, conversion operator | `operator` |

The host places the whole specifier. Name interiors (including qualified dots/generic names/type arguments) remain delegated. The specifier owns name / terminal dot; the host owns terminal dot / following token under this scoped contract, not other header/body boundaries.

Let **B** be the structural level of code leading the specifier's first source line after available host placement. An inline specifier shares that level; a line-leading specifier uses the host-established level. A separately placed terminal dot and a separately placed following host token each use **B +1**, independently; if both separate, they align. Name-descendant continuations/closers and comments/directives do not reset B.

Preserve each boundary's inline/separated state independently, except shared comment placement can require separation. Standalone dot guards and following-token comments use B +1. A multiline name does not itself separate the dot or following token; width supplies neither fallback. Other host components and exterior trivia retain their owners.

For methods, whole-name-component movement keeps an initially inline specifier/identifier pair together and preserves authored separation. Recalculate B after movement, then normalize separated dot/identifier at B +1. Attached parameter/type-parameter lists inherit the identifier's resulting level, not qualifier start or descendant closer; detached lists retain their host-owned levels. Reconcile applicable host attributes, constraint section, body/arrow, joining, and child baselines after actual changes before further width decisions under [declarations](declarations.md).

## Coverage Obligations

Apply the [global test contract](test-contract.md), including its boundary matrix; all conditional categories apply. Require kind-only preservation and composed one-fix/second-pass stability, with independent and parent-requested agreement.
