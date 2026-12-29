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
    $py = if (Get-Command py -ErrorAction SilentlyContinue) { 'py' } else { 'python' }
    Invoke-Tool $py @('clip_audio.py', 'clip-score.wav')
    if ($LASTEXITCODE -ne 0) { throw "Audio synthesis failed with exit code $LASTEXITCODE" }
    $ffmpeg = (Get-Command ffmpeg).Source
    $out = Join-Path $PSScriptRoot 'Kiwi-TikTok.mp4'
    .\Kiwi.exe --record $ffmpeg (Join-Path $PSScriptRoot 'clip-score.wav') $out
    if ($LASTEXITCODE -ne 0) { throw "Recording failed with exit code $LASTEXITCODE" }
    Invoke-Tool ffprobe @('-v','error','-show_entries','stream=codec_name,width,height,r_frame_rate,duration,sample_rate,channels','-of','json',$out)
    if ($LASTEXITCODE -ne 0) { throw "Video probe failed with exit code $LASTEXITCODE" }
} finally {
    Pop-Location
}
