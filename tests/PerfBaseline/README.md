# PerfBaseline

Repeatable Release-mode measurement harness for the ASCA0001 analyzer and code fix ([#563](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/563), [#443](https://github.com/AndreiShenets/CodeAnalysis.CSharp/issues/443)).
Not in the solution, not packed, and it never modifies `src/`. See `docs/performance/README.md` for the full performance testing guide and dated result format.

## Run

```powershell
# Default steps: Environment, Build, TestSuite (x5), SampleCli (dotnet format x5), Harness (x5).
pwsh scripts/perf-baseline.ps1 -OutDir artifacts/perf/<name>

# Single-iteration comparison run or individual steps
pwsh scripts/perf-baseline.ps1 -Iterations 1 -OutDir artifacts/perf/<name>
pwsh scripts/perf-baseline.ps1 -Steps Build,Harness -HarnessArgs '--scenario','stress','--cases','nested,fields'
pwsh scripts/perf-baseline.ps1 -Steps Profile      # dotTrace Sampling: hotspots
pwsh scripts/perf-baseline.ps1 -Steps Memory       # dotMemory allocation snapshots (.dmw, open in the GUI)
```

Results land in `-OutDir` (default `artifacts/perf/<timestamp>`, git-ignored): `*.json` raw data, `harness.md`, `profiles.md`, logs, and `.dtp` / `.dmw` snapshots.

Profiler steps need the JetBrains command-line tools:

- `dottrace` global tool (`dotnet tool install -g JetBrains.dotTrace.GlobalTools`), found on `PATH` or in `~/.dotnet/tools`;
- `Reporter.exe` from `JetBrains.dotTrace.CommandLineTools.windows-x64` and `dotMemory.exe` from `JetBrains.dotMemory.Console.windows-x64`, extracted anywhere under `%LOCALAPPDATA%\JetBrains\CommandLineTools`.

## What the harness measures

- Engine ops call the real internal `StructuralHonesty.AnalyzeTree` / `StructuralHonesty.Fix` (reflection, no `InternalsVisibleTo`), with a fresh `SemanticModel` per call from a warm `Compilation`.
- Driver ops run `StructuralHonestyAnalyzer` through `CompilationWithAnalyzers` and Fix All through the provider's `GetFixAllProvider()`.
- Every iteration starts after a full GC. Wall time uses `Stopwatch`; allocations use `GC.GetAllocatedBytesForCurrentThread` (engine, single thread) and `GC.GetTotalAllocatedBytes(true)` (driver and Fix All, multi-threaded).
- Up to `--iterations` (5) per series. A series stops early once the next iteration would pass `--budget` (300 s) or a per-iteration timeout (30 s for nested calls); the outcome column says so.
- Stress inputs (issue #443): nested compact calls, flat one-per-line collection, N one-line methods, N `int xN=1;` fields, N-operand `a + … + a`. Binary chains of 1,000 and 1,500 operands run in child processes.
- `Sample.Project` is loaded from the exact csc command line MSBuild produces (`-getItem:CscCommandLineArgs`), so references, the extern alias and `.editorconfig` match the CLI. The in-memory fix is checked against the files `dotnet format` wrote.

## Profiling

`PerfBaseline.exe --workload "<name>" --repeat N` runs one named workload (see `Workloads.All` in `Workloads.cs`) after a warmup. Started under `dottrace --use-api` or `dotMemory --use-api`, it collects only around the workload runs:

```powershell
dottrace start --profiling-type=Sampling --use-api --save-to=<file>.dtp -- tests/PerfBaseline/bin/Release/net10.0/PerfBaseline.exe --workload "methods 500 Fix" --repeat 1
```
