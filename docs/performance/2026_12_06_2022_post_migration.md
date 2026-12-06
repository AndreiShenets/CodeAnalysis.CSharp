# Performance Comparison — 2026-12-06 (Post-Migration)

> Post-migration Release performance verification of the 4-stage connected-tree formatter pipeline and unified `SyntaxFormatter<TNode>` contract ([#569](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/569), parent spec [#571](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/571)).
>
> Baseline: [2026-12-03](2026_12_03_1350.md) (`d7b35e1d`, legacy `CSharpSyntaxRewriter` + `StructuralHonestyIndentationWalker`).

## Environment & Run Metadata

- **Date:** 2026-12-06
- **Commit:** `ce7a9238` (`src/` and `tests/Sample.Project/` clean)
- **Build configuration:** `Release`
- **Iterations:** ×1 per workload (comparison run; `collection` stress case re-measured ×3 after noisy ×1 timings)
- **Hardware / OS:** Intel Core i7-8700K (6C/12T), 31.9 GiB RAM, Windows 11 Pro 10.0.26300
- **Toolchain:** `.NET SDK 11.0.100`, runtime `.NET 10.0.15`, Roslyn `5.12.0`
- **Memory metric:** Cumulative allocations (`GC.GetTotalAllocatedBytes(precise: true)`) unless noted as dotMemory heap snapshot
- **Profilers:** `dotTrace` Sampling (7 workloads) + `dotMemory` snapshots (4 workloads)

---

## 1. End-to-End Solution & CLI

| Workload | 2026-12-03 Baseline (×5 median) | 2026-12-06 Post-Migration (×1) | Speedup / Δ | Details |
|---|---:|---:|---:|---|
| Full test suite (`dotnet test -c Release --no-build`) | 79.56 s | **64.72 s** | **1.23×** (−18.7%) | `2,837 / 2,837` passed, `0` skipped (the 1,500-operand chain test now runs and passes; total test count reflects removed legacy walker/rewriter unit tests) |
| `dotnet format analyzers` on `tests/Sample.Project` (clean reset beforehand) | 52.73 s | **7.76 s** | **6.79×** (−85.3%) | 22/27 files changed (`+6,171 / -3,952` lines), exit 0 |

---

## 2. `tests/Sample.Project` In-Process Breakdown (`27` user files, `103` diagnostics across `22` files)

| Operation | 2026-12-03 Time | 2026-12-06 Time | Speedup | 2026-12-03 Alloc | 2026-12-06 Alloc | Alloc Reduction | Top Slowest File (2026-12-06) |
|---|---:|---:|---:|---:|---:|---:|---|
| Analysis — formatted (driver, `0` diagnostics, IDE steady state) | 1,438 ms | **433.2 ms** | **3.32×** | 222 MB | **87.3 MB** | **2.54×** (−60.7%) | `LabelBoardCases.cs` (`111.8 ms` engine; engine total `438.7 ms`, `65.7 MB`) |
| Analysis — unformatted (driver, `103` diagnostics; was `123`) | 501 ms | **337.0 ms** | **1.49×** | 72 MB | **59.0 MB** | **1.22×** (−18.1%) | `ExhibitScenarios.cs` (`42.8 ms` engine; engine total `126.3 ms`, `31.7 MB`) |
| Single fix (all 27 files) | 26.6 s | **654.6 ms** | **40.6×** | 6.1 GB | **103.8 MB** | **60.2×** (−98.3%) | `LabelBoardCases.cs` (`186.5 ms`, 28%) |
| Fix All — Document scope (per file, 22 files summed) | 50.7 s | **682.6 ms** | **74.3×** | 31.6 GB | **105.3 MB** | **307×** (−99.7%) | `LabelBoardCases.cs` (`202.0 ms`) |
| Fix All — Project scope (1 invocation) | 51.6 s | **310.8 ms** | **166×** | 33.4 GB | **103.9 MB** | **329×** (−99.7%) | Identical to single fix on **27/27** files; converges in **1 pass** (`0` owners after fix) |

Verification notes:
- Unformatted analysis reports `103` diagnostics across `22` files (down from `123`): analysis checks each owner against the tree prepared by Stages 1 and 2, so a parent whose join changes text reports once rather than reporting separate child diagnostics.
- In-memory first-pass fix changes `22` files, leaves `0` owners on re-analysis (single-pass convergence), matches `dotnet format` CLI output on `27/27` files, and matches Project-scope Fix All output on `27/27` files.

---

## 3. Stress Cases (Release `AdhocWorkspace`)

| Case | 2026-12-03 Analysis | 2026-12-06 Analysis | 2026-12-03 Fix / Fix All | 2026-12-06 Fix / Fix All | 2026-12-06 Allocations & Speedup vs. Baseline |
|---|---:|---:|---:|---:|---|
| Nested compact calls (depth `10 / 12 / 13`) | `136 / 489 / 1,010 ms` | **`2.0 / 2.1 / 2.2 ms`** | — | — | `0.1 / 0.1 / 0.1 MB` (was `39 / 178 / 378 MB`); **68× / 233× / 459×** faster |
| Nested compact calls (depth `14 / 15 / 16`) | `2,089 / 4,493 / 9,278 ms` | **`2.5 / 2.7 / 2.9 ms`** | — | — | `0.1 / 0.1 / 0.1 MB` (was `0.80 / 1.69 / 3.55 GB`); **836× / 1,664× / 3,199×** faster |
| Flat collection `[1, 1, ...]` (`4k / 8k / 16k`, ×3 median) | `674 / 2,774 / 11,129 ms` | **`46.1 / 54.6 / 36.2 ms`** | — | — | `9.9 / 19.8 / 39.7 MB` (strictly linear 2.00×/2×); **14.6× / 50.8× / 307×** faster |
| One-line methods (`250 / 500 / 1,000`) | `118 / 252 / 724 ms` | **`87.2 / 104.7 / 227.6 ms`** | Fix: `5.25 / 21.5 / 127.4 s` | Fix: **`203.9 / 251.5 / 525.3 ms`** | Fix alloc `19.2 / 38.1 / 76.5 MB` (1,000 was `11.9 GB`, **159×** less); **25.7× / 85.5× / 243×** faster |
| Fields `int xN=1;` (`50 / 100 / 200`) | `2.9 / 7.0 / 18.6 ms` | **`1.6 / 2.8 / 4.6 ms`** | Fix: `54 / 130 / 579 ms`<br>Fix All: `0.94 / 4.92 / 49.1 s` | Fix: **`2.9 / 4.8 / 14.7 ms`**<br>Fix All: **`5.5 / 6.6 / 12.7 ms`** | 200 Fix All alloc **`2.8 MB`** (was `31.9 GB`, **11,666×** less); Fix All **171× / 745× / 3,866×** faster; identical output to single fix |
| Binary chain (`200 / 400 / 700` operands) | `0.5 / 0.8 / 2.9 ms` | **`2.1 / 3.8 / 6.7 ms`** | Fix: `203 / 1,270 / 2,353 ms` | Fix: **`5.5 / 10.7 / 23.1 ms`** | Fix alloc `1.5 / 3.0 / 5.5 MB`; Fix **36.9× / 119× / 102×** faster |
| Binary chain (`1,000 / 1,500`, child process) | `18.9 / 18.5 ms` | **`32.2 / 48.6 ms`** | **Throws `InsufficientExecutionStackException`** | Fix: **`104.6 / 184.9 ms`** | Fix alloc `7.7 / 12.1 MB`; exit 0, `ownersAfterFix=0`, **stack overflow eliminated** |

Note on `collection` timings: the initial ×1 run (`129.6 / 203.3 / 104.0 ms`) was noisy due to tiered JIT/PGO transitions; re-running `collection` ×3 produced medians `46.1 / 54.6 / 36.2 ms` (`[90.8, 46.1, 29.6]`, `[99.0, 54.4, 54.6]`, `[153.9, 35.4, 36.2] ms`) with deterministic linear allocations (`9.9 / 19.8 / 39.7 MB`).

---

## 4. Profiler Summary (`dotTrace` Sampling + `dotMemory`)

### `dotTrace` Sampling Hotspots

| Workload | Sampled Time | Top Inclusive Hotspots (`TotalTime`) | Top Own-Time Engine Methods (`OwnTime`) |
|---|---:|---|---|
| `sample analyze (unformatted)` (×5) | `894 ms` (`~179 ms/run`) | `ReformatLayout` `453 ms` (51%), `CreateGapTable` `212 ms` (24%, `FrozenRegions.Mark` `134 ms`), `GetBaseline` `147 ms` (16%), `WillBeMultiline` `147 ms` (16%), `NormalizeInlineSpacing` `114 ms` (13%), lazy `GetSymbolInfo` **`96 ms` (11%)** | `GapTable.Prefix` (`37 ms`), `GapTable.GetFirstToken` (`34 ms`), `GapTable.IsLineBreak` (`29 ms`), `GapTable.CollectEntries` (`28 ms`), `GapTable.GetTokenText` (`22 ms`) |
| `sample analyze (formatted)` (×3) | `1,530 ms` (`~510 ms/run`) | `ConnectedAccessChain..ctor` `708 ms` (46%), lazy `IsStaticPath` → `GetSymbolInfo` `671 ms` (44%, `Binder.BindMethodBody` `410 ms`), `MemberAccessExpressionFormatter.ReformatLayout` `593 ms` (39%) | `GapTable.GetFirstToken` (`102 ms`), `StagedFormatter.Analyze` (`30 ms`), `GapTable.GetLastToken` (`21 ms`), `GapTrivia.ReformatBoundary` (`21 ms`), `IsMaxLineLengthExceeded` (`21 ms`) |
| `sample single fix` (×1) | `897 ms` | `StagedFormatter.Format` `727 ms` (81%: `RunLayout` `638 ms`, `GetBaseline` `225 ms`, `ConnectedAccessChain..ctor` `215 ms`, lazy `IsStaticPath` `199 ms`); Roslyn `WithChangedText` / `ParseCompilationUnit` **`149 ms` (17%)** | `GapTable.GetFirstToken` (`70 ms`), `GetSharedBeginningRoot` (`22 ms`), `GetBaseline` (`21 ms`), `GetAttributeLists` (`19 ms`), `ReformatBoundary` (`16 ms`) |
| `methods 500 Fix` (×1) | `573 ms` | `StagedFormatter.Format` `493 ms` (`RunLayout` `357 ms`, `ReformatLayout` `202 ms`, `GetBaseline` `148 ms`, `FormatAfterChildren` `134 ms`, `CreateGapTable` `88 ms`, `FrozenRegions.Mark` `80 ms`, `WillBeMultiline` `78 ms`); `ParseCompilationUnit` `67 ms` | `SyntaxToken.get_FullSpan` (`35 ms`), `Dictionary.FindValue` (`28 ms`), `WillBeMultiline` (`13 ms`), `GapTrivia.ReformatBoundary` (`13 ms`), `FindFirstStartingAtOrAfter` (`13 ms`) |
| `nested 14 Analyze` (×2) | `6 ms` | `StagedFormatter.Analyze` `4 ms` (below sampling resolution; was `5.3 s` / ~100% in `WillChop`/`WillBeMultiline`) | — |
| `collection 8000 Analyze` (×2) | `176 ms` (`~88 ms/run`) | `CreateGapTable` `54 ms` (31%), `CollectionExpressionFormatter.ReformatLayout` `48 ms` (27%), `FrozenRegions.Mark` `44 ms` (25%), `NormalizeInlineSpacing` `43 ms` (24%), `GapTrivia.ReformatBoundary` `41 ms` (23%) | `StagedFormatter.Analyze` (`14 ms`), `GapTable.CollectEntries` (`10 ms`), `CollectFormattedNodes` (`8 ms`), `JoinListCommas` (`8 ms`), `SetOwnedInlineSpacing` (`8 ms`), `ReformatBoundary` (`8 ms`) |
| `fields 100 FixAll` (×1) | `25 ms` | `StructuralHonestyFixProvider.FixDocumentAsync` `22 ms` (single pass per document) | Below sampling resolution |

### `dotMemory` Snapshots & Allocation Observations

Four before/after allocation workspaces were captured locally under `artifacts/perf/post-migration-569/memory/` (`.dmw` files are git-ignored):
- `sample-single-fix.dmw` (`24.2 MB` workspace): pre-workload ~5.6 K objects → post-workload ~389 retained objects delta; cumulative allocations dropped from `6.1 GB` to **`103.8 MB`** (−98.3%).
- `methods-500-fix.dmw` (`11.1 MB` workspace): cumulative allocations **`38.1 MB`** (down from multi-GB rewritten-tree churn).
- `fields-100-fixall.dmw` (`10.7 MB` workspace): cumulative allocations **`1.4 MB`** (matching single fix, eliminating 100× `BatchFixer` amplification).
- `nested-14-analyze.dmw` (`10.2 MB` workspace): cumulative allocations **`0.1 MB`** (down from `0.80 GB`, ~8,000× reduction).

---

## 5. Spec Goal Verification ([#571](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/571))

| Spec Goal | Baseline (`2026-12-03`) | Post-Migration (`2026-12-06`) | Status |
|---|---|---|---|
| Single-pass per-document `FixAllProvider` | `Sample.Project` Fix All: `51.6 s` / `33.4 GB`; `Fields 200` Fix All: `49.1 s` / `31.9 GB` | `Sample.Project` Fix All: **`310.8 ms` / `103.9 MB`** (`166×` faster, `329×` less alloc); `Fields 200`: **`12.7 ms` / `2.8 MB`** (`3,866×` faster) | ✅ Verified |
| Connected-tree fixes without detached-tree rebuilds/`GetText()` | `Sample.Project` single fix: `26.6 s` / `6.1 GB` (`62%` in `GetText()`); `Methods 1,000`: `127.4 s` / `11.9 GB` | `Sample.Project` single fix: **`654.6 ms` / `103.8 MB`** (`40.6×` faster, only one final `WithChangedText`); `Methods 1,000`: **`525.3 ms` / `76.5 MB`** (`243×` faster) | ✅ Verified |
| Fast IDE steady-state formatted analysis | `1,438 ms` / `222 MB` | **`433.2 ms` / `87.3 MB`** (`3.32×` faster, `2.54×` less alloc) | ✅ Verified |
| Lazy `Static path` classification on `Chain`s | `AnnotateStaticPaths` = `45%` (`1,299 ms`) of unformatted analysis | Lazy `GetSymbolInfo` = **`11%`** (`96 ms` / 5 runs) of unformatted analysis | ✅ Verified |
| Linear nested multiline prediction (versioned memo) | `Nested 16`: `9,278 ms` / `3.55 GB` (~2.1×/level) | `Nested 16`: **`2.9 ms` / `0.1 MB`** (`3,199×` faster) | ✅ Verified |
| Linear flat-collection traversal (flat gap table) | `Collection 16k`: `11,129 ms` (~4.05×/2× entries) | `Collection 16k`: **`36.2 ms`** (`307×` faster), strictly linear allocations (`9.9 / 19.8 / 39.7 MB`) | ✅ Verified |
| Iterative deep `Binary unit` traversal (no stack overflow) | `Binary 1,000` / `1,500`: `InsufficientExecutionStackException`; unit test skipped | `Binary 1,000` / `1,500`: **`104.6 ms` / `184.9 ms`**; all `2,837 / 2,837` tests pass with `0` skipped | ✅ Verified |
