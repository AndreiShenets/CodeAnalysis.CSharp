# Performance Testing Guide

This document defines what we measure, how to run repeatable performance tests, and how to record results in `docs/performance/YYYY_MM_DD_HHmm.md`.

## Prerequisites

- **Build configuration:** Always build and run in `Release` (`-c Release`). Never compare `Debug` timings.
- **Clean tree:** Ensure `src/` and `tests/Sample.Project/` have no unintended edits before running.
- **Profilers:**
  - **dotTrace CLI (`dottrace.exe`)**: install once globally if missing:
    ```powershell
    dotnet tool install --global JetBrains.dotTrace.GlobalTools
    ```
  - **dotMemory**: capture allocation/heap snapshots via JetBrains dotMemory (CLI or GUI attach/launch) for key allocation-heavy scenarios.
- **Harness:** Run `scripts/perf-baseline.ps1`, which drives the standalone `tests/PerfBaseline/` harness without modifying `src/` or the solution.

## Standard Workloads

Every performance report covers four layers:

1. **End-to-End Solution & CLI**
   - Full test suite: `dotnet test -c Release --no-build` (wall-clock duration + pass/skip counts).
   - `dotnet format analyzers` on `tests/Sample.Project` (reset `tests/Sample.Project` via `git checkout -- tests/Sample.Project` before each run).
   - `dotnet format analyzers` on `CodeAnalysis.CSharp.slnx` via the referenced NuGet package (`-Steps SolutionCli`), recording wall-clock time, phase timings, and peak working-set / private memory (resetting `src/` and `tests/CodeAnalysis.CSharp.Tests/` after each run).
2. **`tests/Sample.Project` In-Process Breakdown** (`27` files, `100` diagnostics across `22` files)
   - Analysis — already formatted (`0` diagnostics, IDE steady state).
   - Analysis — unformatted (`100` diagnostics).
   - Single fix across all 27 files.
   - Fix All — per document.
   - Fix All — whole project (verify output matches single fix on 27/27 files and converges in 1 pass).
3. **Stress Cases** (`AdhocWorkspace`, Release)
   - Nested compact calls (depths `10, 12, 13, 14, 15, 16`) — analysis time & allocated bytes.
   - Flat collection `[1, 1, ...]` (`4k, 8k, 16k` entries) — analysis time & allocated bytes.
   - One-line methods (`250, 500, 1,000` methods) — analysis & single fix time + allocated bytes.
   - Fields `int xN=1;` (`50, 100, 200` fields) — analysis, single fix & Fix All time + allocated bytes.
   - Deep binary chains (`200, 400, 700, 1,000, 1,500` operands; run `1,000`/`1,500` in an isolated child process so stack overflows cannot crash the harness).
4. **Profiler Evidence (`dotTrace` + `dotMemory`)**
   - **dotTrace Sampling** on representative hotspots: `Sample.Project` formatted analysis, unformatted analysis, single fix, plus stress cases (`Nested 14`, `Collection 8k`, `Methods 500` fix).
   - **dotMemory** heap/allocation snapshots on memory-heavy scenarios (`Methods 500` fix, `Fields 100` Fix All, `Nested 14`, `Sample.Project` single fix).

## Running Measurements

- **Baseline / regression-sensitive runs:** 5 iterations (report min / median / max) when establishing a new baseline.
- **Comparison / verification runs:** 1 full run per workload (plus `dotTrace` and `dotMemory`) is sufficient when comparing against an established baseline unless a result is noisy or borderline.
- **Memory metrics:** Record **Memory Flow** (`GC.GetTotalAllocatedBytes(precise: true)`, cumulative allocations during the operation) alongside any dotMemory peak/retained heap observations. Always label clearly whether a figure is cumulative allocations or live heap size.

### Example Commands (`scripts/perf-baseline.ps1`)

```powershell
# Timings (use -Iterations 1 for comparison runs, default 5 for baselines)
pwsh scripts/perf-baseline.ps1 -OutDir artifacts/perf/run

# Solution-wide dotnet format via the NuGet package (with peak memory tracking)
pwsh scripts/perf-baseline.ps1 -Steps Environment,SolutionCli -Iterations 3 -OutDir artifacts/perf/solution-cli

# dotTrace Sampling profiles
pwsh scripts/perf-baseline.ps1 -Steps Profile -OutDir artifacts/perf/run

# dotMemory snapshots
pwsh scripts/perf-baseline.ps1 -Steps Memory -OutDir artifacts/perf/run
```

## Recording Results

Save each completed report in `docs/performance/` using the date and 24-hour local time prefix, so reports sort in run order:

```text
docs/performance/YYYY_MM_DD_HHmm.md
```

(An optional short suffix names the run, such as `YYYY_MM_DD_HHmm_staged.md`.)

Every result file must record:
1. **Header metadata**: date, git commit SHA / branch, CPU / RAM / OS, `.NET` SDK & runtime version, Roslyn version, build configuration (`Release`), and iteration count (`×5` median or `×1`).
2. **End-to-End table** (`dotnet test`, `dotnet format analyzers` on `tests/Sample.Project`).
3. **`tests/Sample.Project` In-Process table** (time, cumulative allocated bytes, slowest file).
4. **Stress Cases table** (all 5 families, noting any failures/stack overflows).
5. **Profiler summary** (`dotTrace` top inclusive hotspots and `dotMemory` observations).
6. **Delta vs. previous baseline** (for follow-up runs) and key takeaways.
