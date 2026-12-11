$ErrorActionPreference = 'Stop'
$fx = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $fx WPF
Push-Location $PSScriptRoot
try {
    $source = Get-Content 'Kiwi.cs' -Raw
    $source = $source.Replace('internal sealed class KiwiWindow', 'internal sealed partial class KiwiWindow')
    $source = $source.Replace('bool smoke = args.Length', 'if (args.Length == 4 && args[0] == "--record") return KiwiWindow.Record(args[1], args[2], args[3]); bool smoke = args.Length')
    Set-Content -LiteralPath 'Kiwi.RecordEntry.cs' -Value $source -Encoding utf8
    rtk proxy "$fx\csc.exe" /nologo /utf8output /codepage:65001 /optimize+ /target:exe /out:Kiwi.Recorder.exe /resource:Kiwi.ico,Kiwi.ico /resource:Kiwi.png,Kiwi.png "/r:$wpf\WindowsBase.dll" "/r:$wpf\PresentationCore.dll" "/r:$wpf\PresentationFramework.dll" /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xaml.dll Kiwi.RecordEntry.cs ClipCapture.cs PetBrain.cs Routine.cs Motion.cs BirdSprite.cs Props.cs KiwiVoice.cs
    if ($LASTEXITCODE -ne 0) { throw "Recorder build failed with exit code $LASTEXITCODE" }
    rtk proxy py clip_audio.py clip-score.wav
    if ($LASTEXITCODE -ne 0) { throw "Audio synthesis failed with exit code $LASTEXITCODE" }
    $ffmpeg = (Get-Command ffmpeg).Source
    $out = Join-Path $PSScriptRoot 'Kiwi-TikTok.mp4'
    .\Kiwi.Recorder.exe --record $ffmpeg (Join-Path $PSScriptRoot 'clip-score.wav') $out
    if ($LASTEXITCODE -ne 0) { throw "Recording failed with exit code $LASTEXITCODE" }
    rtk proxy ffprobe -v error -show_entries stream=codec_name,width,height,r_frame_rate,duration,sample_rate,channels -of json $out
    if ($LASTEXITCODE -ne 0) { throw "Video probe failed with exit code $LASTEXITCODE" }
} finally {
    Pop-Location
}
