$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class KiwiDesktop {
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct Point {
        public int X, Y;
        public Point(int x, int y) { X = x; Y = y; }
    }
    private delegate bool Callback(IntPtr hwnd, IntPtr unused);
    [DllImport("user32.dll")] private static extern bool EnumWindows(Callback callback, IntPtr unused);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out int p);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out Rect r);
    [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern int GetWindowText(IntPtr hwnd, StringBuilder title, int length);
    public static string Title(IntPtr hwnd) {
        var title = new StringBuilder(200);
        GetWindowText(hwnd, title, title.Capacity);
        return title.ToString();
    }
    public static IntPtr Find(int pid) {
        IntPtr result = IntPtr.Zero;
        EnumWindows((h, l) => {
            int p;
            GetWindowThreadProcessId(h, out p);
            if (p != pid || !IsWindowVisible(h)) return true;
            result = h;
            return false;
        }, IntPtr.Zero);
        return result;
    }
}
'@
[void][KiwiDesktop]::SetProcessDPIAware()
$output = Join-Path (Split-Path $PSScriptRoot) 'outputs\Kiwi.exe'
$staged = Join-Path $PSScriptRoot 'Kiwi.exe'
$profile = Join-Path $env:LOCALAPPDATA 'KiwiDesktopPet\pet.state'
$old = Get-Process Kiwi -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $output }
foreach ($process in $old) {
    $window = [KiwiDesktop]::Find($process.Id)
    if ($window -eq [IntPtr]::Zero) { throw 'Previous pet window is hidden' }
    [void][KiwiDesktop]::PostMessage($window, 0x0010, [IntPtr]::Zero, [IntPtr]::Zero)
    if (-not $process.WaitForExit(5000)) { throw 'Previous pet did not close cleanly' }
}
if (Test-Path $profile) { Copy-Item -LiteralPath $profile -Destination (Join-Path $PSScriptRoot 'pre-update.state') }
Copy-Item -LiteralPath $staged -Destination $output -Force
$process = Start-Process -FilePath $output -PassThru
$deadline = [DateTime]::UtcNow.AddSeconds(5)
do {
    Start-Sleep -Milliseconds 100
    $window = [KiwiDesktop]::Find($process.Id)
} while ($window -eq [IntPtr]::Zero -and [DateTime]::UtcNow -lt $deadline)
if ($window -eq [IntPtr]::Zero) { throw 'Updated pet window did not open' }
$rect = [KiwiDesktop+Rect]::new()
if (-not [KiwiDesktop]::GetWindowRect($window, [ref]$rect)) { throw 'Cannot read pet position' }
$empty = [KiwiDesktop]::WindowFromPoint([KiwiDesktop+Point]::new(($rect.Left + 4), ($rect.Top + 4)))
$hit = [KiwiDesktop]::WindowFromPoint([KiwiDesktop+Point]::new(
    [int](($rect.Left + $rect.Right) / 2), [int]($rect.Top + ($rect.Bottom - $rect.Top) * .65)))
if ($empty -eq $window -or $hit -ne $window) { throw 'Native hit test failed' }
if ([KiwiDesktop]::GetForegroundWindow() -eq $window) { throw 'Pet took keyboard focus' }
"PASS: updated visible pet, opaque body receives pointer, transparent corner passes through, no focus grab"

$hour = [DateTime]::Now.Hour
$quiet = ($hour -ge 6 -and $hour -lt 19)
$want = if ($quiet) { 'Спит|Sleeping' } else { 'Гуляет|Ищет корм|Roaming|Foraging' }
$before = Join-Path $PSScriptRoot 'pre-update.state'
$wasPaused = (Test-Path $before) -and ((Get-Content -LiteralPath $before)[7] -eq '1')
$deadline = [DateTime]::UtcNow.AddSeconds(45)
do {
    Start-Sleep -Milliseconds 250
    if (-not [KiwiDesktop]::GetWindowRect($window, [ref]$rect)) { throw 'Updated pet window closed' }
    $title = [KiwiDesktop]::Title($window)
} while (-not $wasPaused -and $title -notmatch $want -and [DateTime]::UtcNow -lt $deadline)
if (-not $wasPaused -and $title -notmatch $want) { throw "Expected a routine activity, got $title" }
"PASS: native pet window title at local hour ${hour}: $title"

$deadline = [DateTime]::UtcNow.AddSeconds(30)
do {
    $saved = Get-Content -LiteralPath $profile
    if (($saved[0] -eq '2' -or $saved[0] -eq '3') -and (Get-Item -LiteralPath $profile).LastWriteTimeUtc -ge $process.StartTime.ToUniversalTime()) { break }
    Start-Sleep -Milliseconds 550
} while ([DateTime]::UtcNow -lt $deadline)
if (($saved[0] -ne '2' -and $saved[0] -ne '3') -or $saved.Length -lt 9 -or
    (Get-Item -LiteralPath $profile).LastWriteTimeUtc -lt $process.StartTime.ToUniversalTime()) { throw 'Live profile was not saved' }
"PASS: existing profile saved by the updated executable"
