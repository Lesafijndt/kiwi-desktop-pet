param([int] $Seconds = 107, [switch] $DragTake)
$ErrorActionPreference = 'Stop'
$fx = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $fx WPF
Push-Location $PSScriptRoot
try {
    $source = Get-Content 'Kiwi.cs' -Raw
    $source = $source.Replace('bool smoke = args.Length == 2','bool live = args.Length == 2 && args[0] == "--live"; bool smoke = args.Length == 2')
    $source = $source.Replace('if (!first && !smoke)', 'if (!first && !smoke && !live)')
    $source = $source.Replace('string profile = smoke ? null : Path.Combine(', 'string profile = live ? args[1] : smoke ? null : Path.Combine(')
    $source = $source.Replace('new KiwiWindow(profile, !smoke)', 'new KiwiWindow(profile, !smoke && !live, live)')
    $source = $source.Replace('bool enableTray)', 'bool enableTray, bool live = false)').Replace('ShowInTaskbar = false;', 'ShowInTaskbar = live;')
    $source = $source.Replace('0x08000000 | 0x80', '0x08000000 | (live ? 0 : 0x80)')
    Set-Content -LiteralPath 'Kiwi.LiveEntry.cs' -Value $source -Encoding utf8
    rtk proxy "$fx\csc.exe" /nologo /utf8output /codepage:65001 /optimize+ /target:winexe /out:Kiwi.Live.exe /win32icon:Kiwi.ico /resource:Kiwi.ico,Kiwi.ico /resource:Kiwi.png,Kiwi.png "/r:$wpf\WindowsBase.dll" "/r:$wpf\PresentationCore.dll" "/r:$wpf\PresentationFramework.dll" /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xaml.dll Kiwi.LiveEntry.cs PetBrain.cs Routine.cs Motion.cs BirdSprite.cs Props.cs KiwiVoice.cs MenuOutsideClick.cs
    if ($LASTEXITCODE -ne 0) { throw 'Recording copy failed to build' }
    $profile = Join-Path $PSScriptRoot 'live-record.state'
    if ($DragTake) { [IO.File]::WriteAllLines($profile, @('2','35','79','69','3900','918','1','1','85')) }
    else { [IO.File]::WriteAllLines($profile, @('2','35','79','69','3793','918','1','0','85')) }
    $old = Get-Process Kiwi -ErrorAction SilentlyContinue | Where-Object Path -eq (Join-Path (Split-Path $PSScriptRoot) 'outputs\Kiwi.exe')
    if ($old) {
        $state = Join-Path $env:LOCALAPPDATA 'KiwiDesktopPet\pet.state'
        $deadline = [DateTime]::UtcNow.AddSeconds(14)
        while (([DateTime]::UtcNow - (Get-Item -LiteralPath $state).LastWriteTimeUtc).TotalSeconds -gt 3 -and [DateTime]::UtcNow -lt $deadline) {
            Start-Sleep -Milliseconds 250
        }
        $old | Stop-Process
    }
    Start-Process -FilePath .\Kiwi.Live.exe -ArgumentList '--live', ('"' + $profile + '"') -PassThru | Select-Object Id,Name
    $take = if ($DragTake) { 'drag' } else { 'next' }
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot "live-$take-start.txt"),[DateTime]::UtcNow.ToString('O'))
    rtk proxy ffmpeg -hide_banner -loglevel warning -y -f gdigrab -draw_mouse 1 -offset_x 3734 -offset_y 357 -video_size 606x1078 -framerate 30 -i desktop -t $Seconds -an -c:v libx264 -preset ultrafast -crf 16 -pix_fmt yuv420p "Kiwi-desktop-$take.mp4"
    if ($LASTEXITCODE -ne 0) { throw 'Desktop recording failed' }
} finally {
    Pop-Location
}
