# Spacefly: Comet Run

A hands-only PICO OS 6 VR game for the **PICO Space Program — Build with AI Competition** (Unity track).

You are the pilot of a tiny star-skiff threading a collapsing comet lane. Raise both hands like handlebars, tilt them to fly, pinch to burn comet boost, and thread glowing rings for points before the 75-second orbit closes.

![Spacefly menu concept preview](docs/preview-menu.png)

![Spacefly flight HUD concept preview](docs/preview-flight.png)

![Spacefly results card concept preview](docs/preview-results.png)

> The images above are **design mockups** built from the game's real palette, canvas coordinates, and font sizes. They are not Unity captures. See [Verification](#verification) for what has and has not been run.

## What is in the game

- **75-second run** across three sectors: **Cyan Drift**, **Violet Rift**, and **Solar Crown**.
- **Hands-only flight.** Both hands are tracked through PICO's native hand API. The neutral "handlebar" pose is captured when the countdown ends, once your hands are raised and still. Moving your hands left/right/up/down steers the skiff; one lost hand still steers, and losing both drifts you back to center.
- **Pinch boost.** Pinch index finger and thumb on either hand while flying to burn Comet Boost: 35% more speed and 50% more ring points. Boost drains while held and refills from stardust.
- **Ring gates.** Thread a ring to build a combo up to ×8. Pass near the center for a Perfect bonus. A miss resets the combo.
- **Stardust and debris.** Stardust adds points and boost energy. Floating debris costs a shield and a quarter of your boost; lose all three shields and the skiff goes down.
- **Results and best score.** The run ends with a results card, stats, a finish bonus, and a locally saved best score.
- **Pause/resume safety.** Losing app focus pauses the run. Resuming runs a two-second recalibration countdown, and a pinch must be released and re-made after tracking loss so a hand reacquiring does not fire a stray boost or click.
- **No external assets, accounts, or network calls.** The skybox, glow texture, shaders, meshes, HUD, and synthesized ambient music and sound effects are all generated or built from primitives at runtime.

## Controls

| Action | Hands-only input |
| --- | --- |
| Launch | Point at the large gold orb with either hand and pinch (index + thumb). Walking up and poking the orb also works. |
| Steer | Hold both hands in front of you like handlebars. Move them left/right (about 30 cm full range) and up/down (about 20 cm full range). Both hands are averaged. |
| Boost | Pinch index + thumb on either hand while flying. Hold to keep boosting; release to stop. |
| Pause | Leave the app or lose focus. The game pauses and shows the resume orb. |
| Resume | Point at the gold orb and pinch. A two-second hands-up countdown gives the tracking time to recalibrate. |
| Mute | Point at the small violet orb at the upper right and pinch. The setting is remembered. |

Menu orbs highlight when hovered by either hand's aim ray. A fingertip poke works when you are close enough to touch an orb.

## Scoring

| Event | Score / effect |
| --- | --- |
| Ring pass | `100 × combo` (combo increases after the pass, capped at ×8) |
| Perfect ring pass (within 0.65 m of ring center) | Adds `50 × combo` |
| Ring pass while boosting | Multiplies the ring total by 1.5, rounded away from zero |
| Stardust | +25 points and +12% Comet Boost |
| Debris hit | −1 shield, combo resets, −25% Comet Boost |
| Missed ring | Combo resets |
| Complete the 75-second run | +500, plus +250 for each shield remaining |
| Destroyed skiff | No finish bonus |

Comet Boost drains at 0.20 per second while held (5 seconds from full).

## PICO configuration already in the project

- **Mode:** PICO XR (immersive VR, not Spatial), so the game renders its own full 3D space scene.
- **Hands:** `handTracking: 1`, `handTrackingSupportType: HandsOnly` (1), `highFrequencyHand: 1`, adaptive hand scale off. No controller prefabs or controller input bindings are used.
- **Pass-through:** off; this is an opaque space experience.
- **XR origin:** Device tracking origin, Camera Offset at zero, matching PICO's official hand sample so hand joints and the HMD camera share one space.
- **Unity 6 validation settings:** Run In Background enabled, MRC enabled on `PXR_Manager`, default display refresh rate, and Optimize Buffer Discards enabled for Vulkan.
- **PICO SDK:** `com.bytedance.pico.xr` pinned to PICO-Unity-SDK branch `6.3.0`, commit [`a4010e79840d27b66e1dc564784217f7a1ea6654`](https://github.com/Pico-Developer/PICO-Unity-SDK/commit/a4010e79840d27b66e1dc564784217f7a1ea6654) (package version 6.3.2).
- **Unity:** `6000.6.12f1` (revision `ab2f669eaf9f`), the highest final 6000.6 patch returned by Unity's release API when this project was prepared on 2026-12-29.
- **Build target:** Android, IL2CPP, ARM64, Input System package, URP.

The project scaffold came from PICO's official `PICOXR` template (`Pico-Developer/PICO-Unity-Project-Templates`, commit `efae9a630179730a8b3bd52aaa3e569f7b19a23d`), trimmed to the packages Spacefly needs and moved to Unity 6000.6.12f1 as required by the competition setup.

## Open, build, and run

### Prerequisites

1. Follow the official PICO OS 6 Unity setup guide: <https://picospaceprogram.com/setup/unity.md>.
   It covers installing the current stable PICO CLI, the standalone PICO Emulator, Unity 6000.6, and Unity's Android Build Support (SDK, NDK, OpenJDK). Accept Unity's license and sign in yourself; this repository does not contain or bypass any credentials.
2. Install **Unity 6000.6.12f1** with **Android Build Support**.
3. Open this repository folder as a Unity project. The first import resolves packages from GitHub and the Unity registry; the package lockfile is intentionally not committed, so Unity will create a fresh `Packages/packages-lock.json`. Expect package downloads and a few domain reloads.

### Build the APK

- In Unity, open `Assets/Scenes/Spacefly.unity` (it is already the only scene in Build Settings).
- Choose **Spacefly → Build Android APK** from the menu bar.
- The build script writes `Builds/Android/Spacefly.apk`.

For a batch-mode build:

```bash
Unity -batchmode -quit -projectPath . -buildTarget Android \
  -executeMethod Spacefly.EditorTools.SpaceflyBuild.BuildAndroid \
  -logFile build.log
```

Use the actual Unity 6000.6.12f1 executable path on your machine. The PICO build processor adds the hands-only manifest entries and hand-tracking permission from `Assets/Resources/PXR_ProjectSetting.asset`.

### Run on the PICO Emulator or a headset

1. Provision and start a PICO OS 6 virtual device with the current PICO CLI, following the setup guide above.
2. Enable webcam-driven hand simulation in the standalone PICO Emulator (or use real tracked hands on a PICO headset). Mouse drag and controller emulation are not the same as tracked hands.
3. Install and launch `Builds/Android/Spacefly.apk` on the selected emulator serial or headset.
4. Point at the gold orb, pinch, and fly. For the emulator, the PICO setup guide's webcam hand-simulation milestone is the relevant test path.

### Editor Play Mode

PICO's native hand API returns no data in a normal desktop Editor Play session, so `SpaceflyGame` includes an **Editor-only autopilot preview**: it auto-starts after the title card, steers toward the next ring, boosts periodically, shows the results card, and loops. If real PICO hand data is available (for example through PICO Live Preview), real tracking takes over and the autopilot is ignored. The autopilot path is not present in Android builds.

## Project layout

```text
Assets/
  Scenes/Spacefly.unity          Boot scene: XR Origin, PXR_Manager, Spacefly root
  Scripts/
    SpaceflyGame.cs              State machine, track spawning, collisions, scoring
    SpaceflyHands.cs             PICO hand joints, steering, pinch hysteresis, hand visuals
    SpaceflyWorld.cs             Sky, planet, stars, cockpit, rings, dust, debris, bursts
    SpaceflyHud.cs               World-space HUD, menu, orb buttons, results card
    SpaceflyAudio.cs             Runtime-synthesized music and sound effects
    SpaceflyRules.cs             Pure scoring, geometry, boost, and pacing rules
    SpaceflyTypes.cs             Palette, sectors, style constants
  Editor/SpaceflyBuild.cs        Android APK build menu and batch entry point
  Resources/
    PXR_ProjectSetting.asset     Hands-only PICO project flags
    Spacefly/Shaders/            Skybox, surface, additive, transparent shaders
    Spacefly/Textures/           Generated nebula skybox and glow sprite
  Settings/                      URP assets from the PICO template
  XR/                            PXR_Loader, PXR_Settings, XR general settings
Packages/manifest.json           Pinned PICO SDK commit and Unity packages
ProjectSettings/                 Unity 6000.6.12f1 project settings
docs/                            Design mockup previews
```

All gameplay objects are created procedurally at runtime by `SpaceflyGame`; the scene only needs the XR rig and one `Spacefly` GameObject with the `SpaceflyGame` component.

## Verification

What was actually run in the preparation environment (a Linux orb with no Unity Editor, no PICO Emulator, and no headset):

- **C# compile check against API stubs:** all runtime scripts and the Editor build script compile with 0 errors in three configurations: Editor + PICO define, device + PICO define, and no-PICO fallback. The stubs mirror the Unity, UGUI, and PICO signatures used; they are not Unity's assemblies, so a real Unity compile is still required.
- **Pure rule tests:** 88/88 checks passed for time/speed pacing, sector boundaries, ring/perfect/dust/debris geometry boundaries, combo scoring and capping, boost multipliers, finish bonuses, and boost drain/refill. Checked with a plain .NET harness against `Assets/Scripts/SpaceflyRules.cs` during preparation.
- **Runtime audio synthesis check:** the actual `SpaceflyAudio.Build()` code was executed with functional audio stubs; 163/163 checks passed for clip lengths, finite samples, non-clipping peaks, source routing, mute, and boost fade in/out.
- **Static project checks:** manifest JSON parses; the scene GUID in Build Settings matches `Assets/Scenes/Spacefly.unity`; the scene's `SpaceflyGame` script GUID matches its `.meta`; PICO assets point at the pinned SDK GUIDs; hands-only and high-frequency hand flags are set; the build scene is present.
- **Design previews:** the menu, flight HUD, and results card mockups in `docs/` were rendered and inspected for layout, contrast, and overlap. They are not engine captures.

Not yet verified:

- **No Unity Editor compile or APK build has been run here.** No licensed Unity install or PICO Emulator was available, and Unity's license/account sign-in is a user action.
- **No PICO Emulator or headset run.** Hand tracking, aim-ray hover/pinch, camera framing, shader rendering in URP, UGUI text layout with Unity's runtime font, and runtime audio synthesis on Android have not been observed in-engine.
- **No webcam hand-simulation run, physical-device test, or demo video.**
- **First-import risk:** PICO's template targets Unity 6000.3.25f1 while the competition setup calls for 6000.6.12f1. The project is pinned to 6000.6.12f1 as required; if Unity or the PICO SDK reports a version-specific package issue on first import, resolve it in the Editor and record the change.

## Competition submission checklist

- [ ] Open in Unity 6000.6.12f1, let packages resolve, and fix any Editor-only compile or import issues.
- [ ] Build `Builds/Android/Spacefly.apk` with Android Build Support installed.
- [ ] Run on the PICO Emulator with webcam hand simulation enabled, then on a headset if available.
- [ ] Verify hands-only flow: launch, steer, boost, pass/miss a ring, collect stardust, hit debris, finish, replay, pause/resume, mute.
- [ ] Record a 30–60 second demo showing the real app in action: title card, pinch launch, steering through a ring, boost, stardust, a debris hit, results, and resume.
- [ ] Push the repository and submit the repo link, APK, testing instructions, and demo video through the competition portal.

## Credits and licenses

- PICO Unity XR template, PICO Unity SDK, and their assets are from [Pico-Developer](https://github.com/Pico-Developer) and remain under their respective licenses.
- Spacefly's gameplay code, shaders, generated skybox/glow textures, procedural meshes, HUD, and synthesized audio were created for this project.
- Built-in Unity UI, URP, Input System, XR Hands, XR Interaction Toolkit, and XR Management packages are used under Unity's package licenses.
