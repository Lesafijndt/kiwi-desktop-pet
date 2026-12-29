# Kiwi Desktop Pet (Windows C#/WPF) & Android (Pixel 10 Pro XL) Design

Date: 2026-12-29

## 1. Intent & Goals
Build on Codex's photorealistic fluffy Kiwi (`Kiwi.png`, `480x400` RGBA) with real-time per-pixel skeletal warping (`BirdSprite`), naturalistic motion curves (`Motion`), and pixel-aligned props (`Props`) across **Windows (C# / WPF)** and **Android / Pixel 10 Pro XL (Kotlin / Jetpack Compose)**. The older Nov 8 plush spritesheet repository (`kiwi-pet`) is left untouched and unused.

## 2. Shared Assets & Renderer
- Single source artwork: `Kiwi.png` (`480x400` RGBA, side profile facing right).
- Android bundles `android/app/src/main/assets/Kiwi.png`.
- Regenerated multi-size `Kiwi.ico` (16/32/48/64/128/256) and Android adaptive/legacy launcher icons directly from `Kiwi.png`.
- Both Windows (`BirdSprite.cs`) and Android (`RealisticBirdRenderer.kt`) run the exact same per-pixel skeletal warp rig (`BodyWidth=168`, `BodyHeight=140`, `PadX=23`, `PadY=16`, `Width=214`, `Height=172`, `Density=1.5`, `PixelsWide=321`, `PixelsHigh=258`, `PivotX=121`, `PivotY=75`, `EyeX=131.2`, `EyeY=51.8`, head/foot/toe/feather masks, synthetic closed-eyelid mask, bill-floor guard, and jaw split).
- Android performs bilinear warping in premultiplied alpha space and un-premultiplies semi-transparent output pixels before `Bitmap.setPixels` so fluffy feather edges have zero halos on dark AMOLED and bright daytime backdrops.
- Horizontal facing uses smooth `.10s` turn-squash mirroring (`visualDirection * squash`).

## 3. Motion, Gaze, Props & Companion Overlays
- Preserves all 26 original Codex activities (`Idle`, `Walking`, `Running`, `Listening`, `Exploring`, `Probing`, `Preening`, `Scratching`, `Ruffling`, `Stretching`, `Settling`, `Sleeping`, `Waking`, `Nesting`, `Berry`, `Worm`, `Ball`, `Following`, `Petted`, `Held`, `Landing`, `Startled`, `Calling`, `Foraging`, `Approaching`, `Greeting`).
- Adds `Jumping` (anticipation crouch -> springy 28px lift with tucked feet and chirp -> soft landing squash) and `Waving` (wingless kiwi greeting: bouncy head-bob, happy tippy-taps, proud head lift, squinting smile, chirp).
- Adds pure helpers:
  - `SampleThrown(time, vx, vy)`: kicking dangling feet, aerodynamic pitch, wide-open eye.
  - `ApplyGaze(ref pose, gazePitch, gazeLean)`: live cursor/touch head pitch & lean.
  - `ApplyCompanionOverlay(ref pose, focus, agent, time)`: subtle thinking nod, waiting tilt, celebratory review bounce, sympathetic failed droop.
- Original Codex `Props` alignments (`Center=130`, `Floor=181`) preserved with optional golden sparkles on Focus completion or agent `review`.

## 4. Interactions, Focus, Hooks, Audio & Localization
- **Single click/tap**: pet (`Petted` + heart + happy trill).
- **Double click/tap**: `JumpAndWave()` combo (`Jumping` -> `Waving` + hop chirp).
- **Drag & toss**: velocity ring buffer -> free-roam exponential drag (`exp(-3.2 * dt)`) & edge bounces (`restitution = 0.58`), or optional gravity `SnapToBottom` (`1650 px/s^2`).
- **Focus / Pomodoro Companion**: 15 / 25 / 45 min presets, pause/resume/cancel, countdown pill.
- **Windows Local Status Bridge** (zero open ports): polls `%LOCALAPPDATA%\KiwiDesktopPet\agent.status` + `Kiwi.exe --status running|waiting|review|failed|idle|clear [--message "..."] [--ttl 120]`.
- **Audio & Haptics**: 6 procedural 24 kHz PCM chirps (`Call`, `Happy`, `Hop`, `Sad`, `FocusDone`, `Sleepy`); quiet during autonomous roaming; Mute toggle + Android `VibrationEffect` haptics.
- **Bilingual EN / RU**: `Auto` OS locale detection + manual override.

## 5. Persistence & Cross-Device Backup
- Windows `pet.state`: backward-compatible read for v1/v2/v3, saves v3.
- Android DataStore Preferences persists pet needs, language, mute, haptics, snap-to-bottom, sensors, focus default, and wallpaper style (`DynamicScene` / `MinimalAmoled`).
- Shared JSON backup schema (`version`, `hunger`, `energy`, `mood`, `trust`, `language`, `muted`, `snapToBottom`, `focusMinutes`), with `ApplyImportedNeeds` restoring all four needs on both platforms.

## 6. Windows & Android Builds
- Windows: zero-dependency `.NET Framework 4.0` (C# 5.0) build via `Build.ps1` embedding `Kiwi.png` and `Kiwi.ico`, tested by `verification.cs`, `MotionVerification.cs`, `RoutineVerification.cs`, `CoreVerification.cs`, `--smoke-test`, and cross-platform `tests/KiwiCoreTests` (`LangVersion=5`).
- Android: Kotlin + Jetpack Compose + Material 3 Dynamic Color (`minSdk 29`, `targetSdk 35`) under `android/` with three synced surfaces (Care Studio, `specialUse` Floating Overlay Pet, and Interactive Live Wallpaper).
- Automated GitHub Actions CI builds & verifies both platforms and publishes `Kiwi.exe` and `KiwiPet-<tag>-Pixel10ProXL.apk` on `v*` tags.
