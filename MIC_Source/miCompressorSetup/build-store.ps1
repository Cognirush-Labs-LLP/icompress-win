<#
.SYNOPSIS
Builds the Microsoft Store package (.msixupload) for upload to Partner Center. Runs locally only.

.DESCRIPTION
Builds with -p:StoreBuild=true, which turns on CodeConsts.IsForStoreDistribution: no donation, SourceForge or macOS links, Store review link, no update check.
No code or project file needs editing. The package is unsigned; the Store signs it.
Output: MIC_Source\miCompressorSetup\Output\store\miCompressor_<version>_x64.msixupload
It holds the .msix and the .appxsym (native symbols, so Partner Center can show crash stacks).
Needs Visual Studio with the WinUI application development workload and the C++ desktop tools (native AOT).

.EXAMPLE
.\build-store.ps1
#>

. "$PSScriptRoot\release-common.ps1"

$version = Get-AppVersion
$storeDir = Join-Path $SetupDir 'Output\store'
$msbuild = Find-MSBuild

Write-Host "`n== Store package (native AOT, MSIX)" -ForegroundColor Cyan
Clear-AppReleaseOutput
New-EmptyDirectory $storeDir
Invoke-Native $msbuild @(
    $AppProject, '/restore', '/t:Publish', '/m', '/nologo', '/v:m',
    '/p:Configuration=Release', '/p:Platform=x64', '/p:RuntimeIdentifier=win-x64',
    '/p:StoreBuild=true',
    '/p:GenerateAppxPackageOnBuild=true', '/p:UapAppxPackageBuildMode=StoreUpload', '/p:AppxBundle=Never',
    # The Store signs the package. With signing off, the csproj's temporary certificate must be off too, or its cleanup step fails.
    '/p:AppxPackageSigningEnabled=false', '/p:GenerateTemporaryStoreCertificate=false',
    "/p:AppxPackageDir=$storeDir\"
)

$upload = Join-Path $storeDir "miCompressor_$($version).0_x64.msixupload"
if (-not (Test-Path $upload)) { throw "Expected package not found: $upload" }
Write-Host "`nDone: $upload ($('{0:N1}' -f ((Get-Item $upload).Length / 1MB)) MB)" -ForegroundColor Green
