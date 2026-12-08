# Performance Comparison — 2026-12-08 (Formatter Rules, #595)

> Comparison run after the formatter rule refinements in [#595](https://github.com/AndreiShenets/CodeAnalysis.CSharp/pull/595).
>
> Baselines: [2026-12-06 engine optimizations](2026_12_06_2115_engine_optimizations.md) and [2026-12-07 solution CLI](2026_12_07_0855_solution_cli.md).

**Result:** no clear engine regression. Allocations are flat, and alternating old/new runs overlap in time. `SampleCli` is currently unreliable (see [Harness Issues](#6-harness-issues)).

## Environment & Run Metadata

- **Date:** 2026-12-08
- **Commit / Branch:** `e993a0cb` (`chore/run-performance-tests`, `src/` and `tests/Sample.Project/` clean)
- **Build configuration:** `Release`, built with analyzers off (see [Harness Issues](#6-harness-issues))
- **Iterations:** ×1 per workload; `SolutionCli` ×3; `collection` from a separate ×3 run; old/new engine check 4 × 3
- **Hardware / OS:** Intel Core i7-8700K (6C/12T), 31.9 GiB RAM, Windows 11 Pro 10.0.26300
- **Toolchain:** `.NET SDK 11.0.100`, harness runtime `.NET 10.0.15`, Roslyn `5.12.0`, PowerShell `7.6.10`
- **Memory metric:** Cumulative allocations (`GC.GetTotalAllocatedBytes(precise: true)`) unless noted

---

## 1. End-to-End Solution & CLI

| Workload | Previous | Current | Δ | Details |
|---|---:|---:|---:|---|
| Full test suite (`dotnet test -c Release --no-build`) | 60.34 s | **71.12 s** | +17.9% | `2,954 / 2,954` passed, `0` skipped (was `2,844` tests) |
| `dotnet format analyzers` on `tests/Sample.Project` | 6.84 s | **7.35 s** | +7.5% | 23/27 files changed (`+6,698 / -3,972`), exit 0; output matches the in-process fix on 27/27 files |
| `dotnet format analyzers` on `CodeAnalysis.CSharp.slnx` (×3 median) | 26.33 s | **27.99 s** | +6.3% | Peak working set `1,018.5 MB` (was `1,027.0`), peak private `905.5 MB` (was `915.6`) |

The solution run uses the published `11.0.1` package in both reports, so it does not measure the #595 engine. Its input also differs: 647 files changed (`+32,875 / -27,033`), was 761.

| Solution run | Wall Time | `Format complete` | Diagnostics | Fixing | Peak Working Set | Peak Private Memory |
|---:|---:|---:|---:|---:|---:|---:|
| 1 | 26.00 s | 25,466 ms | 12,021 ms | 8,281 ms | 1,009.1 MB | 822.7 MB |
| 2 | 27.99 s | 27,252 ms | 10,308 ms | 9,094 ms | 1,068.0 MB | 922.5 MB |
| 3 | 28.70 s | 28,059 ms | 11,816 ms | 8,433 ms | 1,018.5 MB | 905.5 MB |

---

## 2. `tests/Sample.Project` In-Process Breakdown (`27` user files, `136` diagnostics across `23` files)

The new rules report more: `136` diagnostics in `23` files, was `103` in `22`.

| Operation (×1) | Previous Time | Current Time | Δ | Previous Alloc | Current Alloc |
|---|---:|---:|---:|---:|---:|
| Analysis — formatted (engine, warm) | 282.2 ms | **298.0 ms** | +5.6% | 32.4 MB | 32.3 MB |
| Analysis — formatted (engine, fresh compilation) | 304.2 ms | **330.9 ms** | +8.8% | 33.5 MB | 33.4 MB |
| Analysis — unformatted (engine) | 83.9 ms | **97.0 ms** | +15.6% | 19.0 MB | 19.0 MB |
| Analysis — formatted (driver) | 324.6 ms | **356.0 ms** | +9.7% | 55.1 MB | 55.3 MB |
| Analysis — unformatted (driver) | 286.8 ms | **351.7 ms** | +22.6% | 46.6 MB | 47.2 MB |
| Single fix (all 27 files) | 381.2 ms | **511.3 ms** | +34.1% | 47.2 MB | 47.6 MB |
| Fix All — Document scope | 439.5 ms | **510.0 ms** | +16.0% | 50.1 MB | 50.8 MB |
| Fix All — Project scope | 176.2 ms | **194.0 ms** | +10.1% | 48.8 MB | 49.3 MB |

---

## 3. Old vs. New Engine, Same Session

Every ×1 time above is slower, so the pre-#595 engine (`e1271ac2`) and the current one were run alternately on the same machine, 4 processes each with 3 iterations. Values are the median of the 4 process medians, with their range.

| Operation | Old (`e1271ac2`) | New (`e993a0cb`) |
|---|---:|---:|
| Analysis — formatted (engine, warm) | 500 ms (488–522) | 376 ms (265–519) |
| Analysis — formatted (engine, fresh compilation) | 329 ms (319–415) | 318 ms (283–397) |
| Analysis — unformatted (engine) | 95 ms (86–99) | 95 ms (90–122) |
| Analysis — formatted (driver) | 271 ms (236–289) | 266 ms (254–351) |
| Analysis — unformatted (driver) | 223 ms (192–239) | 221 ms (205–323) |
| Single fix (all 27 files) | 391 ms (380–449) | 427 ms (393–473) |
| Fix All — Document scope | 417 ms (415–696) | 459 ms (411–491) |
| Fix All — Project scope | 178 ms (157–201) | 179 ms (159–196) |

Analysis and Project-scope Fix All are level. Single fix and Document-scope Fix All have higher medians (+9–10%), but the ranges overlap; the fastest process medians differ by +3% and −1%. The machine was noisy, so a difference of a few percent cannot be ruled out.

---

## 4. Stress Cases (Release `AdhocWorkspace`)

| Case | Previous | Current | Allocations (Previous → Current) |
|---|---:|---:|---|
| Nested compact calls, analysis (`10 / 12 / 13 / 14 / 15 / 16`) | `1.1 / — / — / 1.3 / — / 1.5 ms` | `1.1 / 1.1 / 1.2 / 1.9 / 1.4 / 1.5 ms` | `0.1 → 0.1 MB` |
| Flat collection, analysis (`4k / 8k / 16k`, ×3 median) | `30.7 / 30.1 / 67.8 ms` | `40.9 / 21.0 / 23.6 ms` | `2.4 / 4.8 / 9.7 MB`, unchanged |
| One-line methods, analysis (`250 / 500 / 1,000`) | — | `84.1 / 149.8 / 277.5 ms` | `5.5 / 11.0 / 22.0 MB` |
| One-line methods, fix (`250 / 500 / 1,000`) | `133.8 / 236.3 / 480.5 ms` | `170.6 / 299.2 / 632.2 ms` | `10.9 / 21.5 / 43.3 MB`, unchanged |
| Fields, analysis (`50 / 100 / 200`) | — | `2.8 / 3.7 / 6.8 ms` | `0.2 / 0.5 / 1.0 MB` |
| Fields, fix (`50 / 100 / 200`) | — | `4.2 / 5.5 / 14.4 ms` | `0.3 / 0.6 / 1.1 MB` |
| Fields, Fix All (`50 / 100 / 200`) | `4.4 / — / 10.6 ms` | `5.8 / 30.6 / 12.1 ms` | `0.4 / 0.6 / 1.1 MB`; `50` and `200` unchanged |
| Binary chain, analysis (`200 / 400 / 700`) | — | `2.8 / 5.2 / 10.5 ms` | `0.2 / 0.5 / 0.9 MB` |
| Binary chain, fix (`200 / 400 / 700`) | — | `6.3 / 14.3 / 34.5 ms` | `0.8 / 1.6 / 3.1 MB` |
| Binary chain, analysis (`1,000 / 1,500`, child process) | — | `31.9 / 47.6 ms` | No stack overflow |
| Binary chain, fix (`1,000 / 1,500`, child process) | `110.6 / 146.1 ms` | `83.1 / 231.2 ms` | No stack overflow |

`—`: not recorded in the previous report. The slower ×1 values did not hold in the ×3 run: first iterations of methods fix were `129.5 / 258.1 / 400.9 ms`, the fields `100` Fix All median was `5.8 ms`, and the binary `1,500` fix median was `142.6 ms`.

---

## 5. Profiler Summary

### `dotTrace` Sampling

| Workload | Profiled Time | Top Inclusive Engine Hotspots |
|---|---:|---|
| `sample analyze (unformatted)` (×5) | 1,183 ms | `ReformatLayout` 532 ms, `NormalizeInlineSpacing` 255 ms, `GetBaseline` 179 ms, `WillBeMultiline` 175 ms |
| `sample analyze (formatted)` (×3) | 2,776 ms | `ReformatLayout` 2,196 ms, `GetBaseline` 828 ms, `WillBeMultiline` 628 ms, `ConnectedAccessChain..ctor` 554 ms, `IsStaticPath` 496 ms (18%, was 21.5%) |
| `sample single fix` (×1) | 1,443 ms | `StagedFormatter.Format` 1,226 ms, `RunLayout` 1,084 ms, `GetBaseline` 351 ms, `WillBeMultiline` 283 ms; Roslyn reparse 204 ms |
| `methods 500 Fix` (×1) | 421 ms (was 424) | `StagedFormatter.Format` 350 ms, `RunLayout` 183 ms, `CreateGapTable` 110 ms (`FrozenRegions.Mark` 102 ms, all Roslyn `GetDiagnostics`) |
| `collection 8000 Analyze` (×2) | 140 ms | `ReformatSeparatedList` 49 ms, `NormalizeInlineSpacing` 29 ms, `EnsureBlankLinesAroundMultilineAttributedEntries` 14 ms (added by #595) |
| `nested 14 Analyze` (×2) / `fields 100 FixAll` (×1) | 4 ms / 15 ms | Too short for useful sampling |

### `dotMemory`

Before/after snapshots were captured for all four workloads (git-ignored, not analyzed in the GUI). Workspace sizes match the post-migration run: single fix `24.5 MB`, methods 500 fix `11.2 MB`, fields 100 Fix All `10.7 MB`, nested 14 `10.2 MB`.

---

## 6. Harness Issues

1. **The default `Build` and `SampleCli` steps fail on `main`.** #595 formatted `src/` for the unpublished `11.0.2`, while `Directory.Packages.props` still references `11.0.1`, which reports 251 `ASCA0001` errors. This run built with `-p:RunAnalyzers=false` and set `RunAnalyzersDuringBuild=false` in the environment for `SampleCli`. Publishing and referencing `11.0.2` resolves it.
2. **`SampleCli` does not always measure the local engine.** Since #593, `dotnet format` on `Sample.Project` loads both the local analyzer and the `11.0.1` package (same assembly name) into one process. Across 10 runs, 5 changed 23 files (`+6,698 / -3,972`, matching the local engine) and 5 changed 21 files (`+6,169 / -3,951`, close to the pre-#595 result). The 7.35 s above is a run that matched the local engine. Bumping the package hides the difference but does not remove the ambiguity.
3. **`SolutionCli` blocks a later `SampleCli`.** It leaves empty `src/*/bin/Debug` directories, which the `SampleCli` guard rejects until they are removed.
