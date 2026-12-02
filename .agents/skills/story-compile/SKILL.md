---
name: story-compile
description: Converts locked Story Bible sections into validated game data (regions, quests, dialogue, lore keys, strings) with placeholders flagged. Use after a canon lock or when the user types /story-compile.
---

# Story compile

1. Read docs/STORY_BIBLE.md. List the sections locked since the last compile (compare canonVersion with src/data/story/.compiled).
2. For each, generate or update data: src/data/story/{regions,factions,cast,quests,dialogue}/*.json, strings in src/data/strings/en.json under stable keys, and lore keys for banners, shrines, creatures, and parts. Follow the schemas in src/core/types.ts.
3. Write within the rating, tone, and voice cards. Dialogue boxes are 140 characters or fewer.
4. Run schema validation and the quest-graph validator: every quest reachable, no dead ends, every flag set before it is read.
5. Emit a Story Build Report: new content, placeholders, [AGENT-CHOICE] items, and anything blocked by missing canon.
6. Add one playable proof (a scene, quest step, or dialogue) and say exactly how to reach it in the build.
