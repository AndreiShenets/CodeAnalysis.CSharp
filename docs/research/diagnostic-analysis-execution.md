# Diagnostic analysis execution — research/proposal

2026-11-01. **Nonbinding consultation, not a formatting specification or implementation authorization.** Local source inspected at `2c0740ec9a109fe4dbb8b244369f9e16f97bcf5d`; Roslyn sources pinned below. Namespace behavior authority remains reviewed tests at `c32a309` and subsequent human clarification: broaden diagnostics only for actual parent-owned modifications.

## Microsoft evidence

- [Microsoft Learn](https://learn.microsoft.com/dotnet/api/microsoft.codeanalysis.diagnostics.analysiscontext.registersyntaxtreeaction) documents syntax-tree actions as supported document-level diagnostic callbacks. It does **not** recommend this particular candidate-collection/ancestor-suppression algorithm or claim tree callbacks are universally faster.
- Roslyn's [IDE0055 implementation][formatter] uses `SyntaxTreeWithoutSemanticsAnalysis`, registers a tree action inside compilation-start solely to capture `Compilation.Options`, requests formatting for `FilterSpan ?? root.FullSpan`, then reports minimized text-change spans. This is strong first-party precedent for tree-scoped formatting analysis, **not our ownership/deduplication policy**.
- Maintainer [performance guidance][performance] favors syntax, cheap local checks, and avoiding unnecessary work; [another comment][walks] identifies repeated ancestor walking as an algorithmic problem. These older discussions support reducing repeated work, not an absolute ranking of callback kinds. [PR #67818][filter-pr] specifically measured IDE0055 improvements from span-limited formatting; its numbers cannot predict this formatter's performance.

## Local findings: scheduling and attribution are separate

[`StructuralHonestyDiagnosticAnalyzer.cs`](../../src/CodeAnalysis.CSharp/StructuralHonestyDiagnosticAnalyzer.cs) invokes recursive analysis per supported node, then repeats it for supported ancestors. [`StructuralHonesty.cs`](../../src/CodeAnalysis.CSharp/StructuralHonesty.cs) constructs fresh options/rewriter/indentation state for each call. Analysis stops subsequent visits after the first change, returning `ChangesApplied && TargetNodeChanged`.

[`StructuralHonestySyntaxRewriter.cs`](../../src/CodeAnalysis.CSharp/StructuralHonestySyntaxRewriter.cs) confirms attribution defects independently of scheduling:

- `ApplyResult` recognizes only the original target reference (3325–3344); immutable child replacement can change that reference before parent reconciliation.
- `VisitChild` sends child replacement through parent `ApplyResult` (2297–2305), potentially attributing a child-only change to its parent.
- Direct writes such as `VisitRefType` (724) and `VisitDeclarationChild` (2332–2366) bypass `TargetNodeChanged`.
- First-change exit skips later children, so parent reconciliation need not see their eventual layout. Namespace visitors already reconcile after children (146–168); shallow original-snapshot checks cannot substitute for this.

The [fix provider](../../src/CodeAnalysis.CSharp.CodeFixes/StructuralHonestyFixProvider.cs) formats the document root. Diagnostic location and fix scope therefore differ. Existing [architecture](../agents/formatter-architecture.md) assigns change tracking/replacement bookkeeping to the rewriter and formatting decisions to pure extensions.

## Options

| Approach | Expected work and practical impact |
| --- | --- |
| 1. Current per-node plus recursive ancestors | Repeats overlapping subtree visits and context setup; ancestor suppression adds further analyses. Early exits reduce some runs but compromise owner completeness. |
| 2. Tree-local candidates, recursive `Analyze` per owner | Smallest scheduling change: replace registrations/reporting and ancestor reanalysis with one local result set. Still sums subtree-analysis costs; clean deeply nested inputs can retain quadratic traversal work. Existing attribution defects remain. |
| 3. One root formatter invocation recording real owners | Preferred target: reuse existing traversal/reconciliation, record original owners at actual owned edits, then select diagnostics. Removes independent subtree analyses. Requires auditing direct change writes, child insertion, immutable identity, and early exits across the rewriter—not merely changing `ApplyResult`. Existing internal revisits remain; neither strict linear time nor lower allocations is established. |
| 4. Per-node own-boundary checks/cache | Attractive where checks are genuinely independent and cheap. Incomplete for post-child spacing/width/baseline dependencies here. Cross-callback caching requires concurrency, snapshot/options lifetime, and cancellation handling; a callback-local cache cannot share work between node callbacks. More machinery than option 2. |
| 5. Compilation-start/end aggregation | Supported for compilation-wide analysis, poorly matched to document-local formatting. End reporting becomes non-local and is excluded from IDE span diagnostic queries ([IDE design][ide]); canceled/intermediate compilations may never reach end ([action semantics][semantics]). Capturing immutable options at start, as IDE0055 does, is different. |

These are algorithmic expectations, not benchmark results. Complete rewrite recording can allocate more than a successful early-exit check.

## Invocation lifetime, spans, cancellation

Keep candidates, identity bookkeeping, and indentation caches inside each tree callback. Report before return; let cancellation propagate and check it during traversal/selection/reporting. Recompute when invoked again; host snapshot caching owns reuse. Callback ordering is unspecified, and hosts can retain equivalent effects without rerunning callbacks ([semantics][semantics]). `SyntaxTree.GetDiagnostics` reads diagnostics embedded in syntax, not analyzer reports ([source][parse]); it cannot serve as deduplication state.

[FilterSpan](https://learn.microsoft.com/dotnet/api/microsoft.codeanalysis.diagnostics.syntaxtreeanalysiscontext.filterspan) scopes requested diagnostics, not necessarily all required input context. Ancestors and neighboring entries can affect indentation/grouping. Start with full-tree computation as a correctness baseline; optimize dependency-aware spans only after validation/measurement.

Roslyn [filters diagnostic primary spans by intersection][scope], including in [analysis results][results]. Suppress a local candidate only when its genuinely changed ancestor diagnostic remains eligible. **With current whole-node locations, a containing ancestor intersects every span intersecting its descendant**; size alone does not exclude it. The trap arises if locations narrow to headers/edits or selection uses containment instead of intersection.

## Proposed next step

Seek approval for owner-tracking validation before implementing option 3. Option 2 is a cheaper interim scheduling change only after trustworthy attribution; do not sell it as one-pass formatting. Touch points: analyzer registration/selection, core collection entry point, rewriter owner tracking. Verify partial-constructor coverage before retiring callback-specific routing.

```text
tree callback(snapshot, options, cancellation):
    reject parser-diagnostic roots
    candidates = run existing root formatter, recording original OWNED edits
    eligible = candidates whose diagnostic locations intersect requested span
    report eligible owners having no eligible, genuinely changed ancestor
```

Validate child-only, parent-plus-child, sibling attributes, post-child parent edits, replacement identity, repeated/canceled/span requests, and option changes. Measure elapsed time, allocations, and visits on clean/dirty wide/deep files and narrow IDE requests. No benchmarks, builds, or tests were run for this note.

[formatter]: https://github.com/dotnet/roslyn/blob/d53e65ceaf037efb4f0c43c5a2ae4a3e19f5a59f/src/Analyzers/Core/Analyzers/Formatting/AbstractFormattingAnalyzer.cs
[semantics]: https://github.com/dotnet/roslyn/blob/d53e65ceaf037efb4f0c43c5a2ae4a3e19f5a59f/docs/analyzers/Analyzer%20Actions%20Semantics.md
[ide]: https://github.com/dotnet/roslyn/blob/d53e65ceaf037efb4f0c43c5a2ae4a3e19f5a59f/docs/ide/api-designs/Diagnostic%20Analysis.md
[performance]: https://github.com/dotnet/roslyn/issues/25259#issuecomment-535170528
[walks]: https://github.com/dotnet/roslyn/issues/25259#issuecomment-535166715
[filter-pr]: https://github.com/dotnet/roslyn/pull/67818
[scope]: https://github.com/dotnet/roslyn/blob/d53e65ceaf037efb4f0c43c5a2ae4a3e19f5a59f/src/Compilers/Core/Portable/DiagnosticAnalyzer/AnalysisScope.cs#L281-L315
[results]: https://github.com/dotnet/roslyn/blob/d53e65ceaf037efb4f0c43c5a2ae4a3e19f5a59f/src/Compilers/Core/Portable/DiagnosticAnalyzer/AnalysisResultBuilder.cs#L512-L520
[parse]: https://github.com/dotnet/roslyn/blob/d53e65ceaf037efb4f0c43c5a2ae4a3e19f5a59f/src/Compilers/CSharp/Portable/Syntax/CSharpSyntaxTree.cs#L773-L797
