# Project Menagerie — Session Handover & Engineering Memory

- **Last updated**: 2026-12-02
- **Phase**: Phase 2 complete (`canonVersion: 4`) — ready for Phase 3 (Summoning) + Rounds 4 & 5
- **Resume command**: Say `/resume-session` in any new chat (or read this file + `docs/PROJECT_STATE.md`).

---

## 1. Locked Creative Canon (`docs/STORY_BIBLE.md`, `canonVersion: 4`)
- **Round 1 (Vibe & Promise + 2.5D HD-2D Art Update)**:
  - **Tone**: Mature (17+) grimdark dark fantasy sharply contrasted against a bright, sunlit surface.
  - **Visuals**: 2.5D HD-2D neo-pixel art (`docs/ART_BIBLE.md`) — `2:1` isometric elevated stone/moss/water diorama arenas with volumetric sunbeams, paired with `3/4` isometric chunky rounded chibi base body types (`frames`) and 6 swappable modular part slots (`Crest`, `Eyes`, `Maw`, `Mantle`, `Limbs`, `Tail`), including heavy body-horror parts (`2C`) in crisp sel-out pixel grammar.
  - **Pacing & Platform**: Straight-into-play brisk opening (`5D`); mobile-first short bursts & offline commute sessions (`4A&D`, portrait + landscape, desktop supported).
  - **IP & Boundaries**: No off-limits dark-fantasy themes, under strict guardrails: 100% original IP, zero third-party franchise terms (*Trench Crusade*, *Axie*, etc.), and zero real-world living religions or sacred figures.
- **Round 2 (World Premise)**:
  - **Era & Tech Paradigm**: Year **3337**. Civilization evolved through **biotechnology** (flesh-sculpting, living organs, wetware, grown organic architecture) instead of mechanical machines or steel cyberpunk.
  - **Geography & Scale**: A multi-tiered industrial-medieval megacity stacked endlessly over ancient catacombs, masked by bright pastel facades.
  - **Creature Origin**: Living war-homunculi / flesh-relics that **were once human**—bio-modified into bright chibi vessels accepting 6 swappable bio-parts.
  - **Society & Grafting**: Mandatory wartime conscription; every squad splices salvaged bio-parts to survive the attrition front.
  - **Central Catastrophe**: The awaited Messiah returned—not as humanity expected—shattering into living relics whose remains ignited endless biotech attrition wars (100% original fictional cosmology).
  - **Opening Hook (`5C` `[AGENT-CHOICE]`)**: After finding a courier's map with a sector violently cut out, the protagonist descends into the erased catacomb sector after dark to uncover the buried truth of the first human conversions.
- **Round 3 (Creatures & Classes `[AGENT-CHOICE]`)**:
  - **Six Organ-Class Castes**: **Ichor** (`tide`), **Pyre** (`ember`), **Spore** (`bloom`), **Nerve** (`gale`), **Marrow** (`stone`), **Choir** (`umbra`).
  - **Design & Naming**: Porcelain-plush `3/4` isometric chibi shells with one human vestige, escalations from catacomb bone-sutures (`Common`) to spire-porcelain relic-flesh (`Legendary`), named as clinical-folk compounds (`Brine-Tot`, `Fever-Pup`, `Moss-Kin`, `Twitch-Pip`, `Marrow-Cub`, `Hymn-Doll`).
  - **Legendaries & Anchor (`Eyes`)**: Legendaries are **Splinters of the Returned**; the `Eyes` slot anchors humanity and wounded emotion. Wild vessels scavenge trench bone/flora; Summoned vessels reconstitute from Echo-marrow at shrines.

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
- `src/data/`: Validated JSON content (`meta.json`, `strings/en.json`, `story/{.compiled,world.json,creatures.json}`, `combat/{classes,statuses,passives,cards,parts,frames}.json`, `combat/bundle.ts`).
- `src/creatures/`: Modular bean-silhouette NeoPixel schema (`schema.ts` — facing z-orders, pivots, elemental palette LUTs), parts (`beanParts.ts`), and 4-pose sheet + normal-map assembler (`assembler.ts`).
- `src/rendering/`: WebGL `HD2DLitSpritePipeline` (`litSpritePipeline.ts`), pure damped spring & shadow projection math (`springPhysics.ts`, `isoMath.ts`), and elemental pixel bursts (`billboardUnit.ts`).
- `src/animation/`: 4-column horizontal sheet slicer (`sliceMath.ts`, `sheetImporter.ts`) and combat hop/attack/cast/recoil state machine (`combatAnimator.ts`).
- `src/game/`: Phaser 3 scenes & 2.5D pixel rendering (`createGame.ts`, `BootScene.ts`, `TitleScene.ts`, `BattleScene.ts`, `arenaBackdrop.ts`, `battleVisuals.ts`, `isoArena.ts`, `pixelDraw.ts`, `creatureParts.ts`, `creatureRenderer.ts`).
- `src/ui/`: Mobile-first DOM overlays & PWA (`styles.css`, `titleOverlay.ts`, `teamSelect.ts`, `battleHud.ts`, `battleResult.ts`, `battleController.ts`, `settingsModal.ts`, `pwaUpdate.ts`).
- `src/save/`: Atomic IndexedDB saves & `.json` export/import (`db.ts`).
- `tools/`: `pack-creature-sheet.mjs` + `pack-creature-sheet.d.mts` (`512x128` 4-pose sheet packer), `recolor-quadruped.mjs` (HSV hue-shift LUT tool), `generate-redesign-manifest.ts` (`assets/prompts/creature_redesign_manifest.json`), `process-assets.mjs` + `process-assets.d.mts`, `validate-data.ts`, `sim-battle.ts`, `generate-icons.mjs`, and stubs `sim-gacha.ts`, `sim-economy.ts`.
- `assets/raw/` -> `public/assets/processed/`: Generated `arenas/verdant_ruin_arena.jpg` (`1280x720`), 6 quadruped `creatures/frame_*.png` (`frame_bloom`, `frame_gale`, `frame_stone` unique + temporary LUT variants `frame_tide`, `frame_ember`, `frame_umbra` pending quota reset), and `tiles/sprite_00..07.png` + `atlas.json`.
- `research/`: `01-tonal-contrast-grimdark-worldbuilding.md`, `02-biopunk-megacity-catacombs.md`, `03-modular-anatomy-creature-naming.md`.

---

## 4. Verified Baseline & Commands
- `npm run check`: `tsc --noEmit`, `eslint .`, `vitest run` (`11` files, `29` tests), `validate:data` (`68` strings, `3` placeholders, `canonVersion=4`, `worldYear=3337`, `6` frames, `36` parts, `24` cards, `12` passives).
- `npm run sim:battle`: `10,000` battles in `3.26s`, median `8` rounds (`IQR [7, 9]`), classes in `48.36–53.98%`, max part/card delta `57.68%` (`+7.68` pts).
- `npm run build`: `32` precache entries (`2145.01 KiB`, under `5 MB`, `dist/sw.js`).
- `npm run test:e2e` (`BypassSandbox: true`): `4 passed (1.1m)` — Playtest Script A desktop `1280x720` (`40.1s`) + phone `390x844` (`15.2s`, `>= 30` FPS) + title desktop (`3.3s`) + phone (`822ms`).
- `npm run test:offline` (`BypassSandbox: true`): `1 passed (12.7s)` — offline load, full round battle, IndexedDB save, and offline reload with zero external requests.

---

## 5. Next Up After Break
1. **Interview Round 4 (Protagonist & companions)** & **Round 5 (Conflict, factions & summoning lore)** using Inspiration Cards from `research/03-modular-anatomy-creature-naming.md`.
2. **Phase 3 (Summoning)**: Build Starter/Standard/Featured/Part banners, pity counters, odds/history modal, skippable summon sequence, collection codex, Echo conversion, star promotion, and `sim:gacha`.
3. Regenerate unique quadruped art for `frame_tide`, `frame_ember`, and `frame_umbra` once `image-generator` quota resets (~3h32m from 2026-12-02 14:05 UTC+7).
