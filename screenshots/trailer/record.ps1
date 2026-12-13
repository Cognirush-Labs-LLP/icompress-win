<#
Records the trailer's screen recording (see ../guide/trailer.md): File Explorer on the left, the app on the right, and the
real mouse doing the story in order: drag the photo folder into the app, tick Sub-Folders, pick the size and format, open
the Preview, drag the Quality slider, go back and Compress All. A red ring marks every click.

It takes over the screen for about a minute: don't touch the mouse or keyboard. Your saved settings are restored afterwards.
Writes <Output> and <Output>.events.json: when and where each action happened, which trailer.psd1 refers to by name.
Run with Windows PowerShell 5.1 (UI Automation comes from .NET Framework):
  powershell -NoProfile -ExecutionPolicy Bypass -File screenshots\trailer\record.ps1 -FFmpeg C:\ffmpeg-9.0.2_tem\bin\ffmpeg.exe
#>
param(
    [string]$Folder = 'D:\Photos\Trip\Holiday 2026',   # made by ../guide/make-sample-data.ps1
    [string]$Output = 'D:\Photos\trailer\recording.mp4',
    [string]$FFmpeg = 'ffmpeg',
    [string]$Exe
)
$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
if (-not $Exe) { $Exe = Join-Path $repo 'MIC_Source\miCompressor\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\Mass Image Compressor.exe' }
New-Item -ItemType Directory -Force (Split-Path $Output) | Out-Null

# The recorded area: File Explorer at the left, the app (1200x800, as in the screenshots) overlapping it at the right.
$explorerRect = @{ X = 0; Y = 0; W = 660; H = 800 }
$appRect = @{ X = 620; Y = 0; W = 1200; H = 800 }
$area = @{ W = 1820; H = 792 }   # the windows' visible frames end above y = 800

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Windows.Forms, System.Drawing
Add-Type -ReferencedAssemblies System.Windows.Forms, System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Windows.Forms; using System.Runtime.InteropServices; using System.Threading;
public static class Mouse {
  [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
  [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
  [DllImport("user32.dll")] static extern void mouse_event(uint f, int x, int y, uint d, UIntPtr e);
  [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, UIntPtr e);
  static void Put(int x, int y) {   // absolute move as real input, so drag and drop sees it
    var s = Screen.PrimaryScreen.Bounds;
    mouse_event(0x8001, (x * 65535 + s.Width / 2) / (s.Width - 1), (y * 65535 + s.Height / 2) / (s.Height - 1), 0, UIntPtr.Zero);
  }
  // Moves along an eased path, like a hand: slow start, fast middle, slow stop.
  public static void Glide(int x, int y, int ms) {
    POINT p; GetCursorPos(out p);
    int steps = Math.Max(1, ms / 10);
    for (int i = 1; i <= steps; i++) {
      double t = (double)i / steps, e = t * t * (3 - 2 * t);
      Put((int)Math.Round(p.X + (x - p.X) * e), (int)Math.Round(p.Y + (y - p.Y) * e));
      Thread.Sleep(10); Application.DoEvents();
    }
  }
  public static void Down() { mouse_event(0x0002, 0, 0, 0, UIntPtr.Zero); }
  public static void Up() { mouse_event(0x0004, 0, 0, 0, UIntPtr.Zero); }
  public static void Keys(params byte[] keys) {
    foreach (var k in keys) keybd_event(k, 0, 0, UIntPtr.Zero);
    for (int i = keys.Length - 1; i >= 0; i--) keybd_event(keys[i], 0, 2, UIntPtr.Zero);
  }
}
// A brand red ring that marks a click: on top, never activated, and clicks pass through it.
public class Ring : Form {
  static readonly Color Key = Color.FromArgb(193, 0, 0);   // close to the ring's red, so its smoothed edge shows no fringe
  public Ring() {
    FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
    StartPosition = FormStartPosition.Manual; Size = new Size(56, 56); BackColor = Key; TransparencyKey = Key;
  }
  protected override bool ShowWithoutActivation { get { return true; } }
  protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x80000 | 0x20 | 0x8000000 | 0x80 | 0x8; return p; } }
  protected override void OnPaint(PaintEventArgs e) {
    e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    using (var pen = new Pen(Color.FromArgb(192, 0, 0), 5)) e.Graphics.DrawEllipse(pen, 4, 4, 47, 47);
  }
  public void At(int x, int y) { Location = new Point(x - 28, y - 28); Opacity = 0.9; Show(); Refresh(); Application.DoEvents(); }
  public void FadeOut() { for (int i = 8; i >= 0; i--) { Opacity = i / 10.0; Application.DoEvents(); Thread.Sleep(25); } Hide(); }
}
'@

$UI = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]
$CT = [System.Windows.Automation.ControlType]
function Cond($prop, $value) { [System.Windows.Automation.PropertyCondition]::new($prop, $value) }
function Find($root, $prop, $value, [int]$seconds = 10) {
    $deadline = (Get-Date).AddSeconds($seconds)
    do {
        $e = @($root.FindAll($TS::Descendants, (Cond $prop $value)) | Where-Object { -not $_.Current.IsOffscreen }) | Select-Object -First 1
        if ($e) { return $e }
        Start-Sleep -Milliseconds 200
    } while ((Get-Date) -lt $deadline)
    throw "Not on screen: $value"
}
function ByName($root, $name) { Find $root $UI::NameProperty $name }
function ById($id) { Find $w $UI::AutomationIdProperty $id }
function Center($e) { $r = $e.Current.BoundingRectangle; @([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)) }
function Place($win, $rect) {
    $win.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern).Move($rect.X, $rect.Y)
    $win.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern).Resize($rect.W, $rect.H)
}

$events = [System.Collections.Generic.List[object]]::new()
$clock = $null
function Log($name, $x, $y) {
    $t = if ($clock) { [math]::Round($clock.Elapsed.TotalSeconds + $script:lead, 2) } else { 0 }
    $events.Add([ordered]@{ name = $name; t = $t; x = $x; y = $y })
    '{0,6:N2}s  {1}' -f $t, $name
}
$ring = New-Object Ring
function Click($name, $x, $y) {
    [Mouse]::Glide($x, $y, 700); Start-Sleep -Milliseconds 250
    Log $name $x $y
    $ring.At($x, $y); [Mouse]::Down(); Start-Sleep -Milliseconds 90; [Mouse]::Up()
    Start-Sleep -Milliseconds 150; $ring.FadeOut()
}

# Default settings for the take; the user's are restored at the end, as the driver does.
$config = Join-Path $env:LOCALAPPDATA 'miCompressor\user_config'
$backup = Join-Path $env:TEMP 'mic-trailer-user_config.backup'
if (Test-Path $backup) { Remove-Item $backup -Recurse -Force }
$hadConfig = Test-Path $config
if ($hadConfig) { Copy-Item $config $backup -Recurse; Remove-Item $config -Recurse -Force }

$app = $null; $explorer = $null; $rec = $null
try {
    # Explorer opens on the folder that holds the photo folder, so only that one folder shows.
    $before = @($UI::RootElement.FindAll($TS::Children, (Cond $UI::ClassNameProperty 'CabinetWClass')) | ForEach-Object { $_.Current.NativeWindowHandle })
    Start-Process explorer.exe "`"$(Split-Path $Folder)`""
    $deadline = (Get-Date).AddSeconds(15)
    while (-not $explorer -and (Get-Date) -lt $deadline) {
        Start-Sleep -Milliseconds 300
        $explorer = @($UI::RootElement.FindAll($TS::Children, (Cond $UI::ClassNameProperty 'CabinetWClass')) | Where-Object { $before -notcontains $_.Current.NativeWindowHandle }) | Select-Object -First 1
    }
    if (-not $explorer) { throw 'No new File Explorer window' }

    $app = Start-Process $Exe -WorkingDirectory (Split-Path $Exe) -PassThru
    $w = $null; $deadline = (Get-Date).AddSeconds(30)
    while (-not $w -and (Get-Date) -lt $deadline) { Start-Sleep -Milliseconds 500; $w = $UI::RootElement.FindFirst($TS::Children, (Cond $UI::ProcessIdProperty $app.Id)) }
    if (-not $w) { throw 'No app window within 30s' }
    Start-Sleep -Seconds 4   # the window appears before its content
    Place $w $appRect
    Place $explorer $explorerRect
    Start-Sleep -Seconds 1

    # Large icons in Explorer, then the app in front of it, before recording starts.
    [Mouse]::Glide(400, 12, 300); [Mouse]::Down(); [Mouse]::Up(); Start-Sleep -Milliseconds 500
    [Mouse]::Keys(0x11, 0x10, 0x32); Start-Sleep -Seconds 1   # Ctrl+Shift+2
    $folderItem = ByName $explorer (Split-Path $Folder -Leaf)   # found after the view change, which moves it
    [Mouse]::Glide($appRect.X + 600, 12, 300); [Mouse]::Down(); [Mouse]::Up()
    [Mouse]::Glide(1300, 500, 300); Start-Sleep -Seconds 1

    # Record. ffmpeg's -progress file says when the first frame is in, which is time 0 for the events.
    $progress = Join-Path $env:TEMP 'mic-trailer-progress.txt'
    if (Test-Path $progress) { Remove-Item $progress }
    $psi = New-Object System.Diagnostics.ProcessStartInfo $FFmpeg
    $psi.Arguments = "-hide_banner -loglevel error -y -f gdigrab -framerate 30 -offset_x 0 -offset_y 0 -video_size $($area.W)x$($area.H) -draw_mouse 1 -i desktop " +
                     "-c:v libx264 -preset ultrafast -crf 8 -pix_fmt yuv444p -progress `"$progress`" -stats_period 0.1 `"$Output`""
    $psi.UseShellExecute = $false; $psi.RedirectStandardInput = $true; $psi.CreateNoWindow = $true
    $rec = [System.Diagnostics.Process]::Start($psi)
    $deadline = (Get-Date).AddSeconds(10)
    while (-not ((Test-Path $progress) -and (Get-Content $progress -Raw) -match 'out_time_us=(\d+)')) {
        if ((Get-Date) -gt $deadline) { throw 'ffmpeg did not start recording' }
        Start-Sleep -Milliseconds 50
    }
    $script:lead = [double]$Matches[1] / 1e6   # recording time already passed when the clock starts
    $clock = [System.Diagnostics.Stopwatch]::StartNew()
    Log 'start' 0 0
    Start-Sleep -Milliseconds 1200

    # 1. Drag the photo folder from Explorer into the app's empty list.
    $x, $y = Center $folderItem
    [Mouse]::Glide($x, $y, 800); Start-Sleep -Milliseconds 300
    Log 'drag' $x $y
    $ring.At($x, $y); [Mouse]::Down(); Start-Sleep -Milliseconds 200; $ring.FadeOut()
    [Mouse]::Glide($x + 20, $y + 10, 150)
    $dropX = $appRect.X + 380; $dropY = 470
    [Mouse]::Glide($dropX, $dropY, 1400); Start-Sleep -Milliseconds 400
    [Mouse]::Up()
    Log 'drop' $dropX $dropY
    Start-Sleep -Milliseconds 900

    # 2. Include sub-folders and open the folder in the list.
    $sub = ByName $w 'Sub-Folders'
    $r = $sub.Current.BoundingRectangle
    Click 'subfolders' ([int]$r.X + 11) ([int]($r.Y + $r.Height / 2))
    Start-Sleep -Milliseconds 700
    $tree = Find $w $UI::ControlTypeProperty $CT::TreeItem
    $r = $tree.Current.BoundingRectangle
    Click 'expand' ([int]$r.X + 14) ([int]$r.Y + 20)
    Start-Sleep -Milliseconds 1000

    # 3. Size and format: open each dropdown and click the item.
    foreach ($pick in @(@('DimensionStrategyComboBox', 'Max Longest Edge', 'resize'), @('OutputFormatCombobox', 'JPEG', 'format'))) {
        $x, $y = Center (ById $pick[0])
        Click "$($pick[2])-open" $x $y
        Start-Sleep -Milliseconds 700
        $item = @($w.FindAll($TS::Descendants, (Cond $UI::ControlTypeProperty $CT::ListItem)) | Where-Object {
            -not $_.Current.IsOffscreen -and ($_.Current.Name -eq $pick[1] -or ($_.FindFirst($TS::Descendants, (Cond $UI::NameProperty $pick[1])))) }) | Select-Object -First 1
        if (-not $item) { throw "No item '$($pick[1])' in $($pick[0])" }
        $x, $y = Center $item
        Click $pick[2] $x $y
        Start-Sleep -Milliseconds 800
    }

    # 4. Preview the first photo and drag the Quality slider: down, wait for the new size, then back up a little.
    $x, $y = Center (ByName $w 'Preview')
    Click 'preview' $x $y
    Start-Sleep -Milliseconds 2500
    $quality = ByName $w 'QUALITY'
    $qy = $quality.Current.BoundingRectangle.Y
    $slider = @($w.FindAll($TS::Descendants, (Cond $UI::ControlTypeProperty $CT::Slider)) | Where-Object { -not $_.Current.IsOffscreen -and [math]::Abs($_.Current.BoundingRectangle.Y - $qy) -lt 30 }) | Select-Object -First 1
    if (-not $slider) { throw 'No Quality slider' }
    $range = $slider.GetCurrentPattern([System.Windows.Automation.RangeValuePattern]::Pattern).Current
    $r = $slider.Current.BoundingRectangle
    $pad = 10   # the thumb's centre stays this far inside the slider's ends
    function ThumbX($v) { [int]($r.X + $pad + ($v - $range.Minimum) / ($range.Maximum - $range.Minimum) * ($r.Width - 2 * $pad)) }
    $sy = [int]($r.Y + $r.Height / 2)
    [Mouse]::Glide((ThumbX $range.Value), $sy, 700); Start-Sleep -Milliseconds 250
    Log 'slider' (ThumbX $range.Value) $sy
    $ring.At((ThumbX $range.Value), $sy); [Mouse]::Down(); Start-Sleep -Milliseconds 150; $ring.FadeOut()
    [Mouse]::Glide((ThumbX 55), $sy, 1200)
    Log 'slider-low' (ThumbX 55) $sy
    Start-Sleep -Milliseconds 2600
    [Mouse]::Glide((ThumbX 70), $sy, 700); [Mouse]::Up()
    Log 'slider-set' (ThumbX 70) $sy
    Start-Sleep -Milliseconds 2600

    # 5. Back to the list and Compress All; wait for Done!
    $x, $y = Center (ById 'BackButton')
    Click 'back' $x $y
    Start-Sleep -Milliseconds 800
    $x, $y = Center (ById 'CompressAllButton')
    Click 'compress' $x $y
    [Mouse]::Glide($x - 300, $y + 300, 800)
    [void](Find $w $UI::NameProperty 'Done!' 300)
    Log 'done' 0 0
    Start-Sleep -Seconds 3
    Log 'end' 0 0
}
finally {
    if ($rec -and -not $rec.HasExited) { $rec.StandardInput.Write('q'); $rec.StandardInput.Close(); [void]$rec.WaitForExit(15000) }
    $ring.Close()
    if ($app -and -not $app.HasExited) { $app.Kill(); [void]$app.WaitForExit(5000) }
    if ($explorer) { try { $explorer.GetCurrentPattern([System.Windows.Automation.WindowPattern]::Pattern).Close() } catch { } }
    if (Test-Path $config) { Remove-Item $config -Recurse -Force }
    if ($hadConfig) { Copy-Item $backup $config -Recurse }
    $out = Join-Path $Folder 'Compressed'
    if (Test-Path $out) { Remove-Item $out -Recurse -Force }
    if ($events.Count) { $events | ConvertTo-Json | Set-Content "$Output.events.json" -Encoding UTF8 }
    'App and Explorer closed, saved settings restored.'
}
