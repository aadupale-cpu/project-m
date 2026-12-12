# Project State

- Phase: 8 (Polish & Ship + Round 10 **Liela** COMPLETE — **Godot 4.7.2 Mono (.NET 10 / C#)**; `canonVersion: 11`; Phases 0–8 verified on `.NET 10.0.115` with 14/14 C# tests + `ProjectMenagerie.csproj` 0 errors + English/Filipino localization)
- canonVersion: 11
- Last session: 2026-12-04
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
- **DesignGenRef 2.5D Asset Pack & Handoff (`tools/process-design-gen.py`, `assets/generated/design-gen-ref/`, `docs/HANDOFF_ART_WIRING.md`)**:
  - Expanded `tools/process-design-gen.py` to support all 40 sheets (23 bodies + 216 parts), auto-ingest artifact `.jpg`s, export `256×192` (`godot/Assets/pixel_style/`) + `64×48` (`godot/Assets/`), and build group contact sheets.
  - **Graphics purged (engine-first pivot)**: Removed all AI-generated/processed PNGs & JPGs (`assets/{generated,raw,bean-concept}/`, `godot/Assets/{bodies,parts,pixel_style,Creatures,Tiles}/`, `godot/Data/pixel_style/`, `public/assets/processed/`), art-gen scripts (`tools/process-design-gen.py`, `tools/render-example-creatures.py`), `ASSET_SOURCES.md`, and `docs/HANDOFF_ART_WIRING.md`. Kept `DesignGenRef/` (11 JPGs + PDFs/prompt pack) for future human artist commission and `public/icons/` (4 PWA icons).
  - **Modular logic preserved 100%**: Decoupled all 239 `.tres` files (`23` bodies + `216` parts) from deleted PNGs (`0` broken `res://Assets/` references) so `ModularCreature3D` falls back cleanly to procedural `PlaceholderPartTextures`; updated `CreatureRegistry.cs` (`PreferPixelStyle = false`), `RigOrbitVerification.cs`, and `MenagerieTests` (`Program.cs`).
- **Phase 3 Summoning System (`godot/Data/summon.json`, `godot/Core/SummonEngine.cs`, `godot/Core/SaveSystem.cs`, `godot/Game/SummonPanelController.cs`, `godot/Game/MainController.cs`, `godot/Tests/Program.cs`)**:
  - Data-driven `summon.json` (`canonVersion: 10`, `Common/Uncommon/Rare/Epic/Legendary` rates summing to `1.0`, `10` Epic+ / `60` soft / `80` hard Legendary pity, `50/50` featured guarantee, `200`-pull history cap, Echo conversion, 1★–5★ promotion costs, and all 4 canon shrines: Starter, Standard, Featured, Part).
  - Pure deterministic `SummonEngine.cs` (`LoadCatalog`, `ExecutePulls` with dedicated saved `RngStream`, `PromoteStar`, `RunMonteCarlo` 1,000,000-pull `sim:gacha`), wired into `SaveFile.Summon` (`SaveSystem.cs`).
  - Full `SummonPanelController.cs` UI wired into `MainController.cs` Title Screen (`Summoning Shrines & Codex`): 4 banners, live pity counters, Odds & Pool tab, 200-pull History tab, Codex & Star Promotion tab, spend confirmation dialog, skippable reveal overlay, plus battle victory rewards (`+25 Coins`, `+2 Sigils`).
  - Added `TestSummonEngineAndSimGacha` in `godot/Tests/Program.cs` (pending `.NET 10` run on desktop — `dotnet` not installed in Termux).
- **Phase 4 Open World MVP (`godot/Core/WorldModel.cs`, `godot/Core/TamingEngine.cs`, `godot/Data/world/*.json`, `godot/Scenes/World.tscn`, `godot/Game/WorldController.cs`, `godot/Game/SaveSlotManager.cs`, `tools/validate-maps.py`)**:
  - Pure deterministic C# `WorldValidator`, `WorldEngine` (grid movement, portals, `wander`/`flee`/`ambush` wild stepping, resource nodes, NPC/Shrine/TrialBoss interactions), and `TamingEngine` (Common/Uncommon-only Bond taming on `World` `RngStream`).
  - 3 interconnected Region 1 maps (`region1_caravan.json`, `region1_route.json`, `region1_trial.json`) validated via `python3 tools/validate-maps.py` (100% BFS reachability from spawn to every portal, NPC, shrine, resource node, wild spawn, and Trial 1 boss).
  - `World.tscn` + `WorldController.cs` (procedural 3D isometric map, WASD/Arrows + ≥48dp mobile touch D-pad, NPC flag-setting dialogue, in-world Shrine opening `SummonPanelController`, wild encounter + Bond/Taming modal, Trial 1 Boss, and 3-slot `SaveSlotManager` + autosave) wired to Title Screen (`Open World (Region 1)`).
  - Added `TestPhase4WorldAndTaming` (map validator + Playtest Script B) in `godot/Tests/Program.cs`.
- **Phase 5 Story Slice (`godot/Core/StoryEngine.cs`, `godot/Data/story/{quests,dialogue,cutscenes}/`, `godot/Data/strings/en.json`, `godot/Game/WorldController.cs`, `tools/validate-story.py`, `godot/Tests/Program.cs`)**:
  - Pure deterministic C# `StoryLoader`, `QuestEngine` (`flags` & `counters` progression + idempotent step/quest rewards), `DialogueEngine` (branching flag-gated nodes/choices), `CutsceneEngine`, and `StoryValidator`.
  - Compiled Chapter 1 (`ch1_erased_sector` 4-step quest, 4 branching dialogue graphs including `dlg_ch1_boss_dilemma`, 2 cutscenes `cs_ch1_opening` & `cs_ch1_climax`, `.compiled` `canonVersion: 10`), with all dialogue/cutscene strings `<= 140` chars in `en.json`.
  - Wired Quest Journal button & modal, HUD active objective, Cutscene-Lite letterbox overlay (camera offsets + music cues + Next/Skip), branching NPC dialogue, Ridge action counter, and Vault Boss moral dilemma into `WorldController.cs`.
- **Phase 6 Progression & Economy (`godot/Data/economy/economy.json`, `godot/Core/EconomyEngine.cs`, `godot/Core/SaveSystem.cs`, `godot/Game/WorldController.cs`, `godot/Tests/Program.cs`)**:
  - Data-driven `economy.json` (`levelCap: 40`, diminishing XP curve, fusion 45/45/10 + 20-step eggs, release Essence, Camp Rest daily Sigil, 5-fragment Sigil conversion, earned-currency shop, `simTargets`).
  - Pure deterministic C# `EconomyEngine` + `EconomySimulator` (`RunSimEconomy` + `RunChapter1Bot`), `EggInstance` + day/fragment save fields in `SaveSystem.cs`, and `Camp / Shop` 3-tab modal (`Camp`, `Refit & Fusion`, `Shop`) in `WorldController.cs`.
  - Removed obsolete pre-Phase-3 `godot/SummonBanner.cs` & `godot/SummonBanner.tscn`.
  - Added `TestPhase6ProgressionAndEconomy` in `godot/Tests/Program.cs`.
- **Phase 7 Content Expansion (`godot/Data/combat/frames.json`, `godot/Data/story/regions.json`, `godot/Data/world/region2..9+hidden.json`, `godot/Data/story/quests/chapters_2_to_12.json`, `godot/Core/EndgameEngine.cs`, `godot/Game/WorldController.cs`, `tools/generate-phase7-content.py`)**:
  - Expanded `frames.json` to 12 balanced frames (2 per class) while keeping 10k `sim:battle` within `47.05%–53.52%`.
  - Generated all 9 canon biomes + 1 hidden vault (`12` validated maps total), Chapters 2–12 + 30 regional side quests (`42` quests total), and 275 keyed strings (`<= 140` chars) in `en.json`.
  - Added pure C# `EndgameEngine.cs` (`RegionChecklistValidator`, `FastTravel`, `ClaimCodexMilestone`, `RunGauntletWave`) and wired `Travel` (Fast Travel + Codex + Endgame Gauntlet) modal into `WorldController.cs`.
  - Added `TestPhase7ContentExpansion` in `godot/Tests/Program.cs` and Region Checklist checks to `tools/validate-story.py`.
- **Phase 8 Polish & Ship (`godot/Game/SynthAudio.cs`, `godot/Core/SaveSystem.cs`, `godot/Game/WorldController.cs`, `CREDITS.md`, `README.md`, `godot/Tests/Program.cs`)**:
  - Added 100% offline procedural PCM `SynthAudio.cs` (`AudioStreamGenerator`, zero external audio files).
  - Upgraded `SaveSystem.cs` with `SettingsSaveState` accessibility fields (`MasterVolume`, `ColorblindPalette`, `BattleSpeed`, `AutoBattle`, `SkipAnimations`, `Language`), `MigrateIfNeeded`, and `ExportJson`/`ImportJson` with checksum verification.
  - Wired Settings/Accessibility/Save-Transfer modal and skippable 3-step Quick Tutorial into `WorldController.cs`.
  - Created `CREDITS.md` and player-facing `README.md` at repo root; added `TestPhase8PolishAndShip` (save export/import, migration clamping, offline static audit).
- **Round 10 Locked & Compiled (`canonVersion: 11`, Title: `Liela`)**:
  - Locked Round 10 in `docs/STORY_BIBLE.md` & `docs/INTERVIEW_LOG.md`: Title **Liela**, sunlit porcelain & brass reliquary UI, sparse regional ambient audio (music for bosses/cutscenes), English (`en`) + Filipino (`fil`), Windows + Android APK.
  - Compiled `godot/Data/strings/fil.json` (40 keys, all `dlg.*`/`cs.*` `<= 140` chars), updated `en.json` (`app.title = "Liela"`), `godot/project.godot`, `README.md`, `CREDITS.md`, `.compiled` (`canonVersion: 11`), and added live `EN / FIL` language toggle in `WorldController.cs`.
- **Creature Engine v6.2 Integrated (`godot/scripts/creatures/`, `godot/shaders/creatures/`, `godot/assets/creatures/bean_v6/`, `godot/Game/ModularCreatureRig3D.cs`)**:
  - Installed `bean-living-rig` and `bean-sprite-v5` globally in `~/.agents/skills/`.
  - Dropped in all 9 v6.2 C# scripts, 9 `.gdshader` files, 9 aligned `256×256` bodies + 400 pre-split parts + `anim/` expressions, and Python v6.2 tools (`extract_class_v6.py`, `recolor_shader.py`).
  - Wired `ModularBeanRig2D` (`AssetRootPath = "res://assets/creatures/bean_v6"`) + `BeanBattleAnimator2D` into `ModularCreatureRig3D.cs`.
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
- `dotnet build godot/ProjectMenagerie.csproj -c Debug`: **0 Warning(s), 0 Error(s)**.
- `dotnet build godot/Tests/MenagerieTests.csproj -c Release -p:UseAppHost=false`: **0 Warning(s), 0 Error(s)**.
- `dotnet exec godot/Tests/bin/Release/net10.0/MenagerieTests.dll`: **all 14 checks passed, exit code 0**:
  - PRNG determinism & serialization
  - ContentRegistry & GenomeModel (12 frames)
  - ClassCatalog (9 classes) & BodySocketCatalog (23 calibrated 3D socket configs)
  - Modular `.tres` definitions verified (23 unique bodies + 216 unique parts; graphics decoupled)
  - 54 Pure Archetypes (`.tres` + 23/23 bodies) & Deterministic `ModularCreatureGenerator`
  - Mendelian `BreedingEngineCore` (1000 crosses `pure_01` × `pure_07`: `class=49.9%`, `horn=54.0%`; exact `37.5/9.375/3.125` weights verified)
  - `SummonEngine` & `sim:gacha` 1M pulls (`maxEpic=10`, `maxLeg=75`, `featOfLeg=66.69%`)
  - Phase 4 `WorldValidator` (12 maps) & Playtest Script B (NPC, portal, tame, summon, save/reload)
  - Phase 5 `StoryValidator` & Playtest Script C (Ch1 start-to-boss, journal, dilemma, save/reload)
  - Phase 6 Progression & Economy (`sim:economy`: `early=7.0/h`, `epic=0.5h`, `leg=8.8h`; Ch1 bot `18m`)
  - Phase 7 Content Expansion (12 frames, 12 maps, 10 regions, 42 quests, Codex+Gauntlet OK)
  - Phase 8 Polish & Ship (Save Export/Import, Migration, Settings, `CREDITS.md`/`README.md`, Offline Audit)
  - Battle determinism (6 rounds, winner=player) & Save checksum
  - C# `sim:battle` (`10000` battles in `5.97s`, median=`8` rounds, class win rates `47.05%–53.52%`)
- `python3 tools/validate-maps.py`: **12/12 maps passed**.
- `python3 tools/validate-story.py`: **passed** (42 quests, 4 dialogue graphs, 2 cutscenes, 10 regions, 275 strings `<= 140` chars; 63 `[PLACEHOLDER]` keys reported).
- Pure C# core check (`godot/Core/StoryEngine.cs`, `godot/Core/EconomyEngine.cs`, `godot/Core/EndgameEngine.cs`): **0** `Godot`, `System.Random`, or `DateTime.Now` references.

## In progress
- **All Phases (0–8) & Rounds (1–10) Complete**: **Liela** (`canonVersion: 11`) is playable end-to-end and verified offline on `.NET 10.0.115`. Ready for Windows/Android export & optional final art pass.
- **Session 2026-12-11: Liela v7 Track A + v7.1/v7.2 Combat Integration** (engine wiring only, not yet built):
  - Extracted `BeanWashiStyleController2D.cs` → `godot/scripts/rig/`
  - Extracted `bean_washi_watercolor_v7.gdshader` + `bean_fainted_watercolor_v7.gdshader` → `godot/shaders/`
  - Copied all v7.1 + v7.2 `.cs`/`.json` → `godot/scripts/combat/`
  - Created `godot/scripts/combat/BattleSceneController.cs`: 3v3 test team spawn, 6-card deck building from parts, Stage 2 + Charm mutations, `ResolveCard()` → `PlayCardOutcomeAsync()` loop, `ApplyStage2Visuals()` on spawn, `PlayEnchantProcShimmer()` on evolution
  - `dotnet build` NOT run (no .NET SDK in this environment); code reviewed for namespace/path correctness

## Next (max 5)
1. **Run Godot 4.7.2 on Windows desktop** (`--path godot`) to playtest **Liela** across World, Summon, Camp, Travel, Settings (`EN / FIL`), and Battle.
2. **Export Windows & Android portrait APK** from Godot 4.7.2 when ready.
3. **Commission or generate art later**: Use `DesignGenRef/` for modular creature parts, and **SpriteCast** on Windows for Region 1–9 overworld characters/props.

## Post-Completion Art Reminder: SpriteCast
- **Tool**: [`Sunghwan0112/spritecast`](https://github.com/Sunghwan0112/spritecast) (MIT, runs on Windows desktop with Python + Playwright + Chrome/Edge, supports `--manual` free ChatGPT mode or `OPENAI_API_KEY`).
- **Use for**: Region 1 overworld sprites & props (`World.tscn`) — protagonist, companions (Rival, Scholar-Healer, Trickster), Caravan NPCs, Shrines, 3337 ruins — exported as static PNGs + Godot 4 metadata (`godot/Assets/world/`).
- **Do NOT use for**: Modular 6-slot Anchor A creature bodies/parts (`ModularCreature3D` requires `23` bodies + `216` shader-neutral 7-color parts from `DesignGenRef/`).

## Open questions for the user
- Ready to start **Phase 5 Story Slice** (Quest engine, dialogue graphs, Chapter 1 start-to-boss) or test/verify Phase 3 & 4 on your `.NET 10` / Godot 4.7.2 machine first?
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
