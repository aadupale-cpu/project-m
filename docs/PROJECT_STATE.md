# Project State

- Phase: 3 (complete — ported to **Godot 4.7.2 Mono (.NET 10 / C#)**; 9-class / 54-archetype / Rare-Shiny expansion verified; canon Rounds 1–8 locked; ready for Phase 4 Open World MVP on Godot 4)
- canonVersion: 8
- Last session: 2026-12-02
- Portrait mode: Android phone first layout (portrait orientation, 1080×1920 safe area, touch targets ≥48dp); Online mode optional for LAN/local features; UI scaling: Viewport {2:1} isometric diorama scaled to portrait safe area; HUD elements repositioned for vertical play

## Done
- **Ported Project Menagerie to Godot 4.7.2 Mono (.NET 10 / C#)** in `godot/` (user-approved stack switch; legacy Phase 0–2 Phaser 3 Web PWA remains intact in `src/` as reference archive):
  - **100% offline C# project**: `godot/nuget.config` (local bundled `GodotSharp/Tools/nupkgs`), `godot/ProjectMenagerie.csproj` (`Godot.NET.Sdk/4.7.2`, `net10.0`), `godot/project.godot` (`default_texture_filter=0`, `1280x720`).
  - **Pure deterministic C# core (`godot/Core/`)**: `RngStream`, `Models`, `ContentRegistry`, `GenomeModel`, `SaveSystem`, `BattleState`, `BattleDamage`, `BattleStatus`, `BattleEngine`, `BattleAi` (zero `Godot` imports, zero `System.Random`, zero `DateTime.Now`).
  - **5 custom HD-2D shaders (`godot/Shaders/`)**: `water_flow.gdshader`, `bio_pulse.gdshader`, `foliage_sway.gdshader`, `sunbeam.gdshader`, and `creature_billboard.gdshader` (Y-billboard, `filter_nearest`, warm rim lighting, hit flash, alpha scissor).
  - **Living 3D Biopunk Trench-Bastion Diorama (`godot/Game/BiopunkDioramaArena.cs`, `PixelTextureFactory.cs`)**: multi-tiered 7×5 floating stone bastion, ossified bone-rib archway, pulsing crimson-sinew pillars, 4 flickering brass reliquary lanterns (`OmniLight3D`), animated water pool & waterfall with splash `GpuParticles3D`, swaying mossy foliage, volumetric sunbeams, drifting dust motes, ACES + Bloom + tilt-shift `CameraAttributesPractical` DoF, smooth camera presets, and glowing 3D tactical grid tiles.
  - **Animated 6-Part Modular Quadruped Rigs (`godot/Game/QuadrupedPartArt.cs`, `ModularCreatureRig3D.cs`)**: `SubViewport` 160×160 layered quadruped puppet (`BaseBody`, 4 `Leg`s, `Tail`, `Mantle`, `Crest`, 5-expression `Eyes`, `Maw`) with continuous breathing/blinking/tail-wag/leg-stride, damped spring physics, parabolic hop attacks/casts, pixel particle bursts, 3D HP/Shield bars, Last Stand aura, clickable `Area3D`, plus live toggle to `512x128` HD Sheet mode.
  - **Complete Playable Loop (`godot/Game/MainController.cs`, `UiHelper.cs`, `godot/Scenes/Main.tscn`)**: Title Screen → 3v3 Team Select → Battle HUD (damage preview, Undo, Resolve, Speed `1x/2x/3x`, Grid toggle, Camera preset toggle, `HD Sheet` / `6-Part Rig` toggle) → Result modal + checksummed `user://slot_0.json` save.
- **Quadruped 4-legged NeoPixel assets synced** (`godot/Assets/Creatures/` & `public/assets/processed/creatures/`):
  - **3 unique generated quadruped sheets**: `frame_bloom.png` (`Moss-Kin`), `frame_gale.png` (`Twitch-Pip`), `frame_stone.png` (`Marrow-Cub`).
  - **3 temporary quadruped LUT variants** via `tools/recolor-quadruped.mjs`: `frame_tide.png` (`Brine-Tot`), `frame_ember.png` (`Fever-Pup`), `frame_umbra.png` (`Hymn-Doll`) pending `image-generator` HTTP 429 quota reset.
- **Prompt 1 2.5D/3D Modular Rigging Architecture (`godot/Core/`, `godot/Scripts/Resources/`, `godot/Shaders/`, `godot/Scenes/creatures/`)**:
  - `ModularRigModel.cs`: pure C# `ClassCatalog` expanded to **9 classes** (6 Basic + 3 Rare: Class_07 Cyber, Class_08 Nox, Class_09 Lux) with 5-stop color ramps, Rare Shiny hex colors, directional multiplier matrix, + `BodySocketCatalog` (`body_01..body_23` calibrated 3D `Marker3D` socket configs) + `BasicClassIndexForParts()` (Class_07→1, 08→2, 09→3).
  - `[GlobalClass]` Resource schemas: `CreatureClassData.cs` (added `Name`, `IsRareClass`, `PaletteVariant`, Rare Shiny color exports; `FromSpec()` sets `PaletteVariant = 1` for `ClassType.Rare`), `PartData.cs`, `SocketTransformData.cs`, `BodyData.cs`, `CreatureGenomeResource.cs`.
  - **modular_part_spatial.gdshader**: Rare Shiny support — `use_shiny_palette` bool uniform + `outline_color_shiny`/`shadow_color_shiny`/`primary_color_shiny`/`highlight_color_shiny`/`belly_color_shiny`/`secondary_color_shiny` color uniforms; `remap_luma(luma, shiny)`; fragment call sites use shiny palette when `use_shiny_palette` is true.
  - `ModularCreature3D.tscn` + `ModularCreature3D.cs` + `PlaceholderPartTextures.cs` + `RigOrbitVerification.tscn`: `Node3D` + `BodyVisual` + 6 `Marker3D` sockets (`SocketBack`, `SocketTail`, `SocketEars`, `SocketHorn`, `SocketEyes`, `SocketMouth`) verified headless across all 23 bodies, 4 orbit/tilt camera angles, and 3 billboard modes.
  - `ModularCreature3D.SetPaletteUniforms()` now wires `use_shiny_palette` + all `_shiny` color uniforms from `CreatureClassData` to every `ShaderMaterial`, enabling Rare Shiny palettes per material.
- **Prompt 2 23 Unique Bodies & 216 Distinct Part Varieties (`tools/godot-art/`, `tools/generate-godot-parts.mjs`, `godot/Assets/`, `godot/Data/`)**:
  - Generated **23 unique `64x48` body PNGs** (`godot/Assets/bodies/body_01.png`..`body_23.png`) + **23 calibrated `BodyData` `.tres`** (`godot/Data/bodies/body_01.tres`..`body_23.tres`) with varying silhouettes, legs, postures, and surface textures (smooth, tufted, plated, finned, segmented, rounded).
  - Generated **216 structurally distinct part PNGs** (`godot/Assets/parts/{eyes,ears,mouth,horn,back,tail}/`, 6 classes × 6 varieties = 36 per slot) + **216 `PartData` `.tres`** (`godot/Data/parts/{slot}/`) with strict anti-recolor enforcement (every body and every part within a slot has both a unique SHA-256/MD5 hash AND a unique alpha-silhouette hash).
  - **pixel_style 4x upscaled assets** (`godot/Assets/pixel_style/` + `godot/Data/pixel_style/`): all 23 bodies + 216 parts upscaled 4× nearest-neighbor with `.tres` texture path remapping + `mapping_manifest.json`.
  - All 239 PNGs imported cleanly into Godot 4.7.2 Mono (`--headless --import`) and verified via `ResourceLoader.Load<BodyData>` / `ResourceLoader.Load<PartData>` in `RigOrbitVerification.cs`.
- **Prompt 3 54 Pure Archetypes & Procedural Randomizer Engine (`godot/Core/ModularGeneticsModel.cs`, `godot/Scripts/Resources/`, `godot/Data/presets/`, `godot/Game/`)**:
  - Expanded `ModularGeneticsModel.cs` archetypes **36 → 54**; rare classes use mapped basic part graphics via `BasicClassIndexForParts()`; roll logic 1–9.
  - Generated **54 canonical Pure Archetypes** (`godot/Data/presets/pure_01.tres`..`pure_54.tres` via `tools/generate-godot-presets.mjs`): 6 sets per Class across 9 Classes, covering all 23 bodies, with homozygous `D == R1 == R2` on every locus.
  - Updated `CreatureRegistry.cs` preset loop **36 → 54**; updated `CreatureLabController.cs` UI heading + prev/next/rnd buttons **36 → 54**; `RigOrbitVerification.cs` counts updated (9 classes, 54 presets).
  - Registered `CreatureRegistry` autoload singleton indexing all **9 classes**, 23 bodies, 216 parts, and **54 pure presets**.
- **Prompt 4 Punnett Square & Mendelian Genetics Breeding Engine (`godot/Core/BreedingEngineCore.cs`, `godot/Game/BreedingEngine.cs`)**:
  - Implemented pure deterministic C# `BreedingEngineCore.BreedCreatures` across all 8 independent loci using exact parental transmission weights (`37.5% D / 9.375% R1 / 3.125% R2` per parent = `50% + 50% = 100%`), constructing the Punnett cross for `D` while retaining the unexpressed transmitted parent allele in `R1` and drawing `R2` from the remaining parental pool.
  - Implemented `CalculateBreedingProbabilities` (exact analytical percentage breakdown summing to `100.0%` per locus for all 8 loci before breeding) and `BreedingEngine.BreedAndMount` (hydrates offspring, mounts directly onto `ModularCreature3D.tscn` with cohesive color harmony, and compiles its 6-card battle deck immediately).
- **Interactive 3D Creature Lab & Breeding Sandbox (`godot/Scenes/CreatureLab.tscn`, `godot/Game/CreatureLabController.cs`, wired into `MainController.cs` Title Screen)**:
  - Free-orbit/zoom 3D turntable stage with 4 camera presets (`Side`, `Iso 45°`, `Rear`, `Top`), `Auto-Spin`, and live `Billboard` mode toggle (`Disabled`, `FixedY`, `Enabled`).
  - Left panel: **54 Pure Archetypes** browser, deterministic procedural randomizer (`PureClass`, `WeightedClass`, `FullHybrid`) + 3 color harmony modes (`ClassUnified`, `AccentPreserved`, `SplitComplement`), and manual Class / 23-Body / 6-Slot (36 varieties each) stepper.
  - Right panel: Parent A / Parent B Mendelian Breeding Lab with live Punnett-square probability preview, 1-click breeding onto the 3D rig, 8-locus `D | R1 | R2` inspector, and compiled 6-card battle deck readout.
- **Manifest**: `docs/NanoBanana_9Class_Manifest.json` created (9 classes, 23 bodies, 216 parts, 54 archetypes, Rare Shiny specs).
- **Canon Rounds 1–7 locked** (docs/STORY_BIBLE.md canonVersion: 7, docs/INTERVIEW_LOG.md):
  - Round 1: dark fantasy + bright cutesy contrast, Mature 17+, mobile-first brisk pacing
  - Round 2: year 3337 biotech megacity-catacombs, once-human war-homunculi, mandatory grafting, returned-Messiah relic war
  - Round 3: 6 organ-class castes (Ichor/Pyre/Spore/Nerve/Marrow/Choir), porcelain-plush chibi with human vestiges, clinical-folk names, Splinters of the Returned legendaries
  - Round 4: fully custom exiled protagonist; companions Rival + Scholar-Healer + Trickster (all attractive females, romance threads); dialogue agency = flag-setting choices; probe = demand truth about mentor
  - Round 5: Antagonist = The Taint; Factions = Graft-Surgeon Guild + Warden Order + Echo-Scholars + Catacomb Scavengers; Summoning = four shrine sources (memory, land energy, Echo-marrow bargains, starlight), earned-currency-only, Starter/Standard/Featured/Part banners with drop rates + pity counters; stakes = local-to-world AND personal-to-world; probe = expose Echo-Scholars
  - Round 6: 9 biomes × 6 creature types; mobile Caravan home base; no region gating at start; abilities open shortcuts but don't block progression; both hidden region + per-region secrets; ancient 3337 ruins appear as modern buildings
- **Story data compiled** (`godot/Data/story/`): `.compiled` canonVersion 7 with `cast`, `factions`, `antagonist`, `summoning`, `regions` sections; `cast.json`, `factions.json`, `regions.json` created; `strings/en.json` updated with all lore keys.
- **New tool**: `tools/generate-pixel-style-assets.mjs` — upscales 1× PNGs to 4× pixel_style with `.tres` path remapping and MD5 uniqueness verification.
- **Canon Rounds 1–5 locked** (docs/STORY_BIBLE.md canonVersion: 7, docs/INTERVIEW_LOG.md):
  - Round 1: dark fantasy + bright cutesy contrast, Mature 17+, mobile-first brisk pacing
  - Round 2: year 3337 biotech megacity-catacombs, once-human war-homunculi, mandatory grafting, returned-Messiah relic war
  - Round 3: 6 organ-class castes (Ichor/Pyre/Spore/Nerve/Marrow/Choir), porcelain-plush chibi with human vestiges, clinical-folk names, Splinters of the Returned legendaries
  - Round 4: fully custom exiled protagonist; companions Rival + Scholar-Healer + Trickster (all attractive females, romance threads); dialogue agency = flag-setting choices; probe = demand truth about mentor
  - Round 5: Antagonist = The Taint (force of nature); Factions = Graft-Surgeon Guild + Warden Order + Echo-Scholars + Catacomb Scavengers; Summoning = memory/land/bargain/starlight shrine sources, earned-currency-only, Starter/Standard/Featured/Part banners with drop rates + pity counters; stakes = local-to-world AND personal-to-world; probe = expose Echo-Scholars
- **Story data compiled** (`godot/Data/story/`): `.compiled` canonVersion 6 with `cast`, `factions`, `antagonist`, `summoning` sections; `cast.json` and `factions.json` created; `strings/en.json` updated with all lore keys.
## Verified checks (this session)
- `dotnet build godot/ProjectMenagerie.csproj -c Debug`: **0 Warning(s), 0 Error(s)** (~38s).
- `dotnet build godot/Tests/MenagerieTests.csproj -c Release`: **0 Warning(s), 0 Error(s)** (~3s).
- `dotnet exec godot/Tests/bin/Release/net10.0/MenagerieTests.dll`: **all 8 checks passed, exit code 0**:
  - PRNG determinism & serialization
  - ContentRegistry & GenomeModel
  - ClassCatalog (9 classes) & BodySocketCatalog (23 calibrated 3D socket configs)
  - Modular libraries verified (legacy 1x + pixel-style 4x: 23 unique bodies + 216 unique parts each)
  - 54 Pure Archetypes (.tres + 23/23 bodies) & Deterministic ModularCreatureGenerator
  - Mendelian BreedingEngineCore (1000 crosses pure_01 x pure_07: class=49.9%, horn=54.0%; exact 37.5/9.375/3.125 weights verified)
  - Battle determinism (6 rounds, winner=player) & Save checksum
  - C# sim:battle (10000 battles in 5.40s, median=8 rounds, class win rates 47.74%–53.63%)

## In progress
- All 4 prompts of the **Godot 2.5D/3D Modular Creature & Mendelian Genetics Engine** are complete and verified.

## Next (max 5)
1. **Build Phase 3 Summoning & Breeding Lab UI**: Implement pure C# `SummonEngine.cs` (`godot/Core/`) with dedicated saved `RngStream`, Starter/Standard/Featured/Part banners, pity (`10` soft / `60` soft / `80` hard Legendary), 50/50 featured guarantee, Echo duplicate conversion, and `1,000,000`-pull `sim:gacha` verification in `godot/Tests/`.
2. **Generate banner art assets**: 4 banner types (Starter/Standard/Featured/Part) with rare-shiny palettes for Class_07/08/09; wire `use_shiny_palette` + all `_shiny` uniforms per material.
3. **Implement gacha UI**: Godot Canvas/popup with summon cost display, pity counter (consecutive non-rare tracks per banner, resets on rare or better), pool contents, last 200 pulls history, spend confirmation dialog, skippable summon animation onto `ModularCreature3D.tscn`.
4. **Collection Codex**: Browse owned creatures, show duplicates-to-Echo conversion, filter by banner, rarity, and class.
5. **Run `/phase-report`** at end of Phase 3 to document completion.

## Open questions for the user
- Ready to begin **Phase 3 (Summoning)** in Godot 4.7.2?
- Round 7 interview (Chapters and Set Pieces) pending when Phase 5 begins.
- Rare classes (Cyber/Nox/Lux) reuse basic-class part graphics via `BasicClassIndexForParts()` — confirmed as intended approach for now; unique rare part art can be added later.

## Open questions for the user
- Rare classes (Cyber/Nox/Lux) reuse basic-class part graphics via `BasicClassIndexForParts()` — confirm this is the intended approach or if rare classes should eventually get unique part art.

## How to run
- **Launch Godot 4.7.2 game**: `& "C:\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe" --path godot`
- **Build Godot C# offline**: set `DOTNET_CLI_HOME`, `NUGET_PACKAGES`, `APPDATA`, `LOCALAPPDATA` to `godot\.godot\*`, then `dotnet build godot/ProjectMenagerie.csproj`
- **Run C# tests & 10k-battle balance sim**: `dotnet run --project godot/Tests/MenagerieTests.csproj -c Release`
- **Godot headless import & smoke test**: `& "C:\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe" --path godot --headless --import` then `--headless --quit-after 3`
- **Legacy web prototype (archived)**: `npm run check`, `npm run sim:battle`, `npm run build && npm run preview`

## Known issues
- `image-generator` quota (`HTTP 429`) exhausted after `Moss-Kin` and `Twitch-Pip`; `frame_tide`, `frame_ember`, and `frame_umbra` use crisp temporary quadruped hue-shifted variants until quota resets.
- `git` is not on system PATH; invoked via `C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe`.
- Remaining `[PLACEHOLDER]` items: `godot/Data/combat/parts.json` (36 parts), `cards.json` (24 cards), `passives.json` (12 passives), `statuses.json` (7 statuses), `godot/Data/story/world.json`, and 3 keys in `godot/Data/meta.json` (`app.title`, `app.subtitle`, `phase0.previewNotice`).
