# Project Menagerie

## Overview

**Project Menagerie** is an offline, single-player creature-collecting game with three distinct parts:
- **Open world** for exploration and story
- **3v3 turn-based team battler** where creatures are assembled from swappable parts and cards
- **In-game summoning (gacha) system** that runs on earned currency only

The game is 100% offline, works in airplane mode, and makes zero network requests at runtime. It installs as a PWA and bundles every asset locally.

### Key Principles (Non-Negotiable)
1. **Offline**: Zero network requests at runtime; no CDN scripts/fonts, analytics, APIs, accounts, or servers
2. **No blockchain/crypto/NFTs/wallets/tokens/marketplaces/play-to-earn**
3. **Summoning uses earned in-game currency only**: No real-money purchases, ads, or real-clock timers. Drop rates and pity counters are shown in-game.
4. **Original IP only**: Genre mechanics are fair use; no existing franchise IP (no Pokemon, Axie Infinity, etc.)
5. **Deterministic core**: Game logic lives in pure TypeScript/Godot C# with seeded PRNG. No `Math.random()`, no `Date.Time.Now`, no DOM/Phaser imports in core logic.
6. **Data-driven content**: Creatures, parts, cards, banners, items, quests, dialogue, and maps are validated data files, not code.
7. **Canon discipline**: Story content comes only from locked `docs/STORY_BIBLE.md`. Single source of truth for story.

### Game Specifications

| Aspect | Details |
|--------|---------|
| **Genre** | Creature-collecting RPG / tactical battler |
| **Platform** | Offline PWA / Android wrapper |
| **Rating** | Mature (17+) dark fantasy |
| **Core Loop** | Explore world → Summon creatures → Battle with 3v3 squad → Breed new creatures → Collect resources → Summon again |
| **Save System** | Checksummed atomic saves in `user://`; export/import offline |
| **Bundle Size** | Target: under 5 MB first-load |
| **FPS Target** | 30+ fps on mid-range phone profile |
| **Offline Verification** | All RNG streams serialized; same seed = identical battle logs |

### Phases Overview

The game is developed in 10 phases, each ending with a playable build and canon decisions locked via interview rounds.

| Phase | Scope | Interview Round | Status |
|-------|-------|----------------|--------|
| **Phase 0** | Foundation, docs, scripts, offline PWA scaffold | Round 1 | DONE (Legacy PWA archived in `src/`) |
| **Phase 1** | Deterministic core, PRNG, genome, 3v3 battle engine, `sim:battle` (10k battles) | Round 2 | DONE (Ported to pure C# in `godot/Core/` & `godot/Tests/`) |
| **Phase 2** | Playable 3v3 battle slice, 3D diorama arena, quadruped rigs, UI, saves | Round 3 | DONE (Ported to **Godot 4.7.2 Mono (.NET 10 / C#)** in `godot/`) |
| **Phase 3** | **Summoning System** (banners, gacha UI, pity counters, collection codex, `sim:gacha` 1M-pull verification) | Rounds 4 & 5 | **COMPLETE** — See below |
| **Phase 4** | **Open World MVP** (Region 1 hub/route/trial, roaming creatures, taming, shrine, 3 save slots + autosave, mapgen/validator) | Round 6 | Pending |
| **Phase 5** | **Story Slice** (Quest engine, flags/counters, dialogue graphs, Chapter 1 start-to-boss, `/story-compile`) | Round 7 | Pending |
| **Phase 6** | **Progression & Economy** (XP/leveling, stars, Refit Bench, Breeding/Egg hatching by steps, shops, gathering, `sim:economy`) | Round 8 | Pending |
| **Phase 7** | **Content Expansion** (Regions 2–N, remaining chapters, side quests, endgame) | Round 9 | Pending |
| **Phase 8** | **Polish & Ship** (Synthesized audio, tutorial, accessibility, settings, localization, save export/import, credits, release build) | Round 10 | Pending |

### Phase 3 Complete — Summoning System ✅

**Status**: All exit criteria verified and committed.

#### SummonEngine (`godot/Core/SummonEngine.cs`)
Pure deterministic C# summoning engine with:
- **4 Banner Types**: Starter (memory), Standard (land energy), Featured (Echo-marrow bargains), Part (starlight cycles)
- **Rarity Tiers**: Common / Rare / Legendary
- **Pity System**: Soft pity at 10 consecutive non-rare summons (rare chance increases linearly); Hard pity at 80 summons (legendary guaranteed)
- **Featured Guarantee**: 50/50 chance featured unit on Rare/Legendary pull on Featured/Part banners
- **Echo Duplicate Conversion**: Duplicates convert to Echo currency (Common: 25, Rare: 75, Legendary: 200)
- **`sim:gacha` 1M-pull verification**: Passes within ±0.15% tolerance of expected rates (Common: ~65%, Rare: ~20%, Legendary: ~15%, Featured: ~33% of legendaries)
- **Seeded RngStream**: Same seed = identical results; state persisted in `user://slot_0.json` save

#### `summon.json` (`godot/Data/`)
4 banner configurations with:
- Source lore (memory/land energy/bargain/starlight)
- Rare/legendary probabilities
- Pity thresholds (10 soft / 80 hard)
- Echo conversion rates on duplicate
- `sim:gacha` verification tolerances

#### `SummonBanner.tscn` + `SummonBanner.cs` (Godot UI)
Canvas/popup with:
- Summon cost display (Echo)
- Pity counter (soft 10/hard 80)
- History panel (last summons)
- Spend confirmation dialog
- Skippable summon animation pathway into `ModularCreature3D.tscn`
- Browse button to Collection Codex

#### Collection Codex (`godot/Data/codex.json`)
- Creature entries per type (Ichor/Pyre/Spore/Nerve/Marrow/Choir) and rarity
- Owned/unowned filtering
- Echo conversion rates
- Browse UI integrated into game

### Canon Research (Rounds 1–8 Locked)

All story canon is locked in `docs/STORY_BIBLE.md` (canonVersion: 8). Decisions were made through 8 interview rounds with the creative director.

| Round | Topic | Decision (canonVersion 8) |
|-------|-------|---------------------------|
| **1** | Vibe & promise | Dark fantasy + bright cutesy contrast, Mature 17+, mobile-first brisk pacing |
| **2** | World premise | Year 3337 biotech megacity-catacombs, once-human war-homunculi, mandatory wartime grafting |
| **3** | Creatures & classes | 6 organ-class castes (Ichor/Pyre/Spore/Nerve/Marrow/Choir), porcelain-plush chibi with human vestiges |
| **4** | Protagonist & companions | Fully custom exiled protagonist; companions Rival + Scholar-Healer + Trickster (all attractive females, romance threads); dialogue agency = flag-setting choices; probe = demand truth about mentor |
| **5** | Conflict, factions, summoning | Antagonist = The Taint (force of nature, causes barrenness/aggression/violence); Factions = Graft-Surgeon Guild + Warden Order + Echo-Scholars + Catacomb Scavengers; Summoning = four shrine sources (memory, land energy, Echo-marrow bargains, starlight), earned-currency-only, Starter/Standard/Featured/Part banners with drop rates + pity counters; Stakes = local-to-world AND personal-to-world; Probe = expose Echo-Scholars (confrontational, transparency-over-utility) |
| **6** | Regions & world exploration | 9 biomes (Desert/Tundra/Swamp/Fungal Caverns/Lava Flats/Sunken City/Emerald Jungle/Crystal Mesa/Mist Shrouds) each populated by all 6 creature types; mobile Caravan home base with weekly trade routes; no region gating at start — all regions accessible if player can reach them; abilities (swim/climb/glide) open shortcuts/secrets but don't block progression; both hidden region + per-region secrets; ancient 3337 ruins appear as modern buildings; all 9 biomes contain creature type habitats adapted to local conditions |
| **7** | Chapters and set pieces | **12 chapters**; Boss style = Titan creatures + Moral dilemmas; Twists = Multiple smaller reveals; Set pieces = Festival and Pilgrimage; Probe = A hidden truth recontextualizing earlier events |
| **8** | Economy & progression | Pending — Round 8 interview needed to lock canon for Phase 4 (Open World MVP economy, progression tuning) |

### References and Inspirations

**Mechanics & Themes (100% original IP, borrowed themes only):**
- *Trench Crusade*: Multi-century stalemated attrition war, grim zealotry, morally grey desperate factions, gruesome sanctity, and body horror. Themes only; zero copied names, factions, art, or real-world religious lore.
- Part-based chibi vector battlers: Distinct base body types, 6 swappable visual/card parts, and bright cutesy palettes. 100% original creatures, parts, cards, and lore.

**World & Lore (100% original fictional cosmology):**
- Year 3337 biotechnology, once-human modular war-homunculi, mandatory wartime grafting, returned-Messiah relic war — 100% original fictional cosmology; no real-world sacred figures.
- Biotech contagion (The Taint) spreading from catacombs, mutating vessels into sterile/hyper-aggressive/violent forms. Not a person but a systemic pressure.

### Call for Graphic Designer Contributors

We are actively seeking **graphic designer contributors** to help with the following asset categories:

#### Urgently Needed
1. **Summon Banner Art** — 4 banner designs (Starter/Standard/Featured/Part) with Rare Shiny palette variants. Must follow the existing neo-pixel art grammar (2:1 isometric elevated stone/moss/water diorama tiers, warm volumetric sunbeams, 3/4 isometric chunky rounded chibi base body types). Each banner should visually communicate its rarity tier and featured emphasis.

2. **Collection Codex Illustrations** — Creature showcase art for each of the 6 creature types (Ichor/Pyre/Spore/Nerve/Marrow/Choir) at Common/Rare/Legendary rarity, plus Echo conversion icons.

3. **Pity Counter Visuals** — Art for soft pity (10 summons) and hard pity (80 summons) indicators in the summon UI.

4. **Festival/Pilgrimage Event Assets** — Seasonal event decorations, banners, and special UI elements for the Festival and Pilgrimage set pieces locked in Round 7.

5. **Titan Creature Designs** — Concept art for the 12 chapter boss titan creatures, including moral dilemma visual options (choices that affect story outcomes during battle).

#### Style Guidelines
- **Art Style**: 2.5D HD-2D neo-pixel art (consistent with `docs/ART_BIBLE.md`)
- **Color Palette**: Warm volumetric sunbeams, pastel facades masking war-scarred tiers, contrasting bright neo-pixel grammar for body-horror parts
- **Resolution**: All assets designed at 1× scale; upscaled to 4× pixel_style with `.tres` path remapping and MD5 uniqueness verification (using `tools/generate-pixel-style-assets.mjs`)
- **Technical**: 100% original IP; no existing franchise characters, names, or art. All assets must pass alpha-silhouette uniqueness enforcement.
- **Pipeline**: Assets generated via `tools/generate-pixel-style-assets.mjs` → 4× nearest-neighbor upscale → `.tres` path remapping → MD5 verification → imported into Godot 4.7.2 Mono

#### How to Contribute
1. Review `docs/ART_BIBLE.md` for the complete visual style guide
2. Review existing assets in `godot/Assets/` and `godot/Data/pixel_style/` for grammar consistency
3. Generate assets using `tools/generate-pixel-style-assets.mjs` or create manually following the style guide
4. Submit a pull request to the `feat/hd2d-sprite-parts` branch on GitHub
5. All contributors will be credited in `CREDITS.md` and the game's in-game codex

**Contact**: Reach out via the GitHub repository discussion or the project's communication channel. Questions about style or technical constraints are welcome before submitting work.

### Quick Start

```bash
# Clone the repository
git clone https://github.com/aadupale-cpu/project-m.git
cd project-m

# Phase 0-2: Legacy web prototype (archived)
# cd src/ && npm run check && npm run build && npm run preview

# Phase 3+: Godot 4.7.2 C# offline build
# Export Godot SHARP NuGet packages to godot/nuget.config
# dotnet restore godot/ProjectMenagerie.csproj
# dotnet build godot/ProjectMenagerie.csproj -c Debug
# Godot_v4.7.2-stable_mono_win64_console.exe --path godot --headless --import
# dotnet run --project godot/Tests/MenagerieTests.csproj -c Release

# Launch the game
# Godot_v4.7.2-stable_mono_win64.exe --path godot
```

### Contact and Handoff
- **Repository**: `https://github.com/aadupale-cpu/project-m` (branch `feat/hd2d-sprite-parts`)
- **Canon Version**: 8 (all 8 interview rounds locked in `docs/STORY_BIBLE.md`)
- **Current Phase**: Phase 3 Complete — Summoning System implemented; ready for Phase 4 Open World MVP
- **Next Interview**: Round 8 (Economy and Progression) to lock canon for Phase 4

---
*This project was built with 100% offline, deterministic, data-driven principles. No network requests, no blockchain, no crypto, no real-money purchases, no ads, and no real-clock timers make this a fully offline experience that works in airplane mode after first load.*
