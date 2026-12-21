# GS&S AR Patrol — Unity Project

This is the universal iOS and Android trainee application foundation.

## What is implemented

- Unity 6 project targeting iOS and Android.
- AR Foundation with ARKit and ARCore providers.
- Deterministic, data-driven C# simulation core.
- Random Patrol without a manual scan button.
- Continuous surface scanning and random event timing.
- Stop-before-interaction motion gate.
- Spatial incident anchor placement.
- Dynamic prototype fire, smoke, sparks, light, and optional spatial audio.
- Touch actions with different consequences.
- Rule-based scoring, event timeline, deterministic replay, and What If comparison.
- Runtime device capability reporting.
- Persistent TRAINING indicator and immediate stop control.

## Important truth boundary

The source implements the first spatial-AR vertical slice, but it is not considered physically validated until it is opened in Unity, built, signed, and tested on real iOS and Android devices.

The browser prototype and the Unity prototype are different products:

- The browser prototype is a camera-overlay demonstration.
- The Unity application is the operational spatial-AR path.

## Required development environment

Install Unity Hub and Unity `6000.7.0f1` with:

- iOS Build Support.
- Android Build Support.
- Android SDK and NDK tools.
- OpenJDK.

For iOS, also install Xcode on macOS and configure an approved signing team.

## Open the project

1. Clone or download the repository.
2. In Unity Hub, choose **Add project from disk**.
3. Select `universal/UnityProject`.
4. Allow Unity Package Manager to restore the packages in `Packages/manifest.json`.
5. Resolve any package prompts before creating the scene.

## Create the first prototype scene

Create a new scene and add the standard AR Foundation objects using the Unity menus available in the installed editor version:

1. Add an **AR Session**.
2. Add an **XR Origin (Mobile AR)**.
3. On the XR Origin, confirm or add:
   - `AR Plane Manager`
   - `AR Raycast Manager`
   - `AR Anchor Manager`
   - `AR Occlusion Manager`
4. Confirm the AR camera contains:
   - `Camera`
   - `AR Camera Manager`
   - `AR Camera Background`
   - the pose-driver component created by the Mobile AR template
5. Create a GameObject named `GSAR Systems`.
6. Add:
   - `MotionSafetyGate`
   - `ARCapabilityReporter`
   - `ARPatrolController`
   - `TrainingPrototypeHUD`
7. The patrol controller automatically finds the AR managers and loads `Resources/Scenarios/fire_office_v1.json`.
8. Use **GS&S AR Patrol → Validate Prototype Scene** before building.
9. Save the scene under `Assets/GSAR/Scenes/RandomPatrol.unity` and add it to Build Profiles.

## iOS build

1. Open **File → Build Profiles** and select iOS.
2. Enable the ARKit provider in XR Plug-in Management.
3. Set an organization-approved bundle identifier.
4. Add camera and motion usage descriptions in Player Settings.
5. Build the Xcode project.
6. Open it in Xcode, choose the approved signing team, and install on the iPhone 15 Pro.
7. Run the physical-device checklist in `universal/docs/DEVICE_TEST_MATRIX.md`.

## Android build

1. Select Android in Build Profiles.
2. Enable the ARCore provider in XR Plug-in Management.
3. Set the package identifier and minimum Android level required by the chosen ARCore package.
4. Build and install on an ARCore-certified test phone.
5. Confirm the application reports the correct capability tier and degrades safely when depth is unavailable.

## First physical-device test

The first successful build should prove only the following:

1. Camera and AR session start.
2. Horizontal or vertical surfaces are detected.
3. Random Patrol runs without a scan button.
4. The interaction waits until the phone is held still.
5. The fire is placed at a real surface location.
6. The fire remains spatially stable after looking away and returning.
7. The event continues to evolve with time.
8. Actions change fire, smoke, and risk.
9. Emergency stop ends the simulation immediately.
10. The debrief explains the score and timeline.

Do not mark depth, occlusion, scene mesh, relocalization, voice, backend, Admin Patrol, or Live Control as complete until each has its own physical or integration test.

## Known limitations of the current slice

- Fire visuals are generated prototype particle systems, not final production VFX.
- There is no approved fire procedure content yet; numerical values are development fixtures.
- Speech recognition is not yet connected.
- Admin Patrol and Live Control require the shared backend.
- Persistent room relocalization has not yet been implemented.
- iOS and Android builds have not yet been signed or physically tested from this repository.

## Core validation

The platform-neutral simulation core is tested by GitHub Actions using:

```bash
dotnet test universal/Tests/GSARCore.Tests/GSARCore.Tests.csproj --configuration Release
```

Unity-specific compilation and device tests require the Unity editor and platform toolchains.
