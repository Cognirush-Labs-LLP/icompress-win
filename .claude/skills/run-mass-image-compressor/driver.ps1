<#
Launches Mass Image Compressor, runs the given steps through UI Automation, then kills it.
The user's saved settings are backed up first and restored afterwards, because Compress overwrites them.
Run with Windows PowerShell 5.1 (powershell.exe): UI Automation comes from .NET Framework.

  powershell -NoProfile -ExecutionPolicy Bypass -File driver.ps1 [options] <step> <step> ...

Steps are listed in SKILL.md. A failed step stops the run and exits with code 1.
#>
[CmdletBinding(PositionalBinding = $false)]
param(
    [string]$Exe,
    [string]$ImagePath,
    [string]$OutDir = (Join-Path $env:TEMP 'mic-driver'),
    [int]$SavedFormat = -1,
    [switch]$CleanConfig,
    [string]$Region,
    [string]$Language,
    [Parameter(ValueFromRemainingArguments = $true)][string[]]$Steps
)
$ErrorActionPreference = 'Stop'

$repo = (Resolve-Path (Join-Path $PSScriptRoot '..\..\..')).Path
if (-not $Exe) { $Exe = Join-Path $repo 'MIC_Source\miCompressor\bin\x64\Release\net10.0-windows10.0.19041.0\win-x64\Mass Image Compressor.exe' }
if (-not (Test-Path $Exe)) { Write-Output "App not built: $Exe"; exit 1 }

$shots = Join-Path $OutDir 'shots'
New-Item -ItemType Directory -Force $shots | Out-Null
if (-not $ImagePath) {
    # A copy outside the repo: the app's default output folder sits next to the input.
    $inputDir = Join-Path $OutDir 'input'
    if (Test-Path $inputDir) { Remove-Item $inputDir -Recurse -Force }
    New-Item -ItemType Directory $inputDir | Out-Null
    $ImagePath = Join-Path $inputDir 'sample.png'
    Copy-Item (Join-Path $repo 'MIC_Source\miCompressor\Assets\SplashScreen.scale-400.png') $ImagePath
}

Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes, System.Drawing
Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System; using System.Drawing; using System.Runtime.InteropServices; using System.Threading;
public static class MicNative {
  [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
  [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] static extern void mouse_event(uint f, uint x, uint y, uint d, UIntPtr e);
  [DllImport("user32.dll")] static extern void keybd_event(byte k, byte s, uint f, UIntPtr e);
  [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
  public static bool IsForeground(IntPtr h) { return GetForegroundWindow() == h; }
  [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int size);
  // The visible frame: GetWindowRect also counts the invisible resize borders, which capture as dark strips.
  static RECT Frame(IntPtr h) { RECT r; DwmGetWindowAttribute(h, 9, out r, Marshal.SizeOf(typeof(RECT))); return r; }
  public static void PrintShot(IntPtr h, string path) {
    RECT r; GetWindowRect(h, out r); RECT f = Frame(h);
    using (var b = new Bitmap(r.R - r.L, r.B - r.T)) using (var g = Graphics.FromImage(b)) {
      IntPtr dc = g.GetHdc(); PrintWindow(h, dc, 2); g.ReleaseHdc(dc);
      using (var c = b.Clone(new Rectangle(f.L - r.L, f.T - r.T, f.R - f.L, f.B - f.T), b.PixelFormat)) c.Save(path);
    }
  }
  public static void ScreenShot(IntPtr h, string path) {
    SetForegroundWindow(h); Thread.Sleep(400);
    RECT r = Frame(h);
    using (var b = new Bitmap(r.R - r.L, r.B - r.T)) using (var g = Graphics.FromImage(b)) {
      g.CopyFromScreen(r.L, r.T, 0, 0, b.Size); b.Save(path);
    }
  }
  public static void RightClick(int x, int y) { SetCursorPos(x, y); Thread.Sleep(300); mouse_event(8, 0, 0, 0, UIntPtr.Zero); mouse_event(16, 0, 0, 0, UIntPtr.Zero); }
  public static void Hover(int x, int y) { SetCursorPos(x - 3, y); Thread.Sleep(200); mouse_event(1, 2, 0, 0, UIntPtr.Zero); Thread.Sleep(100); mouse_event(1, 1, 0, 0, UIntPtr.Zero); }
  // Turns the wheel with the pointer at x, y: positive notches scroll up, negative down.
  public static void Wheel(int x, int y, int notches) {
    Hover(x, y); Thread.Sleep(200);
    // The pointer is put back before every notch, in case the user's own mouse moved it.
    for (int i = 0; i < Math.Abs(notches); i++) { SetCursorPos(x, y); mouse_event(0x800, 0, 0, (uint)(notches > 0 ? 120 : -120), UIntPtr.Zero); Thread.Sleep(60); }
  }
  public static void Key(byte k) { keybd_event(k, 0, 0, UIntPtr.Zero); keybd_event(k, 0, 2, UIntPtr.Zero); }
  public static void Esc() { Key(0x1B); }
}
'@

$UI = [System.Windows.Automation.AutomationElement]
$TS = [System.Windows.Automation.TreeScope]
$CT = [System.Windows.Automation.ControlType]
$ExpandP = [System.Windows.Automation.ExpandCollapsePattern]::Pattern
$InvokeP = [System.Windows.Automation.InvokePattern]::Pattern
$SelectP = [System.Windows.Automation.SelectionPattern]::Pattern
$SelectItemP = [System.Windows.Automation.SelectionItemPattern]::Pattern
$ValueP = [System.Windows.Automation.ValuePattern]::Pattern
$ToggleP = [System.Windows.Automation.TogglePattern]::Pattern

function Cond($prop, $value) { [System.Windows.Automation.PropertyCondition]::new($prop, $value) }
function ById($id) { $w.FindFirst($TS::Descendants, (Cond $UI::AutomationIdProperty $id)) }
function NeedById($id) { $e = ById $id; if (-not $e) { throw "No element with id '$id'" }; $e }

# Steps name controls by their English text. In another language, its translation is looked for instead.
$translations = @{}
$lang = Join-Path $repo 'MIC_Source\miCompressor\lang'
$english = @{}
foreach ($t in Import-Csv (Join-Path $lang 'meta.csv') -Encoding UTF8) { $english[$t.Key] = $t.English }
foreach ($file in Get-ChildItem $lang -Filter '*_*.csv') {
    foreach ($t in Import-Csv $file.FullName -Encoding UTF8 | Where-Object { $_.Translation }) {
        # A text with a value in it, such as "Warnings ({0})", is known by the part before the value.
        $translations[$english[$t.Key].Split('{')[0]] += @($t.Translation.Split('{')[0])
    }
}
function Names($text) { @($text) + @($translations[$text] | Where-Object { $_ }) }

function AllByName($name) { @(foreach ($n in Names $name) { $w.FindAll($TS::Descendants, (Cond $UI::NameProperty $n)) | Where-Object { -not $_.Current.IsOffscreen } }) }
function IsShown($name) { (AllByName $name).Count -gt 0 }
function Label($item) {
    $t = $item.FindFirst($TS::Descendants, (Cond $UI::ControlTypeProperty $CT::Text))
    if ($t -and $t.Current.Name) { $t.Current.Name } else { $item.Current.Name }
}
function FormatItems() {
    # The compression list is also made of list items, named after their class.
    @($w.FindAll($TS::Descendants, (Cond $UI::ControlTypeProperty $CT::ListItem)) | Where-Object { $_.Current.Name -notlike 'miCompressor.*' })
}
function CurrentFormat() {
    $s = (NeedById 'OutputFormatCombobox').GetCurrentPattern($SelectP).Current.GetSelection()
    if ($s.Count -gt 0) { Label $s[0] } else { '(none)' }
}
function MenuItems() {
    # Flyouts can appear under the window or as their own top-level popup.
    $names = [ordered]@{}
    foreach ($scope in @($w, $UI::RootElement)) {
        foreach ($e in $scope.FindAll($TS::Descendants, (Cond $UI::ControlTypeProperty $CT::MenuItem))) {
            try { if ($e.Current.ProcessId -eq $app.Id -and -not $e.Current.IsOffscreen) { $names[$e.Current.Name] = $e } } catch { }
        }
    }
    $names
}

function Connect-Window() {
    $script:w = $null
    $deadline = (Get-Date).AddSeconds(30)
    while (-not $script:w -and (Get-Date) -lt $deadline) {
        if ($app.HasExited) { throw "App exited during startup with code $($app.ExitCode)" }
        $script:w = $UI::RootElement.FindFirst($TS::Children, (Cond $UI::ProcessIdProperty $app.Id))
        if (-not $script:w) { Start-Sleep -Milliseconds 500 }
    }
    if (-not $script:w) { throw 'No window within 30s' }
    Start-Sleep -Seconds 5 # the window appears before its content
    $script:hwnd = [IntPtr]$script:w.Current.NativeWindowHandle
}

function Run-Step($step) {
    $parts = $step -split ':', 2
    $name = $parts[0]
    $arg = if ($parts.Count -gt 1) { $parts[1] } else { '' }
    Write-Output "== $step"
    switch ($name) {
        'state' {
            $s = [ordered]@{ format = CurrentFormat; previewOpen = -not (IsShown 'COMPRESSION LIST'); previewLinks = (AllByName 'Preview').Count }
            foreach ($t in 'QUALITY', 'RESIZE', 'Metadata', 'Keep Created/Modified Time', 'Apply Watermark', 'RENAME OUTPUT IMAGE') { $s[$t] = IsShown $t }
            ($s.GetEnumerator() | ForEach-Object { "$($_.Key)=$($_.Value)" }) -join ' | '
        }
        'tree' {
            $wanted = 'ControlType.ComboBox', 'ControlType.Button', 'ControlType.CheckBox', 'ControlType.Text', 'ControlType.Slider', 'ControlType.ListItem', 'ControlType.TreeItem', 'ControlType.MenuItem', 'ControlType.SplitButton', 'ControlType.Hyperlink', 'ControlType.Edit'
            foreach ($e in $w.FindAll($TS::Descendants, [System.Windows.Automation.Condition]::TrueCondition)) {
                try {
                    $c = $e.Current
                    if ($c.IsOffscreen -or $wanted -notcontains $c.ControlType.ProgrammaticName) { continue }
                    if ($c.Name -or $c.AutomationId) { "{0,-12} '{1}' id='{2}' enabled={3}" -f $c.ControlType.ProgrammaticName.Replace('ControlType.', ''), $c.Name, $c.AutomationId, $c.IsEnabled }
                } catch { }
            }
        }
        'formats' {
            $combo = NeedById 'OutputFormatCombobox'
            $combo.GetCurrentPattern($ExpandP).Expand(); Start-Sleep -Milliseconds 800
            # UI Automation reports the popup's items twice.
            (FormatItems | ForEach-Object { Label $_ } | Select-Object -Unique) -join ' | '
            $combo.GetCurrentPattern($ExpandP).Collapse(); Start-Sleep -Milliseconds 600
        }
        'format' {
            $combo = NeedById 'OutputFormatCombobox'
            if (-not $combo.Current.IsEnabled) { throw 'Format dropdown is disabled (Replace Original is selected)' }
            $combo.GetCurrentPattern($ExpandP).Expand(); Start-Sleep -Milliseconds 800
            $item = FormatItems | Where-Object { (Names $arg) -contains (Label $_) } | Select-Object -First 1
            if (-not $item) { throw "No format named '$arg'" }
            $item.GetCurrentPattern($SelectItemP).Select(); Start-Sleep -Milliseconds 500
            try { $combo.GetCurrentPattern($ExpandP).Collapse() } catch { }
            Start-Sleep -Milliseconds 900
            "format is now $(CurrentFormat)"
        }
        'open' {
            # Opens a dropdown and leaves it open, for screen:<name>. key:Esc closes it.
            (NeedById $arg).GetCurrentPattern($ExpandP).Expand(); Start-Sleep -Milliseconds 900
            "opened $arg"
        }
        'pick' {
            # pick:<id>:<item label>, for a combobox or a button with a drop-down menu.
            $idAndLabel = $arg -split ':', 2
            $combo = NeedById $idAndLabel[0]
            $combo.GetCurrentPattern($ExpandP).Expand(); Start-Sleep -Milliseconds 800
            if ($combo.Current.ControlType -ne $CT::ComboBox) {
                $items = MenuItems
                $name = Names $idAndLabel[1] | Where-Object { $items.Contains($_) } | Select-Object -First 1
                if (-not $name) { throw "No item '$($idAndLabel[1])' in $($idAndLabel[0]). Found: $(@($items.Keys) -join ' | ')" }
                $items[$name].GetCurrentPattern($InvokeP).Invoke(); Start-Sleep -Seconds 1
                return "picked $($idAndLabel[1]) in $($idAndLabel[0])"
            }
            $item = @(FormatItems) | Where-Object { (Names $idAndLabel[1]) -contains (Label $_) } | Select-Object -First 1
            if (-not $item) { throw "No item '$($idAndLabel[1])' in $($idAndLabel[0]). Found: $(@(FormatItems | ForEach-Object { Label $_ } | Select-Object -Unique) -join ' | ')" }
            $item.GetCurrentPattern($SelectItemP).Select(); Start-Sleep -Milliseconds 500
            try { $combo.GetCurrentPattern($ExpandP).Collapse() } catch { }
            Start-Sleep -Milliseconds 900
            "picked $($idAndLabel[1]) in $($idAndLabel[0])"
        }
        'location' {
            (NeedById 'OutputLocationSettingsDropDownButton').GetCurrentPattern($ExpandP).Expand()
            # The first menu after a start can take over a second to show, longer in Chinese.
            $deadline = (Get-Date).AddSeconds(5)
            do { Start-Sleep -Milliseconds 400; $items = MenuItems } while ($items.Count -eq 0 -and (Get-Date) -lt $deadline)
            $name = Names $arg | Where-Object { $items.Contains($_) } | Select-Object -First 1
            if (-not $name) { throw "No location named '$arg'. Found: $(@($items.Keys) -join ' | ')" }
            $items[$name].GetCurrentPattern($InvokeP).Invoke(); Start-Sleep -Seconds 1
            "format dropdown enabled=$((NeedById 'OutputFormatCombobox').Current.IsEnabled), format=$(CurrentFormat)"
        }
        'folder' {
            $box = NeedById 'FoderPathTextBox' # the id's spelling is what the app uses
            if ($arg) { $box.GetCurrentPattern($ValueP).SetValue($arg); Start-Sleep -Seconds 1 }
            "output folder=$($box.GetCurrentPattern($ValueP).Current.Value)"
        }
        'expand' {
            foreach ($e in $w.FindAll($TS::Descendants, (Cond $UI::ControlTypeProperty $CT::TreeItem))) { try { $e.GetCurrentPattern($ExpandP).Expand() } catch { } }
            Start-Sleep -Seconds 1
            "preview links=$((AllByName 'Preview').Count)"
        }
        'preview' {
            $links = AllByName 'Preview'
            if ($links.Count -eq 0) { throw 'No visible Preview link' }
            $links[0].GetCurrentPattern($InvokeP).Invoke(); Start-Sleep -Seconds 2
            # The first click sometimes doesn't open Preview, although the link shows it was pressed: click once more.
            # A slow Preview can open meanwhile and take the link away, so a failed second click is fine.
            if (IsShown 'COMPRESSION LIST') { try { $links[0].GetCurrentPattern($InvokeP).Invoke() } catch { }; Start-Sleep -Seconds 2 }
            "preview open=$(-not (IsShown 'COMPRESSION LIST'))"
        }
        'edit' {
            # The file row's link. A folder row has none, and Preview's toolbar button is reached with click:PreviewEditButton.
            $links = AllByName 'Edit'
            if ($links.Count -eq 0) { throw 'No visible Edit link' }
            $links[0].GetCurrentPattern($InvokeP).Invoke(); Start-Sleep -Seconds 2
            "edit open=$((ById 'EditDone') -ne $null)"
        }
        'click' {
            # Through UI Automation, so the user's mouse and other windows aren't involved. Takes an automation id or a visible name.
            $e = ById $arg
            if (-not $e) { $e = @(AllByName $arg) | Select-Object -First 1 }
            if (-not $e -and $arg.EndsWith('*')) {
                # For a name that holds a number, such as "click:Warnings (*".
                $e = @($w.FindAll($TS::Descendants, (Cond $UI::ControlTypeProperty $CT::Hyperlink)) | Where-Object { $link = $_; Names $arg.TrimEnd('*') | Where-Object { $link.Current.Name.StartsWith($_) } }) | Select-Object -First 1
            }
            if (-not $e) { throw "No control with id or name '$arg'" }
            $pattern = $null
            if ($e.TryGetCurrentPattern($InvokeP, [ref]$pattern)) { $pattern.Invoke() }
            elseif ($e.TryGetCurrentPattern($ToggleP, [ref]$pattern)) { $pattern.Toggle() }
            elseif ($e.TryGetCurrentPattern($SelectItemP, [ref]$pattern)) { $pattern.Select() }
            else { throw "'$arg' can't be clicked through UI Automation" }
            Start-Sleep -Seconds 1
            "clicked $arg"
        }
        'key' {
            # A key goes to whichever window is in front, so it's only sent if that's this app.
            $codes = @{ Left = 0x25; Up = 0x26; Right = 0x27; Down = 0x28; Enter = 0x0D; Esc = 0x1B }
            if (-not $codes.ContainsKey($arg)) { throw "Unknown key '$arg'. Known: $($codes.Keys -join ', ')" }
            [void][MicNative]::SetForegroundWindow($hwnd); Start-Sleep -Milliseconds 400
            if (-not [MicNative]::IsForeground($hwnd)) { throw 'The app is not the foreground window, so no key was sent' }
            [MicNative]::Key([byte]$codes[$arg]); Start-Sleep -Milliseconds 800
            "pressed $arg"
        }
        'resize' {
            # resize:<width>,<height> of the window.
            $size = $arg -split ','
            $w.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern).Resize([double]$size[0], [double]$size[1]); Start-Sleep -Seconds 1
            "resized window to $arg"
        }
        'move' {
            # move:<x>,<y> of the window's top-left corner on screen.
            $at = $arg -split ','
            $w.GetCurrentPattern([System.Windows.Automation.TransformPattern]::Pattern).Move([double]$at[0], [double]$at[1]); Start-Sleep -Milliseconds 600
            "moved window to $arg"
        }
        'text' {
            "$arg = '$((NeedById $arg).Current.Name)'"
        }
        'add' {
            (NeedById 'InputPathTextBox').GetCurrentPattern($ValueP).SetValue($arg); Start-Sleep -Milliseconds 600
            (NeedById 'AddInputPathButton').GetCurrentPattern($InvokeP).Invoke(); Start-Sleep -Seconds 2
            "added $arg"
        }
        'type' {
            # type:<automation id or name>:<text>, leaving the box focused so that key:Enter goes to it.
            # With no text, it only moves focus there: a two-way bound box saves its text when focus leaves it.
            $idAndText = $arg -split ':', 2
            $box = ById $idAndText[0]
            if (-not $box) { $box = @(AllByName $idAndText[0]) | Select-Object -First 1 }
            if (-not $box) { throw "No text box with id or name '$($idAndText[0])'" }
            if ($idAndText[1]) { $box.GetCurrentPattern($ValueP).SetValue($idAndText[1]) }
            $box.SetFocus(); Start-Sleep -Milliseconds 500
            "typed '$($idAndText[1])' in $($idAndText[0])"
        }
        'number' {
            # number:<automation id>:<text>, typed into a number box and committed by moving focus away, as a user would. Prints what the box then shows.
            # Without :<text> it only prints what the box shows.
            $idAndText = $arg -split ':', 2
            $box = (NeedById $idAndText[0]).FindFirst($TS::Descendants, (Cond $UI::AutomationIdProperty 'InputBox'))
            if (-not $box) { throw "'$($idAndText[0])' isn't a number box" }
            if ($idAndText.Count -eq 1) { return "$arg shows '$($box.GetCurrentPattern($ValueP).Current.Value)'" }
            $box.SetFocus(); Start-Sleep -Milliseconds 300
            $box.GetCurrentPattern($ValueP).SetValue($idAndText[1]); Start-Sleep -Milliseconds 300
            $elsewhere = ById 'WatermarkPathBox' # in a dialog, focus can't leave the dialog
            if (-not $elsewhere) { $elsewhere = NeedById 'CompressAllButton' }
            $elsewhere.SetFocus(); Start-Sleep -Milliseconds 600
            "typed '$($idAndText[1])' in $($idAndText[0]), it shows '$($box.GetCurrentPattern($ValueP).Current.Value)'"
        }
        'slider' {
            # slider:<automation id>:<value>
            $idAndValue = $arg -split ':', 2
            (NeedById $idAndValue[0]).GetCurrentPattern([System.Windows.Automation.RangeValuePattern]::Pattern).SetValue([double]$idAndValue[1]); Start-Sleep -Milliseconds 600
            "set $($idAndValue[0]) to $($idAndValue[1])"
        }
        'value' {
            "$arg = '$((NeedById $arg).GetCurrentPattern($ValueP).Current.Value)'"
        }
        'config' {
            $file = Join-Path $env:LOCALAPPDATA "miCompressor\user_config\$arg.json"
            if (Test-Path $file) { "$arg = $([IO.File]::ReadAllText($file))" } else { "$arg is not saved" }
        }
        'shown' {
            "$arg shown=$((ById $arg) -ne $null)"
        }
        'rect' {
            "$arg at $((NeedById $arg).Current.BoundingRectangle)"
        }
        'size' {
            $image = [System.Drawing.Image]::FromFile($arg)
            try { "$arg = $($image.Width) x $($image.Height)" } finally { $image.Dispose() }
        }
        'menu' {
            # The last match is the deepest row: the file, not the list header or the folder row.
            $rows = @($w.FindAll($TS::Descendants, (Cond $UI::NameProperty ([IO.Path]::GetFileName($ImagePath)))))
            if ($rows.Count -eq 0) { throw 'No row for the input image' }
            [void][MicNative]::SetForegroundWindow($hwnd); Start-Sleep -Milliseconds 400
            $r = $rows[$rows.Count - 1].Current.BoundingRectangle
            [MicNative]::RightClick([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)); Start-Sleep -Seconds 1
            "right-click menu: $(@((MenuItems).Keys) -join ' | ')"
            if ($arg) { [MicNative]::ScreenShot($hwnd, (Join-Path $shots "$arg.png")); "screenshot: $(Join-Path $shots "$arg.png")" }
            [MicNative]::Esc(); Start-Sleep -Milliseconds 600
        }
        'hover' {
            # Moves the pointer over a visible text, such as a file name. The last match is the deepest row.
            $found = AllByName $arg
            if ($found.Count -eq 0) { throw "No visible text '$arg'" }
            [void][MicNative]::SetForegroundWindow($hwnd); Start-Sleep -Milliseconds 400
            $r = $found[$found.Count - 1].Current.BoundingRectangle
            [MicNative]::Hover([int]($r.X + $r.Width / 2), [int]($r.Y + $r.Height / 2)); Start-Sleep -Seconds 1
            "pointer over $arg"
        }
        'wheel' {
            # Turns the real mouse wheel: wheel:<text or x,y>:<notches>, negative scrolls down.
            # x,y is a point in the window, as in a shot: rows move as they scroll, a point stays put.
            $wheelParts = $arg -split ':'
            $notches = [int]$wheelParts[-1]
            $text = ($wheelParts[0..($wheelParts.Count - 2)]) -join ':'
            [void][MicNative]::SetForegroundWindow($hwnd); Start-Sleep -Milliseconds 400
            if ($text -match '^(\d+),(\d+)$') {
                $win = $w.Current.BoundingRectangle
                $x = [int]($win.X + [int]$Matches[1]); $y = [int]($win.Y + [int]$Matches[2])
            }
            else {
                $found = AllByName $text
                if ($found.Count -eq 0) { throw "No visible text '$text'" }
                $r = $found[$found.Count - 1].Current.BoundingRectangle
                $x = [int]($r.X + $r.Width / 2); $y = [int]($r.Y + $r.Height / 2)
            }
            [MicNative]::Wheel($x, $y, $notches); Start-Sleep -Milliseconds 800
            "wheel $notches at $text"
        }
        'scroll' {
            # Scrolls the compression list until a file's row shows.
            $found = @($w.FindAll($TS::Descendants, (Cond $UI::ControlTypeProperty $CT::TreeItem)) | Where-Object { $_.Current.Name -eq $arg -or $_.FindFirst($TS::Descendants, (Cond $UI::NameProperty $arg)) } | Where-Object { $_.GetSupportedPatterns() -contains [System.Windows.Automation.ScrollItemPattern]::Pattern })
            if ($found.Count -eq 0) { throw "No row '$arg'" }
            $found[$found.Count - 1].GetCurrentPattern([System.Windows.Automation.ScrollItemPattern]::Pattern).ScrollIntoView(); Start-Sleep -Seconds 1
            "scrolled to $arg"
        }
        'language' {
            # language:<menu item>, such as language:English. The app restarts in that language, with an empty list.
            $old = $app
            $button = NeedById 'LanguageButton'
            $button.GetCurrentPattern($ExpandP).Expand(); Start-Sleep -Milliseconds 800
            $items = MenuItems
            $name = Names $arg | Where-Object { $items.Contains($_) } | Select-Object -First 1
            if (-not $name) { throw "No language '$arg'. Found: $(@($items.Keys) -join ' | ')" }
            try { $items[$name].GetCurrentPattern($ToggleP).Toggle() } catch { } # the app closes before it can answer
            if (-not $old.WaitForExit(10000)) { throw 'The app did not restart' }
            $deadline = (Get-Date).AddSeconds(15)
            do {
                Start-Sleep -Milliseconds 300
                $new = Get-Process | Where-Object { $_.Path -eq $Exe -and $_.StartTime -gt $old.StartTime } | Select-Object -First 1
            } until ($new -or (Get-Date) -gt $deadline)
            if (-not $new) { throw 'The app closed but did not open again' }
            $script:app = $new
            Connect-Window
            "restarted in $((NeedById 'LanguageButton').FindFirst($TS::Descendants, (Cond $UI::ControlTypeProperty $CT::Text)).Current.Name), pid $($app.Id)"
        }
        'compress' {
            # The folder box only shows for Specify Output Folder, and leaves the screen as soon as compression starts.
            $box = ById 'FoderPathTextBox'
            $folder = if ($box) { $box.GetCurrentPattern($ValueP).Current.Value } else { '(not a specified folder)' }
            (NeedById 'CompressAllButton').GetCurrentPattern($InvokeP).Invoke()
            "compressing, output folder: $folder"
        }
        'finish' {
            # Waits for the batch to end, accepting the warnings page if it appears.
            $deadline = (Get-Date).AddSeconds(180)
            while (-not (IsShown 'Done!')) {
                if ((Get-Date) -gt $deadline) { throw 'The batch did not end within 180s' }
                $accept = ById 'CompressDespiteWarnings'
                if ($accept -and $accept.Current.IsEnabled -and -not $accept.Current.IsOffscreen) {
                    'accepting warnings'
                    $accept.GetCurrentPattern($InvokeP).Invoke()
                }
                Start-Sleep -Milliseconds 700
            }
            Start-Sleep -Seconds 1
            'batch done'
        }
        'texts' {
            # Every visible text, in screen order, on one line.
            (@($w.FindAll($TS::Descendants, (Cond $UI::ControlTypeProperty $CT::Text)) | Where-Object { -not $_.Current.IsOffscreen -and $_.Current.Name.Trim() } | ForEach-Object { $_.Current.Name.Trim() })) -join ' | '
        }
        'counts' {
            # The compression list's "selected of total" counts and sizes, per folder.
            (@($w.FindAll($TS::Descendants, (Cond $UI::ControlTypeProperty $CT::Text)) | Where-Object { $_.Current.Name -match '^\d+(( of |/)\d+)?$|( of |/).*B$' } | ForEach-Object { $_.Current.Name })) -join ' | '
        }
        'checked' {
            $e = @(AllByName $arg) | Where-Object { $_.Current.ControlType -eq $CT::CheckBox } | Select-Object -First 1
            if (-not $e) { throw "No checkbox named '$arg' on screen" }
            "$arg = $($e.GetCurrentPattern($ToggleP).Current.ToggleState), enabled=$($e.Current.IsEnabled)"
        }
        'waitfile' {
            $deadline = (Get-Date).AddSeconds(60)
            while (-not (Test-Path $arg)) {
                if ((Get-Date) -gt $deadline) { throw "File did not appear within 60s: $arg" }
                Start-Sleep -Milliseconds 500
            }
            Start-Sleep -Seconds 3 # the file appears before the tools and the results screen finish
            "$arg = $((Get-Item $arg).Length) bytes"
        }
        'shot' { $p = Join-Path $shots "$arg.png"; [MicNative]::PrintShot($hwnd, $p); "screenshot: $p" }
        'screen' { $p = Join-Path $shots "$arg.png"; [MicNative]::ScreenShot($hwnd, $p); "screenshot: $p" }
        'fit' {
            # The app checks its texts every half second and logs one only when two checks in a row find it cut off.
            Start-Sleep -Milliseconds 1500
            if (-not (Test-Path $fitLog)) { throw 'The app is not checking its texts: build it again, as this build is older than the check' }
            $lines = @(Get-Content $fitLog -Encoding UTF8 | Where-Object { $_ })
            $new = @($lines | Select-Object -Skip $script:fitRead)
            $script:fitRead = $lines.Count
            if ($new.Count -eq 0) { 'all texts fit' } else { $new | ForEach-Object { 'CUT OFF: ' + ($_ -replace "`t", ' | ') } }
        }
        'sleep' { Start-Sleep -Seconds ([int]$arg) }
        default { throw "Unknown step '$name'" }
    }
}

# -Region switches the Windows regional format (numbers and dates) for this user while the app runs.
# The whole registry key is saved, as Set-Culture discards formats the user customized.
$regionBackup = Join-Path $OutDir 'region.backup.reg'
function Run-Reg($verb, $arguments) {
    $p = Start-Process reg.exe -ArgumentList "$verb $arguments" -WindowStyle Hidden -Wait -PassThru
    if ($p.ExitCode -ne 0) { throw "reg $verb failed with code $($p.ExitCode)" }
}
function Restore-Region() {
    $original = [regex]::Match([IO.File]::ReadAllText($regionBackup), '"LocaleName"="([^"]+)"').Groups[1].Value
    Set-Culture $original
    Run-Reg 'import' "`"$regionBackup`""
    Remove-Item $regionBackup
    Write-Output "Regional format restored to $original."
}
if (Test-Path $regionBackup) { Restore-Region } # the last run was killed before it could

# Compress saves settings, so every run restores them, whatever happens.
$config = Join-Path $env:LOCALAPPDATA 'miCompressor\user_config'
$backup = Join-Path $OutDir 'user_config.backup'
if (Test-Path $backup) { Remove-Item $backup -Recurse -Force }
$hadConfig = Test-Path $config
if ($hadConfig) { Copy-Item $config $backup -Recurse }
if ($CleanConfig -and $hadConfig) { Remove-Item $config -Recurse -Force }

$app = $null
$exitCode = 0
try {
    if ($SavedFormat -ge 0) {
        # The value is JSON inside a JSON string, so its quotes are the literal text ": keep them exactly.
        $file = Join-Path $config 'SavedOutputSettings.json'
        $text = [IO.File]::ReadAllText($file)
        $changed = [regex]::Replace($text, '(\\u0022Format\\u0022:)\d+', "`${1}$SavedFormat")
        [IO.File]::WriteAllText($file, $changed, (New-Object Text.UTF8Encoding($false)))
    }

    if ($Language) {
        # An empty -Language can't be told from a missing one, so 'windows' stands for the Windows language.
        New-Item -ItemType Directory -Force $config | Out-Null
        $value = if ($Language -eq 'windows') { '' } else { $Language }
        [IO.File]::WriteAllText((Join-Path $config 'Language.json'), "{`"Type`":`"System.String, System.Private.CoreLib, Version=10.0.0.0, Culture=neutral, PublicKeyToken=7cec85d7bea7798e`",`"Value`":`"$value`"}")
    }

    if ($Region) {
        Run-Reg 'export' "`"HKCU\Control Panel\International`" `"$regionBackup`" /y"
        Set-Culture $Region
        # A process started at once can still get the old format, so give Windows time to apply it.
        Start-Sleep -Seconds 3
        Write-Output "Regional format is $Region."
    }

    # The app logs every text that doesn't fit where it's shown, for the fit step.
    $fitLog = Join-Path $OutDir 'text-fit.log'
    if (Test-Path $fitLog) { Remove-Item $fitLog }
    $script:fitRead = 0
    $env:MIC_TEXT_FIT_LOG = $fitLog
    $app = Start-Process $Exe -ArgumentList "`"$ImagePath`"" -WorkingDirectory (Split-Path $Exe) -PassThru
    Connect-Window
    Write-Output "App running, pid $($app.Id). Input: $ImagePath"

    foreach ($step in $Steps) { Run-Step $step }
}
catch {
    Write-Output "STEP FAILED: $($_.Exception.Message)"
    $exitCode = 1
}
finally {
    if ($app -and -not $app.HasExited) { $app.Kill(); $app.WaitForExit(5000) | Out-Null }
    if (Test-Path $regionBackup) { Restore-Region }
    if ($hadConfig) {
        Remove-Item $config -Recurse -Force
        Copy-Item $backup $config -Recurse
    }
    elseif (Test-Path $config) { Remove-Item $config -Recurse -Force }
    Write-Output "App stopped, saved settings restored."
}
exit $exitCode
