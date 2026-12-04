---
name: phase-report
description: Verifies a phase's exit criteria and produces the phase report and updated project state. Use at the end of every phase or when the user types /phase-report.
---

# Phase report

1. Read the current phase's exit criteria in docs/BUILD_PLAN.md. Run every check. Do not mark an item done unless its check passed in this session.
2. Update docs/PROJECT_STATE.md (phase, done, next, open questions, how to run).
3. Output, 15 lines or fewer: Playable now (and how to run it); What changed; Checks (pass or fail list); Placeholders and [AGENT-CHOICE] items; Risks; Next phase and interview round; **SpriteCast Reminder** (`Sunghwan0112/spritecast` on Windows desktop for Region 1 overworld characters, companions, NPCs, Caravan & Shrines — not modular Anchor A parts); YOUR TURN items.
4. Commit with the message chore(phase-N): report.
