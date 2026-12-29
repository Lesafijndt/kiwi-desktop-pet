$ErrorActionPreference = 'Stop'
$fx = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $fx WPF
$hasRtk = $null -ne (Get-Command rtk -ErrorAction SilentlyContinue)

function Invoke-Tool {
    param([Parameter(Mandatory=$true)][string]$Exe, [string[]]$ToolArgs)
    if ($hasRtk) {
        & rtk proxy $Exe @ToolArgs
    } else {
        & $Exe @ToolArgs
    }
}

Push-Location $PSScriptRoot
try {
    $core = @('PetBrain.cs', 'Routine.cs', 'Motion.cs', 'SpriteAtlas.cs', 'FocusSession.cs', 'StatusBridge.cs', 'KiwiPhysics.cs', 'Localization.cs', 'KiwiVoice.cs')
    $appArgs = @(
        '/nologo', '/utf8output', '/codepage:65001', '/optimize+',
        '/target:winexe', '/out:Kiwi.exe',
        '/win32icon:Kiwi.ico',
        '/resource:Kiwi.ico,Kiwi.ico',
        '/resource:assets\spritesheet.png,spritesheet.png',
        "/r:$wpf\WindowsBase.dll",
        "/r:$wpf\PresentationCore.dll",
        "/r:$wpf\PresentationFramework.dll",
        '/r:System.Drawing.dll',
        '/r:System.Windows.Forms.dll',
        '/r:System.Xaml.dll',
        'Kiwi.cs', 'ClipCapture.cs', 'BirdSprite.cs', 'Props.cs', 'MenuOutsideClick.cs'
    ) + $core
    Invoke-Tool "$fx\csc.exe" $appArgs
    if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE" }

    $verifyCommon = @('/nologo', '/utf8output', '/codepage:65001', '/optimize+')
    Invoke-Tool "$fx\csc.exe" ($verifyCommon + @('/out:Kiwi.Verification.exe', 'verification.cs', 'PetBrain.cs', 'Routine.cs', 'Localization.cs', 'StatusBridge.cs'))
    if ($LASTEXITCODE -ne 0) { throw "Verification compilation failed with exit code $LASTEXITCODE" }
    .\Kiwi.Verification.exe
    if ($LASTEXITCODE -ne 0) { throw "Verification failed with exit code $LASTEXITCODE" }

    Invoke-Tool "$fx\csc.exe" ($verifyCommon + @('/out:Kiwi.MotionVerification.exe', 'MotionVerification.cs', 'PetBrain.cs', 'Routine.cs', 'Motion.cs', 'Localization.cs', 'StatusBridge.cs'))
    if ($LASTEXITCODE -ne 0) { throw "Motion test compilation failed with exit code $LASTEXITCODE" }
    .\Kiwi.MotionVerification.exe
    if ($LASTEXITCODE -ne 0) { throw "Motion test failed with exit code $LASTEXITCODE" }

    Invoke-Tool "$fx\csc.exe" ($verifyCommon + @('/out:Kiwi.RoutineVerification.exe', 'RoutineVerification.cs', 'PetBrain.cs', 'Routine.cs', 'Localization.cs', 'StatusBridge.cs'))
    if ($LASTEXITCODE -ne 0) { throw "Routine test compilation failed with exit code $LASTEXITCODE" }
    .\Kiwi.RoutineVerification.exe
    if ($LASTEXITCODE -ne 0) { throw "Routine test failed with exit code $LASTEXITCODE" }

    Invoke-Tool "$fx\csc.exe" ($verifyCommon + @('/out:Kiwi.CoreVerification.exe', 'CoreVerification.cs') + $core)
    if ($LASTEXITCODE -ne 0) { throw "Core test compilation failed with exit code $LASTEXITCODE" }
    .\Kiwi.CoreVerification.exe
    if ($LASTEXITCODE -ne 0) { throw "Core test failed with exit code $LASTEXITCODE" }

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
