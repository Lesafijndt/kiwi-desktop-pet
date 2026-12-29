param([int] $Seconds = 107, [switch] $DragTake)
$ErrorActionPreference = 'Stop'
$hasRtk = $null -ne (Get-Command rtk -ErrorAction SilentlyContinue)
function Invoke-Tool {
    param([Parameter(Mandatory=$true)][string]$Exe, [string[]]$ToolArgs)
    if ($hasRtk) { & rtk proxy $Exe @ToolArgs } else { & $Exe @ToolArgs }
}

Push-Location $PSScriptRoot
try {
    if (-not (Test-Path .\Kiwi.exe)) {
        & (Join-Path $PSScriptRoot 'Build.ps1')
    }
    $profile = Join-Path $PSScriptRoot 'live-record.state'
    if ($DragTake) { [IO.File]::WriteAllLines($profile, @('3','35','79','69','3900','918','1','1','85','auto','0','0','25')) }
    else { [IO.File]::WriteAllLines($profile, @('3','35','79','69','3793','918','1','0','85','auto','0','0','25')) }
    $old = Get-Process Kiwi -ErrorAction SilentlyContinue | Where-Object Path -eq (Join-Path (Split-Path $PSScriptRoot) 'outputs\Kiwi.exe')
    if ($old) {
        $state = Join-Path $env:LOCALAPPDATA 'KiwiDesktopPet\pet.state'
        if (Test-Path $state) {
            $deadline = [DateTime]::UtcNow.AddSeconds(14)
            while (([DateTime]::UtcNow - (Get-Item -LiteralPath $state).LastWriteTimeUtc).TotalSeconds -gt 3 -and [DateTime]::UtcNow -lt $deadline) {
                Start-Sleep -Milliseconds 250
            }
        }
        $old | Stop-Process
    }
    Start-Process -FilePath .\Kiwi.exe -ArgumentList '--live', ('"' + $profile + '"') -PassThru | Select-Object Id,Name
    $take = if ($DragTake) { 'drag' } else { 'next' }
    [IO.File]::WriteAllText((Join-Path $PSScriptRoot "live-$take-start.txt"), [DateTime]::UtcNow.ToString('O'))
    Invoke-Tool ffmpeg @('-hide_banner','-loglevel','warning','-y','-f','gdigrab','-draw_mouse','1','-offset_x','3734','-offset_y','357','-video_size','606x1078','-framerate','30','-i','desktop','-t',"$Seconds",'-an','-c:v','libx264','-preset','ultrafast','-crf','16','-pix_fmt','yuv420p',"Kiwi-desktop-$take.mp4")
    if ($LASTEXITCODE -ne 0) { throw 'Desktop recording failed' }
} finally {
    Pop-Location
}
