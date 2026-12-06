# Formatter Implementation Notes

Mechanics of the connected-tree engine and shared operations, within the [architecture](architecture.md) constraints. These notes grant no architectural exception; resolve conflicts with the human before dependent implementation.

## Reviewing test-driven architectural changes

Before using a failing helper test to justify architecture changes, check that the test meets the helper's contract and caller responsibilities. Separate formatting defects from internal-query failures. Test whether existing mechanisms suffice before adding state or special-case handling.

## Shared mechanisms

### Internal flat gap table

- **Flat token collection:** tokens are collected iteratively via an explicit stack over `ChildNodesAndTokens()` into a contiguous array, giving $O(N)$ collection and $O(1)$ adjacent-token and gap-index lookup without Roslyn neighbor scans.
- **`Version`-invalidated prediction memos:** the gap table increments a monotonic `Version` integer on every real edit. `WillBeMultiline(node, includeWidth)` memos store `(result, version)` and recompute automatically when `Version` changes so inner nodes never reuse stale pre-wrap positions after an outer `Width reduction`.
- **Fast whitespace-only path and `Protective trivia`:** whitespace-only gaps use a direct fast string path; gaps carrying comments, documentation comments, directives, or disabled text delegate to the protected-trivia handler (`ReformatBoundaryTrivia` policy).
- **Precomputed frozen-gap bitset:** `#pragma warning disable ASCA0001` regions and compile-error nodes (including both bordering gaps) are precomputed once per tree into a frozen-gap bitset enforced centrally by every gap writer.
- **Raw strings:** gaps adjacent to raw-string literal, text, and delimiter tokens stay frozen. `Raw-string indentation` applies via token text overrides in Stage 4 using value-preserving line-ending logic (including the bare-CR + LF zero-indent bailout).

### Structural baselines

- `FormatContext.GetBaseline(part)` resolves **current-layout** indentation by walking `Parent` up the original connected tree and calling each ancestor's `GetChildBaseline(parent, child, context)` (with shared header-token resolution in the engine and guarded control-flow/keyword parentheses in shared formatter helpers). Layout-dependent relations are never cached; only layout-independent shared-beginning hops are, so long left-nested chains resolve in one step.
- For owned placement changes, formatters apply contract-relative offsets for the **target layout** directly through `BoundaryLayout`; `GetChildBaseline` reflects the current gap-table layout rather than predicting unapplied moves. Trace each baseline and offset to its structural source and owning rule.

### Diagnostic ownership and Fix All

- **Rollback attribution:** stages 1 and 2 prepare the whole tree once, recording each node's written gaps; then analysis checks each node's Stage 3 `ReformatLayout` from a gap-table checkpoint. When any gap or token the node wrote in Stage 1, 2, or 3 differs from the source text (a gap reverting to original text is no change), analysis rolls back its Stage 3 layout, reports the node, and skips its subtree; unchanged layouts are kept so descendants see restored breaks. Only outermost changed owners (intersecting `FilterSpan` when provided) are reported.
- **No `FormatAfterChildren` escalation in analysis:** container blank-line reconciliation never escalates a child's expansion onto an enclosing container during analysis, keeping ASCA0001 diagnostics on the smallest meaningful syntax node.
- **Per-document `FixAllProvider`:** document, project, and solution Fix All format each affected document once per invocation and apply its single sorted, non-overlapping `TextChange` batch.

## Shared operations

- **High-level `FormatContext` verbs:** keep the gap table internal to the engine; formatters call syntax-level operations on `FormatContext`:
  - **Queries:** `IsLineLeading`, `GetBaseline`, current multiline state, versioned `WillBeMultiline`, `IsMultilineByDirectParts`, lazy `IsStaticPath`, and shared width helpers (`LinePrefixWidth`, `FollowsNarrowLeftPart`, `StartsOneIndentLevelAfter`, and bounded declaration measurement from the first header token excluding attributes).
  - **Writes:** inline separator writes (Stage 1), whitespace-only joins (Stage 2), and boundary layout writes (Stage 3) reusing `BoundaryLayout` (`Structural`, `Attached`, `BlockStart`, `BetweenStatements`, `Grouped`, `FileEnd`, `BlockEnd`, `EmptyBlock`, `WithCommentIndent`).
- **Boundary trivia:** protected gaps normalize line endings and comment reindentation through the shared boundary-trivia handler (`ReformatBoundaryTrivia` policy). With `end_of_line` set, existing and introduced breaks normalize while keeping directive EOLs exact; otherwise new breaks use the inferred document ending. A moved standalone comment shifts its later lines by its first line's visual delta, stopping at column 0. Apply shared-trivia normalization independently of expansion triggers and fix common trivia rules centrally.
- **Lazy `Static path` classification:** `FormatContext.IsStaticPath` binds via `SemanticModel.GetSymbolInfo` lazily only for `Chain` constructs with at least two hops, avoiding upfront whole-tree semantic classification.
- **Iterative `Binary unit` and `Chain` units:** format `Binary unit` (expressions and patterns) and `Chain` constructs as iterative root-driven units rather than recursive node-by-node descent so deep expressions (`>= 1,000` operands) cannot overflow the stack and chain hop breaks are established before hop argument lists measure their lines.
- **Shared syntax-family helpers:** share recurring logic for delimited comma-separated lists, control-flow statements/headers/bodies, declaration headers/bodies/members, and type declarations across their syntax-class formatters.
- **Multiline classification:** classify a child as multiline through `FormatContext.WillBeMultiline`, never its current span alone. Owners predict from their direct parts (`IsMultilineByDirectParts`) and their own layout triggers; unary operands and colon suffixes report only breaks kept by `Protective trivia`.
- **Direct token and context inspection:** inspect tokens, trivia, spans, and `FormatContext` queries directly rather than serializing syntax with `ToString()`/`ToFullString()` for formatting decisions or change detection. Trivia-insensitive equivalence cannot prove unchanged formatting.

## Width context

Measure the entire relevant line directly from the current gap-table state (after Stage 1 inline spacing and Stage 2 joins): leading indentation, preceding text, current gaps, and trailing text/comments. Equality fits. Tabs count as effective `indent_size` regardless of position or `indent_style`, not tab stops; other characters count as UTF-16 units. Remeasure after owned placement changes and each width reduction.

Measurement context is not edit scope. Use full-line context to select the rightmost eligible reduction while editing only owned boundaries. [Ownership restrictions](architecture.md#ownership) still apply: measurement does not authorize compensating for missing parent placement, including declaration separation.

For declaration-owned decisions (including the 50-character declaration width threshold), bound measurement to the declaration—excluding enclosing-declaration prefixes and following declarations—using bounded header measurement from the first non-attribute header token where the rule measures declaration code width.

Implemented parent-owned placement precedes child formatting in Stage 3. Its absence must not cause extra child wrapping; leave missing parent placement with the parent formatter rather than compensating through ancestor inspection.
