# Bodies And Containers

Apply [foundation](foundation.md), [attachment and comments](attachment-and-delimiters.md), and the [all-host default](foundation.md#all-host-default). Distinguish parent-owned body placement from brace/entry layout; moving an entry changes only its start boundary, never all descendant indentation.

## Container Profiles

| Profile | Owned boundaries | Baseline and scope |
| --- | --- | --- |
| Statement block (`Block`) | `{`, direct statement starts, `}`, and intervening trivia; parent owns placement of the block start | Resolved structural brace level B; internal rules apply in every valid context, even through otherwise unformatted parents |
| Braced type body | Type declaration owns `{`, direct authored member starts, `}`, and intervening trivia; there is no `Block` child | B = declaration baseline D under [declarations](declarations.md); class, struct, record-class, and record-struct variants |
| Compilation unit | Direct extern-alias starts, using starts, first assembly/module attribute-list start, member starts, and entry-boundary trivia | Level 0; unbraced root, with distinct grouping and EOF rules below |

Statement interiors, type-member interiors, and root-entry interiors remain delegated. List entries are direct children. Apply entry placement uniformly, without a whitelist of child formatters; independently supported descendants still format through their own operations. A source-parsed direct method/constructor body has no valid block attributes; invalid attributed bodies retain the compiling-source safety boundary. Semicolon-only declarations have no body to format.

## Parent-Owned Body Placement

This variant applies to methods, constructors, and the type declarations in [declarations](declarations.md). Other parents acquire block-interior layout, not these parent-boundary transformations.

Place `{` below the header at D when the normalized header is multiline, the body is multiline, the body contains direct statements/members, an included multiline/boundary comment requires separation, or the eligible body-width step requires it. Evaluate width after required exterior attribute splitting and remeasurement. Preserve an already-separated body. Remove structural gaps between header and body while preserving comments and directives.

A compact comment-free empty `{ }` or `{}` moves intact and remains compact. A body with authored separate brace lines does not collapse. A trailing multiline comment after `}` does not itself move or expand the body; its text still participates in relevant width. Header and body multiline spans and exclusions follow [declarations](declarations.md#header-spans-and-baselines).

For method/constructor expression bodies, apply the [arrow variant](leading-parts.md) instead of braced-body placement. The declaration places the clause; the clause owns its arrow/expression boundary and expression start. Reconcile its required leading/trailing placement after constraint-section or constructor-initializer changes before further width decisions. Expression interiors remain delegated.

## Braced Entry Layout

Apply to both braced profiles, substituting statement or authored member for **entry**:

- Every direct entry starts on its own code line at B + 1, and an entry-bearing body's `}` starts on its own code line at B. An entry sharing `{`'s line is a violation even if `}` is already on another line. Parent placement of `{` remains separate.
- Entry identity determines its first token: a labeled statement starts at its first label identifier, an attributed declaration/local function at its first `[`, an empty statement at `;`, and a direct nested block at `{`. Empty statements count as entries. All direct member kinds receive the same start placement; synthesized members do not count.
- A direct nested block is itself a statement and receives that entry-start baseline. Its own operation owns its closer and interior. Method/constructor body braces retain D regardless of header wrapping, constraints, initializer placement, or child closer lines.
- Compact comment-free empty bodies remain compact inline or on their own line. Authored multiline empty bodies remain multiline; after allowed structural-gap cleanup, empty brace lines are adjacent unless preserved trivia intervenes.
- A comment-only body with braces on different physical lines is multiline. Multiline internal comments require `}` below their final line. Comments attached to `{` remain attached with exact interiors; standalone interior comments use B + 1, including immediately before `}` and in otherwise empty bodies.
- Incorrect owned indentation, configured EOLs, structural gaps, and comment placement independently require correction. Preserve inline spacing and authored code-line boundaries; no braced boundary opts into joining.

### Comment-only width

A single-line comment-only body may remain compact when its relevant current full line fits. Apply available parent placement and structural indentation first. If the line remains overlong, place `}` on its own line at B, even when the remaining comment line cannot fit. Keep opening-brace-attached comments, their sequence, spacing, and exact interiors together; do not split comment text or sequences for width.

Comment-free compact empty bodies retain their protection. Once the closing-brace step is exhausted, preserve unavoidable overlength without further diagnostics; never collapse an already multiline body. Use [full-line measurement and stopping](foundation.md#trigger-model), including applicable suffixes and normalized indentation, within the owning measurement context. Missing parent formatting and neighboring declarations do not authorize compensating block breaks. Parent relocation may satisfy width without expanding the comment-only body; compose the two decisions in one fix without ineffective earlier header wrapping.

### Grouping and directive partitions

Remove blank/whitespace-only structural lines after `{` before the first entry and after the last entry before `}`. Remove such beginning/end gaps around boundary comments, retaining comment order. Preserve the exact number of blank lines between direct entries, including their placement around inter-entry comment sequences; standalone comments within a group gap do not create new structural edges. Impose no minimum separation by member kind. Preserve the whitespace contents of retained grouping lines.

A directive partitions a boundary trivia sequence. Remove the brace-adjacent gap on the brace's side of that directive; preserve gaps on the other side rather than reaching through `#region`/`#endregion` to clean the region interior merely because it contains the first/last entry. Preserve internal entry-group gaps around directive sections. Apply this partition rule also to empty/comment-only bodies.

Apply shared [comment ownership](attachment-and-delimiters.md#comment-ownership), [standalone comment indentation](foundation.md#standalone-comment-indentation), and [directive preservation](foundation.md#comments-and-directives). Same-line comments remain with their preceding token/entry; a multiline comment after `{` stays there with following code below it. Standalone final interior comments stay at entry indentation, not the closer's level. Documentation, disabled text, directive bytes and terminating EOLs, and delegated literal/comment interiors remain protected. Normalize configured EOLs only at owned boundaries; introduced broken lines have no trailing whitespace.

## Unbraced Root Entries

Apply the same direct-entry start pattern at level 0 to `CompilationUnit.Externs`, `Usings`, and `Members`, with the following root-specific parameters. The compilation unit owns no child keywords, aliases, semicolons, braces, header, separators, or body terminator.

| Boundary | Required placement |
| --- | --- |
| Each extern alias and using directive, including `global`, static, and alias forms | Own code line at level 0; separate successive directives and following attributes/members without adding an empty line for a section transition |
| Each member after a previous member or import | Own code line at level 0; an attributed declaration starts at its first `[` |
| First assembly/module attribute list after imports | Own code line at level 0 |
| Subsequent assembly/module lists and final-list / first-member boundary | [Attribute sequence](sequences.md) with H = 0; retain accepted short inline final-list/first-member layouts rather than unconditionally separating that first member |

Regular-source members include block/file-scoped namespaces, classes, structs, interfaces, enums, delegates, both record kinds, and `GlobalStatement`; valid script members use the same entry rule. A `GlobalStatement` is a direct wrapper: place its first token without inspecting or rewriting the wrapped statement interior. Imports/types inside namespaces, including file-scoped namespaces, belong to those namespaces. The root does not simulate their missing boundaries. Directives and comments are trivia, not entries.

Preserve order, attribute partitioning, and authored code-line separation. Root boundaries do not join. Apply assembly/module attribute sequence/following-token triggers under their owning contract: preceding import lines and unrelated member-interior breaks do not independently split that sequence. Without following members the sequence ends at its final `]`; EOF remains protected.

### Root grouping and file edges

Preserve exact counts and placement of blank/whitespace-only lines at every root-owned boundary: between directives, sections, and members; around comments/directives; before first content; and after last content. Preserve file-header spacing. Required code-line separation introduces no empty line. Braced-body beginning/end gap cleanup does not transfer to the root.

At entry boundaries, standalone leading ordinary comments use level 0 under shared comment indentation; same-line trailing comments stay with the preceding entry, with following code below them where required. Preserve documentation interiors, comment order, directive bytes/EOLs, and disabled text. Do not sort imports or move entries across directives.

Preserve `EndOfFileToken` and EOF trivia, including final standalone comments, existing final newline, and absence of a final newline. EOF is not a closing delimiter and has no comment-relocation or gap-cleanup rule. Preserved EOF trivia is not a configured-EOL normalization target. Empty, whitespace-only, and comment/directive-only files have no entry-placement transformation.

### Root processing and stopping

Correct required starts, level-0 indentation, owned comment placement, and configured entry-boundary EOLs before child width decisions. Same-line entries violate placement independently of width, count, or child multiline shape. Apply attribute exterior/interior cooperation after available root placement, reconcile actual changes and baselines, then visit independently supported children.

Beyond contracted attribute operations, the root has no width fallback. Child owners decide their own normalization and width; no root operation splits directive names, aliases, declarations, or wrapped statements. Preserve exhausted overlength without ineffective diagnostics. Root/child composition must converge in one fix and remain stable on the next pass.

## Coverage

Apply the [global test contract](test-contract.md); all conditional categories apply. Require one-fix composition and second-pass stability, distinguishing owner-only boundary changes from composed child formatting. For the root, nested/mixed coverage concerns descendants inside entries, not nested compilation units.
