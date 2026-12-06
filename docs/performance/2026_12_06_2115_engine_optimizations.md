# Performance Comparison — 2026-12-06 (Post-Migration Engine Optimizations)

> Comparison run after implementing the follow-up engine optimizations identified from the [2026-12-06 post-migration](2026_12_06_2022_post_migration.md) `dotTrace` profiles:
> 1. Directive-gated `#pragma` scan (`ContainsDirectives`) and lazy frozen-region array allocation.
> 2. Deferred `semanticModel.GetDiagnostics()` on zero-edit clean analyses (plus a new fresh-compilation harness scenario).
> 3. `IsStaticPath` syntactic scope/predefined-type fast-path, `ConnectedAccessChain` per-root cache, syntactic `HasNestedCallChain`, and lone inline non-call hop shortcut.
> 4. `StagedFormatter.RunLayout` version-checked `FormatAfterChildren` skip.
> 5. `FormatContext.GetSharedBeginningRoot` self-root caching and removal of duplicate node header checks in `GetRelation`.
> 6. `GapTable` compact `int[]` span-start/end arrays and `List<SyntaxToken>` → exact-size `Entry[]` collection.
> 7. `GapTrivia.ReformatBoundary` fast-paths for unchanged same-line and canonical broken whitespace gaps.

## Environment & Run Metadata

- **Date:** 2026-12-06
- **Base commit:** `843c43c9` (same engine as `ce7a9238`)
- **Build configuration:** `Release`
- **Iterations:** ×1 per workload (`collection` re-measured ×3)
- **Hardware / OS:** Intel Core i7-8700K (6C/12T), 31.9 GiB RAM, Windows 11 Pro 10.0.26300
- **Toolchain:** `.NET SDK 11.0.100`, runtime `.NET 10.0.15`, Roslyn `5.12.0`
- **Memory metric:** Cumulative allocations (`GC.GetTotalAllocatedBytes(precise: true)`)

---

## 1. End-to-End Solution & CLI

| Workload | Before (`ce7a9238`) | After (Optimized) | Speedup / Δ | Details |
|---|---:|---:|---:|---|
| Full test suite (`dotnet test -c Release --no-build`) | 64.72 s | **60.34 s** | **1.07×** (−6.8%) | `2,844 / 2,844` passed, `0` skipped (incl. 7 new regression tests) |
| `dotnet format analyzers` on `tests/Sample.Project` | 7.76 s | **6.84 s** | **1.13×** (−11.9%) | 22/27 files changed (`+6,171 / -3,952` lines), exit 0 |

---

## 2. `tests/Sample.Project` In-Process Breakdown (`27` user files, `103` diagnostics across `22` files)

| Operation | Before Time | After Time | Speedup | Before Alloc | After Alloc | Alloc Δ |
|---|---:|---:|---:|---:|---:|---:|
| Analysis — formatted (engine, warm) | 438.7 ms | **282.2 ms** | **1.55×** | 65.7 MB | **32.4 MB** | **−50.7%** |
| Analysis — formatted (engine, **fresh compilation**) | — | **304.2 ms** | — | — | **33.5 MB** | Only `+22 ms / +1.1 MB` over warm |
| Analysis — unformatted (engine) | 126.3 ms | **83.9 ms** | **1.51×** | 31.7 MB | **19.0 MB** | **−40.1%** |
| Analysis — formatted (driver) | 433.2 ms | **324.6 ms** | **1.33×** | 87.3 MB | **55.1 MB** | **−36.9%** |
| Analysis — unformatted (driver) | 337.0 ms | **286.8 ms** | **1.18×** | 59.0 MB | **46.6 MB** | **−21.0%** |
| Single fix (all 27 files) | 654.6 ms | **381.2 ms** | **1.72×** | 103.8 MB | **47.2 MB** | **−54.5%** |
| Fix All — Document scope (22 files summed) | 682.6 ms | **439.5 ms** | **1.55×** | 105.3 MB | **50.1 MB** | **−52.4%** |
| Fix All — Project scope (1 invocation) | 310.8 ms | **176.2 ms** | **1.76×** | 103.9 MB | **48.8 MB** | **−53.0%** |

`LabelBoardCases.cs` (largest file, 33% of project bytes): formatted analysis `111.8 → 64.3 ms` (−42.5%), single fix `186.5 → 95.5 ms` (−48.8%).

---

## 3. Stress Cases (Release `AdhocWorkspace`)

| Case | Before (`ce7a9238`) | After (Optimized) | Allocations (Before → After) |
|---|---:|---:|---|
| Nested compact calls, analysis (`10 / 14 / 16`) | `2.0 / 2.5 / 2.9 ms` | **`1.1 / 1.3 / 1.5 ms`** | `0.1 → 0.1 MB` (**1.93×** faster at depth 16) |
| Flat collection `[1, 1, ...]`, analysis (`4k / 8k / 16k`, ×3 median) | `46.1 / 54.6 / 36.2 ms` | **`30.7 / 30.1 / 67.8 ms`** | `9.9 / 19.8 / 39.7 MB` → **`2.4 / 4.8 / 9.7 MB`** (**−75.6%** alloc) |
| One-line methods, fix (`250 / 500 / 1,000`) | `203.9 / 251.5 / 525.3 ms` | **`133.8 / 236.3 / 480.5 ms`** | `19.2 / 38.1 / 76.5 MB` → **`10.9 / 21.5 / 43.3 MB`** (**−43.4%** alloc) |
| Fields, Fix All (`50 / 200`) | `5.5 / 12.7 ms` | **`4.4 / 10.6 ms`** | `0.8 / 2.8 MB` → **`0.4 / 1.1 MB`** (**−60.7%** alloc) |
| Binary chain, fix (`1,000 / 1,500`, child process) | `104.6 / 184.9 ms` | **`110.6 / 146.1 ms`** | `7.7 / 12.1 MB` → **`4.4 / 6.9 MB`** (**−43.0%** alloc) |

---

## 4. `dotTrace` Sampling Summary

- **`FrozenRegions.Mark` & `DescendantTriviaOnly`:** dropped completely out of the top 30 in unformatted analysis, formatted analysis, and single fix.
- **`GapTable.GetFirstToken`:** dropped from `#1` engine own-time hotspot (`102 ms` formatted ×3, `70 ms` fix) out of the top 30 in both formatted analysis and single fix.
- **`FormatContext.GetSharedBeginningRoot` & `GetAttributeLists`:** dropped out of the top 30 in single fix.
- **`FormatAfterChildren`:** dropped out of the top 30 in `methods 500 Fix` (total sampled time `576 → 424 ms`).
- **`IsStaticPath` / `GetSymbolInfo`:** dropped from `44%` to `21.5%` (`584 / 2,712 ms`) of formatted analysis, and out of the top 30 in unformatted analysis and single fix.
