# Kiwi v2 Desktop Pet (Windows C#/WPF) & Android (Pixel 10 Pro XL) Design

Date: 2026-12-28

## 1. Intent & Goals
Upgrade `kiwi-desktop-pet` to use the cohesive v2 plush Kiwi spritesheet from `kiwi-pet` (leaving `kiwi-pet` untouched as a read-only artwork archive), deepen Kiwi's interactivity and coding-companion features, and deliver a companion native Android app tailored for the Pixel 10 Pro XL inside the same repository (`android/`).

## 2. Repository & Shared Assets
- Monorepo layout in `kiwi-desktop-pet` on branch `feat/v2-spritesheet-and-android`.
- `kiwi-pet` remains unmodified.
- Copy `assets/spritesheet.png` (1536x2288 RGBA, 8x11 grid, 192x208 cells, baseline y=202) and `assets/pet_request.json` into `kiwi-desktop-pet/assets/`.
- Android mirrors `assets/spritesheet.png` into `android/app/src/main/assets/spritesheet.png`.
- Remove photorealistic `Kiwi.png`, pixel-warping code in `BirdSprite.cs`, and brittle source-replacement entry copies (`Kiwi.LiveEntry.cs`, `Kiwi.RecordEntry.cs`).
- Regenerate `Kiwi.ico` (16/32/48/64/128/256) and Android launcher/adaptive icons from idle cell `(0, 0)`.

## 3. Sprite Mapping, Gaze & Layered Transforms
Do **not** horizontally mirror spritesheet cells; rows 1 and 2 are natively authored for right and left movement. Layer subtle procedural squash/stretch, tilt, lift/bounce, and breathing on top of the selected frame:

| Row | Name | Frames | Usage |
|-----|------|--------|-------|
| 0 | `idle` | 6 | Resting, blinking (`[280,110,110,140,140,320]` ms), waking end |
| 1 | `running-right` | 8 | Rightward walking, running, following, approaching, ball chase, foraging walk |
| 2 | `running-left` | 8 | Leftward walking, running, following, approaching, ball chase, foraging walk |
| 3 | `waving` | 4 | Greeting, calling, double-click/double-tap hello |
| 4 | `jumping` | 5 | Jump, ball push bounce, startled hop, thrown airborne (`col 2`), landing squash (`col 4`) |
| 5 | `failed` | 8 | Low mood, aborted focus, external `failed` status; **cols 4-5** breathe gently in nest for Sleeping/Settling/Nesting |
| 6 | `waiting` | 6 | Listening, hungry begging, held/dangling (`cols 2-4` + pendulum tilt), paused focus, external `waiting` status |
| 7 | `running` | 6 | Thinking pose: active focus session, exploring, foraging search, external `running` status |
| 8 | `review` | 6 | Happy squint: petted, satisfied post-eat, completed focus, external `review` status |
| 9-10 | `look` | 16 | Clockwise gaze from `000` (up) to `337.5` in 22.5 deg steps for cursor/touch tracking and glancing down (`135`/`225`) at food/ball |

Priority order: `isThrown` > `Held` > `Landing` > direct interactive reactions (`Petted`, `Jumping`, `Waving`, `Berry`, `Worm`, `Ball`, `Calling`, `Startled`, `Greeting`) > external `agentStatus` > `focusState` > autonomous activities.

## 4. Props, Physics, Focus & External Hooks
- **Props**: Plush-matched warm palette aligned to cell baseline (`y=202` -> floor): ground shadow, burrow nest (back + front rim), oak leaf litter, plump berries, animated pink worm, mint stitched ball, floating coral hearts, sparkles on review/completion, `z z z` bubble when sleeping.
- **Drag & Toss Physics**:
  - Single click/tap: pet (`Review`, hearts, happy trill).
  - Double click/tap: Jump -> Wave combo (`Jumping` then `Waving`).
  - Drag: velocity ring buffer -> release launches throw physics.
  - Default mode (`snapToBottom = false`): free-roam with exponential drag (`exp(-3.2 * dt)`) and elastic bounces (`restitution = 0.58`) off all screen edges, settling where it stops.
  - Optional mode (`snapToBottom = true`): gravity (`1650 px/s^2`), wall bounces, gentle floor bounce, rests along the bottom edge.
- **Focus / Pomodoro Companion**: Presets 15 / 25 / 45 min, pause/resume/cancel, live `MM:SS` countdown pill. Drives `running` (focusing), `waiting` (paused), `review` (completed, 8s banner), `failed` (aborted, 5s banner).
- **Windows Local Status Bridge** (zero open ports):
  - Polls `%LOCALAPPDATA%\KiwiDesktopPet\agent.status` every 0.5s.
  - Accepts both `key=value` lines and flat JSON (`state`, `message`, `ttl`).
  - CLI helper: `Kiwi.exe --status running|waiting|review|failed|idle|clear [--message "..."] [--ttl 120]`.
  - Auto-expires cleanly back to autonomous behavior after TTL.

## 5. Audio, Haptics & Localization
- Procedural 24kHz 16-bit PCM chirps for `Call`, `Happy`, `Hop`, `Sad`, `FocusDone`, `Sleepy`.
- Quiet during autonomous roaming; audible only on direct user interactions and Focus timer alerts, gated by a `Muted` toggle.
- Android adds crisp `VibrationEffect` haptics on tap, jump/wave, toss bounce, and focus completion (toggleable).
- Bilingual English (`en`) and Russian (`ru`) UI with `Auto` OS locale detection and manual override across Windows menus, tray, bubbles, window title, and Android Compose UI + system strings.

## 6. Persistence & Cross-Device Backup
- Windows `pet.state`: backward-compatible read for v1 (8 lines), v2 (9 lines), and v3 (13 lines); saves v3 adding `language`, `muted`, `snapToBottom`, `focusMinutes`.
- Android DataStore Preferences persists pet state, settings, `wallpaperStyle` (`DynamicScene` / `MinimalAmoled`), `sensorsEnabled`, and `hapticsEnabled`.
- Manual JSON export/import shared schema on both platforms:
  `{ "version": 3, "hunger": ..., "energy": ..., "mood": ..., "trust": ..., "language": "auto|en|ru", "muted": false, "snapToBottom": false, "focusMinutes": 25 }`.

## 7. Windows Architecture & Build
- Preserve zero-dependency `.NET Framework 4.0` (C# 5.0) compilation in `Build.ps1` with automatic fallback if `rtk` is unavailable.
- Strict C# 5.0 syntax ceiling across every `.cs` file (enforced via `<LangVersion>5</LangVersion>` in `tests/KiwiCoreTests` and static check).
- Unified `Program.Main` in `Kiwi.cs` supporting `--status`, `--record`, `--live`, and `--smoke-test`.
- Verification: `verification.cs`, `MotionVerification.cs`, `RoutineVerification.cs`, `CoreVerification.cs`, cross-platform `dotnet run --project tests/KiwiCoreTests/KiwiCoreTests.csproj`, plus GitHub Actions `windows-latest` build & smoke test.

## 8. Android Architecture (Pixel 10 Pro XL)
- Native Kotlin + Jetpack Compose + Material 3 Dynamic Color under `android/`.
- `compileSdk = 35`, `targetSdk = 35`, `minSdk = 29`, edge-to-edge layout.
- Three integrated surfaces sharing one `PetRepository` singleton:
  1. **Interactive Care Studio** (`MainActivity` + `KiwiStudioScreen`): touch gaze, tap/double-tap/drag-toss stage, needs HUD, care actions, Focus card, Overlay/Wallpaper controls, settings, and SAF JSON backup export/import.
  2. **Floating Overlay Pet** (`FloatingPetService`): `specialUse` foreground service + `TYPE_APPLICATION_OVERLAY` view with drag/toss/edge-bounce, tap/double-tap, and long-press compact action menu (Berries, Worm, Ball, Focus 25m, Studio, Hide Overlay).
  3. **Interactive Live Wallpaper** (`KiwiWallpaperService`): `WallpaperService` with circadian cozy scene (Dawn, Day, Dusk, deep AMOLED starry Night with fireflies) or toggleable Minimal AMOLED / Material You backdrop, touch reactions, and toggleable accelerometer tilt/shake reactions (paused when invisible).
- Local verification: `./gradlew testDebugUnitTest assembleDebug` + APK inspection + GitHub Actions `ubuntu-latest` CI job.

## 9. Non-Goals / Anti-Goals
- No background cloud sync, accounts, or open network ports on Windows.
- No modifications to `kiwi-pet`.
- No horizontal mirroring of directional spritesheet rows.
- No audio spam during autonomous idle/walking loops.
