# Renders every page in this folder to out/<page>.png, and every page in a language folder such as zh-Hans
# to out/<language>/<page>.png, with headless Microsoft Edge (see ../guide/README.md).
#   powershell -NoProfile -ExecutionPolicy Bypass -File screenshots\store\render.ps1            # 1920x1080
#   powershell -NoProfile -ExecutionPolicy Bypass -File screenshots\store\render.ps1 -Scale 2   # 3840x2160
param([int]$Scale = 1)
$ErrorActionPreference = 'Stop'

$edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge not found' }

$outRoot = Join-Path $PSScriptRoot 'out'
# Its own profile, so the user's Edge and its sign-in are left alone.
$edgeProfile = Join-Path $env:TEMP 'mic-store-render'

Add-Type -AssemblyName System.Drawing
$pages = @(Get-ChildItem $PSScriptRoot -Filter '*.html') + @(Get-ChildItem $PSScriptRoot -Directory | Where-Object Name -ne 'out' | Get-ChildItem -Filter '*.html')
foreach ($page in $pages | Sort-Object FullName) {
    $folder = $page.Directory.Name
    $out = if ($page.DirectoryName -eq $PSScriptRoot) { $outRoot } else { Join-Path $outRoot $folder }
    New-Item -ItemType Directory -Force $out | Out-Null
    $png = Join-Path $out ($page.BaseName + '.png')
    $name = if ($out -eq $outRoot) { $page.Name } else { "$folder/$($page.Name)" }
    if (Test-Path $png) { Remove-Item $png }
    Start-Process $edge -Wait -WindowStyle Hidden -ArgumentList @(
        '--headless=new', '--disable-gpu', '--hide-scrollbars', '--no-first-run',
        "--user-data-dir=`"$edgeProfile`"", "--force-device-scale-factor=$Scale",
        '--window-size=1920,1080', '--virtual-time-budget=3000',
        "--screenshot=`"$png`"", ([Uri]$page.FullName).AbsoluteUri)
    if (-not (Test-Path $png)) { throw "No screenshot for $name" }
    $img = [System.Drawing.Image]::FromFile($png)
    try { '{0,-26} {1} x {2}  {3:N0} KB' -f $name, $img.Width, $img.Height, ((Get-Item $png).Length / 1KB) } finally { $img.Dispose() }
}
