# GS&S AR Patrol — Device Test Matrix

Status: **In Progress**

This document records representative physical-device validation. A capability is not considered supported until the corresponding test passes on physical hardware and evidence is attached.

## Confirmed pilot devices

| Platform | Model | Provisional capability tier | Status | Notes |
|---|---|---:|---|---|
| iOS | iPhone 15 Pro | Tier A — Advanced spatial AR | Confirmed for pilot | Run runtime checks for depth, occlusion, tracking, lighting, audio, haptics, performance, thermal behavior, and battery impact. Hardware expectations never replace runtime capability detection. |
| Android | Not selected | TBD | Blocked | Select an ARCore-certified phone that represents a realistic security-team device. |

## Evidence record

For each physical run, record:

| Field | Required value |
|---|---|
| Build | Commit SHA, app version, build type, and signing method |
| Device | Model, OS version, free storage, battery level, and power state |
| Environment | Room, lighting, reflective surfaces, network state, and approximate temperature |
| Result | Pass, Fail, Blocked, or Not Supported |
| Evidence | Screenshot, screen recording, Unity/Xcode/Android log, and written observation |
| Defect | Issue link and reproduction steps when a test fails |

Do not store office imagery or recordings unless the test location and retention method are approved.

## Stage 0 — Unity export readiness

- Open with Unity `6000.7.0f1` and allow packages to resolve.
- Run **GS&S AR Patrol → Create or Repair Prototype Scene**.
- Run **GS&S AR Patrol → Prepare Prototype Build**.
- Enter approved iOS and Android application identifiers.
- Enable ARKit for iOS and ARCore for Android.
- Run **Validate Current Scene** and **Validate Build Readiness**.
- Resolve all Unity compilation errors before exporting.
- Record the exact commit SHA used for the build.

## Stage 1 — iPhone 15 Pro validation

### Installation and lifecycle

- Export a signed development build from Unity through Xcode.
- Verify the camera permission prompt contains the approved training explanation.
- Verify clean launch, suspend, resume, interruption, and AR-session recovery.
- Verify the persistent TRAINING label and immediate stop control.
- Do not request microphone or speech-recognition permission in this stage; live speech is not connected yet.

### AR tracking and placement

- Detect horizontal planes in a normal office environment.
- Detect vertical planes where supported by the configured manager.
- Let Random Patrol select an event without using a scan button.
- Confirm the interaction does not begin until the phone is held still.
- Confirm the provider creates a tracked anchor rather than a local untracked GameObject.
- Turn away, move, and return; verify the incident remains spatially stable.
- Repeat in bright, normal, and low-light office conditions.
- Record tracking loss or anchor drift with approximate distance and duration.

### Capability reporting

- Record the reported capability tier.
- Record whether environment depth is reported as supported.
- Verify depth-dependent effects use a clear fallback when support is absent.
- Confirm no capability is inferred only from the device model.

### Fire vertical slice

- Place the source object on a real floor or tabletop surface.
- Verify fire intensity, smoke density, glow, sparks, and light follow simulation variables.
- Verify the event continues to evolve without trainee action.
- Verify safe actions improve the outcome.
- Verify the dangerous door action worsens fire, smoke, and risk.
- Verify simulated suppression changes both the authoritative state and rendered event.
- Verify emergency stop ends scenario progression and removes the incident immediately.

### Touch and transcript-intent flow

- Execute each scenario action through touch.
- In a Development Build, submit `I assess the scene`; verify the non-critical action can execute when confidence is sufficient.
- Submit `I raise the alarm`; verify an explicit confirmation is required before execution.
- Submit `אני מבודד את האזור עכשיו`; verify Hebrew intent matching and confirmation.
- Submit unrelated text; verify no action is guessed or executed.
- Submit deliberately ambiguous text; verify clarification is requested.
- Leave a confirmation pending, then stop the scenario; verify the pending action is cancelled.
- Confirm the transcript debug panel is absent from a non-development production build.

### Debrief and determinism

- Complete one safe sequence and one unsafe sequence.
- Verify the score explanation identifies passed, failed, and critical criteria.
- Verify the timeline contains the performed actions and state changes.
- Replay the same command sequence and compare the final variables.
- Run a What If branch and verify the alternative result is explained.

### Performance and resilience

- Measure frame rate during low, medium, and high visual intensity.
- Run a sustained session and record thermal warnings, battery consumption, and visual degradation.
- Test interruption by notification, phone lock, and application backgrounding.
- Verify the application recovers safely or clearly ends the exercise.

### Safety and privacy

- Verify the interaction phase does not start while the user is walking.
- Verify immediate stop remains visible and responsive during every phase.
- Inspect network traffic and confirm camera frames are not uploaded by default.
- Verify no office image, video, or transcript is stored without an approved policy.
- Confirm the test uses simulated actions only and does not require real emergency equipment.

## Stage 2 — Android pilot selection and validation

The first Android pilot phone should:

- Be listed as ARCore certified at the time of selection.
- Represent a realistic device used by the target security teams.
- Support the configured AR Foundation and ARCore XR Plug-in versions.
- Preferably support depth for comparison with the iPhone 15 Pro.
- Sustain the prototype VFX without unsafe thermal behavior.

Repeat every applicable Stage 1 test on Android. Record differences in tracking quality, depth availability, anchor stability, permissions, performance, thermal behavior, and battery impact. Unsupported advanced capabilities must degrade clearly rather than silently.

## Live speech stage — not yet active

This stage starts only after an approved speech provider and privacy model are selected.

- Connect an iOS speech-to-text adapter to `VoiceIntentBridge.SubmitTranscript`.
- Connect an Android speech-to-text adapter to the same final-transcript boundary.
- Request microphone and speech permissions only when live speech is enabled.
- Verify partial transcripts never execute actions.
- Verify final transcripts follow the same confidence, ambiguity, and confirmation rules as the development harness.
- Test Hebrew and English in realistic office noise.
- Verify audio and transcripts are not retained or uploaded outside the approved policy.

## Exit criteria for the first device stage

The first device stage is complete only when:

1. The shared fire scenario runs from the same C# simulation core on iOS and Android.
2. Both platforms detect a surface, create a provider-tracked anchor, and keep the incident spatially stable.
3. Capability-specific features degrade clearly and safely when unsupported.
4. The motion gate and emergency stop pass physical-device tests.
5. Touch and transcript-confirmation flows preserve the authoritative action boundary.
6. Privacy inspection confirms no default camera-frame upload or unapproved storage.
7. All failures have evidence and an issue with reproducible steps.
