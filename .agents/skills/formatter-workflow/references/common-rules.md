# Common formatting rules

Cross-cutting defaults only. Agents are not allowed to change this file without explicit approval from a human reviewer.

## Defaults

- **Preservation:** retain inline spacing and authored breaks except selected transformations.
- **Protected content:** preserve literal contents, documentation, directives, and disabled text. Ordinary-comment indentation may change through agreed shared operations.
- **Hosts:** format supported syntax kinds in every valid context. An exclusion applies only to the explicitly named part.

## Structural layout

- Use structural baselines, never authored whitespace columns. Successive breaks and guarding trivia add no indentation levels.
- **Indentation inheritance:** a non-leading part inherits its parent's resolved baseline by default. A leading part applies its syntax-defined offset; explicit syntax or attachment rules may select another indentation source.
- **Host-relative continuations:** a separated continuation uses its formatting host's structural baseline +1 by default. Resolve nested hosts' baselines first: a continuation of an already-continued host adds one level to that host's baseline, not to the outermost baseline or authored column. Apply explicit contract offsets where specified.
- **Invisible wrappers:** pass through the structural baseline unchanged and perform no independent formatting. Placement remains with the containing owner; interiors remain with their actual owners. Traversal reaches supported children without a wrapper formatter or diagnostic registration. Apply this rule to kinds explicitly identified as invisible wrappers by their contracts, not merely to unsupported kinds.
- Attached blocks share the preceding component's structural baseline. Ordinary entries use baseline +1; closers use baseline. Apply the owning contract's offsets for continuations and sections.
- **Braced-body placement:** place a braced body below its preceding header when that header or the body is multiline, its contents require expanded layout, or shared comment placement requires separation. The host owns this move. Remove structural header/body gaps and move compact empty braces intact.
- **Compact expansion threshold:** where compact nonempty layouts are permitted, expand with chopping when both the direct-entry count exceeds its threshold and the local construct length exceeds its threshold. Exceeding either threshold alone does not require expansion. Maximum line width is an independent trigger. Preserve authored multiline layouts and chop their entries rather than joining them back.
- Trailing comments stay with their token/entry, including openers. Standalone comments between entries accompany the following entry.
- **Comments before list closers:** standalone ordinary comments inside a delimited list, immediately before its closing delimiter, use one indentation level beyond the closer's structural baseline (**B + 1**), including protected empty lists. They remain attached to the closing token; attachment does not require matching its indentation. The closer stays at **B**. Preserve code-attached trailing-comment interiors, directives, and disabled text.
- Remove only permitted structural gaps; preserve protected content, code/comment order, and contract-defined grouping.
- **Comma-separated lists:** remove blank and whitespace-only lines at owned interior boundaries, including around boundary comments/directives. Select the preceding-entry/comma boundary for [whitespace-only joining](#joining) with no separator. Preserve trailing commas and delegated interiors. Keep authored multiline nonempty lists multiline, with entries on separate lines; empty lists follow their owning contract. This does not remove exterior grouping between distinct lists.
- **Statement/declaration spacing:** between adjacent statements or declarations, require at least one blank line when either entry is multiline or a class declaration. Classes require this separation even when single-line. Other consecutive single-line entries need only a line break; preserve authored larger gaps. Using directives do not require surrounding blank lines, even if multiline. This rule does not introduce gaps at file or container edges; section boundaries retain their own rules.
- **Spacing through trivia:** required entry gaps precede leading-comment groups and follow trailing comments; gaps within a comment group do not satisfy entry separation. For region and conditional groups, retain required gaps outside the group and between active entries and bordering directives. Preserve disabled branches exactly.

## Joining

- Join only explicitly selected whitespace-only boundaries using their specified separator. Non-whitespace trivia protects separation.
- **Empty-list joining:** for a list explicitly selected by its owning contract, join a multiline empty interior with no separator under the whitespace-only rule above. Preserve already-inline spacing. Other list kinds keep their own empty-layout rules.
- Apply eligible joins before multiline classification and width decisions. Reconcile required joins and changed baselines after child moves.

## Width

- Apply required placement, indentation, joins, and child normalization before measuring.
- Apply eligible reductions right to left, remeasuring after each; stop when lines fit. This is a behavioral order, not a traversal schedule.
- Accept unavoidable overlength after exhausting agreed reductions.
