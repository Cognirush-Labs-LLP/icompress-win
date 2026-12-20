<#
Checks that every text fits on screen in one language. It drives the app through the same list of states every time:
every choice of every dropdown, every menu and dropdown list open, the dialogs, notes and error messages it can reach,
Preview, Edit, the watermark dialog, and a batch from start to done. At each state the app's own text check
(ui\common\TextFitCheck.cs) reports any text from lang\meta.csv that is cut off. A text set to end with "..." when too long is left out.

  powershell -NoProfile -ExecutionPolicy Bypass -File lang-check.ps1 -Language de [-Exe <published exe>] [-Runs batch]

-Runs picks the app sessions: settings (settings, menus, Preview, Edit, start screen) and batch (compressing, errors, warnings).
Both by default; batch alone takes a few minutes, enough after changing only a text shown while or after compressing.

Prints the cut-off texts and writes them to <OutDir>\lang-check-<language>.txt. Screenshots of the main states,
named <language>-*.png, go to <OutDir>\shots for a look at the whole screen. Exits with 1 if a text is cut off or a step failed.
Not covered: tooltips, the Microsoft Store version's dialogs, and dragging. Check those by hand.
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory = $true)][string]$Language,
    [string]$Exe,
    [ValidateSet('settings', 'batch')][string[]]$Runs = @('settings', 'batch'),
    [string]$OutDir = (Join-Path $env:TEMP 'mic-driver')
)
$ErrorActionPreference = 'Stop'

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
$driver = Join-Path $PSScriptRoot 'driver.ps1'

# Choices are named by their English text, as the driver's steps are. The driver finds their translation.
$english = [ordered]@{}
foreach ($t in Import-Csv (Join-Path $repo 'MIC_Source\miCompressor\lang\meta.csv') -Encoding UTF8) { $english[$t.Key] = $t.English }
function En([string[]]$keys) { $keys | ForEach-Object { $english[$_] } }
$locations = En 'LocationCompressedFolder', 'LocationNextToOriginal', 'LocationReplaceOriginal', 'LocationSpecificFolder'
$resizes = En 'ResizeKeepSame', 'ResizePercentage', 'ResizeMaxLongestEdge', 'ResizeMaxHeight', 'ResizeMaxWidth', 'ResizeFixedHeight', 'ResizeFixedWidth', 'ResizeFitInFrame', 'ResizeFixedInFrame'
# In list order: a long dropdown only holds the items near the one chosen, so a pick can't jump far.
$prints = En @($english.Keys | Where-Object { $_ -like 'Print*' -and $_ -notin 'PrintSize', 'PrintMargin' })
$formats = (En 'FormatKeepSame'), 'JPEG', 'PNG', 'WebP', 'AVIF', 'JPEG XL', 'GIF', (En 'FormatIcon')
$nameModes = En 'FilterContains', 'FilterStartsWith', 'FilterEndsWith', 'FilterGlob', 'FilterRegex'
$sizeModes = En 'FilterBiggerThan', 'FilterSmallerThan'
$L = $Language

# One app session through the settings, menus, Preview, Edit and the start screen, with the driver's sample image.
$settings = @('sleep:3', 'move:0,0', 'expand', 'fit', "shot:$L-main")
foreach ($x in $locations) { $settings += "location:$x", 'fit' }
$settings += 'open:OutputLocationSettingsDropDownButton', 'fit', "screen:$L-save-at", 'key:Esc'
foreach ($x in $resizes) { $settings += "pick:DimensionStrategyComboBox:$x", 'fit' }
$settings += 'open:DimensionStrategyComboBox', 'fit', "screen:$L-resize", 'key:Esc'
$settings += "pick:DimensionStrategyComboBox:$(En 'ResizeFitInFrame')"
foreach ($x in $prints) { $settings += "pick:PrintDimensionComboBox:$x", 'fit' }
$settings += 'open:PrintDimensionComboBox', 'fit', "screen:$L-print-sizes", 'key:Esc', "shot:$L-print"
$settings += "pick:DimensionStrategyComboBox:$(En 'ResizeKeepSame')"
foreach ($x in $formats) { $settings += "format:$x", 'fit' }
$settings += 'open:OutputFormatCombobox', 'fit', "screen:$L-format", 'key:Esc', "format:$(En 'FormatKeepSame')"
$settings += "click:$(En 'SkipSensitiveMetadata')", 'fit', "shot:$L-metadata", "click:$(En 'SkipSensitiveMetadata')"
$settings += 'open:ThumbnailModeButton', 'fit', "screen:$L-thumbnails", 'key:Esc'
$settings += "click:$(En 'FilterFileName')", "click:$(En 'FilterFileSize')", 'fit', "shot:$L-filters"
foreach ($x in $nameModes) { $settings += "pick:FileNameFilterModeDropdown:$x", 'fit' }
$settings += 'open:FileNameFilterModeDropdown', 'fit', 'key:Esc'
foreach ($x in $sizeModes) { $settings += "pick:FileSizeComparatorDropdown:$x", 'fit' }
$settings += 'open:FileSizeComparatorDropdown', 'fit', 'key:Esc', 'open:FileSizeUnitDropdown', 'fit', 'key:Esc'
$settings += "click:$(En 'FilterFileName')", "click:$(En 'FilterFileSize')"
$settings += "menu:$L-file-menu", 'fit'
$settings += 'type:FoderPathTextBox:C:\a|b', 'fit', 'type:FoderPathTextBox:C:\temp\con', 'fit', 'type:FoderPathTextBox:temp', 'fit', "shot:$L-path-error"
$settings += "location:$(En 'LocationNextToOriginal')", 'compress', 'fit', "screen:$L-prefix-dialog", 'key:Esc', "location:$(En 'LocationCompressedFolder')"
$settings += 'preview', 'fit', "click:$(En 'PreviewCompressed')", 'sleep:3', 'fit', "shot:$L-preview", 'click:BackButton'
$settings += 'edit', 'fit', 'type:EditWidthBox:99999', 'click:OK', 'fit', "shot:$L-edit-error"
$settings += 'type:EditWidthBox:1', 'type:EditHeightBox:1', 'click:OK', 'fit', "click:$(En 'Cancel')"
$settings += "click:$(En 'RemoveAll')", 'fit', "shot:$L-start", 'open:LanguageButton', 'fit', "screen:$L-language", 'key:Esc'
# Last, as the driver can't close it: Esc goes to its focused path box, and its buttons aren't in the window's UI Automation tree.
$settings += 'click:ApplyWatermarkCheckBox', 'click:WatermarkSettingsButton', 'fit', "screen:$L-watermark"

# A second session with a folder whose images are all in a sub-folder, plus one broken image and one TIFF, which is saved as JPEG:
# Nothing to Compress, then a batch with an error and a warning, then the same batch again for the warnings before compressing, canceled there.
# Dialogs are closed with Esc: their buttons aren't in the window's UI Automation tree.
$batchDir = Join-Path $OutDir 'lang-check-input'
if (Test-Path $batchDir) { Remove-Item $batchDir -Recurse -Force }
$sub = New-Item -ItemType Directory (Join-Path $batchDir 'photos\sub')
$sample = Join-Path $repo 'MIC_Source\miCompressor\Assets\SplashScreen.scale-400.png'
# Enough images for the Processing screen to stay up a few seconds: this sample takes seconds per image.
foreach ($i in 1..12) { Copy-Item $sample (Join-Path $sub "photo$i.png") }
[IO.File]::WriteAllBytes((Join-Path $sub 'broken.png'), [byte[]](1..200))
Add-Type -AssemblyName System.Drawing
$image = [Drawing.Image]::FromFile($sample)
try { $image.Save((Join-Path $sub 'scan.tif'), [Drawing.Imaging.ImageFormat]::Tiff) } finally { $image.Dispose() }
$batch = @('sleep:3', 'move:0,0', "location:$(En 'LocationCompressedFolder')", 'compress', 'fit', "screen:$L-nothing-dialog", 'key:Esc')
$batch += "click:$(En 'SubFolders')", 'compress', 'sleep:1', 'fit', "shot:$L-processing", 'finish', 'fit', "shot:$L-done"
$batch += "click:$((En 'Errors') -replace '\{0\}.*', '*')", 'fit', "shot:$L-errors", "click:$(En 'Back')"
$batch += "click:$((En 'Warnings') -replace '\{0\}.*', '*')", 'fit', "shot:$L-post-warnings", "click:$(En 'Back')"
$batch += 'compress', 'sleep:2', 'fit', "shot:$L-warnings", 'click:CancelCompression', 'fit'

$cut = [ordered]@{}
$failed = @()
$allRuns = @(@{ Name = 'settings'; Args = @(); Steps = $settings }, @{ Name = 'batch'; Args = @('-ImagePath', (Join-Path $batchDir 'photos')); Steps = $batch })
foreach ($run in $allRuns | Where-Object { $_.Name -in $Runs }) {
    Write-Output "== $($run.Name): $($run.Steps.Count) steps"
    $driverArgs = @('-NoProfile', '-ExecutionPolicy', 'Bypass', '-File', $driver, '-CleanConfig', '-Language', $Language, '-OutDir', $OutDir) + $run.Args
    if ($Exe) { $driverArgs += '-Exe', $Exe }
    $lastStep = ''
    & powershell.exe @driverArgs @($run.Steps) 2>&1 | ForEach-Object {
        $line = "$_"
        if ($line.StartsWith('== ') -and $line -ne '== fit') { $lastStep = $line.Substring(3) }
        elseif ($line.StartsWith('CUT OFF: ')) { if (-not $cut.Contains($line)) { $cut[$line] = $lastStep } }
        elseif ($line.StartsWith('STEP FAILED')) { $failed += "$($run.Name): $line (step: $lastStep)" }
    }
}

$report = @("Text check, language $Language, $(Get-Date -Format 'yyyy-MM-dd HH:mm')")
$report += if ($cut.Count -eq 0) { 'All texts fit.' } else { "$($cut.Count) cut off (key | text | problem | control, then the state it was found in):" }
foreach ($line in $cut.Keys) { $report += "  $($line.Substring(9))   [after: $($cut[$line])]" }
if ($failed) { $report += 'Steps that failed, so the states after them were not checked:'; $report += $failed | ForEach-Object { "  $_" } }
$report += "Screenshots: $(Join-Path $OutDir 'shots')\$L-*.png. Not covered: tooltips, the Store version's dialogs, dragging."
$reportFile = Join-Path $OutDir "lang-check-$Language.txt"
[IO.File]::WriteAllLines($reportFile, $report, (New-Object Text.UTF8Encoding($false)))
$report
"Report: $reportFile"
if ($cut.Count -gt 0 -or $failed) { exit 1 }
