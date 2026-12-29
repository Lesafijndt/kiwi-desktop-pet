<div align="center">

# Kiwi Pet v2

**Codex's photorealistic fluffy Kiwi bird — animated in real time with per-pixel skeletal warping on Windows (C# / WPF) and Android / Pixel 10 Pro XL (Kotlin / Jetpack Compose).**

[![Build and Verify](https://github.com/Lesafijndt/kiwi-desktop-pet/actions/workflows/build-and-verify.yml/badge.svg)](https://github.com/Lesafijndt/kiwi-desktop-pet/actions/workflows/build-and-verify.yml)
[![Latest Release](https://img.shields.io/github/v/release/Lesafijndt/kiwi-desktop-pet?label=release&color=3E6B47)](https://github.com/Lesafijndt/kiwi-desktop-pet/releases/latest)
![Windows .NET 4.0](https://img.shields.io/badge/Windows-.NET%20Framework%204.0%20%2F%20WPF-2A3B2E)
![Android API 35](https://img.shields.io/badge/Android-API%2029%E2%80%9335%20%7C%20Pixel%2010%20Pro%20XL-3E6B47)

<img src="docs/assets/kiwi-hero.png" alt="Realistic fluffy Kiwi desktop pet hero banner" width="820" />

</div>

---

## Quick Download

Grab the latest prebuilt binaries from **[GitHub Releases](https://github.com/Lesafijndt/kiwi-desktop-pet/releases/latest)**:

- **Windows Desktop:** `Kiwi.exe` — zero-dependency single-file executable (runs on built-in `.NET Framework 4.0` WPF; embeds `Kiwi.png` and multi-size `Kiwi.ico`).
- **Android (Pixel 10 Pro XL):** `KiwiPet-v2.0.0-Pixel10ProXL.apk` — install via `adb install -r KiwiPet-v2.0.0-Pixel10ProXL.apk` or sideload directly on your phone.

---

## Features at a Glance

Both platforms run the **exact same realistic fluffy Kiwi (`Kiwi.png`, `480×400`)** driven by a real-time per-pixel skeletal warp engine (`BirdSprite.cs` / `RealisticBirdRenderer.kt`) with articulated head pivot, alternating legs and claws, feather ruffling wave, synthetic blinking eyelid, opening bill/jaw, smooth `.10s` turn-squash mirroring, and pixel-aligned props.

| Feature | Windows Desktop (`Kiwi.exe`) | Android / Pixel 10 Pro XL (`android/`) |
|---|---|---|
| **Artwork & Rig** | Realistic `Kiwi.png` + `BirdSprite.cs` skeletal warp | Realistic `Kiwi.png` + `RealisticBirdRenderer.kt` skeletal warp |
| **Gaze Tracking** | Live cursor head-pitch/lean & idle facing | Live touch head-pitch/lean & idle facing |
| **Interactions** | Click to pet, double-click jump & greeting, drag & toss | Tap to pet, double-tap jump & greeting, drag & toss |
| **Physics** | Free-roam edge bounce + optional snap-to-bottom | Free-roam edge bounce + optional snap-to-bottom |
| **Focus Companion** | 15 / 25 / 45 min timer + naturalistic posture overlays | 15 / 25 / 45 min timer + naturalistic posture overlays |
| **Coding Agent Hook** | Local `agent.status` watcher + `--status` CLI | — |
| **Surfaces** | Borderless topmost window + system tray | Care Studio + Floating Overlay + Live Wallpaper |
| **Phone Extras** | — | Material 3 Dynamic Color, Pixel haptics, tilt/shake sensors, AMOLED starry night |
| **Audio** | 6 procedural 24 kHz chirps (quiet while roaming) + Mute | 6 procedural 24 kHz chirps (quiet while roaming) + Mute |
| **Languages** | Auto / English / Русский | Auto / English / Русский |
| **Backup** | Backward-compatible `pet.state` (v1/v2 → v3) + JSON | DataStore Preferences + SAF JSON export/import |

---

## Windows Coding-Agent Status Hook

Drive Kiwi's posture from scripts or agent hooks with zero open ports:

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
Compiles `Kiwi.exe` with `csc.exe` (falls back cleanly when `rtk` isn't installed), embeds `Kiwi.png` and `Kiwi.ico`, executes `verification.cs`, `MotionVerification.cs`, `RoutineVerification.cs`, and `CoreVerification.cs`, and runs the WPF `--smoke-test`.

Cross-platform C# 5.0 core tests (Linux / macOS / Windows):
```bash
dotnet run --project tests/KiwiCoreTests/KiwiCoreTests.csproj
```

### Android (Pixel 10 Pro XL)
```bash
cd android
./gradlew clean testDebugUnitTest assembleDebug
```
Output APK: `android/app/build/outputs/apk/debug/app-debug.apk`.

Install and enable on Pixel 10 Pro XL:
1. Sideload `KiwiPet-v2.0.0-Pixel10ProXL.apk` (or `adb install -r KiwiPet-v2.0.0-Pixel10ProXL.apk`).
2. Open **Kiwi Pet**.
3. Toggle **Floating Overlay Pet** (grant *Display over other apps* when prompted; long-press Kiwi for quick actions), or tap **Set as Live Wallpaper**.

---

## Design Spec

See [docs/superpowers/specs/2026-12-28-kiwi-v2-desktop-and-android-design.md](docs/superpowers/specs/2026-12-28-kiwi-v2-desktop-and-android-design.md) for the full architecture and skeletal rig specification.