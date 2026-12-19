# Builds the Store trailer from a screen recording and the segments in trailer.psd1 (see ../guide/trailer.md).
#   powershell -NoProfile -ExecutionPolicy Bypass -File screenshots\trailer\compose.ps1
# Writes out\trailer.mp4 (1920x1080, H.264 + silent AAC, the Store's encoding), out\thumbnail.png and out\hero.png.
# Another language's trailer: -Config screenshots\trailer\zh-Hans\trailer.psd1, whose Language writes to out\<Language>.
# Needs ffmpeg on PATH (winget install Gyan.FFmpeg) or -FFmpeg <path to ffmpeg.exe>, and Microsoft Edge.
param(
    [string]$Config = (Join-Path $PSScriptRoot 'trailer.psd1'),
    [string]$FFmpeg = 'ffmpeg'
)
$ErrorActionPreference = 'Stop'
$cfg = Import-PowerShellDataFile $Config
$fps = $cfg.Fps
$fade = $cfg.Fade

# The recording sits in this box on the right of each frame; the caption takes the left.
$area = @{ X = 600; Y = 140; W = 1260; H = 800 }

$edge = @("${env:ProgramFiles(x86)}\Microsoft\Edge\Application\msedge.exe", "$env:ProgramFiles\Microsoft\Edge\Application\msedge.exe") |
    Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $edge) { throw 'Microsoft Edge not found' }

$out = if ($cfg.Language) { Join-Path $PSScriptRoot "out\$($cfg.Language)" } else { Join-Path $PSScriptRoot 'out' }
$lang = if ($cfg.Language) { $cfg.Language } else { 'en' }
$frames = Join-Path $out 'frames'
New-Item -ItemType Directory -Force $frames | Out-Null
$edgeProfile = Join-Path $env:TEMP 'mic-store-render'

# ffmpeg wants "1.5", whatever the Windows number format is.
function Num($x) { ([double]$x).ToString('0.###', [Globalization.CultureInfo]::InvariantCulture) }
function Even($x) { 2 * [math]::Round($x / 2) }

# Renders an HTML page (relative to this folder) to a 1920x1080 PNG, passing $hash after '#'.
function Render-Page($page, $png, $hash = '') {
    $url = ([Uri](Resolve-Path (Join-Path $PSScriptRoot $page)).Path).AbsoluteUri
    if ($hash) { $url += '#' + [Uri]::EscapeDataString($hash) }
    if (Test-Path $png) { Remove-Item $png }
    Start-Process $edge -Wait -WindowStyle Hidden -ArgumentList @(
        '--headless=new', '--disable-gpu', '--hide-scrollbars', '--no-first-run',
        "--user-data-dir=`"$edgeProfile`"", '--window-size=1920,1080', '--virtual-time-budget=3000',
        "--screenshot=`"$png`"", "`"$url`"")
    if (-not (Test-Path $png)) { throw "No screenshot for $page" }
}

# A time is seconds in the recording, or an action from record.ps1's log plus an offset, such as 'drop+0.5'.
$logs = @{}
function At($value, $file) {
    if ($value -isnot [string]) { return [double]$value }
    if ($value -notmatch '^(.+?)([+-]\d+(\.\d+)?)?$') { throw "Bad time '$value'" }
    $name = $Matches[1]; $offset = if ($Matches[2]) { [double]$Matches[2] } else { 0 }
    if (-not $logs[$file]) { $logs[$file] = Get-Content "$file.events.json" -Raw | ConvertFrom-Json }
    $e = $logs[$file] | Where-Object name -eq $name | Select-Object -First 1
    if (-not $e) { throw "No action '$name' in $file.events.json" }
    $e.t + $offset
}

# Pass 1: each segment to its own lossless file, so ffmpeg holds one segment at a time and pass 2 only joins them.
$segments = @()
$lengths = @()
for ($k = 0; $k -lt $cfg.Segments.Count; $k++) {
    $s = $cfg.Segments[$k]
    $seg = Join-Path $frames "segment$k.mkv"
    if ($s.Card) {
        $png = Join-Path $frames "card$k.png"
        Render-Page $s.Card $png
        if ($k -eq 0) { Copy-Item $png (Join-Path $out 'thumbnail.png') }
        $length = $s.Seconds
        $inputs = '-loop', '1', '-framerate', $fps, '-t', (Num $length), '-i', $png
        $graph = "[0:v]fps=$fps,setsar=1,format=rgb24[s]"
    } else {
        $speed = if ($s.Speed) { $s.Speed } else { 1 }
        $file = if ($s.File) { $s.File } else { $cfg.Recording }
        $from = At $s.From $file; $to = At $s.To $file
        $length = ($to - $from) / $speed
        if ($s.Crop) { $cx, $cy, $cw, $ch = $s.Crop } else {
            # The whole recording: read its size from ffmpeg's stream info, which it prints to stderr
            # (Windows PowerShell would stop on that under 'Stop').
            $ErrorActionPreference = 'Continue'
            $info = (& $FFmpeg -hide_banner -i $file 2>&1 | Out-String)
            $ErrorActionPreference = 'Stop'
            if ($info -notmatch 'Video:.*?(\d{3,5})x(\d{3,5})') { throw "Can't read the size of $file" }
            $cx = 0; $cy = 0; $cw = [int]$Matches[1]; $ch = [int]$Matches[2]
        }
        $scale = [math]::Min($area.W / $cw, $area.H / $ch)
        if ($scale -gt 2) { Write-Warning "Segment $k is enlarged $([math]::Round($scale, 2))x and may look soft; crop a larger area." }
        $w = Even ($cw * $scale); $h = Even ($ch * $scale)
        $x = $area.X + [math]::Round(($area.W - $w) / 2); $y = $area.Y + [math]::Round(($area.H - $h) / 2)

        $png = Join-Path $frames "frame$k.png"
        Render-Page 'frame.html' $png (@{ lang = $lang; step = $s.Step; caption = $s.Caption; x = $x; y = $y; w = $w; h = $h } | ConvertTo-Json -Compress)

        $view = "crop=${cw}:${ch}:${cx}:${cy}"
        if ($s.CropFrom) {
            # Zoom smoothly from CropFrom to Crop over the segment's first $cfg.Zoom seconds. perspective maps the moving
            # rectangle onto the frame below the pixel, so the zoom doesn't wobble; the scale after it restores the shape.
            $fx, $fy, $fw, $fh = $s.CropFrom
            if ([math]::Abs($fw / $fh - $cw / $ch) -gt 0.02) { throw "Segment ${k}: Crop and CropFrom need the same shape (width / height)" }
            $ease = "st(0,min(in/$([int]($cfg.Zoom * $fps)),1));ld(0)*ld(0)*(3-2*ld(0))"
            function Glide($a, $b) { "'$a+($($b - $a))*($ease)'" }
            $view = "perspective=x0=$(Glide $fx $cx):y0=$(Glide $fy $cy):x1=$(Glide ($fx + $fw) ($cx + $cw)):y1=$(Glide $fy $cy)" +
                    ":x2=$(Glide $fx $cx):y2=$(Glide ($fy + $fh) ($cy + $ch)):x3=$(Glide ($fx + $fw) ($cx + $cw)):y3=$(Glide ($fy + $fh) ($cy + $ch))" +
                    ":sense=source:eval=frame:interpolation=cubic"
        }
        $inputs = '-ss', (Num $from), '-t', (Num ($to - $from)), '-i', $file,
                  '-loop', '1', '-framerate', $fps, '-t', (Num $length), '-i', $png
        $graph = "[0:v]setpts=(PTS-STARTPTS)/$(Num $speed),fps=$fps,$view,scale=${w}:${h}:flags=lanczos[v];" +
                 "[1:v][v]overlay=${x}:${y}:shortest=1:format=rgb,setsar=1,format=rgb24[s]"
    }
    & $FFmpeg -hide_banner -loglevel error -y @inputs -filter_complex $graph -map '[s]' -c:v libx264rgb -qp 0 -preset ultrafast $seg
    if ($LASTEXITCODE) { throw "ffmpeg failed on segment $k ($LASTEXITCODE)" }
    $segments += $seg
    $lengths += $length
}

# Pass 2: cross-fade the segments one after another; each fade starts $fade before the joined part ends.
$inputs = @()
foreach ($seg in $segments) { $inputs += '-i', $seg }
$filters = @()
$last = '0:v'
$end = $lengths[0]
for ($k = 1; $k -lt $lengths.Count; $k++) {
    $filters += "[$last][${k}:v]xfade=transition=fade:duration=$(Num $fade):offset=$(Num ($end - $fade))[x$k]"
    $last = "x$k"
    $end += $lengths[$k] - $fade
}
$filters += "[$last]scale=out_color_matrix=bt709:out_range=tv,format=yuv420p,setparams=range=tv:color_primaries=bt709:color_trc=bt709:colorspace=bt709[video]"

# Store encoding: H.264 High, closed GOP of half the frame rate, 2 B-frames; AAC-LC 48 kHz stereo (silent).
$mp4 = Join-Path $out 'trailer.mp4'
$inputs += '-f', 'lavfi', '-t', (Num $end), '-i', 'anullsrc=r=48000:cl=stereo'
& $FFmpeg -hide_banner -loglevel error -y @inputs -filter_complex ($filters -join ';') `
    -map '[video]' -map "$($segments.Count):a" -c:v libx264 -profile:v high -preset slow -crf 16 -maxrate 50M -bufsize 50M `
    -g ([int]($fps / 2)) -keyint_min ([int]($fps / 2)) -sc_threshold 0 -bf 2 -flags +cgop `
    -c:a aac -b:a 384k -ar 48000 -shortest -movflags +faststart $mp4
if ($LASTEXITCODE) { throw "ffmpeg failed ($LASTEXITCODE)" }

if ($cfg.HeroPhoto) { Render-Page 'hero.html' (Join-Path $out 'hero.png') ([Uri]$cfg.HeroPhoto).AbsoluteUri }

'{0}  {1:N1} s  {2:N1} MB' -f $mp4, $end, ((Get-Item $mp4).Length / 1MB)
