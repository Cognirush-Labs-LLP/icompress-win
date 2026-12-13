# Builds the sample "data" folder that the Store screenshots show (see README.md, Sample data).
# Files are hard links to the originals in $Source, so the folder takes no extra disk space.
# $Source and $Target must be on the same drive. Rerunning replaces $Target.
param(
  [string]$Source = 'D:\work\cognirush\data',
  [string]$Target = 'D:\Photos\data'
)
$ErrorActionPreference = 'Stop'
$jpegs = Join-Path $Source 'JPEG,PNG,HEIC, TIFF, WebP, RAW\jpeg_images'

# Sub-folder => files, repeated in turn until the count is reached, named <prefix><number><extension>.
$plan = @(
  @{ Dir = 'Vacation';     Count = 40; Prefix = 'IMG_2';  Files = 'chakdol.jpg','rasta.jpg','mahal.jpg','hathi.jpg' }
  @{ Dir = 'Nature';       Count = 25; Prefix = 'DSC_3';  Files = 'surajmukhi.jpg','hathi.jpg','rasta.jpg' }
  @{ Dir = 'Phone Camera'; Count = 30; Prefix = 'IMG_4';  Files = 'surajmukhi.jpg','chakdol.jpg','hathi_compressed.heic','temp\raw_images\CR3_sample.heic','temp\raw_images\DNG_Sample.heic','temp\raw_images\ARW_sample.heic' }
  @{ Dir = 'RAW';          Count = 7;  Prefix = 'DSC_5';  Files = (Get-ChildItem (Join-Path $Source 'raw_images') -File | Where-Object Name -ne '.DS_Store').FullName }
  @{ Dir = 'Website';      Count = 9;  Prefix = 'banner-'; Files = (Join-Path $Source 'jxl\red-room.png'),(Join-Path $Source 'jxl\red-room.webp'),(Join-Path $Source 'jxl\dice.png'),(Join-Path $Source 'low_color1.png'),(Join-Path $Source 'low_color_2.png'),(Join-Path $Source 'mix_low_and_high.png'),(Join-Path $Source 'w1.webp'),(Join-Path $Source 'PNG_Samples\pg-coral.png'),(Join-Path $Source 'PNG_Samples\ia-forrest.png') }
)

if (Test-Path $Target) { Remove-Item $Target -Recurse -Force }
foreach ($p in $plan) {
  $dir = New-Item -ItemType Directory -Force (Join-Path $Target $p.Dir)
  for ($i = 0; $i -lt $p.Count; $i++) {
    $file = $p.Files[$i % $p.Files.Count]
    if (-not [IO.Path]::IsPathRooted($file)) { $file = Join-Path $jpegs $file }
    $name = '{0}{1:D3}{2}' -f $p.Prefix, ($i + 1), [IO.Path]::GetExtension($file)
    New-Item -ItemType HardLink -Path (Join-Path $dir $name) -Target $file | Out-Null
  }
  '{0,-13} {1} files' -f $p.Dir, $p.Count
}

# The watermark for image 5, next to the sample folder: white text with a soft shadow on transparent.
Add-Type -AssemblyName System.Drawing
$mark = Join-Path (Split-Path $Target) 'watermark.png'
$bmp = New-Object System.Drawing.Bitmap 1100, 220
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.TextRenderingHint = 'AntiAliasGridFit'
$font = New-Object System.Drawing.Font 'Segoe UI Semibold', 110, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
$g.DrawString([char]0xA9 + ' Your Name', $font, (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(110, 0, 0, 0))), 14, 24)
$g.DrawString([char]0xA9 + ' Your Name', $font, [System.Drawing.Brushes]::White, 8, 18)
$bmp.Save($mark, [System.Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $bmp.Dispose()
"watermark     $mark"
