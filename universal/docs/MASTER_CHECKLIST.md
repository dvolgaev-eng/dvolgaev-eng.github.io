# GS&S AR Patrol — Master Checklist

This file is the source of truth for the universal iOS and Android product.

Status values: **Done, In Progress, Next, Later, Blocked**.

## Architecture and governance

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| ARC-001 | Universal iOS and Android architecture | Done | Unity + AR Foundation decision |
| ARC-002 | ARKit provider on iOS | In Progress | Package configured; Unity/Xcode device export pending |
| ARC-003 | ARCore provider on Android | In Progress | Package configured; Android device export pending |
| ARC-004 | Separate deterministic simulation authority | Done | C# core package |
| GOV-001 | Master checklist in source control | Done | This file |
| GOV-002 | Scenario and procedure approval workflow | Later | Requires admin/backend implementation |
| GOV-003 | Professional owner for each procedure | Blocked | Organizational decision |

## Simulation core

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| SIM-001 | Versioned JSON scenario definitions | Done | Office fire sample |
| SIM-002 | Continuous state evolution | Done | Fixed tick engine |
| SIM-003 | Frame-rate-independent timing | Done | Accumulator-based one-second ticks and tests |
| SIM-004 | Actions and omissions change outcomes | Done | Fire rules |
| SIM-005 | Unsafe actions can worsen incident | Done | Open-door and unsafe-suppression rules |
| SIM-006 | Timestamped timeline | Done | Timeline events and snapshots |
| SIM-007 | Weighted scoring and critical caps | Done | Debrief evaluator |
| SIM-008 | Deterministic replay | Done | SimulationRun replay |
| SIM-009 | What If branching | Done | CompareWhatIf |
| SIM-010 | Parallel incidents | Later | Multi-scenario orchestration |
| SIM-011 | Schema migration and signing | Later | Scenario package service |

## Random Patrol

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| RP-001 | No manual scan button | Done in source | Continuous raycast loop |
| RP-002 | Random trigger window | Done in source | Randomized delay |
| RP-003 | Suitable-surface requirement | Done in source | Plane/feature raycast |
| RP-004 | Stop-before-interaction safety gate | In Progress | Motion gate exists; physical calibration pending |
| RP-005 | Auto-place provider-tracked incident anchor | In Progress | Async anchor flow implemented; physical validation pending |
| RP-006 | Emergency stop | Done in source | Stops pending placement, session, and visuals |
| RP-007 | Adaptive scenario selection | Later | Requires history and backend |

## Spatial AR

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| AR-001 | Plane detection | In Progress | Unity manager and scene tool implemented; device test pending |
| AR-002 | Raycast placement | In Progress | Controller implementation; device test pending |
| AR-003 | Stable anchor after looking away | Blocked | Physical-device test required |
| AR-004 | Environment depth and occlusion | Next | Capability detection exists; device configuration and test pending |
| AR-005 | Scene mesh where supported | Next | Advanced-device tier |
| AR-006 | Relocalization and saved zones | Later | World-map/cloud-anchor strategy |
| AR-007 | Non-AR fallback clearly labeled | Next | Tier C training mode |

## Fire vertical slice

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| FIRE-001 | Dynamic fire and smoke variables | Done | Scenario rules |
| FIRE-002 | Prototype flames, smoke, sparks, light | Done in source | Runtime visual controller |
| FIRE-003 | Visuals bind to simulation state | Done in source | FireVisualController.ApplyState |
| FIRE-004 | Simulated extinguisher changes incident | Done in core | Suppression rules |
| FIRE-005 | Spatial audio clip and tuning | Next | Production audio asset required |
| FIRE-006 | Production VFX and occlusion | Next | Unity VFX/device validation |
| FIRE-007 | Approved professional values | Blocked | Fire procedure SME approval |

## Interaction, voice, and AI

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| INT-001 | Touch actions | Done in prototype | Training HUD |
| INT-002 | Hebrew and English live speech recognition | In Progress | Safe transcript bridge complete; approved iOS/Android speech adapters pending |
| INT-003 | Intent confidence, ambiguity, and clarification | Done in source | Local IntentMatcher and tests |
| INT-004 | Declaration vs executed action | Done in source | requiresConfirmation plus VoiceIntentBridge confirmation gate |
| INT-005 | Development transcript test harness | Done in source | Hidden outside Editor/Development Build |
| AI-001 | AI cannot override approved rules | Done by architecture | Deterministic core is authoritative |
| AI-002 | Approved AI or speech service | Blocked | Enterprise approval and privacy review |
| AI-003 | Virtual witness and casualty dialogue | Later | Medical vertical slice |

## Evaluation and debrief

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| EVT-001 | Score 0–100 with explanation | Done in core | Criterion results |
| EVT-002 | Full event timeline | Done in core | Timeline snapshots |
| EVT-003 | Procedure evidence references | Done in schema | Evidence field |
| EVT-004 | What If comparison | Done in core | Alternative branch comparison |
| EVT-005 | Production debrief UI | Next | Replace temporary HUD |
| EVT-006 | Professional feedback wording | Blocked | SME review |

## Admin and backend

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| ADM-001 | Secure authentication and RBAC | Later | Backend selection required |
| ADM-002 | User and team management | Later | Admin web application |
| ADM-003 | Scenario Builder | Later | Visual authoring tool |
| ADM-004 | Admin Patrol placement | Later | Shared spatial-zone storage |
| ADM-005 | Live Control | Later | Real-time audited commands |
| ADM-006 | Reports and exports | Later | Backend results store |

## Privacy and safety

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| SEC-001 | Camera frames local by default | In Progress | No upload path in prototype; network validation pending |
| SEC-002 | Approved training zones and times | Later | Policy/backend enforcement |
| SEC-003 | Encryption, retention, deletion | Blocked | Enterprise backend policy |
| SAFE-001 | Persistent TRAINING indicator | Done in prototype | HUD banner |
| SAFE-002 | Immediate stop control | Done in prototype | Emergency stop |
| SAFE-003 | Do not interact while walking | In Progress | Motion gate calibration pending |
| SAFE-004 | No real emergency equipment required | Next | Scenario governance |
| SAFE-005 | Voice commands cannot bypass confirmation | Done in source | Bridge and structural tests |

## Build, testing, and distribution

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| BUILD-001 | Prototype scene creation/repair tool | Done in source | Unity Editor menu |
| BUILD-002 | Scene and component validation | Done in source | Validate Current Scene |
| BUILD-003 | Non-secret build preparation | Done in source | Scene list, camera description, IL2CPP, ARM64 |
| BUILD-004 | Bundle IDs and signing identity | Blocked | Organization-approved values required; tooling deliberately does not guess |
| TEST-001 | Core build and automated tests | Done | Core CI green |
| TEST-002 | Unity source preflight | Done | Package, scenario, voice, anchor, and build-readiness checks |
| TEST-003 | Unity Editor compilation | Blocked | Unity 6000.7.0f1 environment required |
| TEST-004 | iPhone 15 Pro physical test | Blocked | Unity/Xcode signed build required |
| TEST-005 | ARCore Android physical test | Blocked | Select pilot device and create signed build |
| TEST-006 | Tracking, thermal, battery, and FPS matrix | Later | Physical builds |
| TEST-007 | Network/privacy inspection | Later | Physical build and backend |
| DIST-001 | Managed iOS distribution | Blocked | Apple enterprise/TestFlight decision |
| DIST-002 | Managed Android distribution | Blocked | Managed Google Play decision |

## Immediate next milestone

1. Open the project in Unity `6000.7.0f1` and allow all packages to resolve.
2. Run **Create or Repair Prototype Scene**.
3. Run **Prepare Prototype Build**, then supply approved application identifiers and Apple signing information.
4. Resolve any Unity compilation findings and create the first signed iOS export.
5. Verify plane detection, automatic tracked-anchor placement, motion gate, anchored fire, emergency stop, transcript-confirmation flow, and debrief on the iPhone 15 Pro.
6. Select an ARCore-certified Android pilot device and repeat the same acceptance flow.
