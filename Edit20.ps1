$ErrorActionPreference = 'Stop'
$shots = @(
    @{Input=0; Start=8.70; End=10.0; Frames=30; Crop='606:1078:0:0'; Speed=1.0},
    @{Input=1; Start=27.2; End=32.5; Frames=141; Crop='486:864:100:214'; Speed=1.0},
    @{Input=2; Start=13.04; End=13.59; Frames=36; Crop='400:712:22:330'; Speed=0.45},
    @{Input=0; Start=17.05; End=21.75; Frames=96; Crop='432:768:8:310'; Speed=1.30},
    @{Input=1; Start=70.05; End=72.65; Frames=68; Crop='432:768:169:297'; Speed=1.0},
    @{Input=0; Start=35.45; End=40.90; Frames=85; Crop='432:768:79:310'; Speed=1.65},
    @{Input=1; Start=86.68; End=88.32; Frames=47; Crop='432:768:167:285'; Speed=1.0},
    @{Input=0; Start=64.60; End=66.55; Frames=54; Crop='406:722:101:318'; Speed=1.0},
    @{Input=1; Start=93.44; End=95.30; Frames=43; Crop='432:768:167:285'; Speed=1.0}
)

$invariant = [System.Globalization.CultureInfo]::InvariantCulture
$streams = for ($i = 0; $i -lt $shots.Length; $i++) {
    $shot = $shots[$i]
    $start = $shot.Start.ToString($invariant)
    $end = $shot.End.ToString($invariant)
    $speed = $shot.Speed.ToString($invariant)
    "[$($shot.Input):v]trim=start=$($start):end=$end,setpts=(PTS-STARTPTS)/$speed,crop=$($shot.Crop),scale=1080:1920:flags=lanczos,setsar=1,fps=30,tpad=stop_mode=clone:stop_duration=0.12,trim=end_frame=$($shot.Frames),setpts=N/(30*TB)[s$i]"
}
$labels = (-join (0..($shots.Length-1) | ForEach-Object { "[s$_]" }))
$filters = ($streams -join ';') + ";$($labels)concat=n=$($shots.Length):v=1:a=0[v]"
Push-Location $PSScriptRoot
try {
    rtk proxy ffmpeg -hide_banner -loglevel error -y -i Kiwi-desktop-raw.mp4 -i Kiwi-desktop-next.mp4 -i Kiwi-desktop-drag.mp4 -filter_complex $filters -map '[v]' -r 30 -an -c:v libx264 -preset fast -crf 17 -pix_fmt yuv420p -movflags +faststart Kiwi-Desktop-20s.mp4
    if ($LASTEXITCODE -ne 0) { throw 'Edit failed' }
    rtk proxy ffmpeg -hide_banner -loglevel error -xerror -i Kiwi-Desktop-20s.mp4 -f null NUL
    if ($LASTEXITCODE -ne 0) { throw 'Edited video failed full decode' }
    $probe = (rtk proxy ffprobe -v error -show_entries stream=codec_name,width,height,r_frame_rate,duration,nb_frames -of json Kiwi-Desktop-20s.mp4 | Out-String) | ConvertFrom-Json
    if ($probe.streams.Length -ne 1 -or $probe.streams[0].nb_frames -ne '600' -or $probe.streams[0].duration -ne '20.000000') {
        $probe | ConvertTo-Json -Depth 5
        throw 'Expected exactly 600 frames and 20 seconds'
    }
    $probe | ConvertTo-Json -Depth 5
    rtk proxy ffmpeg -hide_banner -loglevel error -y -i Kiwi-Desktop-20s.mp4 -vf 'fps=1/2,scale=180:320,tile=5x2:margin=4:padding=4:color=0x202020' -frames:v 1 -update 1 live-20-review.png
    if ($LASTEXITCODE -ne 0) { throw 'Preview failed' }
} finally { Pop-Location }
