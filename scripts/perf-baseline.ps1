<#
.SYNOPSIS
    Repeatable Release-mode performance baseline for the ASCA0001 analyzer and code fix.

.DESCRIPTION
    Steps (run in this order by default; pick a subset with -Steps):
      Environment  machine, OS, SDK, runtime and commit facts
      Build        dotnet build -c Release of the solution and the harness
      TestSuite    full test suite, -Iterations times, wall time and counts
      SampleCli    dotnet format analyzers on tests/Sample.Project, -Iterations times, reset after every run
      SolutionCli  dotnet format analyzers on CodeAnalysis.CSharp.slnx via the NuGet package, -Iterations times, with peak memory, reset after every run
      Harness      in-process AdhocWorkspace scenarios (stress cases and Sample.Project breakdown)
      Profile      dotTrace Sampling snapshots of -ProfileWorkloads (collection limited to the workload through
                   JetBrains.Profiler.Api), exported with dotTrace Reporter to top own/total time tables
      Memory       dotMemory allocation snapshots (before/after the workload) of -MemoryWorkloads, for the GUI

    Every step writes its raw logs and a JSON result into -OutDir. Nothing under src/ is ever modified.

.EXAMPLE
    pwsh scripts/perf-baseline.ps1
    pwsh scripts/perf-baseline.ps1 -Iterations 1 -OutDir artifacts/perf/compare
    pwsh scripts/perf-baseline.ps1 -Steps Environment,Build,Harness -HarnessArgs '--scenario','stress'
#>
param(
    [ValidateSet('Environment', 'Build', 'TestSuite', 'SampleCli', 'SolutionCli', 'Harness', 'Profile', 'Memory')]
    [string[]]$Steps = @('Environment', 'Build', 'TestSuite', 'SampleCli', 'Harness'),

    [int]$Iterations = 5,

    [string]$OutDir,

    [string[]]$HarnessArgs = @(),

    # "<workload name>=<repeat>" pairs; names come from Workloads.All in tests/PerfBaseline/Workloads.cs.
    [string[]]$ProfileWorkloads = @(
        'sample analyze (unformatted)=5',
        'sample analyze (formatted)=3',
        'sample single fix=1',
        'methods 500 Fix=1',
        'nested 14 Analyze=2',
        'collection 8000 Analyze=2',
        'fields 100 FixAll=1'
    ),

    [int]$ProfileTop = 30,

    [string[]]$MemoryWorkloads = @(
        'methods 500 Fix=1',
        'fields 100 FixAll=1',
        'nested 14 Analyze=1',
        'sample single fix=1'
    )
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'
[System.Globalization.CultureInfo]::CurrentCulture = [System.Globalization.CultureInfo]::InvariantCulture

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
Set-Location $repoRoot

if (-not $OutDir) {
    $OutDir = Join-Path $repoRoot ("artifacts/perf/" + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}

New-Item -ItemType Directory -Force $OutDir | Out-Null
$OutDir = (Resolve-Path $OutDir).Path

$solution = 'CodeAnalysis.CSharp.slnx'
$testProject = 'tests/CodeAnalysis.CSharp.Tests/CodeAnalysis.CSharp.Tests.csproj'
$harnessProject = 'tests/PerfBaseline/PerfBaseline.csproj'
$sampleProject = 'tests/Sample.Project/Sample.Project.csproj'
$samplePath = 'tests/Sample.Project'

function Write-Json($Value, [string]$Name) {
    $path = Join-Path $OutDir $Name
    $Value | ConvertTo-Json -Depth 8 | Set-Content -Encoding utf8 $path
    Write-Host "Wrote $path"
}

function Get-Stats([double[]]$Values) {
    $sorted = @($Values | Sort-Object)
    $count = $sorted.Count
    $median =
        if ($count % 2 -eq 1) {
            $sorted[[int][math]::Floor($count / 2)]
        }
        else {
            ($sorted[$count / 2 - 1] + $sorted[$count / 2]) / 2
        }

    [ordered]@{
        Min = [math]::Round($sorted[0], 2)
        Median = [math]::Round($median, 2)
        Max = [math]::Round($sorted[$count - 1], 2)
    }
}

function Invoke-Timed([string]$LogPath, [scriptblock]$Command) {
    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    $output = & $Command 2>&1
    $exitCode = $LASTEXITCODE
    $stopwatch.Stop()
    $output | ForEach-Object { "$_" } | Set-Content -Encoding utf8 $LogPath

    [pscustomobject]@{
        Seconds = $stopwatch.Elapsed.TotalSeconds
        ExitCode = $exitCode
        Output = ($output | ForEach-Object { "$_" }) -join "`n"
    }
}

function Assert-CleanPath([string]$Path) {
    $status = git status --porcelain -- $Path

    if ($status) {
        throw "Expected a clean '$Path' but git status reports:`n$status"
    }
}

if ('Environment' -in $Steps) {
    $cpu = Get-CimInstance Win32_Processor | Select-Object -First 1
    $computer = Get-CimInstance Win32_ComputerSystem
    $os = Get-CimInstance Win32_OperatingSystem

    $environment =
        [ordered]@{
            Commit = (git rev-parse HEAD)
            Branch = (git branch --show-current)
            SrcClean = -not (git status --porcelain -- src)
            Cpu = $cpu.Name.Trim()
            Cores = $cpu.NumberOfCores
            LogicalProcessors = $cpu.NumberOfLogicalProcessors
            RamGiB = [math]::Round($computer.TotalPhysicalMemory / 1GB, 1)
            Os = "$($os.Caption) $($os.Version) build $($os.BuildNumber)"
            SdkVersion = (dotnet --version)
            Sdks = @(dotnet --list-sdks)
            Runtimes = @(dotnet --list-runtimes | Where-Object { $_ -like 'Microsoft.NETCore.App*' })
            PowerShell = $PSVersionTable.PSVersion.ToString()
        }

    Write-Json $environment 'environment.json'
}

if ('Build' -in $Steps) {
    $build = Invoke-Timed (Join-Path $OutDir 'build-solution.log') { dotnet build $solution -c Release }

    if ($build.ExitCode -ne 0) {
        throw "Solution build failed; see build-solution.log"
    }

    $harnessBuild = Invoke-Timed (Join-Path $OutDir 'build-harness.log') { dotnet build $harnessProject -c Release }

    if ($harnessBuild.ExitCode -ne 0) {
        throw "Harness build failed; see build-harness.log"
    }
}

if ('TestSuite' -in $Steps) {
    $runs = @()

    for ($index = 1; $index -le $Iterations; $index++) {
        Write-Host "Test suite run $index/$Iterations"
        $log = Join-Path $OutDir "test-run-$index.log"
        $run = Invoke-Timed $log { dotnet test $testProject -c Release --no-build }

        # Microsoft.Testing.Platform summary lines: "total: N", "failed: N", "succeeded: N", "skipped: N".
        $summary =
            [regex]::Match(
                $run.Output,
                'total:\s*(\d+)[,\s]*failed:\s*(\d+)[,\s]*succeeded:\s*(\d+)[,\s]*skipped:\s*(\d+)'
            )

        $runs +=
            [ordered]@{
                Run = $index
                Seconds = [math]::Round($run.Seconds, 2)
                ExitCode = $run.ExitCode
                Total = if ($summary.Success) { [int]$summary.Groups[1].Value } else { $null }
                Failed = if ($summary.Success) { [int]$summary.Groups[2].Value } else { $null }
                Passed = if ($summary.Success) { [int]$summary.Groups[3].Value } else { $null }
                Skipped = if ($summary.Success) { [int]$summary.Groups[4].Value } else { $null }
            }

        Write-Host ("  {0:N2} s, exit {1}" -f $run.Seconds, $run.ExitCode)
    }

    Write-Json ([ordered]@{ Runs = $runs; Stats = (Get-Stats ($runs | ForEach-Object { $_.Seconds })) }) 'test-suite.json'
}

if ('SampleCli' -in $Steps) {
    Assert-CleanPath $samplePath

    # Restore and build once so every timed run starts from the same warm state.
    $prepare = Invoke-Timed (Join-Path $OutDir 'sample-cli-prepare.log') { dotnet build $sampleProject -c Release }

    if ($prepare.ExitCode -ne 0) {
        throw "Sample.Project build failed; see sample-cli-prepare.log"
    }

    # dotnet format has no configuration switch; MSBuild reads Configuration from the environment, so the
    # workspace resolves the analyzer references to src/*/bin/Release. No bin/Debug analyzer may exist, so a
    # run that changes files proves the Release analyzers were loaded.
    foreach ($debugOutput in 'src/CodeAnalysis.CSharp/bin/Debug', 'src/CodeAnalysis.CSharp.CodeFixes/bin/Debug') {
        if (Test-Path $debugOutput) {
            throw "Remove $debugOutput first so dotnet format cannot load a Debug analyzer."
        }
    }

    $previousConfiguration = $env:Configuration
    $env:Configuration = 'Release'
    $runs = @()

    for ($index = 1; $index -le $Iterations; $index++) {
        Assert-CleanPath $samplePath
        Write-Host "dotnet format run $index/$Iterations"
        $log = Join-Path $OutDir "sample-cli-run-$index.log"

        $run =
            Invoke-Timed $log {
                dotnet format analyzers $sampleProject --diagnostics ASCA0001 --severity info
            }

        $changed = @(git diff --name-only -- $samplePath)
        $stat = (git diff --shortstat -- $samplePath) -join ''

        if ($index -eq 1) {
            git diff --stat -- $samplePath | Set-Content -Encoding utf8 (Join-Path $OutDir 'sample-cli-run-1.diffstat.txt')
            git diff -- $samplePath | Set-Content -Encoding utf8 (Join-Path $OutDir 'sample-cli-run-1.diff')

            # Keep the formatted files so the harness can compare its in-memory fix with the CLI result.
            foreach ($file in $changed) {
                $relative = $file.Substring($samplePath.Length + 1)
                $target = Join-Path $OutDir "sample-cli-formatted/$relative"
                New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
                Copy-Item $file $target
            }
        }

        git checkout -- $samplePath
        Assert-CleanPath $samplePath

        $runs +=
            [ordered]@{
                Run = $index
                Seconds = [math]::Round($run.Seconds, 2)
                ExitCode = $run.ExitCode
                FilesChanged = $changed.Count
                ShortStat = $stat.Trim()
            }

        Write-Host ("  {0:N2} s, exit {1}, {2} files changed" -f $run.Seconds, $run.ExitCode, $changed.Count)
    }

    $env:Configuration = $previousConfiguration
    Write-Json ([ordered]@{ Runs = $runs; Stats = (Get-Stats ($runs | ForEach-Object { $_.Seconds })) }) 'sample-cli.json'
}

if ('SolutionCli' -in $Steps) {
    $solutionPaths = @('src', 'tests/CodeAnalysis.CSharp.Tests')

    foreach ($path in $solutionPaths) {
        Assert-CleanPath $path
    }

    $packageProps = Get-Content -Raw 'Directory.Packages.props'
    $versionMatch = [regex]::Match($packageProps, 'Include="AndreiShenets\.CodeAnalysis\.CSharp"\s+Version="([^"]+)"')

    if (-not $versionMatch.Success) {
        throw 'Could not find AndreiShenets.CodeAnalysis.CSharp PackageVersion in Directory.Packages.props.'
    }

    $packageVersion = $versionMatch.Groups[1].Value
    $prepare = Invoke-Timed (Join-Path $OutDir 'solution-cli-prepare.log') { dotnet restore $solution }

    if ($prepare.ExitCode -ne 0) {
        throw "Solution restore failed; see solution-cli-prepare.log"
    }

    $nugetRoot =
        if ($env:NUGET_PACKAGES) {
            $env:NUGET_PACKAGES
        }
        else {
            Join-Path $env:USERPROFILE '.nuget/packages'
        }

    $pkgDir = Join-Path $nugetRoot "andreishenets.codeanalysis.csharp/$packageVersion"
    $metaPath = Join-Path $pkgDir '.nupkg.metadata'
    $packageSource = if (Test-Path $metaPath) { (Get-Content -Raw $metaPath | ConvertFrom-Json).source } else { $null }
    $analyzerDll =
        Get-ChildItem -Path $pkgDir -Recurse -Filter 'AndreiShenets.CodeAnalysis.CSharp.dll' -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName
    $productVersion =
        if ($analyzerDll) {
            [System.Diagnostics.FileVersionInfo]::GetVersionInfo($analyzerDll).ProductVersion
        }
        else {
            $null
        }

    Write-Host "SolutionCli package: AndreiShenets.CodeAnalysis.CSharp $packageVersion (source: $packageSource, product: $productVersion)"

    $runs = @()

    for ($index = 1; $index -le $Iterations; $index++) {
        foreach ($path in $solutionPaths) {
            Assert-CleanPath $path
        }

        Write-Host "dotnet format solution run $index/$Iterations"
        $log = Join-Path $OutDir "solution-cli-run-$index.log"
        $errLog = Join-Path $OutDir "solution-cli-run-$index.err.log"

        $beforeIds = @(Get-Process dotnet -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Id)
        $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
        $proc =
            Start-Process -FilePath dotnet -ArgumentList @(
                'format',
                'analyzers',
                $solution,
                '--no-restore',
                '--diagnostics',
                'ASCA0001',
                'ASCA0002',
                'ASCA0003',
                'ASCA0004',
                'ASCA0005',
                'ASCA0006',
                '--severity',
                'warn',
                '--verbosity',
                'diagnostic'
            ) -NoNewWindow -PassThru -RedirectStandardOutput $log -RedirectStandardError $errLog

        $peakWs = 0L
        $peakPriv = 0L

        while (-not $proc.HasExited) {
            $procs = Get-Process dotnet -ErrorAction SilentlyContinue | Where-Object { $_.Id -notin $beforeIds }
            $sumWs = ($procs | Measure-Object -Property WorkingSet64 -Sum).Sum
            $sumPriv = ($procs | Measure-Object -Property PrivateMemorySize64 -Sum).Sum

            if ($sumWs -gt $peakWs) {
                $peakWs = $sumWs
            }

            if ($sumPriv -gt $peakPriv) {
                $peakPriv = $sumPriv
            }

            Start-Sleep -Milliseconds 200
        }

        $stopwatch.Stop()
        $exitCode = $proc.ExitCode

        $changed = @(git diff --name-only -- @solutionPaths)
        $stat = (git diff --shortstat -- @solutionPaths) -join ''

        if ($index -eq 1) {
            git diff --stat -- @solutionPaths | Set-Content -Encoding utf8 (Join-Path $OutDir 'solution-cli-run-1.diffstat.txt')
        }

        git checkout -- @solutionPaths

        foreach ($path in $solutionPaths) {
            Assert-CleanPath $path
        }

        $logText = Get-Content -Raw $log
        $formatCompleteMatch = [regex]::Match($logText, 'Format complete in (\d+)ms\.')
        $diagnosticsMatch = [regex]::Match($logText, 'Determining diagnostics\.\.\.[\s\S]*?Complete in (\d+)ms\.')
        $fixingMatch = [regex]::Match($logText, 'Fixing diagnostics\.\.\.[\s\S]*?Complete in (\d+)ms\.')

        $peakWsMb = [math]::Round($peakWs / 1MB, 1)
        $peakPrivMb = [math]::Round($peakPriv / 1MB, 1)

        $runs +=
            [ordered]@{
                Run = $index
                Seconds = [math]::Round($stopwatch.Elapsed.TotalSeconds, 2)
                FormatCompleteMs = if ($formatCompleteMatch.Success) { [int]$formatCompleteMatch.Groups[1].Value } else { $null }
                DiagnosticsMs = if ($diagnosticsMatch.Success) { [int]$diagnosticsMatch.Groups[1].Value } else { $null }
                FixingMs = if ($fixingMatch.Success) { [int]$fixingMatch.Groups[1].Value } else { $null }
                PeakWorkingSetMb = $peakWsMb
                PeakPrivateMemoryMb = $peakPrivMb
                ExitCode = $exitCode
                FilesChanged = $changed.Count
                ShortStat = $stat.Trim()
            }

        Write-Host (
            "  {0:N2} s (PeakWS {1:N1} MB, PeakPriv {2:N1} MB), exit {3}, {4} files changed" -f
                $stopwatch.Elapsed.TotalSeconds,
                $peakWsMb,
                $peakPrivMb,
                $exitCode,
                $changed.Count
        )
    }

    Write-Json (
        [ordered]@{
            PackageVersion = $packageVersion
            PackageSource = $packageSource
            AssemblyProductVersion = $productVersion
            Runs = $runs
            Stats = (Get-Stats ($runs | ForEach-Object { $_.Seconds }))
            PeakWorkingSetMb = (Get-Stats ($runs | ForEach-Object { $_.PeakWorkingSetMb }))
            PeakPrivateMemoryMb = (Get-Stats ($runs | ForEach-Object { $_.PeakPrivateMemoryMb }))
        }
    ) 'solution-cli.json'
}

function Invoke-Harness([string]$Name, [string[]]$Arguments) {
    $exe = Join-Path $repoRoot 'tests/PerfBaseline/bin/Release/net10.0/PerfBaseline.exe'

    if (-not (Test-Path $exe)) {
        throw "Harness is not built: $exe. Run -Steps Build first."
    }

    $allArguments = @('--repo', $repoRoot, '--out', (Join-Path $OutDir "$Name.json")) + $Arguments
    Write-Host "Harness: $exe $($allArguments -join ' ')"
    & $exe @allArguments 2>&1 | Tee-Object -FilePath (Join-Path $OutDir "$Name.log")

    if ($LASTEXITCODE -ne 0) {
        throw "Harness '$Name' failed with exit code $LASTEXITCODE"
    }
}

if ('Harness' -in $Steps) {
    Assert-CleanPath $samplePath
    $cliFormatted = Join-Path $OutDir 'sample-cli-formatted'
    $cliArguments = if (Test-Path $cliFormatted) { @('--cli-formatted', $cliFormatted) } else { @() }
    Invoke-Harness 'harness' (@('--iterations', "$Iterations") + $cliArguments + $HarnessArgs)
    Assert-CleanPath $samplePath
}

$harnessExe = Join-Path $repoRoot 'tests/PerfBaseline/bin/Release/net10.0/PerfBaseline.exe'

function Get-Slug([string]$Name) {
    ($Name -replace '[^A-Za-z0-9]+', '-').Trim('-').ToLowerInvariant()
}

function Get-DotTraceTools {
    $dottrace = (Get-Command dottrace -ErrorAction SilentlyContinue)?.Source

    if (-not $dottrace) {
        $dottrace = Join-Path $env:USERPROFILE '.dotnet/tools/dottrace.exe'
    }

    $reporter =
        Get-ChildItem (Join-Path $env:LOCALAPPDATA 'JetBrains/CommandLineTools') -Recurse -Filter Reporter.exe -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName

    if (-not (Test-Path $dottrace) -or -not $reporter) {
        throw 'Needs the dottrace global tool (JetBrains.dotTrace.GlobalTools) and Reporter.exe from ' +
            'JetBrains.dotTrace.CommandLineTools.windows-x64 under %LOCALAPPDATA%/JetBrains/CommandLineTools.'
    }

    return $dottrace, $reporter
}

# Profiles one workload with dotTrace (--use-api: only the workload runs are collected) and returns the
# Reporter's per-function rows (FQN, Calls, OwnTime, TotalTime in ms).
function Invoke-DotTrace([string]$Type, [string]$Entry, [string]$Directory, [string]$Pattern = '.*') {
    $dottrace, $reporter = Get-DotTraceTools
    $name, $repeat = $Entry -split '=', 2
    $slug = Get-Slug $name
    $snapshot = Join-Path $Directory "$slug.dtp"
    $report = Join-Path $Directory "$slug-report.xml"
    $patternFile = Join-Path $Directory 'pattern.xml'
    "<Patterns><Pattern>$([System.Security.SecurityElement]::Escape($Pattern))</Pattern></Patterns>" | Set-Content -Encoding utf8 $patternFile
    Write-Host "dotTrace $Type '$name' x$repeat"

    & $dottrace start "--profiling-type=$Type" --use-api --overwrite --no-check-for-updates "--save-to=$snapshot" `
        $harnessExe -- --workload $name --repeat $repeat --out (Join-Path $Directory "$slug.json") 2>&1 |
        Set-Content -Encoding utf8 (Join-Path $Directory "$slug.log")

    & $reporter report $snapshot "--pattern=$patternFile" "--save-to=$report" --overwrite 2>&1 |
        Set-Content -Encoding utf8 (Join-Path $Directory "$slug-reporter.log")

    [xml]$xml = Get-Content -Raw $report
    $end = Select-String -Path (Join-Path $Directory "$slug.log") -Pattern 'PROFILE-END' | Select-Object -Last 1

    [pscustomobject]@{
        Name = $name
        Repeat = $repeat
        Snapshot = $snapshot
        Workload = if ($end) { $end.Line.Trim() } else { '(no PROFILE-END line; see log)' }
        Functions = @($xml.Report.Function)
    }
}

if ('Profile' -in $Steps) {
    $directory = Join-Path $OutDir 'profiles'
    New-Item -ItemType Directory -Force $directory | Out-Null
    $markdown = [System.Text.StringBuilder]::new()

    foreach ($entry in $ProfileWorkloads) {
        $result = Invoke-DotTrace 'Sampling' $entry $directory
        [void]$markdown.AppendLine("### $($result.Name) (x$($result.Repeat), Sampling)")
        [void]$markdown.AppendLine()
        [void]$markdown.AppendLine("Snapshot: ``$($result.Snapshot)``. $($result.Workload)")
        [void]$markdown.AppendLine()

        foreach ($order in 'OwnTime', 'TotalTime') {
            [void]$markdown.AppendLine("| Top $ProfileTop by $order | Own ms | Total ms |")
            [void]$markdown.AppendLine('|---|---|---|')

            $result.Functions |
                Sort-Object { [double]$_.$order } -Descending |
                Select-Object -First $ProfileTop |
                ForEach-Object {
                    [void]$markdown.AppendLine(('| `{0}` | {1:N0} | {2:N0} |' -f $_.FQN, [double]$_.OwnTime, [double]$_.TotalTime))
                }

            [void]$markdown.AppendLine()
        }
    }

    $markdown.ToString() | Set-Content -Encoding utf8 (Join-Path $OutDir 'profiles.md')
    Write-Host "Wrote $(Join-Path $OutDir 'profiles.md')"
}

if ('Memory' -in $Steps) {
    $dotMemory =
        Get-ChildItem (Join-Path $env:LOCALAPPDATA 'JetBrains/CommandLineTools') -Recurse -Filter dotMemory.exe -ErrorAction SilentlyContinue |
            Select-Object -First 1 -ExpandProperty FullName

    if (-not $dotMemory) {
        throw 'Needs dotMemory.exe from JetBrains.dotMemory.Console.windows-x64 under %LOCALAPPDATA%/JetBrains/CommandLineTools.'
    }

    $directory = Join-Path $OutDir 'memory'
    New-Item -ItemType Directory -Force $directory | Out-Null

    foreach ($entry in $MemoryWorkloads) {
        $name, $repeat = $entry -split '=', 2
        $slug = Get-Slug $name
        Write-Host "dotMemory '$name' x$repeat"

        # The harness takes "before" and "after" snapshots with allocation collection around the workload.
        & $dotMemory start --use-api --no-check-for-updates --overwrite "--save-to-file=$(Join-Path $directory "$slug.dmw")" `
            $harnessExe -- --workload $name --repeat $repeat --out (Join-Path $directory "$slug.json") 2>&1 |
            Set-Content -Encoding utf8 (Join-Path $directory "$slug.log")
    }
}