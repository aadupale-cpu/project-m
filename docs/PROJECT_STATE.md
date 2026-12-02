# Project State

- Phase: 2 (complete — ready for Phase 3; quadruped 4-legged NeoPixel slice verified)
- canonVersion: 4
- Last session: 2026-12-02

## Done
- Locked **quadruped 4-legged horizontal bean-loaf anatomy** across `docs/ART_BIBLE.md`, `docs/STORY_BIBLE.md`, `src/creatures/beanParts.ts`, `src/game/battleVisuals.ts`, `src/game/TitleScene.ts`, and `assets/prompts/creature_redesign_manifest.json` (`npm run generate:manifest`).
- Shipped 6 quadruped `512x128` 4-pose NeoPixel creature sheets in `public/assets/processed/creatures/`:
  - **3 unique generated quadruped sheets**: `frame_bloom.png` (`Moss-Kin`), `frame_gale.png` (`Twitch-Pip`), and `frame_stone.png` (`Marrow-Cub`) showcased on `TitleScene`.
  - **3 temporary quadruped LUT variants** via `tools/recolor-quadruped.mjs`: `frame_tide.png` (`Brine-Tot`), `frame_ember.png` (`Fever-Pup`), and `frame_umbra.png` (`Hymn-Doll`) while `image-generator` hit HTTP 429 quota (`~3h32m` reset).
- Verified all Phase 2 & quadruped-redesign checks after final edits: `npm run check` (`11` test files, `29` tests passed in `907ms`; `68` strings, `3` placeholders, `canonVersion=4`), `npm run sim:battle` (`10,000` battles in `3.26s`, median `8` rounds, classes `48.36%–53.98%`), `npm run build` (`60` modules, `32` precache entries, `2145.01 KiB`, `dist/sw.js`), `npm run test:e2e` (`4 passed (1.1m)` — desktop `40.1s`, phone `15.2s` `>= 30` FPS), and `npm run test:offline` (`1 passed (12.7s)` zero external requests).

## In progress
- Live LAN preview server running on `http://192.168.1.236:4173/` (`http://localhost:4173/`) for iPad & desktop browser testing.

## Next (max 5)
1. Answer Interview **Round 4 (Protagonist and companions)** and **Round 5 (Conflict, factions, and summoning lore)** to start **Phase 3 (Summoning)**.
2. Regenerate unique quadruped sheets for `frame_tide` (`Brine-Tot`), `frame_ember` (`Fever-Pup`), and `frame_umbra` (`Hymn-Doll`) once the `image-generator` quota resets (~3h32m from 2026-12-02 14:05 UTC+7), and pack via `npm run pack:creature`.

## Open questions for the user
- Confirm how the quadruped bean-loaf creatures look on iPad (`http://192.168.1.236:4173/`).
- Proceed to **Phase 3 (Summoning)** & **Round 4 (Protagonist and companions)** now?

## How to run
- Dev server: `npm run dev`
- Production preview (PWA active): `npm run build && npm run preview` (LAN: `npx vite preview --host 0.0.0.0 --port 4173 --strictPort`)
- Quadruped tools: `npm run pack:creature`, `node tools/recolor-quadruped.mjs`, `npm run generate:manifest`, `npm run process:assets`
- Checks (typecheck, lint, unit tests, data validation): `npm run check`
- Battle balance sim (`10,000` battles): `npm run sim:battle`
- E2E & Offline PWA tests (`BypassSandbox: true` on Windows, stop preview daemon first): `npm run test:e2e`, `npm run test:offline`

## Known issues
- `image-generator` quota (`HTTP 429`) exhausted after `Moss-Kin` and `Twitch-Pip`; `frame_tide`, `frame_ember`, and `frame_umbra` use crisp temporary quadruped hue-shifted variants until quota resets (~3h32m).
- `git` is not on system PATH; invoked via `C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe`.
- Remaining `[PLACEHOLDER]` items: `src/data/combat/parts.json` (36 parts), `cards.json` (24 cards), `passives.json` (12 passives), `statuses.json` (7 statuses), `src/data/story/world.json`, and 3 keys in `src/data/meta.json` (`app.title`, `app.subtitle`, `phase0.previewNotice`).
