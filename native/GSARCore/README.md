# GS&S AR Patrol — Native Foundation

This folder contains the first production-oriented implementation layer for the native iPhone product.

It currently includes:

- A deterministic Swift simulation engine.
- Versioned JSON scenario definitions.
- Continuous time progression while the trainee does nothing.
- Actions that change scenario state and consequences.
- A timestamped event timeline.
- Rule-based evaluation with critical-failure score caps.
- A complete initial office-fire scenario.
- Automated tests covering escalation, safe stabilization, unsafe actions, schema validation, and scoring.

Run the tests from this directory:

```bash
swift test
```

The engine intentionally contains no AR, speech, AI, networking, or UI code. Those layers will submit typed actions to this core. AI may interpret a trainee’s words, but it does not authoritatively define procedure or scoring.
