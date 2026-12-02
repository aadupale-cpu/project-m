# Project State

- Phase: 0 (build verified; awaiting Round 1 Canon Lock and /phase-report)
- canonVersion: 0
- Last session: 2026-12-02

## Done
- Unpacked 20 files from `GAME_BRIEF.md` and initialized Git (`main` branch via GitHub Desktop bundled `git.exe`).
- Installed pinned Phase 0 stack (`phaser@3.90.0`, `idb@8.0.4`, `vite@8.4.1`, `vite-plugin-pwa@2.0.0`, `typescript@5.9.3`, `vitest@5.1.2`, `@playwright/test@1.65.2`, `eslint@10.16.0`, `tsx@4.23.15`, `zod@4.6.7`, `@types/node@26.6.11`).
- Built pure `src/core` (`types.ts`, `strings.ts`, `eventBus.ts`, `saveSchema.ts`) with ESLint purity rules banning `Math.random`, `Date.now`, DOM, and network APIs.
- Built IndexedDB atomic save/load + JSON export/import (`src/save/db.ts`), Phaser 3 `BootScene` + `TitleScene` with procedural flat-vector chibi creature previews, mobile-first DOM UI + accessibility toggles, and Workbox PWA offline precache + update prompt.
- Verified `npm run check`, `npm run build`, `npm run test:e2e`, `npm run test:offline`, and `sim:*` placeholders.

## In progress
- Round 1 Canon Card awaiting user Lock, Edit, or Park.

## Next (max 5)
1. Lock Round 1 Canon Card into `docs/STORY_BIBLE.md` (`canonVersion: 1`) and `docs/INTERVIEW_LOG.md`.
2. Run `/research-note` on Round 1 visual/narrative inspirations and `/phase-report` for Phase 0.
3. Start Phase 1 (Core engine): seeded RNG streams, genome/stats, headless 3v3 battle engine, starter data, and `sim:battle`.
4. Run Interview Round 2 (World premise).

## Open questions for the user
- Lock, Edit, or Park the Round 1 Canon Card.
- Optional: add Git to system PATH if you want `git` available directly without invoking GitHub Desktop's bundled binary.

## How to run
- Dev server: `npm run dev`
- Production preview (PWA active): `npm run build && npm run preview`
- Checks (typecheck, lint, unit tests, data validation): `npm run check`
- E2E tests: `npm run test:e2e`
- Offline PWA test: `npm run test:offline`

## Known issues
- `git` is not on system PATH; currently invoked via `C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe`.
- Three placeholder string keys (`app.title`, `app.subtitle`, `phase0.previewNotice`) are tracked in `src/data/meta.json` until Round 10 / story compile.
