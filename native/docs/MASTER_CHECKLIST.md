# GS&S AR Patrol — Master Checklist

This file is the project source of truth. Update it at the end of every development stage.

Status values: **Done, In Progress, Next, Later, Blocked**.

## Product governance

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| GOV-001 | Maintain one master checklist in source control | Done | This file |
| GOV-002 | Distinguish working, simulated, and planned capabilities | Done | Audit and architecture documents |
| GOV-003 | Name a professional owner for every approved procedure | Blocked | Organization decision |
| GOV-004 | Scenario review, approval, versioning, and signature | Next | Signed scenario-package workflow |
| GOV-005 | Scores support learning and are not automatic employment decisions | Next | Product policy and admin notice |

## Current prototype

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| WEB-001 | Review deployed V2 | Done | `CURRENT_V2_AUDIT.md` |
| WEB-002 | Keep V2 as UX demo, not operational AR | Done | Architecture decision |
| WEB-003 | Preserve V2 while native work proceeds | Done | Existing GitHub Pages deployment |

## Architecture

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| ARC-001 | Compare native Swift, Unity, and WebAR | Done | `ARCHITECTURE.md` |
| ARC-002 | Select native iPhone runtime | Done | `ARCHITECTURE.md` |
| ARC-003 | Define client, admin, backend, and AI boundaries | Done | `ARCHITECTURE.md` |
| ARC-004 | Confirm target iPhone models and minimum iOS | Blocked | Device inventory decision |
| ARC-005 | Select approved backend, SSO, AI, and storage | Blocked | Security and platform review |

## Simulation engine

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| SIM-001 | Versioned JSON scenario definition | Done | `Scenarios/fire_v1.json` |
| SIM-002 | Continuous time progression | Done | `SimulationEngine.advance` |
| SIM-003 | Actions modify scenario state | Done | Rules and tests |
| SIM-004 | Incident evolves without trainee action | Done | Automated test |
| SIM-005 | Unsafe actions can worsen the incident | Done | Automated test |
| SIM-006 | Timestamped action and state timeline | Done | `SimulationState.timeline` |
| SIM-007 | Rule-based criterion scoring | Done | `DebriefEvaluator` |
| SIM-008 | Critical-failure score cap | Done | Automated test |
| SIM-009 | Deterministic replay and branch-from-time | Next | State snapshots and replay API |
| SIM-010 | Parallel incidents | Later | Multi-instance orchestration |
| SIM-011 | Scenario schema migration | Later | Migration tests |

## Native iPhone application

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| IOS-001 | Xcode application project and signed build | Next | Requires macOS, Xcode, signing, and device |
| IOS-002 | One-handed SwiftUI navigation | Next | Physical-device usability test |
| IOS-003 | Full Hebrew and English localization | Next | Localization test matrix |
| IOS-004 | Persistent TRAINING label | Next | Every session screen |
| IOS-005 | Immediate stop control | Next | Stops AR, audio, speech, and session |
| IOS-006 | Offline session queue | Later | Network-loss test |

## AR runtime

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| AR-001 | ARKit world tracking | Next | Physical-device test |
| AR-002 | Plane detection and raycast placement | Next | Anchor-placement test |
| AR-003 | Stable anchor after turning away and returning | Next | Persistence test |
| AR-004 | Scene reconstruction where supported | Next | LiDAR capability test |
| AR-005 | Occlusion and person depth where supported | Next | Visual validation |
| AR-006 | Lighting, scale, shadows, and spatial audio | Next | Visual/audio validation |
| AR-007 | Save and load `ARWorldMap` by approved zone | Later | Relocalization test |
| AR-008 | Fallback path for non-LiDAR iPhones | Next | Capability-tier design |
| AR-009 | Random Patrol safe placement and motion gate | Next | No interaction while walking |
| AR-010 | Admin Patrol spatial placement | Later | Admin-to-trainee test |

## Fire vertical slice

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| FIRE-001 | Dynamic fire scenario rules | Done | Scenario JSON |
| FIRE-002 | Fire, smoke, and victim risk grow over time | Done | Automated tests |
| FIRE-003 | Safe and unsafe actions alter the outcome | Done | Rules and tests |
| FIRE-004 | 3D source object and spatial anchor | Next | Physical-device build |
| FIRE-005 | Dynamic fire, smoke, glow, sparks, and occlusion | Next | RealityKit VFX |
| FIRE-006 | Simulated extinguisher changes visuals in real time | Next | Variable binding |
| FIRE-007 | Spatial sound and haptics | Next | Device test |
| FIRE-008 | Procedure-approved criteria and weights | Blocked | SME review and approval |

## Voice and AI

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| AI-001 | Hebrew and English speech recognition | Next | Command-recognition tests |
| AI-002 | Local or on-device processing when supported | Next | Privacy-mode test |
| AI-003 | Intent confidence, clarification, and confirmation | Next | Low-confidence cases |
| AI-004 | Distinguish declaration from execution | Done in schema | `requiresConfirmation` |
| AI-005 | AI cannot modify authoritative rules | Done | Architecture boundary |
| AI-006 | Approved AI service selection | Blocked | Enterprise approval |
| AI-007 | Virtual witness and casualty dialogue | Later | Medical vertical slice |

## Evaluation and debrief

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| EVT-001 | Full event timeline | Done in core | Timeline events |
| EVT-002 | Criterion-level score explanation | Done in core | Debrief result |
| EVT-003 | Procedure evidence references | Done in schema | Evidence field |
| EVT-004 | What If alternate branch | Next | Replay/branch engine |
| EVT-005 | Professional feedback wording | Blocked | SME review |

## Admin and Live Control

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| ADM-001 | Secure admin web application | Later | Authenticated deployment |
| ADM-002 | User and role management | Later | RBAC tests |
| ADM-003 | Visual Scenario Builder | Later | Create and approve without code |
| ADM-004 | Procedure upload and evidence mapping | Later | Approved document version |
| ADM-005 | Individual and group assignments | Later | Assignment workflow |
| ADM-006 | Live Control real-time commands | Later | Admin-to-device latency and audit test |
| ADM-007 | Reports and exports | Later | Approved report formats |

## Privacy and safety

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| SEC-001 | Camera frames remain local by default | Next | Network inspection |
| SEC-002 | Approved zones and training windows | Later | Policy-enforcement test |
| SEC-003 | Role-based authorization | Blocked | Identity architecture |
| SEC-004 | Encryption in transit and at rest | Blocked | Backend decision |
| SEC-005 | Retention and deletion policy | Blocked | Policy approval |
| SAFE-001 | Stop walking before interaction | Next | Motion-gate test |
| SAFE-002 | Immediate emergency stop | Next | Safety test |
| SAFE-003 | No real emergency equipment or dangerous physical actions | Next | Scenario review |
| SAFE-004 | Clear separation from real incidents | Next | Persistent TRAINING UI |

## Testing and delivery

| ID | Requirement | Status | Acceptance evidence / blocker |
|---|---|---|---|
| TEST-001 | Simulation unit tests | Done | Five tests pass locally with `swift test` |
| TEST-002 | Scenario validation tests | Done | Automated test |
| TEST-003 | Physical iPhone AR tests | Blocked | macOS, Xcode, signing, and devices required |
| TEST-004 | LiDAR and non-LiDAR test matrix | Blocked | Device inventory |
| TEST-005 | Privacy and network inspection | Later | Test report |
| TEST-006 | Pilot in approved training area | Blocked | Organizational approval |
