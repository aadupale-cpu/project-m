# Project State

- Phase: 0 (complete — ready for Phase 1)
- canonVersion: 1
- Last session: 2026-12-02

## Done
- Unpacked 20 files from `GAME_BRIEF.md` and initialized Git (`main` branch via GitHub Desktop bundled `git.exe`).
- Installed pinned Phase 0 stack (`phaser@3.90.0`, `idb@8.0.4`, `vite@8.4.1`, `vite-plugin-pwa@2.0.0`, `typescript@5.9.3`, `vitest@5.1.2`, `@playwright/test@1.65.2`, `eslint@10.16.0`, `tsx@4.23.15`, `zod@4.6.7`, `@types/node@26.6.11`).
- Built pure `src/core` (`types.ts`, `strings.ts`, `eventBus.ts`, `saveSchema.ts`), IndexedDB atomic save/load + `.json` export/import (`src/save/db.ts`), Phaser 3 `BootScene` + `TitleScene`, mobile-first DOM UI, and Workbox offline PWA shell.
- Locked Round 1 canon (`canonVersion: 1`) in `docs/STORY_BIBLE.md` and `docs/INTERVIEW_LOG.md`: dark fantasy with heavy body horror/gore (`2C`) contrasted against bright, cutesy flat-vector modular chibi creatures (`2F`), brisk `5D` opening, mobile-first `4A&D` play.
- Wrote `research/01-tonal-contrast-grimdark-worldbuilding.md` (6 sources, Respect & IP checks, 5 Inspiration Cards).
- Compiled canon v1 (`src/data/story/.compiled`, `src/data/meta.json`, `src/data/strings/en.json`, `DEFAULT_CANON_VERSION = 1`) and added a playable cute-vs.-grim vector contrast proof on the Title screen (`src/game/creaturePreview.ts`).
- Verified `npm run check`, `npm run build` (`1210.89 KiB` precache), `npm run test:e2e`, and `npm run test:offline` all pass.

## In progress
- None (Phase 0 exit criteria met).

## Next (max 5)
1. Start Phase 1 (Core engine): seeded RNG streams, genome/stats, 3v3 headless battle engine, starter data (6 frames, 36 parts, 24 cards, 12 passives), and `sim:battle`.
2. Run Interview Round 2 (World premise) using the 5 Inspiration Cards from `research/01-tonal-contrast-grimdark-worldbuilding.md`.

## Open questions for the user
- Ready for Phase 1 plan + Interview Round 2 (World premise) when you say go.

## How to run
- Dev server: `npm run dev`
- Production preview (PWA active): `npm run build && npm run preview`
- Checks (typecheck, lint, unit tests, data validation): `npm run check`
- E2E tests: `npm run test:e2e`
- Offline PWA test: `npm run test:offline`

## Known issues
- `git` is not on system PATH; invoked via `C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe`.
- Three placeholder string keys (`app.title`, `app.subtitle`, `phase0.previewNotice`) are tracked in `src/data/meta.json` until Round 10 / story compile.
