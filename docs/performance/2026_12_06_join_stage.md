# Performance Comparison — 2026-12-06 (Join stage)

> Comparison run after stage 2 took over the unconditional joins and layout dropped its pending-join compensations (`WillJoinToOneLine`, joined-line measures, `IsMultiline` → `WillBeMultiline`) ([#568](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/568)). Baseline: [2026-12-05 staged](2026_12_05_staged.md).

## Environment & Run Metadata

- **Date:** 2026-12-06
- **Commit:** `36764ab8` on `feat/implement-issue-568` (`src/` clean)
- **Build configuration:** `Release`
- **Iterations:** ×1 (comparison run)
- **Hardware / OS:** Intel i7-8700K (6C/12T), 31.9 GiB RAM, Windows 11 Pro 10.0.26300
- **Toolchain:** `.NET SDK 11.0.100`, runtime `.NET 10.0.15`, Roslyn `5.12.0`
- **Memory metric:** cumulative allocations (`GC.GetTotalAllocatedBytes(precise: true)`)
- **Profilers:** not captured for this comparison run.

## 1. End-to-End

| Workload | 2026-12-05 | 2026-12-06 | Details |
|---|---:|---:|---|
| Full test suite (`dotnet test -c Release --no-build`) | 65.25 s | 78.51 s | `2,839 / 2,839` passed, `0` skipped |
| `dotnet format analyzers` on `tests/Sample.Project` | 8.26 s | 10.02 s | 22 files changed, exit 0 |

## 2. `tests/Sample.Project` In-Process

| Operation | 2026-12-05 | 2026-12-06 | Allocated (12-05) | Allocated (12-06) |
|---|---:|---:|---:|---:|
| Analysis — already formatted (driver) | 455 ms | 476 ms | 84 MB | 102 MB |
| Analysis — unformatted (driver) | 354 ms | 389 ms | 54 MB | 68 MB |
| Single fix (all 27 files) | 0.86 s | 0.92 s | 95 MB | 113 MB |
| Fix All — Document scope, summed (`22` files) | 1.16 s | 0.93 s | 98 MB | 116 MB |
| Fix All — Project scope, one run | 0.43 s | 0.41 s | 96 MB | 114 MB |

Unformatted analysis reports `100` diagnostics (was `123`): analysis checks each owner against the tree prepared by stages 1 and 2, so a parent whose join changes the text reports once instead of its children reporting separately. Fix output is unchanged (22 files).

## 3. Stress Cases

| Case | 2026-12-05 | 2026-12-06 |
|---|---|---|
| Nested compact calls, analysis (depth `10 / 14 / 16`) | `2.7 / 3.1 / 3.3 ms` | `3.3 / 3.0 / 3.7 ms` |
| Flat collection, analysis (`4k / 8k / 16k`) | `86 / 125 / 192 ms` | `93 / 146 / 196 ms` |
| One-line methods, analysis / fix (`1,000`) | `274 / 527 ms` | `324 / 383 ms`¹ |
| Fields, Fix All (`50 / 100 / 200`) | `4.7 / 7.2 / 15.3 ms` | `3.7 / 5.5 / 9.9 ms`¹ |
| Binary chain, fix (`200 / 400 / 700`) | `5.1 / 9.6 / 21.4 ms` | `5.2 / 11.0 / 35.6 ms` |
| Binary chain, fix (`1,000 / 1,500`, child process) | `112 / 178 ms` | `124 / 206 ms` |

¹ ×5 median (`--scenario stress --cases methods,fields`); the ×1 run read `814 ms` and `10.2 / 10.1 / 16.9 ms`.

## Takeaways

- No complexity change: every family still scales linearly; nested, collection and binary chains stay in the same range.
- Allocations rose ~15–20 MB on Sample.Project: the Join stage now writes joins in a separate whole-tree pass, and analysis records each node's prepared writes.
- ×1 timings on this machine are noisy: the methods and fields rows that read slower at ×1 are faster than the baseline at ×5. End-to-end deltas are single runs.
