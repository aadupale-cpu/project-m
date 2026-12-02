# Project State

- Phase: 2 (complete — ready for Phase 3)
- canonVersion: 4
- Last session: 2026-12-02

## Done
- Locked **Round 3 (Creatures and classes)** via `[AGENT-CHOICE]` (`canonVersion: 4`) in `docs/STORY_BIBLE.md`, `docs/INTERVIEW_LOG.md`, and `docs/DECISIONS.md`: six organ castes (`Ichor`, `Pyre`, `Spore`, `Nerve`, `Marrow`, `Choir`), porcelain-plush chibi shells preserving a human vestige, clinical-folk compound names (`Brine-Tot`, `Fever-Pup`, `Moss-Kin`, `Twitch-Pip`, `Marrow-Cub`, `Hymn-Doll`), `Splinters of the Returned` legendaries, and `Eyes` as the emotional anchor slot.
- Wrote `research/03-modular-anatomy-creature-naming.md` (5 sources, Respect check, IP check, 5 Inspiration Cards feeding Rounds 4–5).
- Compiled `canonVersion: 4` into `src/data/story/creatures.json`, `src/data/story/.compiled`, `src/data/story/world.json`, `src/data/meta.json`, `src/core/saveSchema.ts`, `src/data/combat/classes.json`, `src/data/combat/frames.json`, and 12 lore strings (`<= 140` chars) in `src/data/strings/en.json`.
- Extended `tools/validate-data.ts` (`CreaturesLoreSchema` + `validateLoreKeys`) and added Team Select playable proof (`src/ui/teamSelect.ts`, `src/ui/styles.css`) showing organ castes and creature lore subtitles.
- Verified all Phase 2 exit criteria on `canonVersion: 4`: `npm run check` (`10` test files, `22` tests; `68` strings, `3` placeholders, `canonVersion=4`), `npm run sim:battle` (`10,000` battles in `3.88s`, median `8` rounds, classes `48.36%–53.98%`), `npm run build` (`25` precache entries, `1506.43 KiB`, `dist/sw.js`), `npm run test:e2e` (`4 passed (1.4m)` incl. phone `>= 30` FPS), and `npm run test:offline` (`1 passed (13.9s)` zero external requests).

## In progress
- Live `npm run preview` server running on `http://127.0.0.1:4173/` for browser playtesting.

## Next (max 5)
1. Answer Interview **Round 4 (Protagonist and companions)** and **Round 5 (Conflict, factions, and summoning lore)** (or say "surprise me").
2. Start **Phase 3 (Summoning)**: Starter/Standard/Featured/Part banners, pity counters, odds/history modal, skippable summon sequence, collection codex, duplicate-to-Echo conversion, star promotion, and `sim:gacha`.

## Open questions for the user
- Any edits or overrides to Round 3 `[AGENT-CHOICE]` creature/class canon (`Ichor`/`Pyre`/`Spore`/`Nerve`/`Marrow`/`Choir`, `Brine-Tot`/`Fever-Pup`/`Moss-Kin`/`Twitch-Pip`/`Marrow-Cub`/`Hymn-Doll`, `Eyes` anchor).
- Ready for Interview **Round 4 (Protagonist and companions)** for Phase 3.

## How to run
- Dev server: `npm run dev`
- Production preview (PWA active): `npm run build && npm run preview` (`http://127.0.0.1:4173/`)
- Asset processor: `npm run process:assets`
- Checks (typecheck, lint, unit tests, data validation): `npm run check`
- Battle balance sim (`10,000` battles): `npm run sim:battle`
- E2E & Offline PWA tests (`BypassSandbox: true` on Windows, stop `vite preview` daemon first): `npm run test:e2e`, `npm run test:offline`

## Known issues
- `git` is not on system PATH; invoked via `C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe`.
- Remaining `[PLACEHOLDER]` items: `src/data/combat/parts.json` (36 parts), `cards.json` (24 cards), `passives.json` (12 passives), `statuses.json` (7 statuses), `src/data/story/world.json`, and 3 keys in `src/data/meta.json` (`app.title`, `app.subtitle`, `phase0.previewNotice`).
