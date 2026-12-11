$ErrorActionPreference = 'Stop'
$fx = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $fx WPF
Push-Location $PSScriptRoot
try {
    rtk proxy "$fx\csc.exe" /nologo /utf8output /codepage:65001 /optimize+ /target:winexe /out:Kiwi.exe /win32icon:Kiwi.ico /resource:Kiwi.ico,Kiwi.ico /resource:Kiwi.png,Kiwi.png "/r:$wpf\WindowsBase.dll" "/r:$wpf\PresentationCore.dll" "/r:$wpf\PresentationFramework.dll" /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xaml.dll Kiwi.cs PetBrain.cs Routine.cs Motion.cs BirdSprite.cs Props.cs KiwiVoice.cs MenuOutsideClick.cs
    if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE" }
    rtk proxy "$fx\csc.exe" /nologo /optimize+ /out:Kiwi.Verification.exe verification.cs PetBrain.cs Routine.cs
    if ($LASTEXITCODE -ne 0) { throw "Verification compilation failed with exit code $LASTEXITCODE" }
    .\Kiwi.Verification.exe
    if ($LASTEXITCODE -ne 0) { throw "Verification failed with exit code $LASTEXITCODE" }
    rtk proxy "$fx\csc.exe" /nologo /optimize+ /out:Kiwi.MotionVerification.exe MotionVerification.cs PetBrain.cs Routine.cs Motion.cs
    if ($LASTEXITCODE -ne 0) { throw "Motion test compilation failed with exit code $LASTEXITCODE" }
    .\Kiwi.MotionVerification.exe
    if ($LASTEXITCODE -ne 0) { throw "Motion test failed with exit code $LASTEXITCODE" }
    rtk proxy "$fx\csc.exe" /nologo /optimize+ /out:Kiwi.RoutineVerification.exe RoutineVerification.cs PetBrain.cs Routine.cs
    if ($LASTEXITCODE -ne 0) { throw "Routine test compilation failed with exit code $LASTEXITCODE" }
    .\Kiwi.RoutineVerification.exe
    if ($LASTEXITCODE -ne 0) { throw "Routine test failed with exit code $LASTEXITCODE" }
    $capture = Join-Path $PSScriptRoot 'animation-check.txt'
    $p = Start-Process -FilePath .\Kiwi.exe -ArgumentList '--smoke-test', ('"' + $capture + '"') -WindowStyle Hidden -PassThru
    if (-not $p.WaitForExit(15000)) { Stop-Process -Id $p.Id; throw 'Smoke test timed out' }
    if ($p.ExitCode -ne 0) {
        if (Test-Path "$capture.error") { Get-Content "$capture.error" }
        throw "Smoke test exited with code $($p.ExitCode)"
    }
    Get-Content $capture
} finally {
    Pop-Location
}
