# Build Plan

## Scripts (create in Phase 0; names are fixed)
dev, build, preview, validate:data, check (typecheck + lint + unit tests + validate:data), test:e2e, test:offline, sim:battle, sim:gacha, sim:economy.
Validators run in tests and tools (dev dependencies). The game loads data with lightweight type guards.

## Architecture
- src/core: pure logic (rng, battle, summoning, progression, world state, quests, save migrations).
- src/data: JSON content, schemas, strings (src/data/strings/en.json).
- src/game: Phaser scenes (Boot, Title, World, Battle), procedural renderers, input.
- src/ui: DOM/CSS overlays (hand, menus, dialogue, summoning, codex) driven by a typed event bus.
- src/save: IndexedDB access, migrations, export and import.
- tools: simulators, map generator, validators.
- tests: unit, e2e, offline.
RNG streams: world, battle, gacha, loot. Each is seeded and its state is saved.

## Phases
Each phase ends playable. Round numbers refer to docs/INTERVIEW_BANK.md.

### Phase 0: Foundation (Round 1)
Deliver: scaffold, scripts, docs in place, git initialized, installable PWA with a title screen, Story Bible stub with Round 1 canon, types copied to src/core/types.ts.
Exit: check, build, and test:offline pass; the built app loads and runs with the network disabled.

### Phase 1: Core engine (Round 2)
Deliver: seeded RNG streams, data loader and schemas, creature and genome model, headless battle engine, starter content (6 frames, 36 parts, 24 cards, 12 passives), sim:battle.
Exit: the same seed gives identical battle logs (test); sim:battle runs 10,000 battles in under 60 s; class win rates are within 45 to 55 percent.

### Phase 2: Battle slice (Round 3)
Deliver: Battle scene and DOM hand UI, energy, targeting, damage preview, statuses, AI tiers, result screen, team select from a 6-creature starter box, procedural creature renderer.
Exit: three full battles playable on desktop and on a phone viewport; e2e battle test passes; 30+ fps under phone emulation; playtest script A passes.

### Phase 3: Summoning (Rounds 4 and 5)
Deliver: banners (Starter, Standard, Featured, Part), pity, odds and history UI, skippable summon animation, collection codex, duplicates to Echo, stars, pity and RNG state in the save, sim:gacha.
Exit: sim:gacha passes the tolerances in the economy rule; summon, save, reload keeps pity and results; the UI shows rates, pity, pool, and history.

### Phase 4: Open world MVP (Round 6)
Deliver: tile engine, grid movement, region 1 (home village, route, first trial), NPCs with dialogue, roaming wild creatures, battle transitions, taming, an in-world shrine for summoning, 3 save slots plus autosave, map generator and validator.
Exit: a 20-minute path from new game to the first trial boss; validate-maps passes; e2e covers move, battle, tame, summon, save, load; playtest script B passes.

### Phase 5: Story slice (Round 7)
Deliver: quest engine, flags and counters, dialogue graphs, cutscene-lite (camera, text, music cue), Chapter 1 start to finish with a boss, /story-compile pipeline, strings extracted.
Exit: Chapter 1 playable end to end; quest-graph validator passes; placeholder list reported; playtest script C passes.

### Phase 6: Progression and economy (Round 8)
Deliver: leveling, stars, refit bench, fusion and eggs (hatch by steps walked), shops, gathering, camp rest and in-game day loop, sim:economy.
Exit: sim:economy meets the targets in docs/GAME_DESIGN.md; a scripted bot completes Chapter 1 within the time targets.

### Phase 7: Content expansion (Round 9)
Deliver: regions 2 to N, remaining chapters, side quests, codex completion, endgame structure.
Exit: every region passes the region checklist; /balance-sim passes after each region.

### Phase 8: Polish and ship (Round 10)
Deliver: synthesized audio, tutorial, accessibility pass, settings, localization scaffold complete, performance pass, save export and import, credits, release build, player README.
Exit: the release checklist below.

## Region checklist
A shrine tied to a banner; a level band; a wild roster of at least 8 frames; a hub with a shop and 3 or more NPCs; at least 3 side quests; one trial or dungeon with a boss; two secrets; a validated map; ambient audio; all strings keyed; no unflagged placeholders.

## Release checklist
check, test:e2e, and test:offline pass; no non-same-origin request in a full playthrough; first-load size under 5 MB; 30+ fps on a mid-range phone profile; save migration tests pass; save export and import work offline; CREDITS.md complete; every [PLACEHOLDER] resolved or listed with the user's sign-off.

## Content definition of done
Schema valid; ids resolve; strings keyed; lore keys present or placeholder flagged; /balance-sim passed; e2e unaffected.

## Playtest scripts
- A (Phase 2): start, pick a team, win a battle on Easy, lose one on Hard, retry, set speed to 3x, quit to title.
- B (Phase 4): new game, walk to the first NPC, finish the dialogue, fight a wild creature, tame it, visit the shrine, summon once, save, reload, load, continue.
- C (Phase 5 onward): follow the Chapter 1 main quest to its boss; at each step confirm the journal updates and flags persist across save and load.
