# Kiwi Desktop Pet (v2) — Windows & Pixel 10 Pro XL

Interactive v2 plush Kiwi bird companion for **Windows (C# / WPF)** and **Android / Pixel 10 Pro XL (Kotlin / Jetpack Compose)**.

Powered by the cohesive v2 spritesheet (`assets/spritesheet.png`, 1536×2288, 8×11 cells of 192×208) with 9 motion rows, 16 clockwise gaze directions, layered procedural squash/stretch/tilt, bilingual **English / Russian** UI, Focus/Pomodoro companion mode, procedural chirps, and shared JSON backups.

## Features

### Windows Desktop (`Kiwi.exe`)
- Zero-dependency `.NET Framework 4.0` (C# 5.0) build via `Build.ps1` with embedded `spritesheet.png` and v2 `Kiwi.ico`
- Full v2 animation mapping: native `running-right` / `running-left` (no mirroring), waving, jumping, thinking (`running`), waiting, happy (`review`), failed/sad, cozy nest sleeping, and live 360° cursor gaze tracking
- Interactions: single-click to pet (hearts + trill), double-click to jump & wave, drag & toss with edge-bounce momentum (optional **Snap to bottom edge** gravity toggle)
- Focus / Pomodoro companion timer (15 / 25 / 45 min, pause/resume/cancel)
- Local coding-agent status bridge (zero open ports) polling `%LOCALAPPDATA%\KiwiDesktopPet\agent.status`
- Procedural 24 kHz chirps (quiet during autonomous roaming, audible on direct interactions & Focus alerts, with Mute toggle)
- Backward-compatible `pet.state` persistence (reads v1/v2, saves v3) + manual JSON export/import

### Android / Pixel 10 Pro XL (`android/`)
- Native **Kotlin + Jetpack Compose + Material 3 Dynamic Color** (`minSdk 29`, `targetSdk 35`, edge-to-edge)
- **Interactive Care Studio**: 360° touch gaze, tap/double-tap/drag-and-toss stage, needs HUD, care actions, Focus timer, settings, and Storage Access Framework JSON export/import
- **Floating Overlay Pet**: `specialUse` foreground service roaming over apps with drag/toss physics and a long-press quick menu (Berries, Worm, Ball, Focus 25m, Studio, Hide)
- **Interactive Live Wallpaper**: dynamic time-of-day cozy scene synced to Kiwi's circadian routine (Dawn / Day / Dusk / AMOLED starry Night with fireflies) plus a toggleable **Minimal AMOLED** backdrop
- Toggleable **Pixel haptics** and **accelerometer tilt/shake reactions**

## Building & Running

### Windows
```powershell
.\Build.ps1
```
Runs `csc.exe` (falls back automatically if `rtk` is not installed), executes `verification.cs`, `MotionVerification.cs`, `RoutineVerification.cs`, `CoreVerification.cs`, and the WPF `--smoke-test`.

Cross-platform C# 5.0 core tests (Linux/macOS/Windows):
```bash
dotnet run --project tests/KiwiCoreTests/KiwiCoreTests.csproj
```

### Windows Local Status Hook CLI
Drive Kiwi from scripts or coding-agent hooks with zero open ports:
```powershell
.\Kiwi.exe --status running --message "Building APK" --ttl 120
.\Kiwi.exe --status waiting --message "Need approval" --ttl 300
.\Kiwi.exe --status review  --message "PR ready" --ttl 180
.\Kiwi.exe --status failed  --message "Tests failed" --ttl 120
.\Kiwi.exe --status clear
```
Alternatively, write `key=value` lines or flat JSON (`{"state":"running","message":"...","ttl":120}`) directly to `%LOCALAPPDATA%\KiwiDesktopPet\agent.status`.

### Android (Pixel 10 Pro XL)
```bash
cd android
./gradlew testDebugUnitTest assembleDebug
```
Output APK: `android/app/build/outputs/apk/debug/app-debug.apk`.

Install via ADB or sideload directly on your Pixel 10 Pro XL:
```bash
adb install -r android/app/build/outputs/apk/debug/app-debug.apk
```
Then open **Kiwi Pet**, toggle **Floating Overlay Pet** (grant "Display over other apps" when prompted), or tap **Set as Live Wallpaper**.