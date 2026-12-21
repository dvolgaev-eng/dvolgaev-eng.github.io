# GS&S AR Patrol — Universal Mobile Platform Decision

Status: **Accepted**

This decision supersedes the earlier iPhone-only production recommendation. The operational trainee application will target both iOS and Android from one shared product codebase.

## Product target

- Primary form factor: modern smartphones.
- Supported operating systems: iOS and Android.
- Operational AR mode requires an ARKit-compatible iPhone or an ARCore-certified Android device.
- Unsupported devices may receive a limited non-spatial training mode, but must not be presented as providing the same AR capability.

## Selected architecture

### Trainee application

- Unity 6.
- C#.
- AR Foundation as the cross-platform AR abstraction.
- ARKit XR Plug-in on iOS.
- ARCore XR Plug-in on Android.
- Unity rendering, VFX, animation, spatial audio, and haptics abstraction.
- Native platform plug-ins only where required for speech, device policy, authentication, secure storage, or platform-specific AR capability.

### Shared simulation core

- Pure C# assembly with no dependency on Unity scene objects.
- Deterministic state, rules, actions, consequences, timeline, replay, evaluation, and scenario validation.
- Versioned data-driven scenario packages.
- The existing Swift simulation package remains a validated design reference, but is not the production cross-platform core.

### Administration and backend

- Separate secure web application for Admin Patrol, Live Control, Scenario Builder, users, roles, assignments, procedures, reports, and approvals.
- Salesforce-approved identity, API, real-time transport, encrypted data storage, asset storage, and AI gateway.

## Why Unity + AR Foundation

AR Foundation exposes a common API for device tracking, plane detection, raycasts, anchors, image tracking, occlusion, meshing, and other handheld AR capabilities while using ARKit on iOS and ARCore on Android. This provides one main codebase for the operational experience while still allowing capability-specific fallbacks.

## Why not WebAR as the operational runtime

A web application remains useful for demos, stakeholder review, lightweight training, and administration. It is not the primary runtime for the target experience because the product requires reliable spatial anchors, depth and occlusion controls, high-quality 3D VFX, performance management, offline behavior, enterprise authentication, and platform-specific safety controls.

## Capability tiers

Universal support does not mean every phone has identical sensors or AR quality. The application must detect capability at runtime.

### Tier A — Advanced spatial AR

- Plane and anchor tracking.
- Depth or scene mesh.
- Environment occlusion.
- High-quality shadows and lighting.
- Persistent or relocalized placement where supported.

### Tier B — Standard spatial AR

- Plane detection.
- Raycast placement.
- Stable local anchors.
- Estimated depth or limited occlusion when available.
- Reduced VFX density and simplified geometry.

### Tier C — Limited training mode

- Device is not certified or tracking quality is insufficient.
- No claim of spatially anchored AR.
- Optional 2D or tabletop simulation for learning only.
- Operational spatial scenarios are blocked.

## Platform-specific differences

The product will expose one experience, but implementations may differ internally:

- iOS uses ARKit through the ARKit XR Plug-in.
- Android uses ARCore through the ARCore XR Plug-in.
- Depth, mesh reconstruction, people occlusion, persistent anchors, and hardware performance vary by device.
- Features must be enabled only after runtime capability checks.
- Scenario difficulty and VFX quality may be adjusted by device capability without changing professional rules or scoring.

## Distribution

The operational product will be an installed managed application, not only a Safari link.

- iOS: approved enterprise or managed distribution path, or TestFlight during controlled testing.
- Android: managed Google Play or another approved enterprise distribution path.
- The browser prototype remains available as a demonstration and UX laboratory.

## Updated implementation sequence

1. Preserve V2 as a web demonstration.
2. Port the deterministic simulation engine from Swift to pure C#.
3. Add automated C# tests independent of Unity scenes.
4. Create the Unity AR Foundation project.
5. Configure ARKit and ARCore providers.
6. Implement capability detection and Tier A/B/C behavior.
7. Implement plane detection, raycast placement, and anchors.
8. Build one dynamic office-fire vertical slice.
9. Bind fire, smoke, lighting, audio, and haptics to simulation state.
10. Implement the stop-before-interaction safety gate.
11. Add Hebrew and English voice intent with clarification and confirmation.
12. Add timeline, score explanation, and What If replay.
13. Validate on a representative iOS and Android device matrix.
14. Add secure backend, Admin Patrol, and Live Control.

## Master Checklist delta

| ID | Requirement | Status | Notes |
|---|---|---|---|
| ARC-U01 | Universal iOS and Android target confirmed | Done | Product direction |
| ARC-U02 | Unity + AR Foundation selected | Done | Shared AR runtime |
| ARC-U03 | ARKit and ARCore provider strategy defined | Done | Platform plug-ins |
| ARC-U04 | Capability tiers defined | Done | Tier A/B/C |
| SIM-U01 | Port Swift engine design to pure C# | Next | Production shared core |
| SIM-U02 | Add C# automated tests | Next | Must run outside Unity scenes |
| APP-U01 | Create Unity project | Next | Unity 6 and AR Foundation |
| APP-U02 | Configure iOS build | Next | Apple signing required |
| APP-U03 | Configure Android build | Next | Android SDK and signing required |
| AR-U01 | Common plane, raycast, and anchor layer | Next | AR Foundation |
| AR-U02 | iOS capability adapter | Next | ARKit XR Plug-in |
| AR-U03 | Android capability adapter | Next | ARCore XR Plug-in |
| AR-U04 | Depth and occlusion fallbacks | Next | Device-dependent |
| TEST-U01 | Representative iOS device matrix | Blocked | Device inventory required |
| TEST-U02 | Representative Android device matrix | Blocked | Device inventory required |
| DIST-U01 | Managed iOS distribution decision | Blocked | Enterprise approval |
| DIST-U02 | Managed Android distribution decision | Blocked | Enterprise approval |

## Immediate next deliverable

The next code deliverable is a platform-neutral C# simulation package and automated tests, followed by a Unity AR Foundation application shell that can build for both iOS and Android. No AR capability will be marked Done until it has been tested on real devices from both platforms.
