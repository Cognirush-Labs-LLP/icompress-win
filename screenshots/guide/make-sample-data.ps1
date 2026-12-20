# Builds the sample "data" folder that the Store screenshots show (see README.md, Sample data),
# and the photo folder the trailer shows (see trailer.md, Before recording).
# Files are hard links to the originals in $Source, so the folders take no extra disk space.
# $Source and the targets must be on the same drive. Rerunning replaces the targets.
param(
  [string]$Source = 'D:\work\cognirush\data',
  [string]$Target = 'D:\Photos\data',
  [string]$TrailerTarget = 'D:\Photos\Trip\Holiday 2026'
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

# The trailer shows every photo as a thumbnail and the first one large: camera photos only, sunflower first.
$trailerPlan = @(
  @{ Dir = 'Day 1'; Count = 8; Prefix = 'IMG_1'; Files = 'surajmukhi.jpg','chakdol.jpg','hathi.jpg','rasta.jpg','mahal.jpg' }
  @{ Dir = 'Day 2'; Count = 8; Prefix = 'IMG_2'; Files = 'chakdol.jpg','rasta.jpg','surajmukhi.jpg','mahal.jpg','hathi.jpg' }
  @{ Dir = 'Day 3'; Count = 8; Prefix = 'IMG_3'; Files = 'hathi.jpg','mahal.jpg','chakdol.jpg','surajmukhi.jpg','rasta.jpg' }
)

foreach ($set in @(@($Target, $plan), @($TrailerTarget, $trailerPlan))) {
  $root, $folders = $set
  if (Test-Path $root) { Remove-Item $root -Recurse -Force }
  foreach ($p in $folders) {
    $dir = New-Item -ItemType Directory -Force (Join-Path $root $p.Dir)
    for ($i = 0; $i -lt $p.Count; $i++) {
      $file = $p.Files[$i % $p.Files.Count]
      if (-not [IO.Path]::IsPathRooted($file)) { $file = Join-Path $jpegs $file }
      $name = '{0}{1:D3}{2}' -f $p.Prefix, ($i + 1), [IO.Path]::GetExtension($file)
      New-Item -ItemType HardLink -Path (Join-Path $dir $name) -Target $file | Out-Null
    }
    '{0,-26} {1} files' -f (Join-Path $root $p.Dir), $p.Count
  }
}

# The watermarks for image 5, next to the sample folder: white text with a soft shadow on transparent.
# One per Store language. Chinese is written as code points, because Windows PowerShell reads this file as ANSI.
Add-Type -AssemblyName System.Drawing
$marks = @(
  @{ File = 'watermark.png';         Text = 'Your Name';                                    Font = 'Segoe UI Semibold' }
  @{ File = 'watermark-zh-Hans.png'; Text = -join [char[]](0x60A8, 0x7684, 0x540D, 0x5B57); Font = 'Microsoft YaHei UI' } # 您的名字
  @{ File = 'watermark-ja.png';      Text = -join [char[]](0x304A, 0x540D, 0x524D);         Font = 'Yu Gothic UI Semibold' } # お名前
  @{ File = 'watermark-de.png';      Text = 'Ihr Name';                                     Font = 'Segoe UI Semibold' }
  @{ File = 'watermark-fr.png';      Text = 'Votre nom';                                    Font = 'Segoe UI Semibold' }
)
foreach ($m in $marks) {
  $mark = Join-Path (Split-Path $Target) $m.File
  $bmp = New-Object System.Drawing.Bitmap 1100, 220
  $g = [System.Drawing.Graphics]::FromImage($bmp)
  $g.TextRenderingHint = 'AntiAliasGridFit'
  $font = New-Object System.Drawing.Font $m.Font, 110, ([System.Drawing.FontStyle]::Regular), ([System.Drawing.GraphicsUnit]::Pixel)
  $g.DrawString([char]0xA9 + ' ' + $m.Text, $font, (New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(110, 0, 0, 0))), 14, 24)
  $g.DrawString([char]0xA9 + ' ' + $m.Text, $font, [System.Drawing.Brushes]::White, 8, 18)
  $bmp.Save($mark, [System.Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $bmp.Dispose()
  '{0,-26} {1}' -f 'watermark', $mark
}
