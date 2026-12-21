# GS&S AR Patrol — Master Checklist

This file is the source of truth for the universal iOS and Android product.

Status values: **Done, In Progress, Next, Later, Blocked**.

## Architecture and governance

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| ARC-001 | Universal iOS and Android architecture | Done | Unity + AR Foundation decision |
| ARC-002 | ARKit provider on iOS | In Progress | Package configured; physical build pending |
| ARC-003 | ARCore provider on Android | In Progress | Package configured; Android device pending |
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
| RP-004 | Stop-before-interaction safety gate | In Progress | Motion gate exists; device calibration pending |
| RP-005 | Auto-place incident anchor | In Progress | Source implemented; physical validation pending |
| RP-006 | Emergency stop | Done in source | Stops session and visuals |
| RP-007 | Adaptive scenario selection | Later | Requires history and backend |

## Spatial AR

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| AR-001 | Plane detection | In Progress | Unity manager integration |
| AR-002 | Raycast placement | In Progress | Controller implementation |
| AR-003 | Stable anchor after looking away | Blocked | Physical-device test required |
| AR-004 | Environment depth and occlusion | Next | Capability detection and device test |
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
| INT-002 | Hebrew and English speech recognition | Next | Platform speech adapters |
| INT-003 | Intent confidence and clarification | Next | VoiceIntent layer |
| INT-004 | Declaration vs executed action | Done in schema | requiresConfirmation |
| AI-001 | AI cannot override approved rules | Done by architecture | Deterministic core is authoritative |
| AI-002 | Approved AI service | Blocked | Enterprise approval |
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
| SEC-001 | Camera frames local by default | In Progress | Architecture set; network validation pending |
| SEC-002 | Approved training zones and times | Later | Policy/backend enforcement |
| SEC-003 | Encryption, retention, deletion | Blocked | Enterprise backend policy |
| SAFE-001 | Persistent TRAINING indicator | Done in prototype | HUD banner |
| SAFE-002 | Immediate stop control | Done in prototype | Emergency stop |
| SAFE-003 | Do not interact while walking | In Progress | Motion gate calibration pending |
| SAFE-004 | No real emergency equipment required | Next | Scenario governance |

## Testing and distribution

| ID | Requirement | Status | Evidence / blocker |
|---|---|---|---|
| TEST-001 | Core build and automated tests | In Progress | GitHub Actions rerun after timing fix |
| TEST-002 | iPhone 15 Pro physical test | Blocked | Unity/Xcode signed build required |
| TEST-003 | ARCore Android physical test | Blocked | Select pilot device |
| TEST-004 | Tracking, thermal, battery, and FPS matrix | Later | Physical builds |
| TEST-005 | Network/privacy inspection | Later | Physical build and backend |
| DIST-001 | Managed iOS distribution | Blocked | Apple enterprise/TestFlight decision |
| DIST-002 | Managed Android distribution | Blocked | Managed Google Play decision |

## Immediate next milestone

1. Make the simulation CI suite green.
2. Open the Unity project and resolve all packages.
3. Create the first signed iOS build.
4. Verify plane detection, automatic placement, motion gate, anchored fire, emergency stop, and debrief on the iPhone 15 Pro.
5. Select an ARCore-certified Android device and repeat the same test flow.
