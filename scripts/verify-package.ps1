param(
    [Parameter(Mandatory = $true)]
    [string]$PackagePath,

    [Parameter(Mandatory = $true)]
    [string]$ExpectedRoslynFolder,

    [Parameter(Mandatory = $true)]
    [string]$TargetFramework,

    [string]$SdkVersion,

    [switch]$IncludeCSharp15SmokeTest
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

Add-Type -AssemblyName System.IO.Compression.FileSystem

$resolvedPackage = (Resolve-Path -LiteralPath $PackagePath).Path
Write-Host "Verifying package: $resolvedPackage"

$zip = [System.IO.Compression.ZipFile]::OpenRead($resolvedPackage)
try {
    $entries = $zip.Entries | ForEach-Object { $_.FullName }

    $libEntries = @($entries | Where-Object { $_ -like 'lib/*' })
    if ($libEntries.Count -gt 0) {
        throw "Unexpected lib/ entries in analyzer package: $($libEntries -join ', ')"
    }

    $requiredEntries = @(
        "analyzers/dotnet/$ExpectedRoslynFolder/cs/AndreiShenets.CodeAnalysis.CSharp.dll",
        "analyzers/dotnet/$ExpectedRoslynFolder/cs/AndreiShenets.CodeAnalysis.CSharp.CodeFixes.dll",
        'README.md'
    )

    foreach ($required in $requiredEntries) {
        if ($entries -notcontains $required) {
            throw "Missing required package entry '$required'. Present entries:`n$($entries -join "`n")"
        }
    }

    $nuspecEntry = $zip.Entries | Where-Object { $_.FullName -like '*.nuspec' } | Select-Object -First 1
    if ($null -eq $nuspecEntry) {
        throw 'Missing .nuspec in package.'
    }

    $reader = [System.IO.StreamReader]::new($nuspecEntry.Open())
    try {
        [xml]$nuspec = $reader.ReadToEnd()
    }
    finally {
        $reader.Dispose()
    }

    $metadata = $nuspec.package.metadata
    if ($metadata.developmentDependency -ne 'true') {
        throw "Expected <developmentDependency>true</developmentDependency>, got '$($metadata.developmentDependency)'."
    }

    $dependencies = @($metadata.SelectNodes('.//*[local-name()="dependency"]'))
    if ($dependencies.Count -gt 0) {
        throw "Expected empty <dependencies> in analyzer package, found $($dependencies.Count) dependency entries."
    }

    $packageId = $metadata.id
    $packageVersion = $metadata.version
    Write-Host "Archive and .nuspec verified: $packageId $packageVersion ($ExpectedRoslynFolder)"
}
finally {
    $zip.Dispose()
}

$tempDir = Join-Path ([System.IO.Path]::GetTempPath()) ("asca-smoke-" + [System.Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $tempDir | Out-Null

try {
    $feedDir = Split-Path -Parent $resolvedPackage

    if ($SdkVersion) {
        $globalJson = @"
{
  "sdk": {
    "version": "$SdkVersion",
    "rollForward": "latestFeature"
  }
}
"@
        Set-Content -Path (Join-Path $tempDir 'global.json') -Value $globalJson -NoNewline
    }

    $packagesDir = Join-Path $tempDir 'packages'
    $nugetConfig = @"
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <config>
    <add key="globalPackagesFolder" value="$packagesDir" />
  </config>
  <packageSources>
    <clear />
    <add key="local-smoke" value="$feedDir" />
  </packageSources>
</configuration>
"@
    Set-Content -Path (Join-Path $tempDir 'nuget.config') -Value $nugetConfig -NoNewline

    $langVersionElement = if ($IncludeCSharp15SmokeTest) { "`n    <LangVersion>preview</LangVersion>" } else { '' }
    $csproj = @"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>$TargetFramework</TargetFramework>
    <Nullable>enable</Nullable>$langVersionElement
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="$packageId" Version="$packageVersion" PrivateAssets="all" />
  </ItemGroup>
</Project>
"@
    Set-Content -Path (Join-Path $tempDir 'Smoke.csproj') -Value $csproj -NoNewline

    $sampleCode = @'
namespace Smoke;

public sealed class Sample
{
    public int Compute(int value)
    {
        var result =
            value + 1;
        return result;
    }
}
'@
    Set-Content -Path (Join-Path $tempDir 'Sample.cs') -Value $sampleCode -NoNewline

    if ($IncludeCSharp15SmokeTest) {
        $csharp15Code = @'
namespace Smoke;

public union Result(int, string);
'@
        Set-Content -Path (Join-Path $tempDir 'CSharp15Sample.cs') -Value $csharp15Code -NoNewline
    }

    Push-Location $tempDir
    try {
        $sdkInfo = & dotnet --version 2>&1
        Write-Host "Running consumer smoke test on .NET SDK $sdkInfo ($TargetFramework)..."

        $buildOutput = & dotnet build --nologo --verbosity normal 2>&1
        $exitCode = $LASTEXITCODE
        $outputText = ($buildOutput | Out-String)

        if ($exitCode -ne 0) {
            throw "Smoke-test build failed with exit code ${exitCode}:`n$outputText"
        }

        foreach ($forbidden in @('CS8032', 'CS9057', 'AD0001')) {
            if ($outputText -match $forbidden) {
                throw "Smoke-test build reported analyzer load failure '$forbidden':`n$outputText"
            }
        }

        if ($outputText -notmatch 'ASCA0001') {
            throw "Expected ASCA0001 diagnostic from loaded analyzer, but none was reported:`n$outputText"
        }

        Write-Host "Consumer smoke test passed ($packageId $packageVersion on SDK $sdkInfo): ASCA0001 reported cleanly."
    }
    finally {
        Pop-Location
    }
}
finally {
    Remove-Item -LiteralPath $tempDir -Recurse -Force -ErrorAction SilentlyContinue
}
