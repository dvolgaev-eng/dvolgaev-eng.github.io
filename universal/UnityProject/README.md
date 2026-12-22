# GS&S AR Patrol — Unity Project

This directory contains the universal iOS and Android trainee-application foundation.

## Implemented in source

- Unity 6 project with AR Foundation, ARKit, and ARCore packages.
- Deterministic, data-driven C# simulation core.
- Random Patrol without a manual scan button.
- Continuous surface raycasting and randomized incident timing.
- Stop-before-interaction motion gate.
- Provider-tracked spatial anchor creation on devices.
- Dynamic prototype fire, smoke, sparks, light, and optional spatial audio.
- Touch actions with different consequences.
- Rule-based scoring, event timeline, deterministic replay, and What If comparison.
- Runtime AR capability reporting.
- Persistent TRAINING indicator and immediate stop control.
- Local Hebrew/English intent matching with confidence, ambiguity, and confirmation handling.
- A speech-to-text integration boundary that accepts final transcripts but does not choose or contact a speech provider.
- Development-only transcript panel for testing the voice flow without microphone access.
- Editor tools that create/repair the prototype scene and validate build readiness.

## Truth boundary

The source implements the first spatial-AR vertical slice. It is not physically validated until the project is opened in Unity, compiled, signed, installed, and tested on real iOS and Android devices.

The browser prototype and Unity application are different products:

- The browser version is a camera-overlay demonstration.
- The Unity application is the operational spatial-AR path.

The voice bridge currently accepts completed text transcripts. Live microphone speech recognition remains a separate platform integration and must use an approved provider and privacy model.

## Required development environment

Install Unity Hub and Unity `6000.7.0f1` with:

- iOS Build Support.
- Android Build Support.
- Android SDK and NDK tools.
- OpenJDK.

For iOS, install Xcode on macOS and configure an approved Apple signing team.

## Open and prepare the project

1. Clone or download the repository.
2. In Unity Hub, select **Add project from disk**.
3. Select `universal/UnityProject`.
4. Allow Unity Package Manager to restore `Packages/manifest.json`.
5. Resolve package errors before continuing.
6. Run **GS&S AR Patrol → Create or Repair Prototype Scene**.
7. Run **GS&S AR Patrol → Prepare Prototype Build**.
8. Set organization-approved iOS and Android application identifiers. The tooling deliberately does not invent them.
9. Enable ARKit for iOS and ARCore for Android in XR Plug-in Management.
10. Run both validation commands:
    - **GS&S AR Patrol → Validate Current Scene**
    - **GS&S AR Patrol → Validate Build Readiness**

The scene tool creates `Assets/GSAR/Scenes/GSAR_Prototype.unity`, configures the AR managers and GSAR components, and places the scene first in the build scene list.

## Voice-intent test flow

The development transcript panel is visible only in the Unity Editor or a Development Build while an incident is active.

1. Start Random Patrol.
2. Wait for the incident to be placed and activated.
3. Enter a final Hebrew or English transcript in the voice test panel.
4. Submit the transcript.
5. Non-critical actions may execute immediately when confidence is sufficient.
6. Critical actions require explicit **Confirm** or **Cancel**.
7. Ambiguous or low-confidence text is not executed.

Examples:

- `I assess the scene`
- `I raise the alarm`
- `אני מבודד את האזור עכשיו`
- `אני מתחיל פינוי`

This panel is a development harness, not production speech recognition.

## iOS export

1. Open **File → Build Profiles** and select iOS.
2. Confirm ARKit is enabled in XR Plug-in Management.
3. Confirm the approved bundle identifier and camera-usage description.
4. Confirm IL2CPP and ARM64 settings in the readiness report.
5. Export the Xcode project.
6. Open it in Xcode, select the approved signing team, and install it on the iPhone 15 Pro.
7. Run `universal/docs/DEVICE_TEST_MATRIX.md`.

## Android export

1. Select Android in Build Profiles.
2. Confirm ARCore is enabled in XR Plug-in Management.
3. Set the approved package identifier.
4. Confirm IL2CPP and ARM64 settings in the readiness report.
5. Build and install on an ARCore-certified pilot device.
6. Confirm the app reports the correct capability tier and degrades safely when depth is unavailable.

## First physical-device acceptance test

The first build must prove only the following:

1. Camera and AR session start.
2. Horizontal or vertical surfaces are detected.
3. Random Patrol runs without a scan button.
4. Interaction waits until the phone is held still.
5. A provider-tracked anchor is created on a detected surface.
6. The incident remains spatially stable after looking away and returning.
7. The event continues to evolve with time.
8. Touch and confirmed transcript actions change fire, smoke, and risk.
9. Emergency stop ends the simulation immediately.
10. The debrief explains the score and timeline.

Do not mark depth, occlusion, scene mesh, relocalization, live speech, backend, Admin Patrol, or Live Control as complete until each has its own physical or integration test.

## Known limitations

- Fire visuals are generated prototype particle systems, not final production VFX.
- Numerical fire values are development fixtures pending professional procedure approval.
- Live microphone speech recognition is not connected.
- Admin Patrol and Live Control require a shared audited backend.
- Persistent room relocalization is not implemented.
- iOS and Android builds have not yet been signed or physically tested from this repository.

## Automated validation

The simulation and repository preflight tests run through GitHub Actions:

```bash
dotnet test universal/Tests/GSARCore.Tests/GSARCore.Tests.csproj --configuration Release
```

The preflight validates package declarations, scenario synchronization, required source files, voice safety boundaries, tracked-anchor safeguards, and non-secret build preparation. Unity Editor compilation and physical-device tests still require the platform toolchains.
