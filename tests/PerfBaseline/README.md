# PerfBaseline

Repeatable Release-mode measurement harness for the ASCA0001 analyzer and code fix ([#563](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/563), [#443](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/443)).
Not in the solution, not packed, and it never changes `src/` permanently.

## Run

```powershell
# Default steps: Environment, Build, TestSuite (x5), SampleCli (dotnet format x5), Harness (x5).
pwsh scripts/perf-baseline.ps1 -OutDir artifacts/perf/<name>

# Pieces
pwsh scripts/perf-baseline.ps1 -Steps Build,Harness -HarnessArgs '--scenario','stress','--cases','nested,fields'
pwsh scripts/perf-baseline.ps1 -Steps Profile      # dotTrace Sampling: hotspots
pwsh scripts/perf-baseline.ps1 -Steps CallCounts   # dotTrace Tracing: exact call counts
pwsh scripts/perf-baseline.ps1 -Steps Memory       # dotMemory allocation snapshots (.dmw, open in the GUI)
pwsh scripts/perf-baseline.ps1 -Steps Counters     # applies counters.patch, runs, reverts src/
```

Results land in `-OutDir` (default `artifacts/perf/<timestamp>`, git-ignored): `*.json` raw data, `harness.md`, `profiles.md`, `call-counts.md` and `counters.md` tables, logs, `.dtp` / `.dmw` snapshots.

Profiler steps need the JetBrains command-line tools:

- `dottrace` global tool (`dotnet tool install -g JetBrains.dotTrace.GlobalTools`), found on `PATH` or in `~/.dotnet/tools`;
- `Reporter.exe` from `JetBrains.dotTrace.CommandLineTools.windows-x64` and `dotMemory.exe` from `JetBrains.dotMemory.Console.windows-x64`, extracted anywhere under `%LOCALAPPDATA%\JetBrains\CommandLineTools`.

## What the harness measures

- Engine ops call the real internal `StructuralHonesty.AnalyzeTree` / `StructuralHonesty.Fix` (reflection, no `InternalsVisibleTo`), with a fresh `SemanticModel` per call from a warm `Compilation`.
- Driver ops run `StructuralHonestyAnalyzer` through `CompilationWithAnalyzers` and Fix All through the provider's `GetFixAllProvider()` (`BatchFixer`).
- Every iteration starts after a full GC. Wall time uses `Stopwatch`; allocations use `GC.GetAllocatedBytesForCurrentThread` (engine, single thread) and `GC.GetTotalAllocatedBytes(true)` (driver and Fix All, multi-threaded).
- Up to `--iterations` (5) per series. A series stops early once the next iteration would pass `--budget` (300 s) or a per-iteration timeout (30 s for nested calls); the outcome column says so.
- Stress inputs (issue #443): nested compact calls, flat one-per-line collection, N one-line methods, N `int xN=1;` fields, N-operand `a + … + a`. Binary chains of 1,000 and 1,500 operands run in child processes.
- `Sample.Project` is loaded from the exact csc command line MSBuild produces (`-getItem:CscCommandLineArgs`), so references, the extern alias and `.editorconfig` match the CLI. The in-memory fix is checked against the files `dotnet format` wrote.

## Profiling and counters

- `PerfBaseline.exe --workload "<name>" --repeat N` runs one named workload (see `Workloads.All` in `Counters.cs`) after a warmup. Started under `dottrace --use-api` or `dotMemory --use-api`, it collects only around the workload runs.
- CPU hotspots, call counts and allocations come from dotTrace and dotMemory.
- `CallCounts` runs Tracing with `DOTNET_JITMinOpts=1`: with optimized JIT, Tracing misses inlined calls (`VisitTwice` 389 of 502 on `fields 100 Fix`). With MinOpts its counts equal the patched counters exactly. Expect a large slowdown (Sample single fix ~31 min) and treat its times as meaningless; run workloads in parallel with `-CountWorkloads` and separate `-OutDir`s if needed. Snapshots are large (nested 14: 6.4 GB); the Sample Fix All trace needed an 18 GB mapping and failed on a disk with less free space. `counters.patch` adds only what a profiler cannot show: branch outcomes (VisitTwice pass 1 / pass 2 changes, `WithLatestSiblings` rebuilds), loop iterations (`ReplaceInContext` ancestor steps) and which tree a text or line query hits (original, annotated or a rewritten tree) and whether it builds that tree's text.
- Regenerate `counters.patch` from a clean `src/` with `counters/make-counters-patch.ps1`; it fails loudly when an anchor moved.
- `PerfBaseline.exe --counters` needs the patched build; timing runs refuse it.

```powershell
dottrace start --profiling-type=Sampling --use-api --save-to=<file>.dtp -- tests/PerfBaseline/bin/Release/net10.0/PerfBaseline.exe --workload "methods 500 Fix" --repeat 1
```
