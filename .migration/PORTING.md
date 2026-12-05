# Porting legacy syntax owners to staged-engine formatters

Temporary guide for issue #568. Deleted before the PR merges.

## Goal

Each supported syntax class gets one stateless singleton `SyntaxFormatter<TNode>` in
`src/CodeAnalysis.CSharp/Formatting/Syntax/<Class>Formatter.cs`. It replaces the legacy
`src/CodeAnalysis.CSharp/Extensions/<Class>SyntaxExtensions.cs`, its `Visit*` method in
`StructuralHonestySyntaxRewriter.cs`, its arm in `Extensions/MultilinePredictionExtensions.cs` and
`Extensions/InlineSpacingExtensions.cs` (`PredictInlineSeparator`), and the arms of
`StructuralHonestyIndentationWalker.GetStructuralRelation` (lines 710–1496) whose parent is that class.

Behavior must match the legacy engine exactly. The existing tests are the oracle. Do not edit tests or legacy files.

## Read first

- `src/CodeAnalysis.CSharp/Formatting/Engine/*.cs`: gap table, `FormatContext` (partials: Lines, Width,
  Multiline, Baseline, Writes), `SyntaxFormatter`, `StagedFormatter` (pipeline), `FormatterRegistry`.
- `src/CodeAnalysis.CSharp/Formatting/Syntax/BlockFormatter.cs`: reference port of `BlockSyntaxExtensions.cs`.
- `src/CodeAnalysis.CSharp/Formatting/Syntax/Shared/*.cs`: shared helpers already ported (see table below).
- `src/CodeAnalysis.CSharp/BoundaryLayout.cs`: layouts are unchanged; use them as before.

## Pipeline

1. Stage 1: `NormalizeInlineSpacing` on every formatted node, top-down.
2. Stage 2: `Join` (leave the default no-op; legacy joins stay inside `ReformatLayout`).
3. Stage 3: top-down; `ReformatLayout` before children, children right to left, then `FormatAfterChildren`
   (default re-runs `ReformatLayout`, matching legacy `VisitTwice`). Analysis skips `FormatAfterChildren`.

All reads see the current layout: there is no `node`/`result` snapshot pair. Legacy code that reads `node` (the
pre-edit state) after writing `result` must capture those values before the writes.

## API mapping

| Legacy | New |
|---|---|
| `indentationWalker.GetIndentCount(part)` | `context.GetBaseline(part)` |
| `indentationWalker.GetLeadingTriviaIndentCount(part)` | `context.GetLeadingTriviaBaseline(part)` |
| `indentationWalker.IsLeading(part)` / `part.IsLeading(ct)` | `context.IsLeading(part)` (strict: only whitespace after the last break) |
| walker `IsFirstCodeOnLine(part)` | `context.IsLineLeading(part)` |
| walker `GetLineLeadingToken(token)` | `context.GetLineLeadingToken(token)` |
| `a.Span.ConnectsOnTheSameLineWith(b.Span, tree, ct)` | `context.OnSameLine(a, b)` |
| `span.IsMultiline(tree, ct)` / `node.HasMultilineSpan(ct)` | `context.IsMultiline(part)` or `context.SpansLines(first, last)` |
| `x.StaysSeparatedFrom(y, ct)` / `t.KeepsSeparatedFrom(u, ct)` | `context.StaysSeparated(x, y)` |
| `node.WillBeMultiline(options, walker, ct)` | `context.WillBeMultiline(node)` |
| `node.WillBeMultiline(options.WithoutLineLimit(), …)` | `context.WillBeMultiline(node, includeWidth: false)` |
| `node.StaysMultiline(options, walker, ct)` | `context.StaysMultiline(node[, includeWidth])` |
| `node.WillJoinToOneLine(…)` | `context.WillJoinToOneLine(node)` |
| `node.IsMultilineByDirectParts(…)` / central default | `context.IsMultilineByDefault(node, includeWidth)` |
| `IsAuthoredMultiline`, `HasBreakBetweenDirectParts`, `HasPartThatWillBeMultiline`, `WillBeMultilineWithJoinedTerminator` | same names on `context` |
| `result.ReformatBoundaries([a, b, c], layout, …)` | `context.ReformatBoundaries([a, b, c], layout)` or `context.ReformatBoundary(a, b, layout)` |
| `a.ReformatBoundaryTrivia(b, layout, …)` + apply | `context.ReformatBoundary(a, b, layout)` |
| `a.JoinWhitespaceOnlyBoundary(b, separator, ct)` + apply | `context.JoinWhitespaceOnly(a, b, InlineSeparator.X)` (returns joined) |
| `(_, _, bool joinable) = a.JoinWhitespaceOnlyBoundary(b, default, ct)` (probe only) | `context.CanJoin(b)` |
| `a.EnsureBoundaryBlankLines(b, newLine, ct)` + apply | `context.EnsureBlankLines(a, b)` |
| `part.ReformatLeadingTrivia(…)` | `context.ReformatLeadingTrivia(part, commentIndent, codeIndent)` |
| `ReformatSeparatedListBoundaries(…)` | `context.ReformatSeparatedList(opener, entriesAndSeparators, closer, indentCount, expanded)` |
| `node.WithOwnedInlineSpacing(node.InlineSeparatorFor)` | `context.SetOwnedInlineSpacing(node, (left, right) => …)` |
| `token.WithText(…)` / token text rewrites | `context.WriteTokenText(token, text)` |
| `token.GetPreviousToken()` / `GetNextToken()` | `context.PreviousToken(t)` / `context.NextToken(t)` (or Roslyn's, same tokens) |
| `token.TrailingTrivia` / `LeadingTrivia` (current) | `context.GetTrailingTrivia(part)` / `context.GetLeadingTrivia(part)` |
| `token.IsFrozenToken()` | `context.IsFrozenToken(token)` |
| `node.IsStaticPath()` / static-path annotation | `context.IsStaticPath(expression)` |

### Width (important: bounded vs full line)

| Legacy | New |
|---|---|
| `node.IsMaxLineLengthExceeded(options, token, ct)` (node-bounded) | `context.IsMaxLineLengthExceeded(token, node)` |
| `node.IsMaxLineLengthExceeded(options, token, last, ct, retained)` | `context.IsMaxLineLengthExceeded(token, node, last, retained)` |
| `node.IsMaxLineLengthExceeded(options, token, lineIndentCount, [last], ct)` | `context.IsMaxLineLengthExceeded(token, node, lineIndentCount[, last])` |
| `token.IsMaxLineLengthExceeded(options, ct)` (full line) | `context.IsMaxLineLengthExceeded(token)` |
| `indentationWalker.IsMaxLineLengthExceeded(original, candidate, [target], options)` (full line) | `context.IsMaxLineLengthExceeded(target ?? candidate.GetFirstToken())` |
| `indentationWalker.IsJoinedMaxLineLengthExceeded(o, c, first, last, options)` (full) | `context.IsJoinedMaxLineLengthExceeded(first, last)` |
| `node.IsJoinedMaxLineLengthExceeded(options, first, last, ct)` (bounded) | `context.IsJoinedMaxLineLengthExceeded(first, last, node)` |
| `first.IsJoinedPrefixMaxLineLengthExceeded(last, options, ct)` | `context.IsJoinedPrefixMaxLineLengthExceeded(first, last)` |
| `indentationWalker.FollowsNarrowLeftPart(…)` / `token.FollowsNarrowLeftPart(options, ct)` | `context.FollowsNarrowLeftPart(token)` |
| `token.StartsOneIndentLevelAfter(lineStart, options, ct)` | `context.StartsOneIndentLevelAfter(token, lineStart)` |
| `first.IsSyntaxWidthExceeded(last, limit, indentSize, ct)` / `GetSyntaxWidth` | `context.IsSyntaxWidthExceeded(first, last, limit)` / `context.GetSyntaxWidth(first, last)` |
| `node.IsSyntaxLineWidthExceeded(target, limit, indentSize, ct)` | `context.IsSyntaxLineWidthExceeded(node, target, limit)` |
| `node.IsJoinedSyntaxLineWidthExceeded(first, last, limit, indentSize, ct)` | `context.IsJoinedSyntaxLineWidthExceeded(node, first, last, limit)` |
| `first.GetJoinedPartLineRange(part, ct)` / `node.IsJoinedPartLineExceeded(options, token, part, ct)` | `context.GetJoinedPartLineRange(token, part)` / `context.IsJoinedPartLineExceeded(token, part, node)` |
| `root.IsMaxLineLengthExceeded(options, token, last, ct)` (root as bound) | `context.IsMaxLineLengthExceeded(token, context.Gaps.Root, last)` |

### Shared helpers already ported (`Formatting/Syntax/Shared`, extension methods on `FormatContext`)

| Legacy | New |
|---|---|
| `ReformatUnaryOperandBoundary(parts, separator, indent, …)` | `context.ReformatUnaryOperandBoundary(first, second, separator, indentCount)` |
| `WillBeContinuationOnlyMultiline` | `context.WillBeContinuationOnlyMultiline(node)` |
| `JoinListOpener(previous, list)` | `context.JoinListOpener(previous, list)` |
| `JoinSeparatorBoundaries(before, sep, after)` | `context.JoinSeparatorBoundaries(before, sep, after)` |
| `JoinTerminator()` / `ReformatJumpStatement(…)` | `context.JoinTerminator(statement)` / `context.ReformatJumpStatement(statement, keyword, operand, semicolon, indent)` |
| `ReformatHeaderBoundary(previous, following, separator, indent, …, commentIndent)` | `context.ReformatHeaderBoundary(previous, following, InlineSeparator, indent, commentIndent)` |
| `ReformatHeaderPrefixForWidth`, `ReformatHeaderPartsForWidth`, `ReformatEntryPartsForWidth`, `GetMovedListIndentCount` | same names (`HeaderWidthLayout`); `restructure` callbacks are gone; `getParts` is a `Func` re-read each step |
| `TypeDeclarationWidthExtensions.*` | `HeaderWidthLayout.PlacementSyntaxWidthLimit`, `context.IsTypeDeclarationPlacementWidthExceeded`, `context.IsBasePlacementWidthExceeded` |
| `ReformatSectionGaps(entries, originalEntries, …)` | `context.ReformatSectionGaps(entries, preceding)` |
| `ReformatConstraintSection`, `ReformatConstraintSectionForWidth` | same names (`SectionLayout`) |
| `span.IsMultilineAfterEmptyJoin(list, …)` / `IsMultilineAfterJoins` | `context.IsMultilineAfterEmptyJoin(first, last, list)` / `context.IsMultilineAfterJoins(first, last, list, clauses, baseList)` |
| `list.IsSingleLineAfterEmptyJoin(ct)` | `context.IsSingleLineAfterEmptyJoin(list)` |
| `ReformatKeywordOperandParentheses`, `KeywordOperandParenthesesWillBeMultiline` | same names (`KeywordParenthesesLayout`) |
| `ReformatAttributeSequence`, `NormalizeAttributeSequence`, `IsAttributeLineLengthExceeded` | same names (`AttributeLayout`) |
| `HasMultilineSignature`, `PredictHeader`, `SignatureStaysMultiline`, `GetSignatureList` | `DeclarationLayout` |
| `IsMultilineReturnType`, `ReturnTypeStaysMultiline` | `DeclarationLayout` |
| `FitsAfterValueSplit`, `FitsAfterJoinedValueSplit`, `FitsAfterFollowingReduction`, `GetFollowing*` | `DeclarationLayout` |
| `ReformatInitializerPlacement`, `PlacesInitializerBelowHeader`, `HasHeaderPartThatWillBeMultiline` | `DeclarationLayout` |
| `IsOperandMultiline`, `PlaceKeywordOperand` (query clauses) | `DeclarationLayout` |
| `StatementSyntax.GetStartIndent`, `ToLabelIndent` | `StatementLayout` |

Pure syntax helpers stay usable as they are: `AccessChain`, `AccessChainExtensions`, `GetAttributeLists`,
`InlineSeparator`, `SyntaxNodeOrToken.Is/IsIn/FirstToken/LastToken`, `RawStringExtensions` text helpers,
`FrozenSyntax.GetLastPragmaRestoreIndex/GetFirstPragmaDisableIndex`.

## Formatter shape

```csharp
internal sealed class WhileStatementFormatter : SyntaxFormatter<WhileStatementSyntax>
{
    internal static WhileStatementFormatter Instance { get; } = new();

    protected override void NormalizeInlineSpacing(WhileStatementSyntax node, FormatContext context) => …;

    protected override void ReformatLayout(WhileStatementSyntax node, FormatContext context) { … }

    protected override bool WillBeMultiline(WhileStatementSyntax node, FormatContext context, bool includeWidth) => …;

    protected override (SyntaxNodeOrToken Source, uint Offset) GetChildBaseline(
        WhileStatementSyntax parent,
        SyntaxNodeOrToken child,
        FormatContext context
    ) => …;
}
```

- Override `WillBeMultiline` only when the class has an arm in `MultilinePredictionExtensions.WillBeMultiline`
  (port that per-class method; pass `includeWidth` through and drop width-only steps when it is false). Otherwise
  the base default equals the legacy central default.
- Override `NormalizeInlineSpacing` when the legacy file has `NormalizeInlineSpacing`/`InlineSeparatorFor`.
- Override `FormatAfterChildren` only if the legacy `Visit*` method does something different from `VisitTwice`
  (check the rewriter); otherwise keep the default (re-runs layout).
- Several kinds of one class share one formatter. Register every kind of `StructuralHonesty.SupportedKinds`
  for your classes in your batch's registry partial (`Formatting/Engine/FormatterRegistry.<Batch>.cs`, method
  `Register<Batch>` declared in `FormatterRegistry.cs`). Use `#if ROSLYN_5_12_OR_GREATER` as the legacy does.

## GetChildBaseline (walker arms)

Port the walker arms whose parent type is your class, preserving their order and conditions. Central rules
already handled before your override runs: shared first header token → `(parent, 0)`; `VariableDeclaration`,
`ScopedType`, `RefType` children (lines 729–740); guarded parentheses (`ApplyGuardedParentheses`). Generic arms:

1. Return your arms that appear in the walker **before line 825** (and Block-kind arms before line 1152).
2. Then `if (context.GetAttachedChildBaseline(parent, child) is { } attached) return attached;` (lines 825,
   1152, 1308).
3. Then your remaining arms in walker order.
4. Then `context.GetDefaultChildBaseline(parent, child)` (hop-chain root, inline → `(parent, 0)`, else
   `(parent, 1)`). Parents `CompilationUnit`/`FileScopedNamespaceDeclaration` return `(parent, 0)` for
   line-leading children (line 1486) in their own override.

`isFirstCodeOnLine` is `context.IsLineLeading(child)`. `GetPartWithParent(x)`/`Contextualize(x, …)` mean "x in the
current layout": use `x` directly. `WithLatestSiblings(...)` likewise reads the current layout. Use
`FormatContext.GetPrecedingDirectComponent`, `GetDeclarationNameComponent`, `GetFirstHeaderToken`,
`context.ConnectsAfterPartJoins`.

## Rules

- Do not edit `Formatting/Engine/*` (except your registry partial), existing `Formatting/Syntax/Shared/*`, legacy
  files or tests. If you need a helper owned by another syntax class that is not ported yet, implement it as an
  `internal static` method in `Formatting/Syntax/Shared/<YourBatch>Queries.cs`. If you believe the engine has a
  bug or lacks an API, add a minimal extension in that file and describe the problem in your final report.
- Prefer `internal static` methods on your own formatter class for queries other owners will call.
- Build: `dotnet build tests/CodeAnalysis.CSharp.Tests` must have 0 warnings and 0 errors (style rules are errors:
  no `var`, expression-bodied where the analyzers say, `_ =` for discarded results).
- C# layout: multiline assignment value on the next line, indented once, with a blank line after it; one
  argument per line when a call is expanded; blank lines around multiline statements; expand nested ternaries.
- Docs: each formatter class gets a short `<summary>` and an `<example>` with Before/After taken from the legacy
  doc comments. Keep method docs short.
- Keep code simple and direct; no new abstractions beyond what the legacy logic needs.

## Testing

Build, then run your folders through the staged engine:

```bash
ASCA_STAGED_ENGINE=1 dotnet test --project tests/CodeAnalysis.CSharp.Tests --no-build -- \
  --treenode-filter "/*/AndreiShenets.CodeAnalysis.CSharp.Tests.Syntax.<Folder>/*/*"
```

Other batches port other owners in parallel, so failures caused only by an unported owner are expected (for
example, a fix that also needs a statement inside your declaration to move). Fix every failure that your owners
cause. Without the variable the legacy engine runs; it must stay green.

## Report

Commit on your branch (do not push). Report: branch and commit SHA, formatters added, per-folder pass/total
with the staged engine, failures you attribute to other owners (one line each), helpers you added to your
`<Batch>Queries.cs`, and any engine problems.
