# Project State

- Phase: 2 (battle slice verified; awaiting Round 3 answers & /phase-report)
- canonVersion: 3
- Last session: 2026-12-02

## Done
- Updated art canon (`canonVersion: 3`) in `docs/ART_BIBLE.md` and `docs/STORY_BIBLE.md` for **2.5D HD-2D Neo-Pixel** visuals (`2:1` isometric diorama tiles, `3/4` isometric chunky chibi modular creatures, sel-out dark outlines, warm sunlit top-left + cool slate shadow contrast) and compiled `canonVersion=3` into `src/data/meta.json`, `src/data/story/world.json`, `src/data/story/.compiled`, and `src/core/saveSchema.ts`.
- Built offline asset pipeline (`tools/process-assets.mjs` + `process-assets.d.mts`, `npm run process:assets`) and sliced `assets/raw/tiles_verdant_front.png` into 8 sprites (`sprite_00.png`..`sprite_07.png`) + `atlas.json` in `public/assets/processed/tiles/`.
- Built procedural modular 64x64 pixel creature renderer (`src/game/pixelDraw.ts`, `creatureParts.ts`, `creatureRenderer.ts`) covering all 6 body frames, 6 part slots, 36 starter parts, 4 poses (`idle`, `stance`, `attack`, `cast`), and portrait rendering.
- Built 2.5D HD-2D Phaser `BattleScene` (`src/game/isoArena.ts`, `battleVisuals.ts`, `BattleScene.ts`, `BootScene.ts`) and DOM tactical UI (`src/ui/teamSelect.ts`, `battleHud.ts`, `battleResult.ts`, `battleController.ts`) supporting Team Select (6 starter creatures, Easy/Normal/Hard AI), card targeting, live damage preview, Undo, Speed (`1x/2x/3x`), tactical grid toggle, Victory/Defeat result screen, and IndexedDB battle counter persistence.
- Verified after final edits: `npm run check` (10 unit test files, 22 tests; typecheck; eslint; validate:data), `npm run sim:battle` (`10,000` battles in `2.77s`, median `8` rounds), `npm run build` (`25` entries, `1505.18 KiB`), `npm run test:e2e` (`4 passed (1.4m)` across desktop + phone viewports including `>= 30` FPS check), and `npm run test:offline` (`1 passed (11.8s)` with offline battle + IndexedDB save + reload and zero external requests).

## In progress
- Round 3 Story Interview (Creatures & classes) and `/phase-report` to formally close Phase 2.

## Next (max 5)
1. Answer Interview Round 3 (Creatures and classes) so Round 3 canon can be locked and compiled.
2. Run `/phase-report` for Phase 2 once Round 3 is locked (or generate a temporary placeholder report).
3. Start Phase 3 (World & exploration): tilemap exploration, NPC dialogue, quests, and overworld traversal using the 2.5D HD-2D pipeline.

## Open questions for the user
- Round 3 (Creatures & classes): 6 biotech class themes, creature design language, naming style, and Legendary tier identity (or say "surprise me" to lock defaults with `[AGENT-CHOICE]`).

## How to run
- Dev server: `npm run dev`
- Production preview (PWA active): `npm run build && npm run preview`
- Asset processor: `npm run process:assets`
- Checks (typecheck, lint, unit tests, data validation): `npm run check`
- Battle balance sim (`10,000` battles): `npm run sim:battle`
- E2E & Offline PWA tests (`BypassSandbox: true` on Windows): `npm run test:e2e`, `npm run test:offline`

## Known issues
- `git` is not on system PATH; invoked via `C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe`.
- Starter combat names/data (`src/data/combat/*.json`), `src/data/story/world.json`, and 3 keys in `src/data/meta.json` remain `[PLACEHOLDER]` until Round 3 and Round 10 canon locks.
