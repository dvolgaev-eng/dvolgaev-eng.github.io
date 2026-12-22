# GS&S AR Patrol — Universal Mobile Runtime

This directory contains the production-oriented universal implementation for iOS and Android.

## Product direction

- **Trainee application:** Unity 6, C#, and AR Foundation.
- **iOS provider:** ARKit XR Plug-in.
- **Android provider:** ARCore XR Plug-in.
- **Simulation authority:** deterministic C# rules engine.
- **Administration:** separate secure web application and approved backend.
- **AI boundary:** speech and dialogue interpretation only; approved rules remain authoritative.

## What works in source now

- Versioned, data-driven scenario definitions.
- Continuous simulation variables and consequences.
- Frame-rate-independent fixed simulation ticks.
- Timestamped action and state timeline.
- Weighted debrief criteria and critical-failure score caps.
- Deterministic replay and What If branches.
- Initial office-fire scenario.
- Random Patrol controller with no scan button.
- Continuous AR surface search.
- Stop-before-interaction motion gate.
- Spatial incident anchor placement.
- Dynamic prototype fire, smoke, sparks, light, audio hooks, and haptics hook.
- Prototype on-device training HUD and immediate stop control.
- Automated .NET tests and GitHub Actions validation.

## What remains prototype-only

- Fire and smoke are runtime-generated prototype particles, not final production VFX.
- Motion thresholds require calibration on physical phones.
- Anchor stability and occlusion have not yet passed physical-device validation.
- Admin Patrol and Live Control do not yet have a shared secure backend.
- Voice intent, clarification, and confirmation are not yet connected.
- Professional procedure values and scoring weights are placeholders until approved by security SMEs.

## Repository layout

```text
universal/
├── Packages/com.salesforce.gsar.core/   # platform-neutral simulation core
├── Tests/GSARCore.Tests/                # .NET automated tests
├── UnityProject/                        # Unity 6 AR Foundation shell
└── docs/                                # architecture, device matrix, checklist
```

## Unity setup

1. Open `universal/UnityProject` in the Unity editor version recorded in `ProjectSettings/ProjectVersion.txt`.
2. Confirm the Package Manager resolves AR Foundation, ARKit XR, ARCore XR, XR Plug-in Management, URP, and the local GSAR core package.
3. Enable ARKit for iOS and ARCore for Android in **Project Settings → XR Plug-in Management**.
4. Create or open an AR scene containing:
   - AR Session
   - XR Origin (Mobile AR)
   - AR Camera Manager and AR Camera Background
   - AR Plane Manager
   - AR Raycast Manager
   - AR Anchor Manager
5. Add `MotionSafetyGate`, `ARPatrolController`, and `TrainingPrototypeHUD` to a scene object.
6. Assign the AR camera and manager references, or allow the controller to locate them at runtime.
7. Build to a physical AR-capable phone. Editor fallback placement is for development only and is not spatial validation.

## Validation boundary

A capability is not considered complete until it passes on real devices. The first confirmed pilot device is an iPhone 15 Pro. An ARCore-certified Android pilot device is still required.
