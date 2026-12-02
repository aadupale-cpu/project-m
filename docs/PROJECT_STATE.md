# Project State

- Phase: 2 (complete — ready for Phase 3; 2.5D NeoPixel pipeline refactor verified)
- canonVersion: 4
- Last session: 2026-12-02

## Done
- Locked **Round 3 (Creatures and classes)** via `[AGENT-CHOICE]` (`canonVersion: 4`) in `docs/STORY_BIBLE.md`, `docs/INTERVIEW_LOG.md`, and `docs/DECISIONS.md`: six organ castes (`Ichor`, `Pyre`, `Spore`, `Nerve`, `Marrow`, `Choir`), porcelain-plush chibi shells preserving a human vestige, clinical-folk compound names (`Brine-Tot`, `Fever-Pup`, `Moss-Kin`, `Twitch-Pip`, `Marrow-Cub`, `Hymn-Doll`), `Splinters of the Returned` legendaries, and `Eyes` as the emotional anchor slot.
- Refactored creature art & rendering architecture into `src/creatures/` (`schema.ts`, `beanParts.ts`, `assembler.ts`), `src/rendering/` (`litSpritePipeline.ts`, `springPhysics.ts`, `billboardUnit.ts`, `isoMath.ts`), `src/animation/` (`sliceMath.ts`, `sheetImporter.ts`, `combatAnimator.ts`), wired into `BootScene.ts`, `createGame.ts`, `TitleScene.ts`, `BattleScene.ts`, `battleVisuals.ts`, `creatureRenderer.ts`, and `isoArena.ts`:
  - `base_body` + 6 modular parts (`crest`, `eyes`, `maw`, `mantle`, `limbs`, `tail`) with `IsoFacing` z-depth sorting, shared pivots, and 6 elemental Bayer-dithered palette LUTs.
  - Custom WebGL `HD2DLitSpritePipeline` (`SinglePipeline`) adding top-left warm golden rim-lighting & cool lower-right depth bounce over `NEAREST`-filtered strips + Canvas fallback.
  - Damped spring physics (`scaleX`/`scaleY`), real-time projected ground shadows across uneven tiles/steps, and `idle` / `ready` / `hop_move` / `attack` / `cast` / `hit_recoil` / `ko` transitions with elemental pixel bursts.
- Generated `assets/prompts/creature_redesign_manifest.json` via `tools/generate-redesign-manifest.ts` (`npm run generate:manifest`) covering all `6` frames and `36` parts at `128x128` per frame / `512x128` 4-pose strips with normal-map baking enabled and zero third-party IP terms.
- Verified after final edits: `npm run check` (`11` unit test files, `28` tests passed; `68` strings, `3` placeholders, `canonVersion=4`), `npm run sim:battle` (`10,000` battles in `2.81s`, median `8` rounds, classes `48.36%–53.98%`), `npm run build` (`59` modules, `25` precache entries, `1517.44 KiB`), `npm run test:e2e` (`4 passed (1.3m)` incl. desktop `57.5s` & phone `16.3s` `>= 30` FPS), and `npm run test:offline` (`1 passed (9.8s)` zero external requests).

## In progress
- Live LAN preview server running on `http://192.168.1.236:4173/` (`http://localhost:4173/`) for iPad & desktop browser testing.

## Next (max 5)
1. Answer Interview **Round 4 (Protagonist and companions)** and **Round 5 (Conflict, factions, and summoning lore)** (or say "surprise me").
2. Start **Phase 3 (Summoning)**: Starter/Standard/Featured/Part banners, pity counters, odds/history modal, skippable summon sequence, collection codex, duplicate-to-Echo conversion, star promotion, and `sim:gacha`.

## Open questions for the user
- Confirm how the refactored 2.5D NeoPixel bean sprites, spring physics, and stepped diorama look on iPad (`http://192.168.1.236:4173/`).
- Ready for Interview **Round 4 (Protagonist and companions)** for Phase 3.

## How to run
- Dev server: `npm run dev`
- Production preview (PWA active): `npm run build && npm run preview` (LAN: `npx vite preview --host 0.0.0.0 --port 4173 --strictPort`)
- Manifest generator: `npm run generate:manifest`
- Asset processor: `npm run process:assets`
- Checks (typecheck, lint, unit tests, data validation): `npm run check`
- Battle balance sim (`10,000` battles): `npm run sim:battle`
- E2E & Offline PWA tests (`BypassSandbox: true` on Windows, stop preview daemon first): `npm run test:e2e`, `npm run test:offline`

## Known issues
- `git` is not on system PATH; invoked via `C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe`.
- Remaining `[PLACEHOLDER]` items: `src/data/combat/parts.json` (36 parts), `cards.json` (24 cards), `passives.json` (12 passives), `statuses.json` (7 statuses), `src/data/story/world.json`, and 3 keys in `src/data/meta.json` (`app.title`, `app.subtitle`, `phase0.previewNotice`).
