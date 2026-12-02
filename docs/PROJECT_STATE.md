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
- **Verified checks in this session**:
  - `node tools/generate-godot-presets.mjs`: `36 pure archetypes covering 23/23 bodies`.
  - `dotnet build godot/ProjectMenagerie.csproj -c Debug --no-restore` (sandboxed, 100% offline): `0 Warning(s), 0 Error(s)` (`22.50s`).
  - `dotnet run --project godot/Tests/MenagerieTests.csproj -c Release --no-restore` (sandboxed): all checks passed (`TestModularRigSpecs`, `TestModularAssetsUniqueness`, `TestPureArchetypesAndRandomizer`, RNG, Genome, Battle Determinism, Save) + `10,000`-battle balance sim in `2.71s` (median `8` rounds, `47.74%–53.63%`).
  - `npm run lint`: `0 errors, 0 warnings`.
  - Godot 4.7.2 `--headless --path godot res://Scenes/creatures/RigOrbitVerification.tscn` (`BypassSandbox: true`): `[OK] RigOrbitVerification passed` + `[OK] Prompt 3 verified (CreatureRegistry autoload: 6 classes, 23 bodies, 216 parts, 36 pure presets + deterministic randomizer & 6-card decks)`.

## In progress
- Modular Creature & Mendelian Genetics Engine rollout: Prompts 1–3 complete; ready for Prompt 4.

## Next (max 5)
1. Execute **Prompt 4**: implement the **Punnett-square Mendelian genetics & breeding engine** (`BreedingEngine`, `37.5% D / 9.375% R1 / 3.125% R2` parental allele transmission weights, `CalculateBreedingProbabilities`, and 1,000-cross `pure_01` × `pure_07` headless verification).
2. Wire the modular creature generator & breeding lab into the playable Godot 4.7.2 game loop alongside Phase 3 (Summoning).
3. Answer Interview **Round 4 (Protagonist and companions)** and **Round 5 (Conflict, factions, and summoning lore)** to integrate with Phase 3 (Summoning).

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
