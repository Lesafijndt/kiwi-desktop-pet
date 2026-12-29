<div align="center">

# Kiwi Pet v2

**A cozy plush Kiwi bird companion for Windows (C# / WPF) and Android / Pixel 10 Pro XL (Kotlin / Jetpack Compose).**

[![Build and Verify](https://github.com/Lesafijndt/kiwi-desktop-pet/actions/workflows/build-and-verify.yml/badge.svg)](https://github.com/Lesafijndt/kiwi-desktop-pet/actions/workflows/build-and-verify.yml)
[![Latest Release](https://img.shields.io/github/v/release/Lesafijndt/kiwi-desktop-pet?label=release&color=3E6B47)](https://github.com/Lesafijndt/kiwi-desktop-pet/releases/latest)
![Windows .NET 4.0](https://img.shields.io/badge/Windows-.NET%20Framework%204.0%20%2F%20WPF-2A3B2E)
![Android API 35](https://img.shields.io/badge/Android-API%2029%E2%80%9335%20%7C%20Pixel%2010%20Pro%20XL-3E6B47)

<img src="docs/assets/four-stills.png" alt="Kiwi v2 plush poses: idle, wave, jump peak, thinking" width="680" />

<br />

<img src="docs/assets/kiwi.gif" alt="Kiwi v2 animated loop preview" width="220" />

</div>

---

## Quick Download

Grab the latest prebuilt binaries from **[GitHub Releases](https://github.com/Lesafijndt/kiwi-desktop-pet/releases/latest)**:

- **Windows Desktop:** `Kiwi.exe` — zero-dependency single-file executable (runs on built-in `.NET Framework 4.0` WPF).
- **Android (Pixel 10 Pro XL):** `KiwiPet-v2.0.0-Pixel10ProXL.apk` — install via `adb install -r KiwiPet-v2.0.0-Pixel10ProXL.apk` or sideload directly on your phone.

---

## Features at a Glance

Powered by the shared v2 plush spritesheet (`assets/spritesheet.png`, `1536×2288`, 8×11 cells of `192×208`) featuring 9 motion rows (native `running-right` / `running-left`, no mirroring), 16 clockwise gaze directions, layered procedural squash/stretch/tilt, Focus/Pomodoro mode, procedural 24 kHz chirps, and bilingual **English / Russian** UI.

| Feature | Windows Desktop (`Kiwi.exe`) | Android / Pixel 10 Pro XL (`android/`) |
|---|---|---|
| **Artwork & Gaze** | v2 plush atlas, 360° cursor gaze, plush-matched props | v2 plush atlas, 360° touch gaze, plush-matched props |
| **Interactions** | Click to pet, double-click jump & wave, drag & toss | Tap to pet, double-tap jump & wave, drag & toss |
| **Physics** | Free-roam edge bounce + optional snap-to-bottom | Free-roam edge bounce + optional snap-to-bottom |
| **Focus Companion** | 15 / 25 / 45 min timer + pause/resume/cancel | 15 / 25 / 45 min timer + pause/resume/cancel |
| **Coding Agent Hook** | Local `agent.status` watcher + `--status` CLI | — |
| **Surfaces** | Borderless topmost window + system tray | Care Studio + Floating Overlay + Live Wallpaper |
| **Phone Extras** | — | Material 3 Dynamic Color, Pixel haptics, tilt/shake sensors, AMOLED starry night |
| **Audio** | 6 procedural PCM chirps (quiet while roaming) + Mute | 6 procedural PCM chirps (quiet while roaming) + Mute |
| **Languages** | Auto / English / Русский | Auto / English / Русский |
| **Backup** | Backward-compatible `pet.state` (v1/v2 → v3) + JSON | DataStore Preferences + SAF JSON export/import |

---

## Windows Coding-Agent Status Hook

Drive Kiwi's expressions from scripts or agent hooks with zero open ports:

```powershell
.\Kiwi.exe --status running --message "Building APK" --ttl 120
.\Kiwi.exe --status waiting --message "Need approval" --ttl 300
.\Kiwi.exe --status review  --message "PR ready" --ttl 180
.\Kiwi.exe --status failed  --message "Tests failed" --ttl 120
.\Kiwi.exe --status clear
```

You can also write `key=value` lines or flat JSON (`{"state":"running","message":"...","ttl":120}`) directly to `%LOCALAPPDATA%\KiwiDesktopPet\agent.status`.

---

## Building from Source

### Windows (`Kiwi.exe` + Verification Suite)
```powershell
.\Build.ps1
```
Compiles `Kiwi.exe` with `csc.exe` (falls back cleanly when `rtk` isn't installed), embeds `assets\spritesheet.png` and `Kiwi.ico`, executes `verification.cs`, `MotionVerification.cs`, `RoutineVerification.cs`, and `CoreVerification.cs`, and runs the WPF `--smoke-test`.

Cross-platform C# 5.0 core tests (Linux / macOS / Windows):
```bash
dotnet run --project tests/KiwiCoreTests/KiwiCoreTests.csproj
```

### Android (Pixel 10 Pro XL)
```bash
cd android
./gradlew testDebugUnitTest assembleDebug
```
Output APK: `android/app/build/outputs/apk/debug/app-debug.apk`.

Install and enable on Pixel 10 Pro XL:
1. Sideload `KiwiPet-v2.0.0-Pixel10ProXL.apk` (or `adb install -r KiwiPet-v2.0.0-Pixel10ProXL.apk`).
2. Open **Kiwi Pet**.
3. Toggle **Floating Overlay Pet** (grant *Display over other apps* when prompted; long-press Kiwi for quick actions), or tap **Set as Live Wallpaper**.

---

## Design Spec

See [docs/superpowers/specs/2026-12-28-kiwi-v2-desktop-and-android-design.md](docs/superpowers/specs/2026-12-28-kiwi-v2-desktop-and-android-design.md) for the full architecture and sprite mapping specification.