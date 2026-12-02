---
trigger: model_decision
description: Apply when writing or editing story, lore, names, dialogue, quests, NPCs, or region and creature descriptions.
---

# Story canon rules

- Source of truth: docs/STORY_BIBLE.md. Read it before writing any story text. Respect canonVersion and the [LOCKED], [PARKED], [AGENT-CHOICE], and [PLACEHOLDER] tags.
- Never contradict locked canon. If a new idea conflicts, propose a Bible change in the next interview round instead of shipping it.
- Voice: follow each character's voice card. Dialogue boxes are 140 characters or fewer, one idea per box, no exposition dumps. Choices set flags that matter later.
- All player-visible text lives in src/data/strings/<lang>.json under stable keys. No hard-coded strings in scenes.
- Names: run an originality check on every new proper noun. If it is a known franchise term or trademark, rename it.
- The rating and boundaries from Round 1 apply to all text, art, and encounter design.
- Placeholders: set placeholder: true in data and list them in the phase report.
- Cultural sources: when inspired by living traditions, follow the /research-note protocol, ask the user for guidance, and avoid sacred or restricted material.
