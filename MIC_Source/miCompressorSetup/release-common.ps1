# Shared by build-release.ps1 and build-store.ps1. Dot-source it: . "$PSScriptRoot\release-common.ps1"
# Works in Windows PowerShell 5.1 (local) and PowerShell 7 (GitHub Actions).

$ErrorActionPreference = 'Stop'

$SetupDir = $PSScriptRoot
$SourceDir = Split-Path $SetupDir -Parent
$RepoDir = Split-Path $SourceDir -Parent
$AppProjectDir = Join-Path $SourceDir 'miCompressor'
$AppProject = Join-Path $AppProjectDir 'miCompressor.csproj'
$TestProject = Join-Path $SourceDir 'miCompressor.IntegrationTests\miCompressor.IntegrationTests.csproj'
$RepoUrl = 'https://github.com/Cognirush-Labs-LLP/icompress-win'

# Publish compiles to native code (AOT), which needs the Visual Studio C++ build tools. The compiler finds them through vswhere.exe, which Visual Studio installs here.
$env:PATH = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer;$env:PATH"

# Runs a native command and stops the script if it fails. PowerShell doesn't stop on a non-zero exit code by itself.
function Invoke-Native {
    param([Parameter(Mandatory)][string]$Exe, [string[]]$Arguments = @())
    Write-Host "> $Exe $($Arguments -join ' ')" -ForegroundColor DarkGray
    & $Exe @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Exe failed with exit code $LASTEXITCODE" }
}

function Get-VersionFrom {
    param([string]$File, [string]$Pattern)
    $text = Get-Content -LiteralPath $File -Raw
    $m = [regex]::Match($text, $Pattern)
    if (-not $m.Success) { throw "Can't find the version in $File (pattern: $Pattern)" }
    return $m.Groups[1].Value
}

# The version is set by hand in four files. Returns it when they all agree, otherwise stops and lists them.
# With -Tag, the tag must be exactly V<version>, e.g. V4.3.0.
function Get-AppVersion {
    param([string]$Tag)

    $found = [ordered]@{
        'CodeConsts.cs (Version)'                 = Get-VersionFrom (Join-Path $AppProjectDir 'core\common\CodeConsts.cs') 'const string Version = "([^"]+)"'
        'miCompressor.csproj (<Version>)'         = Get-VersionFrom $AppProject '<Version>([^<]+)</Version>'
        'MIC_Setup.iss (MICAppVersion)'           = Get-VersionFrom (Join-Path $SetupDir 'MIC_Setup.iss') '#define MICAppVersion "([^"]+)"'
        'Package.appxmanifest (Identity Version)' = ([xml](Get-Content -LiteralPath (Join-Path $AppProjectDir 'Package.appxmanifest') -Raw)).Package.Identity.Version
    }

    $version = $found['CodeConsts.cs (Version)']
    $problems = @()
    if ($version -notmatch '^\d+\.\d+\.\d+$') { $problems += "CodeConsts.Version '$version' is not major.minor.patch" }
    foreach ($key in $found.Keys) {
        $expected = if ($key -like 'Package.appxmanifest*') { "$version.0" } else { $version }
        if ($found[$key] -ne $expected) { $problems += "$key is '$($found[$key])', expected '$expected'" }
    }
    if ($Tag -and $Tag -cne "V$version") { $problems += "Tag '$Tag' doesn't match the version: expected 'V$version'" }

    if ($problems.Count -gt 0) {
        $found.GetEnumerator() | ForEach-Object { Write-Host ("  {0,-42} {1}" -f $_.Key, $_.Value) }
        throw "Version check failed:`n  " + ($problems -join "`n  ")
    }
    Write-Host "Version $version" -ForegroundColor Green
    return $version
}

# Inno Setup 6 installs to Program Files (x86), Inno Setup 7 to Program Files; a per-user install goes to LocalAppData.
function Find-Iscc {
    $onPath = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($onPath) { return $onPath.Source }
    foreach ($root in @($env:ProgramFiles, ${env:ProgramFiles(x86)}, "$env:LOCALAPPDATA\Programs")) {
        if (-not $root) { continue }
        $iscc = Get-ChildItem -Path $root -Directory -Filter 'Inno Setup *' -ErrorAction SilentlyContinue |
            Sort-Object Name -Descending |
            ForEach-Object { Join-Path $_.FullName 'ISCC.exe' } |
            Where-Object { Test-Path $_ } |
            Select-Object -First 1
        if ($iscc) { return $iscc }
    }
    throw 'Inno Setup (ISCC.exe) not found. Install Inno Setup 6 or 7.'
}

# Visual Studio's 64-bit MSBuild. The Store packaging steps (symbols, .msixupload) don't run under `dotnet`, and under the 32-bit MSBuild in Bin\ they look for the symbols tool in the wrong place.
function Find-MSBuild {
    $msbuild = vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\amd64\MSBuild.exe' | Select-Object -First 1
    if (-not $msbuild) { throw 'Visual Studio MSBuild (64-bit) not found. Install Visual Studio with the WinUI application development workload.' }
    return $msbuild
}

# Deletes the app's Release build output, so a Store build and a GitHub build never share compiled code (the Store flag is a compile-time constant).
# Output lands in bin\Release when no platform is given on the command line, and in bin\x64\Release when -p:Platform=x64 is.
function Clear-AppReleaseOutput {
    foreach ($dir in @('bin\Release', 'obj\Release', 'bin\x64\Release', 'obj\x64\Release')) {
        $path = Join-Path $AppProjectDir $dir
        if (Test-Path $path) {
            Write-Host "Deleting $path"
            Remove-Item -LiteralPath $path -Recurse -Force
        }
    }
}

function New-EmptyDirectory {
    param([string]$Path)
    if (Test-Path $Path) { Remove-Item -LiteralPath $Path -Recurse -Force }
    New-Item -ItemType Directory -Path $Path | Out-Null
}
