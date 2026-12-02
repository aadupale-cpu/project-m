# Project Menagerie — Session Handover & Engineering Memory

- **Last updated**: 2026-12-02
- **Phase**: Phase 1 complete (`canonVersion: 2`) — ready to start **Phase 2: Battle slice** and **Round 3: Creatures and classes**
- **Resume command**: Say `/resume-session` in any new chat (or read this file + `docs/PROJECT_STATE.md`).

---

## 1. Locked Creative Canon (`docs/STORY_BIBLE.md`, `canonVersion: 2`)
- **Round 1 (Vibe & Promise)**:
  - **Tone**: Mature (17+) grimdark dark fantasy sharply contrasted against a bright, cheerful surface.
  - **Visuals**: Cute, bright, rounded, bold-outlined flat-vector chibi base body types (`frames`) with 6 swappable modular part slots (`Crest`, `Eyes`, `Maw`, `Mantle`, `Limbs`, `Tail`). Heavy visual gore and body-horror parts (`2C`) rendered in the same crisp chibi grammar (`2F`).
  - **Pacing & Platform**: Straight-into-play brisk opening (`5D`); mobile-first short bursts & offline commute sessions (`4A&D`, portrait + landscape, desktop supported).
  - **IP & Boundaries**: No off-limits dark-fantasy themes, under strict guardrails: 100% original IP, zero third-party franchise terms (*Trench Crusade*, *Axie*, etc.), and zero real-world living religions or sacred figures.
- **Round 2 (World Premise)**:
  - **Era & Tech Paradigm**: Year **3337**. Civilization evolved through **biotechnology** (flesh-sculpting, living organs, wetware, grown organic architecture) instead of mechanical machines or steel cyberpunk.
  - **Geography & Scale**: A multi-tiered industrial-medieval megacity stacked endlessly over ancient catacombs, masked by bright pastel facades.
  - **Creature Origin**: Living war-homunculi / flesh-relics that **were once human**—bio-modified into bright chibi vessels accepting 6 swappable bio-parts.
  - **Society & Grafting**: Mandatory wartime conscription; every squad splices salvaged bio-parts to survive the attrition front.
  - **Central Catastrophe**: The awaited Messiah returned—not as humanity expected—shattering into living relics whose remains ignited endless biotech attrition wars (100% original fictional cosmology).
  - **Opening Hook (`5C` `[AGENT-CHOICE]`)**: After finding a courier's map with a sector violently cut out, the protagonist descends into the erased catacomb sector after dark to uncover the buried truth of the first human conversions.

---

## 2. Environment & Engineering Memory (Windows Workspace Lessons)
- **Git on Windows**: `git` is not in system `PATH`. Invoke GitHub Desktop's bundled binary with `BypassSandbox: true`:
  `& "C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe"`
- **Playwright (`test:e2e`, `test:offline`)**: Windows sandbox isolates localhost server ports (`http://127.0.0.1:4173`), causing Playwright's `webServer` probe to hang in sandboxed runs. Run `npm run test:e2e` and `npm run test:offline` with `BypassSandbox: true`, and always stop any lingering `vite preview` background daemon (`manage_task` `list` -> `kill`) before running Playwright.
- **Live User Preview**: Run `npm run build` sandboxed, then start ONLY `npm run preview` with `BypassSandbox: true` and `IsDaemon: true` so the user's browser can reach `http://127.0.0.1:4173/`.
- **Pinned Stack & Tooling Gotchas**:
  - `phaser@3.90.0` (Phaser 4 is latest on npm, keep 3.x), `idb@8.0.4`, `vite@8.4.1`, `vite-plugin-pwa@2.0.0`, `typescript@5.9.3` (kept `<6.1.0` for `typescript-eslint@8.74.0`), `vitest@5.1.2`, `@playwright/test@1.65.2`, `eslint@10.16.0`, `tsx@4.23.15`, `zod@4.6.7`, `@types/node@26.6.11`.
  - Vite 8 / Rolldown requires function syntax for `build.rollupOptions.output.manualChunks(id)`.
- **Performance & Code Quality Rules**:
  - Never use `structuredClone` inside hot `src/core/battle/` loops; manual `cloneBattleState` cut `10,000` battles from `64.62s` to `2.71s`.
  - ESLint enforces `<= 300` lines/file, `<= 60` lines/function, zero `any`, zero `!` non-null assertions, zero network APIs in `src/`, and pure deterministic `src/core/` (no `Math.random`, `Date.now`, `new Date()`, DOM, Phaser, or `idb`).

---

## 3. Architecture & Key Files
- `src/core/`: Pure deterministic game engine (`types.ts`, `rng.ts`, `strings.ts`, `eventBus.ts`, `saveSchema.ts`, `contentLoader.ts`, `genome.ts`, `battle/{constants,state,damage,status,passives,actions,engine,ai}.ts`).
- `src/data/`: Validated JSON content (`meta.json`, `strings/en.json`, `story/{.compiled,world.json}`, `combat/{classes,statuses,passives,cards,parts,frames}.json`, `combat/bundle.ts`).
- `src/game/`: Phaser 3 scenes (`createGame.ts`, `BootScene.ts`, `TitleScene.ts`, `creaturePreview.ts`).
- `src/ui/`: Mobile-first DOM overlays & PWA (`styles.css`, `titleOverlay.ts`, `settingsModal.ts`, `pwaUpdate.ts`).
- `src/save/`: Atomic IndexedDB saves & `.json` export/import (`db.ts`).
- `tools/`: `validate-data.ts` (Zod + ref checks), `sim-battle.ts`, `generate-icons.mjs`, and stubs `sim-gacha.ts`, `sim-economy.ts`.
- `research/`: `01-tonal-contrast-grimdark-worldbuilding.md`, `02-biopunk-megacity-catacombs.md`.

---

## 4. Verified Baseline & Commands
- `npm run check`: `tsc --noEmit`, `eslint .`, `vitest run` (`9` files, `21` tests), `validate:data` (`canonVersion=2`, `worldYear=3337`, `6` frames, `36` parts, `24` cards, `12` passives).
- `npm run sim:battle`: `10,000` battles in `~2.7s`, median `8` rounds (`IQR [7, 9]`), classes in `48.36–53.98%`, max part/card delta `+7.68` pts.
- `npm run build`: `16` precache entries (`~1211 KiB`, under `5 MB`).
- `npm run test:e2e` & `npm run test:offline` (`BypassSandbox: true`): desktop + phone portrait title checks & offline IndexedDB reload pass with zero external requests.

---

## 5. Next Up After Break
1. **Interview Round 3 (Creatures & classes)**: Lock the 6 biotech/body-horror class themes, design language, naming rules, and Legendary tier identity using Inspiration Cards from `research/02-biopunk-megacity-catacombs.md`.
2. **Phase 2 (Battle slice)**: Build `BattleScene` + DOM hand UI, Energy pips, melee/ranged targeting, damage preview, status badges, Easy/Normal/Hard AI selector, result screen, 6-creature starter box team select, and modular procedural creature renderer (playtest script A).
