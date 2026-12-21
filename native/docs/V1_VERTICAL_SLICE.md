# GS&S AR Patrol — V1 End-to-End Vertical Slice: Office Fire

Status: **In Progress**

## Goal

Deliver one real native iPhone training flow from session launch through spatial fire placement, evolving simulation, trainee interaction, and professional debrief.

## Definition of done

- Runs as a signed native iPhone application.
- Shows a persistent **TRAINING / תרגול** indicator.
- Includes an immediate stop control.
- Requires the trainee to stop walking before interactive content begins.
- Detects a suitable surface and places a 3D fire anchor.
- Keeps the event at the same world position when the camera turns away and returns.
- Drives fire, smoke, risk, sound, and haptics from simulation variables.
- Continues evolving while the trainee does nothing.
- Accepts touch actions and a limited Hebrew/English voice-command set.
- Separates spoken declaration from confirmed simulated execution.
- Produces a timestamped timeline, criterion-level score, and procedure evidence.
- Does not upload camera frames by default.
- Is tested on the agreed LiDAR and non-LiDAR iPhone capability tiers.

## Work packages

### A. Deterministic simulation core — Done

- Versioned JSON scenario schema.
- Continuous tick processing.
- Action and consequence rules.
- Timeline.
- Rule-based scoring and critical-failure cap.
- Initial fire scenario and automated tests.

### B. Native SwiftUI application shell — Next

- Xcode application target and signing configuration.
- Home, Random Patrol, Admin Patrol, session, and debrief routes.
- TRAINING label, stop control, localization, accessibility, and one-handed controls.

### C. ARKit runtime — Next

- `ARWorldTrackingConfiguration`.
- Horizontal and vertical plane detection.
- Capability checks for scene reconstruction and person depth.
- Tracking-quality feedback.
- Raycast placement and anchor persistence.
- `ARWorldMap` save and relocalization proof.

### D. RealityKit fire rendering — Next

- Approved 3D source object.
- Fire, smoke, heat glow, sparks, and spatial audio.
- Bindings from simulation variables to intensity, spread, density, and visibility.
- Occlusion and lighting validation on supported devices.

### E. Voice intent — Next

- Hebrew and English Apple Speech integration.
- Intent proposal and confidence threshold.
- Clarification and explicit confirmation.
- No direct AI scoring or rule modification.

### F. Debrief and What If — Next

- Full timeline UI.
- Criterion-level score explanation.
- Procedure-evidence references.
- Replay from a selected timeline point with alternate actions.

### G. Admin placement proof — Later in V1

- Native admin placement mode.
- Place and name an anchor in an approved zone.
- Save a local world map and scenario assignment.
- Relocalize on the trainee device and trigger the planned incident.

### H. Enterprise integration — Blocked pending decisions

- SSO and role model.
- Approved backend and AI services.
- Live Control transport.
- Asset and scenario approval workflow.
- Retention and deletion policy.

## Explicit capability labels

### Working now

- Deterministic simulation engine.
- Dynamic office-fire rules.
- Continuous fire/smoke/risk development.
- Consequences of safe and unsafe actions.
- Timeline and rule-based scoring.
- Automated core tests.

### Simulated in the current web demo

- Camera-based patrol experience.
- Random and admin patrol UX.
- Visual overlays and animated effects.
- Local score/history presentation.

### Not yet implemented or device-validated

- Spatial AR anchors and world-map relocalization.
- RealityKit fire/smoke VFX.
- Depth occlusion and scene reconstruction.
- Hebrew/English live speech intent.
- Live Control, secure admin, SSO, and shared backend.
- Physical iPhone test matrix.
