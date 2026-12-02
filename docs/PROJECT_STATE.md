# Project State

- Phase: 1 (complete — ready for Phase 2)
- canonVersion: 2
- Last session: 2026-12-02

## Done
- Implemented deterministic PRNG streams (`src/core/rng.ts`), content registry (`src/core/contentLoader.ts`), creature genome/stats (`src/core/genome.ts`), and headless 3v3 battle engine + Easy/Normal/Hard AI (`src/core/battle/`).
- Built validated starter placeholder combat data (`src/data/combat/`: 6 classes, 7 statuses, 6 frames, 36 parts, 24 cards, 12 passives) and passed `npm run sim:battle` (`10,000` battles in `2.48s`, median `8` rounds, classes `48.36–53.98%`, max part/card delta `+7.68` pts).
- Locked Round 2 canon (`canonVersion: 2`) in `docs/STORY_BIBLE.md` and `docs/INTERVIEW_LOG.md` (year 3337 biotech megacity-catacombs, once-human war-homunculi, mandatory wartime grafting, unexpected returned-Messiah relic war, `5C [AGENT-CHOICE]` dark catacomb descent).
- Wrote `research/02-biopunk-megacity-catacombs.md` (4 sources, Respect & IP checks, 5 Inspiration Cards) and compiled canon v2 (`src/data/story/world.json`, `src/data/story/.compiled`, `src/data/meta.json`, `src/data/strings/en.json`, `DEFAULT_CANON_VERSION = 2`).
- Saved session memory and handover documentation in `docs/HANDOVER.md` and `.agents/rules/windows-env.md`.
- Verified `npm run check` (9 test files, 21 tests), `npm run build` (`1210.89 KiB`), `npm run test:e2e` (2 passed), and `npm run test:offline` (1 passed).

## In progress
- None (Phase 1 exit criteria met; ready for break/handover or Phase 2 kickoff).

## Next (max 5)
1. Review `docs/HANDOVER.md` when resuming after a break (or run `/resume-session`).
2. Start Phase 2 (Battle slice): Phaser Battle scene, DOM hand UI, damage preview, procedural modular chibi+body-horror renderer, and 6-creature starter box team select.
3. Run Interview Round 3 (Creatures and classes) using the 5 Inspiration Cards in `research/02-biopunk-megacity-catacombs.md`.

## Open questions for the user
- Say `go` when ready for the Phase 2 plan and Round 3 (Creatures and classes).

## How to run
- Dev server: `npm run dev`
- Production preview (PWA active): `npm run build && npm run preview`
- Checks (typecheck, lint, unit tests, data validation): `npm run check`
- Battle balance sim (`10,000` battles): `npm run sim:battle`
- E2E & Offline PWA tests (`BypassSandbox: true` on Windows): `npm run test:e2e`, `npm run test:offline`

## Known issues
- `git` is not on system PATH; invoked via `C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe`.
- Starter combat names/data (`src/data/combat/*.json`), `src/data/story/world.json`, and 3 keys in `src/data/meta.json` remain `[PLACEHOLDER]` until Round 3 and Round 10 canon locks.
