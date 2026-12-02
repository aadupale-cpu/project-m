# Project State

- Phase: 2 (complete — ported to **Godot 4.7.2 Mono (.NET 10 / C#)**; ready for Phase 3 Summoning on Godot 4)
- canonVersion: 4
- Last session: 2026-12-02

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
  - `ModularRigModel.cs`: pure C# `ClassCatalog` (`Class_01..Class_06` 5-stop color ramps & directional multiplier matrix) + `BodySocketCatalog` (`body_01..body_23` calibrated 3D `Marker3D` socket configs).
  - `[GlobalClass]` Resource schemas: `CreatureClassData.cs`, `PartData.cs`, `SocketTransformData.cs`, `BodyData.cs`, `CreatureGenomeResource.cs`.
  - `modular_part_spatial.gdshader`: perspective-safe palette swapper preserving `#1c1e26` 1px sel-out outlines & white speculars, configurable `billboard_mode` (`0=Disabled`, `1=FixedY`, `2=Enabled`), and view-space `depth_layer_bias`.
  - `ModularCreature3D.tscn` + `ModularCreature3D.cs` + `PlaceholderPartTextures.cs` + `RigOrbitVerification.tscn`: `Node3D` + `BodyVisual` + 6 `Marker3D` sockets (`SocketBack`, `SocketTail`, `SocketEars`, `SocketHorn`, `SocketEyes`, `SocketMouth`) verified headless across all 23 bodies, 4 orbit/tilt camera angles, and 3 billboard modes.
- **Prompt 2 23 Unique Bodies & 216 Distinct Part Varieties (`tools/godot-art/`, `tools/generate-godot-parts.mjs`, `godot/Assets/`, `godot/Data/`)**:
  - Generated **23 unique `64x48` body PNGs** (`godot/Assets/bodies/body_01.png`..`body_23.png`) + **23 calibrated `BodyData` `.tres`** (`godot/Data/bodies/body_01.tres`..`body_23.tres`) with varying silhouettes, legs, postures, and surface textures (smooth, tufted, plated, finned, segmented, rounded).
  - Generated **216 structurally distinct part PNGs** (`godot/Assets/parts/{eyes,ears,mouth,horn,back,tail}/`, 6 classes × 6 varieties = 36 per slot) + **216 `PartData` `.tres`** (`godot/Data/parts/{slot}/`) with strict anti-recolor enforcement (every body and every part within a slot has both a unique SHA-256/MD5 hash AND a unique alpha-silhouette hash).
  - All 239 PNGs imported cleanly into Godot 4.7.2 Mono (`--headless --import`) and verified via `ResourceLoader.Load<BodyData>` / `ResourceLoader.Load<PartData>` in `RigOrbitVerification.cs`.
- **Prompt 3 36 Pure Archetypes & Procedural Randomizer Engine (`godot/Core/ModularGeneticsModel.cs`, `godot/Scripts/Resources/`, `godot/Data/presets/`, `godot/Game/`)**:
  - Upgraded `CreatureGenomeResource.cs` + added `GeneLocusResource.cs` storing all 8 independent Mendelian loci (`D / R1 / R2` for `creature_class`, `body`, `eyes`, `ears`, `mouth`, `horn`, `back`, `tail`) alongside resolved resource refs.
  - Generated **36 canonical Pure Archetypes** (`godot/Data/presets/pure_01.tres`..`pure_36.tres` via `tools/generate-godot-presets.mjs`): 6 sets per Class across 6 Classes, covering all 23 bodies, with homozygous `D == R1 == R2` on every locus.
  - Registered `CreatureRegistry` autoload singleton (`godot/project.godot` + `godot/Game/CreatureRegistry.cs`) indexing all 6 classes, 23 bodies, 216 parts, and 36 pure presets.
  - Built `CreatureGenerator.cs` + `ModularCreatureGenerator` (deterministic `RngStream` randomizer supporting `PureClass`, `WeightedClass`, and `FullHybrid` rolls, 3 color harmony shader modes on `ModularCreature3D.cs`, and 6-card battle deck compilation with `1.10x` class synergy).
- **Prompt 4 Punnett Square & Mendelian Genetics Breeding Engine (`godot/Core/BreedingEngineCore.cs`, `godot/Game/BreedingEngine.cs`)**:
  - Implemented pure deterministic C# `BreedingEngineCore.BreedCreatures` across all 8 independent loci using exact parental transmission weights (`37.5% D / 9.375% R1 / 3.125% R2` per parent = `50% + 50% = 100%`), constructing the Punnett cross for `D` while retaining the unexpressed transmitted parent allele in `R1` and drawing `R2` from the remaining parental pool.
  - Implemented `CalculateBreedingProbabilities` (exact analytical percentage breakdown summing to `100.0%` per locus for all 8 loci before breeding) and `BreedingEngine.BreedAndMount` (hydrates offspring, mounts directly onto `ModularCreature3D.tscn` with cohesive color harmony, and compiles its 6-card battle deck immediately).
- **Interactive 3D Creature Lab & Breeding Sandbox (`godot/Scenes/CreatureLab.tscn`, `godot/Game/CreatureLabController.cs`, wired into `MainController.cs` Title Screen)**:
  - Free-orbit/zoom 3D turntable stage with 4 camera presets (`Side`, `Iso 45°`, `Rear`, `Top`), `Auto-Spin`, live `Billboard` mode toggle (`Disabled`, `FixedY`, `Enabled`), and live `Art: Pixel-Style 4x` / `Art: Legacy 1x` toggle.
  - Left panel: 36 Pure Archetypes browser, deterministic procedural randomizer (`PureClass`, `WeightedClass`, `FullHybrid`) + 3 color harmony modes (`ClassUnified`, `AccentPreserved`, `SplitComplement`), and manual Class / 23-Body / 6-Slot (36 varieties each) stepper.
  - Right panel: Parent A / Parent B Mendelian Breeding Lab with live Punnett-square probability preview, 1-click breeding onto the 3D rig, 8-locus `D | R1 | R2` inspector, and compiled 6-card battle deck readout.
- **High-Resolution 4x Pixel-Style Modular Remodel (`tools/pixel-style/`, `tools/generate-pixel-style-parts.mjs`, `godot/Assets/pixel_style/`, `godot/Data/pixel_style/`, `assets/previews/pixel_style_contact_sheets/`)**:
  - Built 2.5D SDF/Bezier sculpting + stepped cel-ramp Pixel-Style quantizer (`0.0045` world units/texel, `filter_nearest`, crisp 2-texel sel-out outlines + 1-texel internal separation contours, human-vestige irises/sutures on `Eyes`) producing 23 `256x192` bodies and 216 `4x` parts (`100%` SHA-256 + silhouette unique) without touching legacy `1x` files.
  - Wired `CreatureRegistry.PreferPixelStyle` (default `true`) and automatic per-slot texel scaling in `ModularCreature3D.cs`, plus 9 old-vs-new contact sheets in `assets/previews/pixel_style_contact_sheets/`.
- **Verified checks in this session**:
  - `dotnet build godot/ProjectMenagerie.csproj -c Debug --no-restore` (sandboxed, 100% offline): `0 Warning(s), 0 Error(s)` (`22.47s`).
  - Godot 4.7.2 `--headless --path godot --quit-after 3 res://Scenes/CreatureLab.tscn` (`BypassSandbox: true`): clean exit `0` with zero errors.
  - `dotnet run --project godot/Tests/MenagerieTests.csproj -c Release --no-restore` (sandboxed): all checks passed (`TestModularRigSpecs`, `TestModularAssetsUniqueness`, `TestPureArchetypesAndRandomizer`, `TestMendelianBreeding` — 1,000 crosses `pure_01` × `pure_07`: `class=49.9%`, `horn=54.0%`, exact `37.5/9.375/3.125` weights) + `10,000`-battle balance sim in `2.48s` (median `8` rounds, `47.74%–53.63%`).
  - Godot 4.7.2 `--headless --path godot res://Scenes/creatures/RigOrbitVerification.tscn` (`BypassSandbox: true`):
    - `[OK] RigOrbitVerification passed (23 .tres bodies + 216 .tres parts x 4 angles x 3 billboard modes)`
    - `[OK] Prompt 3 verified (CreatureRegistry autoload: 6 classes, 23 bodies, 216 parts, 36 pure presets + deterministic randomizer & 6-card decks)`
    - `[OK] Prompt 4 verified (1000 crosses pure_01 x pure_07: class=50.2%, body=49.3%, 100% R1/R2 retention + direct ModularCreature3D mount & 6-card deck)`

## In progress
- All 4 prompts of the **Godot 2.5D/3D Modular Creature & Mendelian Genetics Engine** are complete and verified.

## Next (max 5)
1. Wire the **Modular Creature & Breeding Engine** (`CreatureRegistry`, `CreatureGenerator`, `BreedingEngine`, `ModularCreature3D.tscn`) into a playable **Summoning & Breeding Lab** UI in Godot 4.7.2 (Phase 3).
2. Answer Interview **Round 4 (Protagonist and companions)** and **Round 5 (Conflict, factions, and summoning lore)** to lock canon for Phase 3.
3. Run `/phase-report` after Phase 3 builds and passes verification.

## Open questions for the user
- How does the live 3D Biopunk Trench-Bastion arena feel, and do you prefer `6-Part Rig` or `HD Sheet` as the default creature display mode?
- Ready to begin **Phase 3 (Summoning)** & **Round 4 (Protagonist and companions)** in Godot 4.7.2?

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
