# GS&S AR Patrol — Architecture Decision

Status: **Accepted for the first operational vertical slice**

## Selected architecture

- **Trainee application:** Swift, SwiftUI, ARKit, and RealityKit.
- **Simulation:** pure Swift package (`GSARCore`) with deterministic rules, timeline, replay, and scoring.
- **Admin application:** separate secure web application.
- **Backend:** Salesforce-approved SSO, API, event store, encrypted object storage, and real-time transport.
- **AI:** an approved service behind a policy gateway; interpretation and dialogue only, never the authoritative source of procedure or scoring.

## Why native Swift is the primary choice

The primary device is iPhone, and the product depends on Apple-specific world tracking, anchors, relocalization, scene reconstruction, depth and occlusion, camera lifecycle, haptics, spatial audio, speech, and local privacy controls. A native runtime provides the most direct access to these capabilities and the clearest device-capability fallback design.

## Technology comparison

### Swift + ARKit + RealityKit — selected

Strengths:

- Direct access to iPhone spatial tracking and hardware capability checks.
- Strongest path to stable anchors, world-map relocalization, occlusion, local processing, haptics, audio, and speech.
- Best fit for an iPhone-first product and enterprise lifecycle controls.

Trade-offs:

- iOS-only client.
- Requires Xcode, Apple signing, device testing, and an approved distribution path.
- High-quality fire, smoke, and characters still require specialist 3D/VFX work.

### Unity + AR Foundation — retained as a future option

Strengths:

- Strong authoring environment for complex VFX and cross-platform 3D content.
- A possible future path if Android becomes a committed requirement.

Trade-offs:

- Larger runtime and operational footprint.
- Extra abstraction over ARKit-specific capabilities.
- More integration work for enterprise authentication, speech, privacy, and iOS lifecycle controls.

### WebAR / Web App — demo and admin support only

Strengths:

- Instant distribution by URL.
- Useful for UX experiments and non-spatial admin tools.

Limitations:

- Insufficient control for persistent room-scale anchors, world maps, depth-aware occlusion, native device capability management, and reliable enterprise runtime behavior.
- Camera overlays must not be represented as equivalent to spatial AR.

## Native runtime modules

1. **AppShell** — SwiftUI navigation, localization, accessibility, one-handed controls, and a persistent TRAINING indicator.
2. **SafetyGuard** — tracking-quality checks, device-motion checks, stop-before-interaction gate, and immediate stop.
3. **ARRuntime** — world tracking, plane detection, raycasts, anchors, scene reconstruction, world maps, and relocalization.
4. **RealityRuntime** — 3D entities, animation, VFX, lighting, shadows, occlusion, and spatial audio.
5. **GSARCore** — deterministic scenario state, rules, consequences, timeline, scoring, and replay.
6. **VoiceIntent** — Hebrew/English transcription, typed action proposal, confidence, clarification, and confirmation.
7. **ScenarioRuntime** — signed versioned scenario packages and asset manifests.
8. **Debrief** — criterion breakdown, procedure evidence, timeline, and What If replay.
9. **Sync** — assignments, results, offline queue, Live Control commands, and audit trail.

## Admin Patrol localization strategy

Use layered localization instead of relying on one technology for an entire office:

1. Select an approved site and zone.
2. Use an approved coarse trigger such as a reference image, NFC, BLE, or UWB where hardware and policy allow.
3. Relocalize against a saved `ARWorldMap` for the room or zone.
4. Restore approved named anchors.
5. Verify normal tracking quality before rendering the incident.

A visual marker may remain a fallback or bootstrap. It should trigger native relocalization rather than remain the final rendering anchor.

## AI boundary

AI may:

- Transcribe and interpret speech.
- Propose a typed action with a confidence score.
- Run approved witness or casualty dialogue.
- Produce narrative feedback grounded in deterministic engine results and approved procedures.

AI may not:

- Change approved procedure rules during a session.
- Assign authoritative correctness independently of the rules engine.
- Execute uncertain safety-critical actions without clarification or confirmation.
- Upload camera frames to an unapproved service.

## Data-driven scenario packages

Routine new scenarios should be added without changing the application core. A signed scenario package should contain:

- Variables and initial state.
- Available actions and confirmation requirements.
- Triggers, conditions, and effects.
- AR asset bindings.
- Dialogue configuration.
- Evaluation criteria, weights, and critical actions.
- Approved procedure evidence and version.
- Approval metadata and signatures.
