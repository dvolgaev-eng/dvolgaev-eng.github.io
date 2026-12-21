# GS&S AR Patrol — Current V2 Audit

Status: **Done**

## What V2 proves

- A mobile training shell can open from a URL and use the camera.
- Random Patrol and Admin Patrol can be represented in the UX.
- A scenario can interrupt a patrol and lead to actions, a score, and local history.
- Hebrew and English interface directions can coexist.
- The experience can be clearly labeled as training.

## What V2 is technically

V2 is a Safari web application. It renders interface and animated layers over the camera feed. It is useful as a UX and stakeholder demonstration, but it is not spatial AR.

It does not currently provide reliable plane detection, scene meshes, persistent 3D world anchors, depth-aware occlusion, physically based 3D fire or characters, shared spatial coordinates, or secure multi-user administration.

The deployed `v2.html` is also a compressed single-file loader, which makes source review, automated testing, modular development, and long-term maintenance harder than a normal source structure.

## Main gaps against the target product

### AR and rendering

- No ARKit world tracking.
- No RealityKit entity hierarchy.
- No stable spatial anchor when the camera turns away and returns.
- No reliable floor, wall, or surface classification.
- No scene reconstruction or device-capability tiers.
- No production 3D fire, smoke, people, lighting, shadows, occlusion, or spatial audio.

### Simulation

- The interaction is primarily scripted.
- There is no independent continuous state engine.
- There is no deterministic replay or formal scenario validation.
- There is no concurrent-incident model.
- Procedure rules are not cleanly separated from AI interpretation.

### Interaction and AI

- No production Hebrew/English speech pipeline.
- No intent confidence, clarification, or confirmation flow.
- No explicit distinction between declaring an action and executing it in the simulation.
- No approved AI gateway or virtual witness service.

### Evaluation

- No procedure-linked evidence model.
- No complete state timeline and consequence trace.
- No deterministic What If branch.
- No evaluator version and audit record.

### Admin and enterprise platform

- No secure authentication or role-based authorization.
- No shared scenario, assignment, result, or world-map store.
- No approval workflow or Live Control transport.
- Admin markers are local browser data, not a centrally managed spatial-placement system.

### Privacy and safety

- No central enforcement of approved training zones and times.
- No native stop-before-interaction motion gate.
- No enterprise retention, deletion, consent, or audit controls.

## Decision

Keep V2 as a UX and stakeholder-demonstration artifact. Do not evolve its browser runtime into the operational AR runtime. Build the operational trainee application natively for iPhone.
