# Common formatting rules

Cross-cutting defaults only. Changes require explicit human-reviewer approval.

## Defaults

- **Preservation:** retain authored breaks except at selected transformations.
- **Line endings:** inserted breaks use the configured `end_of_line`, or the inferred document ending; authored breaks keep their ending unless `end_of_line` is configured. When an inserted break would join an adjacent bare CR into one CRLF, both breaks take the configured or inferred ending.
- **Protected content:** preserve literal contents, documentation, directives, and disabled text. Ordinary comments follow [comments](#comments) and the [shared trivia operations](implementation-notes.md#shared-operations); raw-string indentation follows [raw-string alignment](#structural-layout). A documentation comment moves as one block: every line takes the same new indentation, and the text after it stays verbatim.
- **Hosts:** format supported kinds in every valid context. Exclusions apply only to the named part.
- **Invalid code:** a file with a parser error is not reported or fixed. A node a compile error is reported on stays as written, with the gaps on both sides of it; everything else is formatted.
- **Suppression:** a region where ASCA0001 is disabled by `#pragma warning` stays unchanged, including its boundaries with the code around it; code after the restore is reported and fixed, including the indentation of its first line.

## Structural layout

- Use structural baselines, not authored whitespace columns. Successive breaks and protective trivia add no levels.
- **Indentation inheritance:** non-leading parts inherit their parent's resolved baseline by default. Leading parts apply syntax-defined offsets; explicit syntax/attachment rules may select another source.
- **Host-relative continuations:** separated continuations default to their formatting host's baseline +1. Resolve nested hosts first: continuing an already-continued host adds a level to that host, not the outermost baseline or authored column. Apply explicit contract offsets.
- **Invisible wrappers:** pass the baseline through unchanged, with no independent formatting or diagnostic registration. Containing owners handle placement; traversal invokes supported children's own formatters. Only contract-designated wrappers qualify—not merely unsupported kinds.
- **Introduced lists:** a comma list introduced by a token (the `:` of base lists and constraint clauses) starts separated entries at the introducer's line baseline + 1, whether the introducer leads or ends its line and whether the first entry shares that line. Separated commas and standalone inter-entry comments use the entry level.
- Attached blocks share the preceding component's baseline. Ordinary entries use baseline +1; closers use baseline. Apply contract offsets for continuations/sections.
- **Braced-body placement:** the host moves a braced body below its header when either is multiline, contents require expansion, or shared comment placement requires separation. Remove structural header/body gaps; move compact empty braces intact.
- **Sibling clauses:** a statement's continuation clauses (`catch`/`finally`, `else`) stay inline or start a line at the statement's baseline. Remove gaps before them; standalone comments before a clause use that baseline. The statement owns this placement and its separation triggers; clause interiors stay with their owners.
- **Control-flow bodies:** embedded-statement bodies of control-flow statements and clauses (`if`, `else`, loops) are always chopped: braced bodies start a line at the statement baseline, other statements at baseline + 1. `catch` and `finally` blocks are likewise always chopped, starting a line at the clause baseline, even when compact (`{ }`); a try statement is therefore always multiline. Remove gaps before them. Never insert or remove braces.
- **Control-flow parentheses:** applies to every control-flow statement/clause keyword and its `(` (`if`, `while`, `for`, `foreach`, `switch`, `using`, `lock`, `catch`, …). A whitespace-only keyword/`(` break joins with one space. Preserve authored breaks after `(` and before `)`: a separated control-flow header uses baseline + 1, a separated `)` the statement baseline. A multiline header puts `)` on its own line and also starts a line after `(`, unless it starts exactly one indentation level (`indent_size`) after its line's first code, so its continuation lines at baseline + 1 align with it: `if (` stays with `indent_size = 4`; `else if (`, `switch (` and `while (` break. Separately, an over-width `(` line breaks after `(` and before `)` unless the header follows a [narrow left part](#width) (`if (`). Width never breaks inside the header.
- **Raw-string alignment:** a multiline raw string's closing `"""` starts at its opener's column when the opener leads its line, otherwise at the opener line's baseline + 1. Only line indentation changes: content lines move by the closer's shift, keeping their indentation relative to it, while text, line breaks and the value stay unchanged. Whitespace-only lines no longer than the closer's old indentation become empty, or keep the new indentation where an empty line would join a bare CR and LF into one break. If indentation alone cannot keep the string unchanged (that join at zero target indentation), leave the string as written. Misalignment triggers the shift even when the opener does not move. Applies to plain, `u8` and interpolated raw strings; in interpolated ones, lines that start inside an interpolation keep Interpolation's rules. Content lines stay unavoidable width.
- **Guarded control-flow parentheses:** protective trivia between the keyword and `(` keeps `(` on its own line at the statement baseline + 1; the parentheses use that level as their baseline, so a separated `)` also uses baseline + 1 and a separated header baseline + 2. A multiline header then also starts a line after `(`. Bodies and following parts keep their statement-relative placement.

  ```csharp
  while // keep
      (
          a
          && b
      )
      M();
  ```

- **Keyword-operand parentheses:** applies to expression keywords followed by parenthesized contents (`unsafe`, `checked`, `unchecked`, `sizeof`, `typeof`, `default`, `__makeref`, `__reftype`, `__refvalue`). A whitespace-only keyword/`(` break joins with the inline separator: one space after `unsafe`, none otherwise. Protective trivia keeps `(` on its own line at the expression baseline + 1, and the parentheses use that level as their baseline. When the contents will be multiline or an authored break follows `(` or precedes `)`, the contents start their own line at baseline + 1 and `)` its own line at baseline; structural gaps are removed and standalone comments before `)` use baseline + 1. Multiple entries (`__refvalue(r, T)`) follow comma-separated lists. Otherwise the parentheses stay compact. Width never breaks them; hosts place the keyword and the contents keep their interiors.

- **Statement labels:** each label of a chain (a label and the labels directly after it) starts its own line at its statement's baseline − 1, never below 0; the host (block, switch section, top-level statements) places it. The labeled statement always starts its own line at the statement baseline, so a break follows every label. Placement never depends on label width.
- **Method-like bodies:** methods, constructors and destructors share body and arrow-clause placement. Braced bodies follow braced-body placement. An arrow clause keeps its authored position unless a host separation trigger applies; a compact over-width clause moves intact to the header baseline + 1 before header width reductions. Clause interiors stay with ArrowExpressionClause.
- **Compact expansion threshold:** where compact nonempty layout is allowed, the owning contract selects a syntax-width limit, a direct-entry-count limit, or a combination of them; chop when that selection is met. Maximum line width triggers independently unless the owning contract excludes it. Preserve authored multiline layouts and chop entries rather than join them back.
- Remove only permitted structural gaps; preserve protected content, code/comment order, and contract-defined grouping.
- **Comma-separated lists:** remove blank/whitespace-only lines at owned interior boundaries, including around boundary comments/directives. [Join](#joining) preceding-entry/comma boundaries with no separator. Preserve trailing commas, child interiors, and exterior grouping between lists. Keep authored multiline nonempty lists multiline, one entry per line; empty lists follow their contract. A list is authored multiline when a break remains after the Join stage: at an owned boundary, or inside an entry that will be multiline.
- **Statement/declaration spacing:** adjacent entries need at least one blank line when either is multiline, a class declaration—even a single-line class—or a `using` / `await using` local declaration, except between two consecutive single-line `using` / `await using` local declarations. Other consecutive single-line entries need only a line break; preserve larger authored gaps. Using directives need no surrounding blank lines, even if multiline. Add no file/container-edge gaps; section boundaries keep their own rules.
- **Attribute gaps:** remove blank and whitespace-only lines between a declaration's attribute lists and between the last list and the declaration. Comments between them stay, with no blank lines around them.
- **Spacing through trivia:** required gaps precede leading-comment groups and follow trailing comments; gaps inside comment groups do not count. For region/conditional groups, retain required gaps outside groups and between active entries and bordering directives. Preserve disabled branches exactly.

## Comments

- Trailing comments stay with their token/entry, including openers. Standalone inter-entry comments accompany the next entry.
- **Comments before list closers:** standalone ordinary comments immediately before a delimited list's closer use **B + 1**, where **B** is the closer's structural baseline, even in protected empty lists. The closer stays at **B**. Comments remain attached to the closing token without sharing its indentation. Preserve code-attached trailing-comment interiors, directives, and disabled text.

## Inline spacing

- **Scope:** the smallest node containing both tokens owns the gap and sets it with the shared helper.
- **Eligibility:** both tokens on one line, gap whitespace only. Cross-line and protected gaps stay; never join.
- **Separator:** none or one space, as Roslyn's default C# formatter (no options). Not configurable.
- **Order:** first. Joins, multiline classification, alignment and width use the normalized gaps.
- **Joins:** a join's separator equals the inline separator for that gap.

## Joining

- Join explicitly selected whitespace-only boundaries with their specified separator. Non-whitespace trivia protects separation.
- **Lone leading `=` / assignment operator:** one with code after it on its line is an author choice; one alone on its line joins the preceding part with one space when that boundary is whitespace-only, otherwise the following value. It stays alone only between two protective comments. Applies to assignment operators and every `=` / value boundary.
- **Unary operands:** a whitespace-only break between a unary operand and its operator joins with the inline separator. Operators: prefix and postfix operators, casts, `ref`, range `..`, `not`, relational and `var` patterns, slice `..`, and a declaration type before its designation. Protective trivia keeps the operand separated at the construct's baseline + 1. Width never breaks them. A `throw` expression instead follows the throw statement: authored separation stays, with the value at baseline + 1.
- **Colon suffixes:** a whitespace-only break before the `:` ending a name colon, attribute target or statement label joins with no separator. Protective trivia keeps `:` on its own line at the name's baseline + 1. The gap after `:` belongs to the parent.
- **Named-argument values:** a named argument's value that will be multiline and shares the `name:` line moves below it to the argument baseline + 1, intact, as a multiline value moves below a trailing `=`. A `ref`/`in`/`out` modifier is short and never splits from its value; with a name, it moves with the value. Property-pattern subpatterns are conditions and keep their pattern on the colon line.
- **Declaration list openers:** in every declaration with a type-parameter or parameter list, a whitespace-only break before the type-parameter `<` (after the name, or `extension`) or the parameter `(` joins with no separator. Protective trivia keeps the opener on its own line at the header continuation baseline.
- **Empty-list joining:** join multiline empty interiors with no separator only where the owning contract selects them and the whitespace-only rule permits. Preserve already-inline spacing; other kinds retain their empty-layout rules.
- Join before multiline classification and width decisions. Layout reads only the joined tree: a break any Join removed never triggers multiline layout, and layout never joins. Reconcile changed baselines after child moves.

## Width

- Apply required placement, indentation, joins, and child normalization before measuring.
- Apply eligible reductions right to left, one at a time, remeasuring after each; stop when lines fit. This is a behavioral order, not a traversal schedule.
- **Header parts:** a declaration header wraps for width by moving whole parts to its continuation baseline, right to left, one part per step while that part's line is still overlong: name component, then type, then keywords and modifiers. A `ref`/`scoped` type moves as one part; while its own line is still overlong, its owner then moves its parts right to left (the type after `scoped`, the underlying type, then `readonly` below `ref`). The first header part never moves. Width alone never breaks inside other parts.
- **Narrow left part:** wherever a part may move to its continuation baseline, it stays when the code before it on its line is the host's first part and its syntax width is not more than one indentation level (`indent_size`), since moving gains no width: `ref int`, `long Name`, `ref readonly` leading a ref local. After `public` / `ref`, `readonly` may still move, since `ref` does not start the host. A multiline following part still moves when a later line returns to its baseline (a closer or a chopped operator or hop line), including one that will become multiline through its own width reductions, so those lines align with its start: `ref` / `Dictionary<` … `>`. A pattern that ends its host stays when it is multiline only through deeper continuation lines (`o is string // keep` / `s`) or is delimited so its closer returns to the line's baseline (`o is {` … `}`). Child-owned reductions, such as list chopping, keep their own contracts.
- **Declaration width threshold:** declarations apply attribute separation while a declaration line's code, excluding indentation, is longer than 50; constraint-section placement applies when the constraint section itself (`where` through its last constraint) is longer than 50, and base-list placement on class, struct, record, union and interface declarations applies when the base list itself (`:` through its last entry) is longer than 50. They use the same order, one step at a time, starting with attribute separation; exactly 50 fits. Empty type-declaration bodies (`{ }`), names, and keyword moves use only the maximum line width. Child constructs use their own width contracts.
- **Clause and base-list width:** a single-line type-parameter constraint clause or a base list with multiple entries chops when its syntax width exceeds 50, independently of maximum line width. Measure the clause from `where` through its last constraint and the base list from `:` through its last entry. Chopping preserves constraint and base-entry interiors, including base-constructor arguments.
- Accept unavoidable overlength after exhausting agreed reductions.
