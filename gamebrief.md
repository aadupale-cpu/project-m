# Project Menagerie (`project-m`) — Comprehensive Device Handoff & Game Brief

> **Repository**: `https://github.com/aadupale-cpu/project-m` (branch `main`, private)
> **Last Updated**: 2026-12-02 · **Canon Version**: `7` · **Current Phase**: Phase 2 Complete + Canon Rounds 1–7 Locked; Phase 3 Summoning Ready** (6 Basic + 3 Rare classes, 23 bodies, 216 parts, 54 pure archetypes, Rare Shiny palettes) | Next: Part/preset generation + manifest + build + tests
> **Note**: This file (`gamebrief.md`) is the living cross-device handoff brief. Do **not** edit the original installer bundle `GAME_BRIEF.md`.

---

## 1. Quick Start on a New Device

### Prerequisites
- **Godot 4.7.2 Mono (.NET / C#)** (`Godot_v4.7.2-stable_mono_win64` or matching OS build)
- **.NET 10 SDK** (`dotnet`)
- **Node.js 22+** (for asset/preset generators and legacy web prototype checks)
- **Git** (plus optional GitHub CLI `gh`)

### Clone & First Run
```bash
git clone https://github.com/aadupale-cpu/project-m.git
cd project-m
```

#### Build & Verify Godot 4.7.2 C# Project (100% Offline)
> On a new machine, run `dotnet restore godot/ProjectMenagerie.csproj` once with `godot/nuget.config` pointing to your local Godot `GodotSharp/Tools/nupkgs` folder (update the path in `godot/nuget.config` if Godot is installed somewhere other than `C:\Godot\Godot_v4.7.2-stable_mono_win64\`).
```powershell
# Optional offline sandbox env vars (prevents writing outside repo):
$env:DOTNET_CLI_HOME = "$PWD\godot\.godot\dotnet"
$env:APPDATA = "$PWD\godot\.godot\appdata"
$env:LOCALAPPDATA = "$PWD\godot\.godot\localappdata"
$env:NUGET_PACKAGES = "$PWD\godot\.godot\nuget"
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = "1"

# 1. Build Godot C# assembly (expected: 0 Warnings, 0 Errors)
dotnet build godot\ProjectMenagerie.csproj -c Debug

# 2. Run pure C# unit tests + 10,000-battle balance sim + 1,000-cross Mendelian breeding test
dotnet run --project godot\Tests\MenagerieTests.csproj -c Release

# 3. Import Godot PNG assets (first time on a new device)
Godot_v4.7.2-stable_mono_win64_console.exe --headless --path godot --import

# 4. Run full headless verification (23 bodies + 216 parts + 36 pure presets + 1,000-cross breeding)
Godot_v4.7.2-stable_mono_win64_console.exe --headless --path godot res://Scenes/creatures/RigOrbitVerification.tscn

# 5. Launch the live game (Title Screen -> 3v3 Battle Arena OR 3D Creature Lab & Breeding)
Godot_v4.7.2-stable_mono_win64.exe --path godot

# 6. Or launch directly into the Interactive 3D Creature Lab & Breeding Sandbox
Godot_v4.7.2-stable_mono_win64.exe --path godot res://Scenes/CreatureLab.tscn
```

#### Headless/Remote Screenshot Capture (Creature Lab)
```powershell
Godot_v4.7.2-stable_mono_win64_console.exe --path godot res://Scenes/CreatureLab.tscn -- --capture-dir=./preview_shots
```
Renders 3 live Vulkan Forward+ PNGs (`lab_01_pure01_iso.png`, `lab_02_pure07_side.png`, `lab_03_bred_offspring.png`) and exits automatically.

#### Regenerate Modular Assets / Presets (if needed)
```bash
node tools/generate-godot-parts.mjs    # 23 unique bodies + 216 unique parts + 239 .tres (MD5 + silhouette checked)
node tools/generate-godot-presets.mjs  # **54** homozygous pure_01..pure_54.tres covering all 23 bodies
```

---

## 2. Mission & Non-Negotiables (`AGENTS.md`)

1. **100% Offline**: Zero network requests at runtime (no CDN scripts/fonts, analytics, APIs, accounts, or servers). Every asset and NuGet package is bundled locally.
2. **Zero Blockchain / Crypto / Monetization**: No crypto, NFTs, wallets, tokens, marketplaces, play-to-earn, real-money purchases, ads, or real-clock timers.
3. **Earned-Currency Summoning Only**: Drop rates, pity counters, pool contents, and last 200 pulls must be shown in-game. Confirm before spending; no auto-spend.
4. **100% Original IP**: Genre mechanics are fair game; names, art, characters, creatures, music, plots, and lore from existing franchises are strictly prohibited (including in code, JSON manifests, and image-gen prompts).
5. **Pure Deterministic Core**: All simulation logic lives in pure C# (`godot/Core/`) with seeded `RngStream` — zero `Godot` imports, zero `System.Random`, zero `DateTime.Now`.
6. **Data-Driven Content**: Creatures, parts, cards, banners, items, quests, dialogue, and maps are validated data files (`.json` / `.tres`), not hardcoded logic.
7. **Canon Discipline**: Story content comes strictly from locked `docs/STORY_BIBLE.md`. Unanswered canon must be asked in an interview round or marked `[PLACEHOLDER]`.
8. **Ask Before**: Changing the stack, adding runtime dependencies, deleting user files, editing locked canon, or loosening rules 1–3.
9. **Operating Loop**: Plan → Build → Verify → Report (`/phase-report`) → Interview (`/interview-round`).

---

## 3. Locked Story Canon (`docs/STORY_BIBLE.md`, `canonVersion: 4`)

- **Pitch `[LOCKED]`**: A bright, cutesy 2.5D HD-2D neo-pixel modular creature-collecting RPG and tactical battler set in a brutal, war-scarred dark-fantasy world where adorable chibi quadruped vessels carry grotesque swappable body-horror parts, harsh sacrifices, and morally grey attrition warfare.
- **Rating & Boundaries `[LOCKED]`**: Mature (17+) dark fantasy; heavy visual damage & body horror rendered in contrasting bright neo-pixel grammar; 100% original fictional cosmology (zero real-world living religions or sacred figures).
- **World (`Round 2`) `[LOCKED]`**:
  - **Era**: Year **3337**. Humanity evolved through **biotechnology** (flesh-sculpting, living organs, wetware, grown organic structures) instead of steel cyberpunk.
  - **Geography**: Multi-tiered industrial-medieval megacity stacked endlessly atop ancient catacombs, draped in bright pastel facades masking war-scarred strata.
  - **Creature Origin**: Living war-homunculi / flesh-relics that **were once human**, bio-engineered into bright chibi vessels built to accept 6 swappable bio-parts.
  - **Central Catastrophe**: The awaited Messiah returned — not as humanity expected — shattering into living relics whose remains ignited endless biotech attrition wars.
  - **Opening Hook (`5C` `[AGENT-CHOICE]`)**: Finding a fallen courier's map with an excised sector, the protagonist descends into the erased catacomb sector after dark to uncover the first human conversions.
- **Creatures & Classes (`Round 3` `[AGENT-CHOICE]`, editable anytime)**:
  - **6 Organ-Class Castes** (two RPS triangles, `1.25x` advantage, `0.80x` disadvantage, `1.10x` same-class synergy):
    - **Ichor** (`tide` / `Class_01`): lymphatic brine, pressurized gill-sacs, osmotic guard (beats Pyre, weak to Spore).
    - **Pyre** (`ember` / `Class_02`): metabolic furnace glands, fever-blood, high-tempo strikes (beats Spore, weak to Ichor).
    - **Spore** (`bloom` / `Class_03`): symbiotic myco-flora, regenerative moss grafts (beats Ichor, weak to Pyre).
    - **Nerve** (`gale` / `Class_04`): bio-electric ganglia, synaptic feather-filaments (beats Marrow, weak to Choir).
    - **Marrow** (`stone` / `Class_05`): calcified ossified carapace plates, bone-ram guard (beats Choir, weak to Nerve).
    - **Choir** (`umbra` / `Class_06`): hollow vocal-reliquaries, third-eye dread-hymns (beats Nerve, weak to Marrow).
  - **Design Language**: Quadruped horizontal porcelain-plush `3/4` isometric chubby bean-loaf silhouettes on 4 stubby legs (wider than tall; rearing onto hind legs only in `cast`), retaining one subtle human vestige.
  - **Clinical-Folk Names**: `Brine-Tot` (`frame_tide`), `Fever-Pup` (`frame_ember`), `Moss-Kin` (`frame_bloom`), `Twitch-Pip` (`frame_gale`), `Marrow-Cub` (`frame_stone`), `Hymn-Doll` (`frame_umbra`).
  - **Legendaries**: **Splinters of the Returned** — bioluminescent porcelain-and-gold relic-shards sealed in deep catacomb vaults.
  - **Emotional Anchor**: The **`Eyes` slot** betrays that the vessel was once human and gets priority visual contrast and wounded expressiveness.
- **Pending Interview Rounds (`docs/INTERVIEW_BANK.md`)**:
  - **Round 4**: Protagonist & companions (origin, motive, companion archetypes, dialogue agency).
  - **Round 5**: Conflict, factions, and summoning shrine lore/costs.
  - **Rounds 6–10**: World regions/biomes, Chapter 1 plot, economy/progression tuning, expansion/endgame, final title & polish.

---

## 4. Master Build Plan & Phase Status

| Phase | Scope | Interview | Status | Notes |
|---|---|---|---|---|
| **Phase 0** | Foundation, docs, scripts, offline PWA scaffold | Round 1 | **DONE** | Legacy PWA archived in `src/` |
| **Phase 1** | Deterministic core, PRNG, genome, 3v3 battle engine, `sim:battle` (10k battles) | Round 2 | **DONE** | Ported to pure C# in `godot/Core/` & `godot/Tests/` |
| **Phase 2** | Playable 3v3 battle slice, 3D diorama arena, quadruped rigs, UI, saves | Round 3 | **DONE** | Ported to **Godot 4.7.2 Mono (.NET 10 / C#)** in `godot/` |
| **Modular Engine (Prompts 1–4 + 9-Class Upgrade)** | 3D `Marker3D` socket rig, 23 unique bodies + 216 distinct parts + 239 `.tres`, **54 pure archetypes (6 per 9 classes)** + `CreatureRegistry` autoload + procedural randomizer, Punnett-square Mendelian breeding (`37.5/9.375/3.125`), Interactive 3D Creature Lab, **Rare Shiny palettes for Class_07/08/09** | — | **IN PROGRESS** | 9 classes defined; part/preset generation + manifest + build + tests pending |
| **Phase 3** | **Summoning System** (Starter/Standard/Featured/Part banners, pity `10` soft / `60` soft / `80` hard Legendary, 50/50 featured guarantee) | Rounds 4 & 5 | **IN PROGRESS** | SummonEngine.cs verified; Banner UI integrated into MainController (Title Screen & Battle HUD); `sim:gacha` 1M-pull verification passing; RngStream state persisted in save; collection codex data built and inspectable.  **Phase 3 exit criteria**: `sim:gacha` tolerance checks, banner UI playtest, codex browse functional. |
| **Phase 4** | **Open World MVP** (Region 1 hub/route/trial, roaming wild creatures, taming, shrine, 3 save slots + autosave, mapgen/validator) | Round 6 | Pending | — |
| **Phase 5** | **Story Slice** (Quest engine, flags/counters, dialogue graphs, Chapter 1 start-to-boss, `/story-compile`) | Round 7 | Pending | — |
| **Phase 6** | **Progression & Economy** (XP/leveling, stars, Refit Bench, Breeding/Egg hatching by steps, shops, gathering, `sim:economy`) | Round 8 | Pending | Mendelian breeding core already complete! |
| **Phase 7** | **Content Expansion** (Regions 2–N, remaining chapters, side quests, endgame) | Round 9 | Pending | — |
| **Phase 8** | **Polish & Ship** (Synthesized audio, tutorial, accessibility, settings, localization, save export/import, credits, release build) | Round 10 | Pending | — |

---

## 5. Major Architecture Adjustments & Evolution (Chronological)

1. **Phase 0–2 Phaser 3 Web PWA (`src/`)**: Built full deterministic TypeScript core (`src/core/`), tuned 10k-battle balance sim (`2.71s` after replacing `structuredClone` with manual `cloneBattleState`), added Vite PWA Workbox offline caching (`< 5 MB`), and ran LAN iPad preview.
2. **2.5D HD-2D NeoPixel Quadruped Art Lock (`ba88646`)**: Upgraded from flat vector sprites to 4-legged horizontal bean-loaf NeoPixel sheets (`512x128` 4-pose strips: `idle`, `ready`, `attack`, `cast`). Generated 3 unique quadruped sheets (`frame_bloom`, `frame_gale`, `frame_stone`) and 3 temporary hue-shifted quadruped variants (`frame_tide`, `frame_ember`, `frame_umbra`) via `tools/recolor-quadruped.mjs` when `image-generator` hit `HTTP 429`.
3. **Approved Stack Switch to Godot 4.7.2 Mono (.NET 10 / C#) (`28e5f68`, Decision #17)**: Switched active runtime to `godot/` for >2GB native desktop/mobile asset scaling, real 3D HD-2D volumetric lighting/DoF/shaders, and non-static animated diorama arenas & quadruped rigs, keeping `src/` intact as archived Phase 0–2 reference.
4. **Prompt 1 — 2.5D/3D Modular Rigging Architecture (`7b5bda3`)**: Built `ModularRigModel.cs` (`ClassCatalog` + `BodySocketCatalog` for 23 calibrated 3D layouts), `[GlobalClass]` C# Resource schemas (`CreatureClassData`, `PartData`, `SocketTransformData`, `BodyData`, `CreatureGenomeResource`), perspective-safe `modular_part_spatial.gdshader` (`billboard_mode` 0/1/2 + `depth_layer_bias` + palette swap), and `ModularCreature3D.tscn` with 6 `Marker3D` sockets (`SocketBack`, `SocketTail`, `SocketEars`, `SocketHorn`, `SocketEyes`, `SocketMouth`).
5. **Prompt 2 — 23 Unique Bodies & 216 Distinct Part Varieties (`3066ea7`)**: Built deterministic pixel-art raster pipeline (`tools/godot-art/` + `tools/generate-godot-parts.mjs`) generating 23 `64x48` body PNGs + `.tres` and 216 part PNGs + `.tres` (6 classes × 6 varieties × 6 slots) with strict **MD5 + alpha-silhouette uniqueness enforcement** (zero palette-swap duplicates) and exact `res://Assets/` casing.
6. **Prompt 3 — 36 Pure Archetypes & Procedural Randomizer (`0761a38`)**: Added `ModularGeneticsModel.cs`, `GeneLocusResource.cs`, upgraded `CreatureGenomeResource.cs` to 8 `D / R1 / R2` loci, generated `pure_01.tres`..`pure_36.tres` (covering all 23 bodies, homozygous `D == R1 == R2`), registered `CreatureRegistry` autoload in `godot/project.godot`, added `CreatureGenerator.cs` (`PureClass` / `WeightedClass` / `FullHybrid` + 6-card deck compiler with `1.10x` class synergy), and added 3 shader color harmonies (`ClassUnified`, `AccentPreserved`, `SplitComplement`).
7. **Prompt 4 — Punnett Square Mendelian Breeding Engine (`79f6086`)**: Added `BreedingEngineCore.cs` & `BreedingEngine.cs` with exact parental allele weights (`37.5% D / 9.375% R1 / 3.125% R2` per parent = `50% + 50% = 100%`), `CalculateBreedingProbabilities` (exact analytical breakdown summing to `100.0%` per locus), and `BreedAndMount`. Verified across 1,000 `pure_01` × `pure_07` crosses in both `MenagerieTests.csproj` and Godot headless.
8. **Interactive 3D Creature Lab & sRGB Shader Fix (`6e0a535`, `f20f529`)**: Built `CreatureLab.tscn` + `CreatureLabController.cs` (wired to Title Screen in `MainController.cs`) with free orbit/zoom camera, 4 angle presets, 3 billboard modes, archetype browser, manual 23-body / 216-part swapper, randomizer, and live Mendelian breeding lab. Visually inspected Vulkan captures and fixed a **linear-vs-sRGB classification bug** in `modular_part_spatial.gdshader` (`pow(tex.rgb, 1/2.2)` before luma/chroma/magenta checks) so magenta accents and dark-gray legs swap cleanly into every class palette.

---

## 6. Active Godot 4.7.2 Project File Map (`godot/`)

- **`godot/Core/` (Pure C#, zero Godot imports, deterministic `RngStream`)**:
  - `RngStream.cs`, `Models.cs`, `ContentRegistry.cs`, `GenomeModel.cs`, `SaveSystem.cs`
  - `BattleState.cs`, `BattleDamage.cs`, `BattleStatus.cs`, `BattleEngine.cs`, `BattleAi.cs`
  - `ModularRigModel.cs` (**9 classes** + 23 calibrated 3D socket layouts)
  - `ModularGeneticsModel.cs` (8-locus `GeneLocus`, **54 pure archetypes**, procedural randomizer, 6-card deck compiler)
  - `BreedingEngineCore.cs` (Punnett-square Mendelian breeding + exact pre-breed probability calculator)
- **`godot/Scripts/Resources/` (`[GlobalClass]` Godot Resources)**:
  - `CreatureClassData.cs`, `SocketTransformData.cs`, `BodyData.cs`, `PartData.cs`, `GeneLocusResource.cs`, `CreatureGenomeResource.cs`
- **`godot/Shaders/`**:
  - `modular_part_spatial.gdshader` (sRGB-classified palette swapper, `billboard_mode` 0/1/2, `depth_layer_bias`, warm rim light)
  - `creature_billboard.gdshader`, `water_flow.gdshader`, `bio_pulse.gdshader`, `foliage_sway.gdshader`, `sunbeam.gdshader`
- **`godot/Game/`**:
  - `CreatureRegistry.cs` (**Autoload** in `godot/project.godot`: **9 classes**, 23 bodies, 216 parts, **54 pure presets**)
  - `ModularCreature3D.cs` (6-`Marker3D` perspective-safe rig + `ApplyColorHarmony`)
  - `CreatureGenerator.cs`, `BreedingEngine.cs`, `CreatureLabController.cs`
  - `MainController.cs`, `BiopunkDioramaArena.cs`, `ModularCreatureRig3D.cs`, `QuadrupedPartArt.cs`, `PixelTextureFactory.cs`, `UiHelper.cs`, `PlaceholderPartTextures.cs`, `RigOrbitVerification.cs`
- **`godot/Scenes/`**:
  - `Main.tscn` (Title Screen → 3v3 Battle Arena or 3D Creature Lab)
  - `CreatureLab.tscn` (Interactive 3D Creature Lab & Breeding Sandbox)
  - `creatures/ModularCreature3D.tscn` (Reusable 6-`Marker3D` modular creature scene)
  - `creatures/RigOrbitVerification.tscn` (Full automated headless verification harness for Prompts 1–4)
- **`godot/Assets/` & `godot/Data/`**:
  - `Assets/bodies/body_01.png`..`body_23.png` + `Data/bodies/body_01.tres`..`body_23.tres`
  - `Assets/parts/{eyes,ears,mouth,horn,back,tail}/` (216 PNGs) + `Data/parts/{slot}/` (216 `.tres`)
  - `Data/presets/pure_01.tres`..`pure_54.tres` (**54** homozygous archetypes)
  - `Assets/Creatures/frame_*.png` (6 quadruped 4-pose sheets) + `Data/combat/*.json`, `Data/strings/en.json`, `Data/meta.json`
- **`godot/Tests/MenagerieTests.csproj`**:
  - `Program.cs`: runs PRNG, ContentRegistry/Genome, ModularRigSpecs, 239-asset SHA-256 uniqueness, **54 Pure Archetypes & Randomizer**, 1,000-cross Mendelian Breeding, Battle Determinism/Save Checksum, and 10,000-battle balance sim.
- **`tools/`**:
  - `tools/generate-godot-parts.mjs` + `tools/godot-art/{drawPrimitives,bodies,partsFace,partsBody}.mjs`
  - `tools/generate-godot-presets.mjs`
  - `tools/pack-creature-sheet.mjs`, `tools/recolor-quadruped.mjs`, `tools/generate-redesign-manifest.mjs`, `tools/sim-battle.ts`, `tools/validate-data.ts`

---

## 7. Persisted `/learn` Rules, Pitfalls & Runbooks (`.agents/`)

All learned rules are committed inside `.agents/rules/` and `.agents/skills/`:

### A. Shader & Art Pipeline (`.agents/rules/hd2d-art-pipeline.md` & `.agents/skills/hd2d-asset-pack/SKILL.md`)
- **Godot Forward+ Linear vs. sRGB Shader Rule**: `uniform sampler2D sprite_tex : source_color` returns **linear RGB** in fragment shaders. Always convert back to perceptual sRGB (`vec3 srgb = pow(max(tex.rgb, vec3(0.0)), vec3(1.0 / 2.2));`) before classifying dark outlines, grayscale ramps, or magenta accent masks (`PAL.ACCENT = [225, 40, 210]`).
- **Exact `res://` Casing**: Godot folders are capitalized (`res://Assets/`, `res://Data/`, `res://Scripts/`, `res://Scenes/`). Always match exact disk casing in `.tres` files so exported PCKs and Linux/macOS builds never fail.
- **Quadruped Anatomy Lock**: Horizontal chubby bean-loaf quadrupeds on 4 stubby legs (wider than tall, no bipedal torso in `idle`/`ready`/`attack`; rear onto hind legs only in `cast`).
- **Anti-Recolor Enforcement**: Every generated body (`23`) and part (`36` per slot) must pass BOTH unique MD5/SHA-256 AND unique alpha-silhouette hash checks.
- **HD-2D Packing Runbook**: Request `1x4` horizontal strips on flat `#1C1E24` charcoal (no floor shadows/text/borders); pack via `npm run pack:creature -- <in> <out> --tolerance=28 --frame-size=128` (`--tolerance=22` for dark-eyed creatures); visually verify every packed PNG.

### B. Windows & Offline Environment (`.agents/rules/windows-env.md`)
- **Offline `.NET` CLI in Sandboxes**: Redirect `DOTNET_CLI_HOME`, `NUGET_PACKAGES`, `APPDATA`, and `LOCALAPPDATA` to `$PWD\godot\.godot\{dotnet,nuget,appdata,localappdata}` so `dotnet build` and `dotnet run` succeed 100% offline using `godot/nuget.config`.
- **Godot Mono Headless**: Must run with `BypassSandbox: true` on Windows because `GodotSharp` reads assemblies/known folders outside the workspace (`SHGetKnownFolderPath`).
- **PowerShell 5.1**: Never chain commands with `&&` (causes `ParserError`); use newline-separated statements.
- **Git on Windows**: On the original laptop `git` wasn't on PATH (used GitHub Desktop's bundled `git.exe`); on a new device use standard `git` if on PATH.
- **Hot Battle Simulation Loops**: Never use `structuredClone` (JS) or heavy reflection serialization inside 10,000-battle loops — use manual field cloning (`cloneBattleState` / C# value/field copy) to keep 10k battles under ~2.5s.
- **Playwright (legacy web archive)**: Keep `workers: 1` and `test.setTimeout(120000)`; run `test:e2e`/`test:offline` outside sandbox with port `4173` free.

### C. Economy, Offline & Canon Rules (`.agents/rules/`)
- **Economy (`economy-and-gacha.md`)**: Earned currency only; rates/pity/costs in validated data files; `sim:gacha` (1,000,000 pulls) must match configured rates within `0.15` percentage points, never exceed hard pity (`80`), and guarantee featured Legendary on 2nd hit. First Epic within ~2h, first Legendary via pity within ~12–15h. Wild-tamed creatures are Common/Uncommon only.
- **Offline (`offline-and-pwa.md`)**: Zero runtime network requests; no real-clock gameplay timers (use in-game day counter); persist all RNG stream states in checksummed atomic saves with Export/Import.
- **Story Canon (`story-canon.md`)**: `docs/STORY_BIBLE.md` is single source of truth; dialogue boxes ≤ 140 chars, one idea per box; all player-visible strings keyed in data; flag placeholders with `placeholder: true`.

---

## 8. Latest Verified Checkpoints & Known Issues

### Last Verified Results (All Passing on `main` @ `f20f529`)
- `dotnet build godot/ProjectMenagerie.csproj -c Debug --no-restore` → **`0 Warning(s), 0 Error(s)`**
- `dotnet run --project godot/Tests/MenagerieTests.csproj -c Release --no-restore`:
  - `[OK] PRNG determinism & serialization`
  - `[OK] ContentRegistry & GenomeModel`
  - `[OK] ClassCatalog (**9 classes**) & BodySocketCatalog (23 calibrated 3D socket configs)`
  - `[OK] Modular library verified (23 unique body PNGs/.tres + 216 unique part PNGs/.tres)`
  - `[OK] **54 Pure Archetypes (.tres + 23/23 bodies) & Deterministic ModularCreatureGenerator`**
  - `[OK] Mendelian BreedingEngineCore (1000 crosses pure_01 x pure_07: class=49.9%, horn=54.0%; exact 37.5/9.375/3.125 weights verified)`
  - `[OK] Battle determinism (6 rounds, winner=player) & Save checksum`
  - `[OK] C# sim:battle (10000 battles in 2.48s, median=8 rounds, class win rates 47.74%–53.63%)`
- `Godot --headless --path godot res://Scenes/creatures/RigOrbitVerification.tscn`:
  - `[OK] RigOrbitVerification passed (23 .tres bodies + 216 .tres parts x 4 angles x 3 billboard modes)`
  - `[OK] Prompt 3 verified (CreatureRegistry autoload: **9 classes**, 23 bodies, 216 parts, **54 pure presets** + deterministic randomizer & 6-card decks)`
  - `[OK] Prompt 4 verified (1000 crosses pure_01 x pure_07: class=50.2%, body=49.3%, 100% R1/R2 retention + direct ModularCreature3D mount & 6-card deck)`
- `Godot --headless --path godot --quit-after 3 res://Scenes/CreatureLab.tscn` → exit `0`, zero errors.
- Live Vulkan Forward+ 3-frame preview of `CreatureLab.tscn` visually inspected & verified.

### Known Issues & Open Placeholders
1. **3 Temporary Quadruped Sheets**: `frame_tide.png` (`Brine-Tot`), `frame_ember.png` (`Fever-Pup`), and `frame_umbra.png` (`Hymn-Doll`) are currently crisp hue-shifted quadruped variants of `Moss-Kin`/`Marrow-Cub` awaiting `image-generator` quota reset for unique art.
2. **NuGet Local Path on New Device**: `godot/nuget.config` points to `C:\Godot\Godot_v4.7.2-stable_mono_win64\GodotSharp\Tools\nupkgs`. Update that single path if Godot 4.7.2 is installed in a different directory on the new device.
3. **Remaining `[PLACEHOLDER]` Data**: `godot/Data/combat/parts.json` (36 legacy combat parts), `cards.json` (24 cards), `passives.json` (12 passives), `statuses.json` (7 statuses), `godot/Data/story/world.json`, and 3 keys in `godot/Data/meta.json` (`app.title`, `app.subtitle`, `phase0.previewNotice`).
4. **Battle ↔ Modular Lab Bridge**: `CreatureLabController.cs` currently compiles the 6-card deck and previews bred creatures in 3D, while `MainController.cs`'s 3v3 battle still spawns from the 6 starter frames (`frame_tide`..`frame_umbra`). Bridging `CreatureGenomeResource` teams directly into 3v3 battle is a clean next step alongside Phase 3.

---

## 9. Recommended Next Steps on the New Device

1. **Run `/resume-session`** in your new chat on the other device (or point the agent to `gamebrief.md` + `docs/PROJECT_STATE.md`).
2. **Phase 3 (Summoning System in Godot 4.7.2 C#)**:
   - Implement pure C# `SummonEngine.cs` (`godot/Core/`) with dedicated saved `RngStream`, Starter/Standard/Featured/Part banners, pity (`10` Epic, `60` soft / `80` hard Legendary, 50/50 featured guarantee), Echo duplicate conversion, and `1,000,000`-pull `sim:gacha` verification in `godot/Tests/`.
   - Build the Godot 4.7.2 Summoning Shrine UI (exact rates, pity counters, pool, last 200 pulls, spend confirmation, skippable summon reveal onto `ModularCreature3D.tscn`) + Collection Codex.
3. **Interview Rounds 4 & 5**:
   - Run `/interview-round` for **Round 7 (Chapters and Set Pieces)** to lock canon for Phase 5 (boss styles, chapter count, twists, set pieces).
4. **Bridge Bred/Summoned Creatures into 3v3 Battle**:
   - Allow saving bred/summoned `CreatureGenomeResource` creatures into the player's roster in `user://slot_0.json` and selecting them in `MainController.cs` Team Select to fight in the 3D Biopunk Trench-Bastion arena.
