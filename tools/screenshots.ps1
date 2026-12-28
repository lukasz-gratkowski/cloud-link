# Renders the app's main states to docs\images (English) or docs\pl\images (-Language pl), without touching any
# real account or download. A shot may name controls to point at, by their x:Name in the XAML; they are outlined
# and numbered in the order given.
# Build first:  dotnet build src\CloudLink -c Release
# -Only takes one or more names or wildcards, for example -Only downloading-*, done-dark. Type such a list in a
# PowerShell window; "pwsh -File" passes it on as loose words, not as a list.
param([string]$Exe = (Join-Path $PSScriptRoot '..\src\CloudLink\bin\Release\net10.0-windows10.0.19041.0\win-x64\CloudLink.exe'),
      [ValidateSet('en', 'pl')][string]$Language = 'en',
      [string]$Out = (Join-Path $PSScriptRoot $(if ($Language -eq 'pl') { '..\docs\pl\images' } else { '..\docs\images' })),
      [string[]]$Only)
$ErrorActionPreference = 'Stop'
if (-not (Test-Path -LiteralPath $Exe)) { throw "No CloudLink at $Exe. Build it first: dotnet build src\CloudLink -c Release" }
Add-Type -AssemblyName System.Drawing, UIAutomationClient, UIAutomationTypes
Add-Type @"
using System; using System.Runtime.InteropServices; using System.Text;
public static class Shot {
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
    public struct POINT { public int X, Y; }

    // The client area in screen pixels.
    public static RECT Client(IntPtr h) {
        RECT c; GetClientRect(h, out c);
        var p = new POINT(); ClientToScreen(h, ref p);
        c.L += p.X; c.R += p.X; c.T += p.Y; c.B += p.Y;
        return c;
    }
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attribute, out RECT r, int size);
    [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);
    [DllImport("user32.dll")] public static extern bool AttachThreadInput(uint from, uint to, bool attach);
    [DllImport("kernel32.dll")] public static extern uint GetCurrentThreadId();
    public struct RECT { public int L, T, R, B; }

    // The window's visible frame. GetWindowRect also takes in the invisible resize border, which PrintWindow
    // paints black (DWMWA_EXTENDED_FRAME_BOUNDS = 9).
    public static RECT Frame(IntPtr h) {
        RECT r;
        if (DwmGetWindowAttribute(h, 9, out r, Marshal.SizeOf(typeof(RECT))) != 0) GetWindowRect(h, out r);
        return r;
    }

    // A window started by a program in the background opens behind, with a grey caption. A program may only
    // bring a window to the front while it shares the input of the window in front.
    public static bool ToFront(IntPtr h) {
        if (SetForegroundWindow(h) && GetForegroundWindow() == h) return true;
        uint pid;
        uint front = GetWindowThreadProcessId(GetForegroundWindow(), out pid), me = GetCurrentThreadId();
        bool attached = front != 0 && front != me && AttachThreadInput(me, front, true);
        try { BringWindowToTop(h); SetForegroundWindow(h); }
        finally { if (attached) AttachThreadInput(me, front, false); }
        return GetForegroundWindow() == h;
    }
}
"@
[Shot]::SetProcessDPIAware() | Out-Null
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path -LiteralPath $Out).Path   # .NET resolves a relative path against another folder than PowerShell does

# The colour of the numbered marks: readable on the light and the dark theme alike.
$markColour = [Drawing.Color]::FromArgb(0xFF, 0x95, 0x00)

# Outlines a rectangle and puts a numbered badge on its top right corner.
function Add-Mark([Drawing.Graphics]$g, [int]$number, [single]$x, [single]$y, [single]$w, [single]$h) {
    $r = 8; $d = 2 * $r
    $path = New-Object Drawing.Drawing2D.GraphicsPath
    $path.AddArc($x, $y, $d, $d, 180, 90)
    $path.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $path.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $path.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $path.CloseFigure()
    $g.DrawPath((New-Object Drawing.Pen $markColour, 3), $path)
    $radius = 14
    $g.FillEllipse((New-Object Drawing.SolidBrush $markColour), $x + $w - $radius, $y - $radius, 2 * $radius, 2 * $radius)
    $font = New-Object Drawing.Font 'Segoe UI', 15, ([Drawing.FontStyle]::Bold), ([Drawing.GraphicsUnit]::Pixel)
    $format = New-Object Drawing.StringFormat
    $format.Alignment = 'Center'; $format.LineAlignment = 'Center'
    $g.DrawString("$number", $font, [Drawing.Brushes]::Black,
        (New-Object Drawing.RectangleF ($x + $w - $radius), ($y - $radius), (2 * $radius), (2 * $radius)), $format)
}

# The window as PrintWindow draws it (PW_RENDERFULLCONTENT, which WinUI needs), cut to its visible frame.
function Get-Picture([IntPtr]$handle) {
    $r = New-Object Shot+RECT
    [Shot]::GetWindowRect($handle, [ref]$r) | Out-Null
    $f = [Shot]::Frame($handle)
    $whole = New-Object Drawing.Bitmap ($r.R - $r.L), ($r.B - $r.T)
    $g = [Drawing.Graphics]::FromImage($whole)
    $dc = $g.GetHdc()
    [Shot]::PrintWindow($handle, $dc, 2) | Out-Null
    $g.ReleaseHdc($dc); $g.Dispose()
    $frame = [Drawing.Rectangle]::Intersect((New-Object Drawing.Rectangle ($f.L - $r.L), ($f.T - $r.T), ($f.R - $f.L), ($f.B - $f.T)),
                                            (New-Object Drawing.Rectangle 0, 0, $whole.Width, $whole.Height))
    $picture = $whole.Clone($frame, $whole.PixelFormat)
    $whole.Dispose()
    Repair-Border $picture ([Shot]::Client($handle)) ($r.L + $frame.X) ($r.T + $frame.Y)
    [pscustomobject]@{ Bitmap = $picture; Left = $r.L + $frame.X; Top = $r.T + $frame.Y }
}

# Below the caption, the frame has a thin border (2 pixels at 150 %) left, right and at the bottom, outside the
# client area. On screen Windows draws it; PrintWindow leaves it black for a WinUI window. Where it came out black
# it gets the colour of the window's edge next to it, as on screen and in the WPF pictures.
function Repair-Border([Drawing.Bitmap]$bitmap, $client, [int]$left, [int]$top) {
    $cl = $client.L - $left; $ct = $client.T - $top; $cr = $client.R - $left; $cb = $client.B - $top
    if ($cl -lt 1 -or $ct -lt 0 -or $cr -gt $bitmap.Width -or $cb -gt $bitmap.Height -or $cr - $cl -lt 10 -or $cb - $ct -lt 10) { return }
    function Test-Black([int]$x, [int]$y) { $p = $bitmap.GetPixel($x, $y); $p.R -eq 0 -and $p.G -eq 0 -and $p.B -eq 0 }
    # Each band, if black, and the strip of the client area beside it that is stretched over it.
    $bands = @(
        @{ Dest = (New-Object Drawing.Rectangle 0, $ct, $cl, ($cb - $ct)); Src = (New-Object Drawing.Rectangle $cl, $ct, 1, ($cb - $ct)); Probe = @(0, [int](($ct + $cb) / 2)) },
        @{ Dest = (New-Object Drawing.Rectangle $cr, $ct, ($bitmap.Width - $cr), ($cb - $ct)); Src = (New-Object Drawing.Rectangle ($cr - 1), $ct, 1, ($cb - $ct)); Probe = @(($bitmap.Width - 1), [int](($ct + $cb) / 2)) },
        @{ Dest = (New-Object Drawing.Rectangle 0, $cb, $bitmap.Width, ($bitmap.Height - $cb)); Src = (New-Object Drawing.Rectangle 0, ($cb - 1), $bitmap.Width, 1); Probe = @([int]($bitmap.Width / 2), ($bitmap.Height - 1)) }
    )
    $g = [Drawing.Graphics]::FromImage($bitmap)
    $g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'
    foreach ($b in $bands) {
        if ($b.Dest.Width -le 0 -or $b.Dest.Height -le 0 -or -not (Test-Black $b.Probe[0] $b.Probe[1])) { continue }
        $strip = $bitmap.Clone($b.Src, $bitmap.PixelFormat)
        $g.DrawImage($strip, $b.Dest, (New-Object Drawing.Rectangle 0, 0, $strip.Width, $strip.Height), [Drawing.GraphicsUnit]::Pixel)
        $strip.Dispose()
    }
    $g.Dispose()
}

function Save-Window([IntPtr]$handle, [string]$path, [string[]]$highlight) {
    # Where the named controls are, read through UI Automation before the picture is taken.
    $boxes = @()
    if ($highlight) {
        $root = [System.Windows.Automation.AutomationElement]::FromHandle($handle)
        foreach ($name in $highlight) {
            # By x:Name (the AutomationId), which is the same in every language.
            $condition = New-Object System.Windows.Automation.PropertyCondition(
                [System.Windows.Automation.AutomationElement]::AutomationIdProperty, $name)
            $element = $root.FindFirst([System.Windows.Automation.TreeScope]::Descendants, $condition)
            if (-not $element) { throw "No control named '$name' in the window for $path" }
            $boxes += , $element.Current.BoundingRectangle
        }
    }

    $shot = Get-Picture $handle
    $g = [Drawing.Graphics]::FromImage($shot.Bitmap)
    $g.SmoothingMode = 'AntiAlias'
    $g.TextRenderingHint = 'AntiAliasGridFit'
    $pad = 7
    for ($i = 0; $i -lt $boxes.Count; $i++) {
        $b = $boxes[$i]
        Add-Mark $g ($i + 1) ($b.X - $shot.Left - $pad) ($b.Y - $shot.Top - $pad) ($b.Width + 2 * $pad) ($b.Height + 2 * $pad)
    }
    $g.Dispose()
    $shot.Bitmap.Save($path); $shot.Bitmap.Dispose()
}

# True once the window shows more than its bare background: a busy PC can take several seconds to draw it.
function Test-Rendered([IntPtr]$handle) {
    $f = [Shot]::Frame($handle)
    if ($f.R - $f.L -lt 200 -or $f.B - $f.T -lt 200) { return $false }
    $shot = Get-Picture $handle
    $bmp = $shot.Bitmap
    $colours = New-Object Collections.Generic.HashSet[int]
    for ($y = 60; $y -lt $bmp.Height - 10; $y += 24) { for ($x = 10; $x -lt $bmp.Width - 10; $x += 24) { [void]$colours.Add($bmp.GetPixel($x, $y).ToArgb()) } }
    $bmp.Dispose()
    $colours.Count -gt 12
}

# The process's visible, titled WinUI windows. A WinUI process has other top-level windows too (input and
# IME windows; the folder picker), which are not CloudLink's.
function Get-Windows([int]$processId) {
    $found = New-Object Collections.Generic.List[object]
    [Shot]::EnumWindows({ param($h, $l)
        $p = 0; [Shot]::GetWindowThreadProcessId($h, [ref]$p) | Out-Null
        if ($p -eq $processId -and [Shot]::IsWindowVisible($h)) {
            $sb = New-Object Text.StringBuilder 256
            [Shot]::GetClassName($h, $sb, 256) | Out-Null
            if ($sb.ToString() -eq 'WinUIDesktopWin32WindowClass') {
                $sb.Clear() | Out-Null
                [Shot]::GetWindowText($h, $sb, 256) | Out-Null
                if ($sb.Length -gt 0) { $found.Add([pscustomobject]@{ Handle = $h; Title = $sb.ToString() }) }
            }
        }
        $true }, [IntPtr]::Zero) | Out-Null
    $found
}

# Window 'Main' is the main window; 'Dialog' is the Help or Settings window it opened (their titles are translated).
$shots = @(
    @{ Name = 'downloading-dark';  Flags = '--dark';                Window = 'Main' },
    @{ Name = 'downloading-light'; Flags = '--light';               Window = 'Main' },
    @{ Name = 'done-dark';         Flags = '--dark', '--done';      Window = 'Main' },
    @{ Name = 'empty-light';       Flags = '--light', '--empty';    Window = 'Main' },
    @{ Name = 'help-dark';         Flags = '--dark', '--help';      Window = 'Dialog' },
    @{ Name = 'settings-light';    Flags = '--light', '--settings'; Window = 'Dialog' },

    # Google Drive with an API key (public links): the walkthrough in docs\USER-GUIDE.md.
    @{ Name = 'google-key-1-settings';   Flags = '--dark', '--google-private', '--empty';   Window = 'Main';   Highlight = 'SettingsButton' },
    @{ Name = 'google-key-2-paste-key';  Flags = '--dark', '--google', '--settings'; Window = 'Dialog'; Highlight = 'GoogleApiKeyBox', 'SaveButton' },
    @{ Name = 'google-key-3-paste-link'; Flags = '--dark', '--google', '--empty', '--link'; Window = 'Main';   Highlight = 'LinksBox', 'StartButton' },
    @{ Name = 'google-key-4-done';       Flags = '--dark', '--google';               Window = 'Main' },

    # Google Drive with a sign-in (private links).
    @{ Name = 'google-signin-1-google-button'; Flags = '--dark', '--google-private', '--empty';              Window = 'Main';   Highlight = 'GoogleButton' },
    @{ Name = 'google-signin-2-paste-client';  Flags = '--dark', '--google-private', '--empty', '--settings'; Window = 'Dialog'; Highlight = 'GoogleClientIdBox', 'GoogleClientSecretBox', 'SaveButton' },
    @{ Name = 'google-signin-3-waiting';       Flags = '--dark', '--google-private', '--empty', '--waiting';  Window = 'Main' },
    @{ Name = 'google-signin-4-done';         Flags = '--dark', '--google-private', '--signed-in';           Window = 'Main';   Highlight = 'GoogleButton' }
)
if ($Only) {
    $shots = @($shots | Where-Object { $name = $_.Name; $Only | Where-Object { $name -like $_ } })
    if (-not $shots) { throw "No picture is named like: $($Only -join ', ')" }
}

foreach ($s in $shots) {
    $p = Start-Process $Exe -ArgumentList (@('--demo', '--lang', $Language) + $s.Flags) -PassThru
    try {
        $w = $null
        for ($waited = 0; $waited -lt 40; $waited++) {
            Start-Sleep -Seconds 1
            $w = Get-Windows $p.Id | Where-Object { ($_.Title -eq 'CloudLink') -eq ($s.Window -eq 'Main') } | Select-Object -First 1
            if ($w -and (Test-Rendered $w.Handle)) { break }
        }
        if (-not $w) { Write-Warning "$($s.Name): no $($s.Window) window" }
        elseif (-not (Test-Rendered $w.Handle)) { Write-Warning "$($s.Name): the window never finished drawing; no picture written" }
        else {
            # In front, so that its caption is drawn as active, as a person sees it.
            if (-not [Shot]::ToFront($w.Handle)) { Write-Warning "$($s.Name): the window could not be brought to the front; its caption is grey" }
            Start-Sleep -Milliseconds 700
            Save-Window $w.Handle (Join-Path $Out "$($s.Name).png") $s.Highlight
        }
    }
    finally {
        if (-not $p.HasExited) { $p.Kill(); $p.WaitForExit(10000) | Out-Null }
    }
}
Get-ChildItem $Out | Select-Object Name, Length
