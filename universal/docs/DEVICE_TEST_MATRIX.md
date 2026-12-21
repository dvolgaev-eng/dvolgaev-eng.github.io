# GS&S AR Patrol — Device Test Matrix

Status: **In Progress**

This document records the representative phones used for cross-platform validation. A device is not considered supported until the relevant tests pass on physical hardware.

## Confirmed pilot devices

| Platform | Model | Provisional capability tier | Status | Notes |
|---|---|---:|---|---|
| iOS | iPhone 15 Pro | Tier A — Advanced spatial AR | Confirmed for pilot | Includes LiDAR hardware. Target advanced tests for scene depth, scene reconstruction, occlusion, stable anchors, lighting, spatial audio, haptics, speech, performance, thermal behavior, and battery impact. Runtime feature checks remain mandatory. |
| Android | Not selected | TBD | Blocked | Select one ARCore-certified Android phone for the first cross-platform pilot. |

## iPhone 15 Pro validation plan

### Installation and lifecycle

- Install a signed development build.
- Verify camera, microphone, motion, and speech permissions.
- Verify clean launch, suspend, resume, interruption, and session recovery.
- Verify the persistent TRAINING label and immediate stop control.

### AR tracking

- Detect horizontal and vertical planes.
- Raycast and place a test anchor.
- Turn away, move, and return; verify the anchor remains spatially stable.
- Test tracking in bright, normal, and low-light office conditions.
- Test relocalization after a session restart.

### Advanced spatial capabilities

- Detect support for scene depth at runtime.
- Detect support for scene reconstruction at runtime.
- Build and inspect a room mesh where supported.
- Test environment occlusion between real furniture and virtual content.
- Test scale and shadow stability at multiple distances.

### Fire vertical slice

- Anchor the source object to a real surface.
- Bind fire intensity, smoke density, glow, sparks, sound, and haptics to simulation variables.
- Verify the fire remains in place as the user changes viewpoint.
- Verify simulated suppression changes the rendered event in real time.
- Measure frame rate, thermal state, and battery consumption.

### Safety and privacy

- Verify the interaction phase does not start while the user is walking.
- Verify immediate stop ends AR, audio, speech, and scenario progression.
- Inspect network traffic to confirm camera frames are not uploaded by default.
- Verify no office image or video is stored without an approved policy.

## Android selection criteria

The first Android pilot phone should:

- Be listed as ARCore certified.
- Represent a realistic device used by the target security teams.
- Support AR Foundation through the ARCore XR Plug-in.
- Preferably support the Depth API for comparison with the iPhone 15 Pro.
- Have enough performance for sustained 3D VFX without unsafe thermal behavior.

## Exit criteria for the first device stage

The device stage is complete only when:

1. The same fire scenario runs from the shared C# simulation core on iOS and Android.
2. Both platforms can detect a plane, place an anchor, and keep the incident spatially stable.
3. Capability-specific features degrade clearly and safely when unsupported.
4. The stop-before-interaction gate and emergency stop pass physical-device tests.
5. Privacy inspection confirms no default camera-frame upload.
