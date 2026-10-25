# Common formatting rules

Apply patterns by structural role, preserving the variants below. Detailed cases belong in reviewed tests; terminology belongs in `GLOSSARY.md`.

## Defaults

- **Indentation:** use structural baselines, never authored whitespace columns.
- **Preservation:** retain inline spacing and authored breaks except selected transformations.
- **Protected content:** preserve child interiors, literal contents, documentation, directives, and disabled text. Ordinary-comment indentation may change through agreed shared operations.
- **Hosts:** supported formatting applies across valid hosts unless explicitly excluded. Scope exclusions to their named boundaries.
- **Width:** apply only agreed reductions; accept unavoidable overlength after exhausting them.

Surface conflicts with existing expectations for review.

## Normalize before reducing width

- Apply required placement, eligible joins, and child normalization; reconcile changed baselines before measuring.
- Apply eligible width reductions right to left, remeasuring after each; stop when lines fit. This is a behavioral order, not a traversal schedule.
- Join only selected whitespace-only boundaries using their specified separator. Preserve already-inline spacing. Non-whitespace trivia protects separation; remove permitted structural gaps without crossing barriers or reordering code/comments.

## Baselines and comments

- Attached blocks share the preceding component's structural baseline. Ordinary entries use baseline +1; closers use baseline. Pattern-specific offsets override these defaults.
- Successive breaks add no levels. Distinguish header continuation, entry nesting, and section baselines.
- Trailing comments stay with their token/entry, including openers. Standalone comments between entries accompany the following entry.
- Standalone closing-boundary comments: closer indentation in parameter/argument lists; entry indentation inside braced bodies.
- When moving a standalone ordinary comment, shift subsequent nonblank lines by the first line's visual-column delta, saturating at column zero. Tabs count as `indent_size`; render whole tabs plus space remainders in tab mode. Preserve internal EOLs, blank-line contents, and text after indentation. A zero visual delta preserves interiors even when the exterior indentation style changes.
- Adjacent comments sharing a line inherit that standalone comment's delta; a new line starts an independent sequence. Code-attached trailing comments retain their interiors when code moves. These shifts never apply inside delegated children, documentation, literals, or disabled text.

## Delimited lists

- **Chopped shape:** each entry starts on its own line at opener baseline +1; closer on its own line at baseline. Host owns opener attachment and following exterior placement; children own entry interiors.
- **Parameters/arguments:** chop nonempty multiline or overwidth lists. Count alone is not a trigger. Empty lists, including comment-containing lists, retain authored single-/multiline shape; width does not expand them.
- **Type parameters:** same chopped shape; width chopping is the declaration's final fallback.
- **Attributes:** entries use baseline +1 with absent/inline target. An author-separated target uses +1, entries +2; closer remains at baseline. Preserve target placement; count alone is not a trigger.
- **Gaps:** remove structural gaps without collapsing multiline empty lists. Preserve inter-entry grouping in attribute lists; remove it in parameter, argument, and type-parameter lists.

## Constraint sections

- **Chop when:** preceding header is multiline; clause count >2; any clause start is separated; any clause is multiline; or the eligible width step requires it.
- **Action:** place the whole section below the header, one clause per line at declaration-name baseline +1. Fitting clause interiors remain compact. Final exterior boundary stays host-owned.
- **Compact:** one or two fitting clauses may remain inline. Count clauses, not individual constraints.

## Colon-led blocks

- **Constraint clauses:** multiline shape requires a leading colon with the first constraint beside it; later constraints start on separate continuation lines. A protected first constraint aligns with the colon/later constraints. Individual constraint count is not a trigger.
- **Base lists:** >2 direct base entries triggers chopping. Measure multiline shape from colon through final entry. Accept both colon positions. A fitting one-/two-entry list may stay intact on a leading-colon continuation; preceding-header multiline shape alone does not chop entries.
- **Joining:** leading colon / first entry uses one space when unprotected. A constraint colon is leading only when on a later line than the constrained name. Trailing colons preserve separated operands.
- **Boundary:** no closing delimiter; following exterior trivia stays with its owner.

## Leading parts and guarded operands

All joins below require whitespace-only separation; preserve already-inline spacing.

| Pattern | Joining | Placement and guarded offsets |
| --- | --- | --- |
| Constructor initializer | Leading colon / keyword: one space; `base` or `this` / opener: none | Introduced separation uses leading colon; preserve authored trailing colon. Separated colon, keyword, and protected opener all use declaration baseline +1. |
| Primary-constructor base type | Base type / argument opener: no space | Protected opener uses base-entry baseline +1. Argument interiors follow the list pattern. |
| Method/constructor arrow | Leading arrow / expression: one space; trailing arrow retains separation | Ordinarily accept both placements; introduced separation defaults to trailing arrow. Expanded method constraint section or separated initializer requires leading arrow. Protected expression below leading arrow: arrow baseline +1; after trailing arrow: declaration baseline +1. |

## Declaration headers

- **Baselines:** ordinary continuations use first-header-token baseline +1; constraint sections use declaration-name baseline +1; bodies use first-header-token baseline.
- **Opener joins:** method/constructor name to parameter opener: no space. For generic methods, use the preceding type-parameter child. Apply the same rule to class/struct/record primary-parameter openers. Other list hosts do not inherit opener joining.
- **Preserve:** authored declaration-name / type-parameter-opener separation.
- **Width variants:** methods have a return-type step; constructors an initializer step; classes base-list/primary-base steps. Structs/records map their actual components and legal base entries, omitting inapplicable steps. Child support does not enable unrelated host transformations.

## Braced bodies

- Host places body start. Statements start on separate lines at brace baseline +1; closer uses baseline. Type bodies apply the entry pattern to members through their actual owner.
- Move compact comment-free empty bodies intact. Keep multiline empty bodies multiline.
- Remove beginning/end structural gaps; preserve inter-entry grouping. Gap cleanup stops at directive partitions.
- Comment-only body: keep compact if it fits after required placement/indentation; otherwise move the closer to its own line, even if the comment remains overlong. Keep opener-attached comments attached; never split their text for width.

## Unbraced file entries

- Compilation-unit extern, using, and member starts use level 0 and separate code lines, regardless of width or child shape. Move only the entry's start boundary; supported children resolve their own interiors. Global statements are direct entries; namespace contents remain namespace-owned.
- Place the first assembly/module attribute list below preceding imports. Subsequent lists and the first following member use the attribute exterior pattern, including accepted compact layouts; later members use ordinary entry separation.
- Preserve root ordering, authored code-line separation, exact blank-line counts and whitespace-only lines, including file-header and section gaps. Introduce no section blank lines or joins. Root gaps are not braced-body structural gaps.
- Preserve EOF trivia and final-newline presence, even with an explicit EOL setting. Empty and comment/directive-only files have no entry-placement action. Directives retain their bytes and terminating EOLs; owned boundary EOL normalization does not extend into child interiors or EOF.
- Root placement precedes attribute width decisions. Beyond attribute cooperation, root entries have no width fallback; accept unavoidable overlength after supported child operations.

## Standalone punctuation

- Preserve authored separation; width introduces no punctuation breaks.
- Baselines: declaration start for method/constructor semicolons; entry level for list commas; specifier start +1 for detached explicit-interface dots and following tokens.
- A guarding standalone comment precedes punctuation on its own line at the punctuation's indentation.

## Attribute exterior placement

- **Scope:** lists belonging to one host form one sequence. No count trigger.
- **Split when:** first opener through first following non-attribute token spans lines; non-attribute host content is multiline; or eligible width pressure requires splitting.
- **Action:** separate every subsequent list and the following non-attribute token at host baseline, even if fewer breaks would fit. Preserve first-list start, order, partitioning, and exterior blank-line grouping.
- **Width order:** required normalization; exterior splitting; ordinary host fallbacks; still-overlong list interiors. Remeasure between steps. Exterior splitting may leave interiors compact.
- **Classification:** host multiline span excludes attributes/exterior trivia. Attribute-only changes do not make the remaining header/body multiline.
- **Assembly/module:** following-member interiors do not trigger splitting. Without following code, end the sequence at the final closer; preserve EOF trivia.
- Exterior placement does not enable other unsupported host transformations; attribute interiors remain child-owned.

## Partial separation

For ref types and explicit-interface specifiers, preserve authored partial separation. Width and multiline children introduce no internal breaks; authored code lines never join. Correct owned indentation, gaps, EOLs, and comments. Preserve child interiors; actual shape changes can still affect supported host operations.
