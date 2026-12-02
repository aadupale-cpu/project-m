# Project State

- Phase: 1 (engine verified; awaiting Round 2 Canon Lock and /phase-report)
- canonVersion: 1
- Last session: 2026-12-02

## Done
- Implemented deterministic PRNG streams (`src/core/rng.ts`: xoshiro128**, 4-stream serializable bank).
- Implemented content registry & lightweight guards (`src/core/contentLoader.ts`) and creature genome/stat/card/passive assembly (`src/core/genome.ts`).
- Implemented headless 3v3 battle engine (`src/core/battle/{constants,state,damage,status,passives,actions,engine,ai}.ts`) with 1-front/2-back formation, melee vs. ranged targeting, combo, Last Stand, 7 statuses, dual class triangles, and Easy/Normal/Hard AI tiers.
- Created validated starter placeholder combat data (`src/data/combat/`: 6 classes, 7 statuses, 6 frames, 36 parts, 24 cards, 12 passives) and extended `tools/validate-data.ts`.
- Implemented `tools/sim-battle.ts` (`10,000` seeded battles in `2.71s`, median `8` rounds, all 6 classes in `48.36–53.98%`, max part/card delta `+7.68` pts).
- Verified `npm run check` (9 test files, 21 tests), `npm run build` (`1210.89 KiB`), `npm run test:e2e` (2 passed), and `npm run test:offline` (1 passed).

## In progress
- Round 2 Canon Card (World premise) awaiting user Lock, Edit, or Park.

## Next (max 5)
1. Lock Round 2 Canon Card into `docs/STORY_BIBLE.md` (`canonVersion: 2`) and `docs/INTERVIEW_LOG.md`.
2. Write Research Note 02 (biotech grimdark megacity + living relic cosmology), run `/story-compile` & `/phase-report` for Phase 1.
3. Start Phase 2 (Battle slice): Phaser Battle scene, DOM hand UI, damage preview, procedural modular creature renderer, and team select.
4. Run Interview Round 3 (Creatures and classes).

## Open questions for the user
- Lock, Edit, or Park the Round 2 Canon Card.

## How to run
- Dev server: `npm run dev`
- Production preview (PWA active): `npm run build && npm run preview`
- Checks (typecheck, lint, unit tests, data validation): `npm run check`
- Battle balance sim (10,000 seeded battles): `npm run sim:battle`
- E2E & Offline PWA tests: `npm run test:e2e`, `npm run test:offline`

## Known issues
- `git` is not on system PATH; invoked via `C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe`.
- Starter frames, parts, cards, passives, classes, and statuses in `src/data/combat/*.json` plus 3 keys in `src/data/meta.json` remain `[PLACEHOLDER]` until Rounds 2–3 and Round 10 canon locks.
