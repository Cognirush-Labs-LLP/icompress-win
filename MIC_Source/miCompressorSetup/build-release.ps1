<#
.SYNOPSIS
Builds the GitHub/SourceForge release: the installer and the portable zip.

.DESCRIPTION
The GitHub workflow (.github/workflows/release.yml) runs this same script, so a release built here matches the one CI builds.
Output goes to MIC_Source\miCompressorSetup\Output\:
  MassImageCompressorInstallerV<x_y_z>.exe   release asset
  MassImageCompressorPortableV<x_y_z>.zip    release asset
  release-notes.md                           draft notes: write the changes, the rest is filled in
  symbols\                                   native .pdb for reading crash dumps (not a release asset)

.PARAMETER Tag
The release tag, e.g. V4.3.0. The script stops unless it matches the version in the code. CI passes it on tag pushes.

.PARAMETER SkipTests
Skip the integration tests, for a quicker local build. CI always runs them.

.EXAMPLE
.\build-release.ps1
.\build-release.ps1 -Tag V4.3.0
#>
param(
    [string]$Tag,
    [switch]$SkipTests
)

. "$PSScriptRoot\release-common.ps1"

$version = Get-AppVersion -Tag $Tag
$fileVersion = $version.Replace('.', '_')
$distDir = Join-Path $SetupDir 'dist'
$outDir = Join-Path $SetupDir 'Output'
$installerName = "MassImageCompressorInstallerV$fileVersion.exe"
$portableName = "MassImageCompressorPortableV$fileVersion"
$iscc = Find-Iscc

if (-not $SkipTests) {
    Write-Host "`n== Integration tests" -ForegroundColor Cyan
    # Network tests read the live version page, so they are left out of release builds.
    Invoke-Native dotnet @('test', $TestProject, '-p:Platform=x64', '--filter', 'Category!=Network')
}

Write-Host "`n== Publish (native AOT, unpackaged)" -ForegroundColor Cyan
Clear-AppReleaseOutput
New-EmptyDirectory $distDir
New-EmptyDirectory $outDir
# The installer ships the unpackaged app, so MSIX packaging stays off. The native .pdb (~68 MB) stays out of dist; it is copied to Output\symbols below.
$portable = @('-c', 'Release', '-p:WindowsPackageType=None', '-p:GenerateAppxPackageOnBuild=false')
Invoke-Native dotnet (@('build', $AppProject) + $portable)
Invoke-Native dotnet (@('publish', $AppProject, '-r', 'win-x64', '--self-contained', 'true', '-p:CopyOutputSymbolsToPublishDirectory=false', '-o', $distDir) + $portable)

Write-Host "`n== Portable zip" -ForegroundColor Cyan
# Same layout as earlier releases: <name>/Run_MassImageCompressor.bat and <name>/dist/...
# Entries are added one by one with '/' separators: ZipFile.CreateFromDirectory in Windows PowerShell 5.1 writes '\', which other tools misread and which would differ from the CI build.
$zipPath = Join-Path $outDir "$portableName.zip"
Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::Open($zipPath, [System.IO.Compression.ZipArchiveMode]::Create)
try {
    $optimal = [System.IO.Compression.CompressionLevel]::Optimal
    [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, (Join-Path $SetupDir 'portable\Run_MassImageCompressor.bat'), "$portableName/Run_MassImageCompressor.bat", $optimal)
    foreach ($file in Get-ChildItem -LiteralPath $distDir -Recurse -File) {
        $entry = "$portableName/dist/" + $file.FullName.Substring($distDir.Length + 1).Replace('\', '/')
        [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $file.FullName, $entry, $optimal)
    }
}
finally { $zip.Dispose() }

Write-Host "`n== Installer" -ForegroundColor Cyan
Invoke-Native $iscc @('/Q', "/O$outDir", (Join-Path $SetupDir 'MIC_Setup.iss'))
$installerPath = Join-Path $outDir $installerName
if (-not (Test-Path $installerPath)) { throw "Inno Setup didn't produce $installerPath" }

Write-Host "`n== Symbols" -ForegroundColor Cyan
$pdb = Get-ChildItem -Path (Join-Path $AppProjectDir 'bin\Release') -Recurse -Filter 'Mass Image Compressor.pdb' |
    Where-Object { $_.Directory.Name -eq 'native' } | Select-Object -First 1
if (-not $pdb) { throw 'Native pdb not found under bin\Release\...\native' }
$symbolsDir = Join-Path $outDir 'symbols'
New-Item -ItemType Directory -Path $symbolsDir | Out-Null
Copy-Item -LiteralPath $pdb.FullName -Destination $symbolsDir

Write-Host "`n== Release notes" -ForegroundColor Cyan
$current = [version]$version
$previousTag = git -C $RepoDir tag --list 'V*' |
    Where-Object { $_ -match '^V(\d+(\.\d+){1,3})$' -and [version]$Matches[1] -lt $current } |
    Sort-Object { [version]$_.Substring(1) } -Descending |
    Select-Object -First 1
$changelog = if ($previousTag) { "**Full Changelog**: $RepoUrl/compare/$previousTag...V$version" } else { '' }
$hashRows = foreach ($file in @($installerPath, $zipPath)) {
    '| {0} | {1} |' -f (Split-Path $file -Leaf), (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash.ToLowerInvariant()
}
$notes = @"
# Mass Image Compressor release version $version

<!-- Write the changes for users here: short bullets, with issue numbers like (#5). Delete this line. -->
-


$changelog

## File Integrity
| FILENAME | SHA256 |
|--- |---|
$($hashRows -join "`n")

# Download
"@
$notesPath = Join-Path $outDir 'release-notes.md'
[System.IO.File]::WriteAllText($notesPath, $notes)

Write-Host "`nDone. Output in $outDir" -ForegroundColor Green
Get-ChildItem -LiteralPath $outDir -Recurse -File | ForEach-Object { '  {0,-50} {1,8:N1} MB' -f $_.FullName.Substring($outDir.Length + 1), ($_.Length / 1MB) }
