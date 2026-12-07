# Liela (Project M) — Asset & Tool Evaluation (Beta P1)

## 1. Grounding Constraints
- **Target Engine**: Godot 4.7.2 Mono (`.NET 10` / C# only), `1280×720` `canvas_items` stretch (`expand`), `default_texture_filter=0` (`NEAREST`), mobile portrait-first safe area (`>=48dp` touch targets).
- **World & Art Direction**: Year 3337 biopunk megacity-catacombs; `2:1` isometric dioramas; `3/4` isometric right-facing quadruped bean-loaf creatures (`64×48` base / `256×192` pixel-style, crisp `#1C1E26` sel-out outlines).
- **Modular Trait-Graft Pipeline**: `ModularCreature3D` requires shader-neutral 7-color Anchor A grayscale bodies (`23`) and `6`-slot swappable parts (`216`) aligned to `Marker3D` sockets so `modular_part_spatial.gdshader` can recolor 9 classes + Rare Shiny palettes.
- **UI Motif (`canonVersion: 11`)**: Sunlit porcelain & brass reliquary frames (`#151923` deep slate, `#F4EFE6` porcelain, `#C9A255` brass, gold suture accents).
- **License Rule**: Zero non-commercial packs in shipping builds (marked `Prototype Only`); zero AI-generated runtime assets; `DesignGenRef/` stays untouched.

---

## 2. Candidate Comparison Table (26 Candidates)

| # | Candidate | Category | Style / Biopunk Fit | Projection / Scale | License | Integration Effort | Verdict |
|---|---|---|---|---|---|---|---|
| 1 | **SpriteCast** (`Sunghwan0112/spritecast`) | Composer Tool | High for overworld NPCs/props; **conflicts** with Anchor A modular creature parts | `2:1` iso / custom camera, Godot 4 export | MIT (tool); user owns output | Medium (Windows desktop + Playwright) | **Adopt Now** (Overworld NPCs/Props only) |
| 2 | **Isometric Monster Generator** (Antahonist) | Composer Tool | Low-Mid: pre-rendered 3D look clashes with crisp `NEAREST` neo-pixel sel-out | Isometric 3D-to-2D renders | Free commercial (no credit; Quaternius CC in docs) | High (doesn't output Anchor A socket parts) | **Skip** |
| 3 | **Spell of Mastery Composer** (NancyGold) | Composer Tool | Low: classic high-fantasy humanoids, not 3337 quadruped bean-loaves | Top-down/3/4 RPG sheets | CC BY 4.0 (commercial OK w/ credit) | High (conflicts with 6-slot `Marker3D` rig) | **Skip** |
| 4 | **Animated Isometric Mechanoid** (Engvee) | Creature | Mid-High (cyber-industrial boss/warden reference) | Isometric, `180p–320p` hi-res frames | Commercial OK (sprites only) | High (too hi-res vs `64×48` bean rigs) | **Prototype Only** |
| 5 | **Animated Isometric HellBeast** (Engvee) | Creature | Mid (dark-fantasy mutant boss reference) | Isometric, hi-res frames | Commercial OK | High (resolution & anatomy mismatch) | **Prototype Only** |
| 6 | **Engvee Free Iso Catalog** (Beetle/Ichtian/etc.) | Creature | Mid (chitin/organ silhouettes useful as reference) | Isometric, hi-res frames | Commercial OK | High (single-piece, not modular 6-slot) | **Skip** |
| 7 | **Voxel Monsters** (voxelgrove) | Creature | Low: blocky 3D voxel aesthetic clashes with hand-pixelled sel-out | 8-dir isometric voxel renders | Commercial OK (no credit req.) | Medium | **Skip** |
| 8 | **Fantasy RPG Creatures** (Electric Lemon) | Creature | Low: standard fantasy monsters, lacks biopunk suture grammar | Side/front RPG battler | Commercial OK (no credit req.) | Medium | **Skip** |
| 9 | **Gridwright Virtual Pet Kit** (sample) | Creature / UI | **High** (vintage virtual-pet egg, care & chibi proportions!) | `32×32` pixel art (clean 2×–4× integer scale) | Commercial OK (Credit req.; **No AI/NFT**) | Low (great for Egg/Care UI & icons) | **Adopt Now** (UI/Egg icons) |
| 10 | **Free Slime Mobs** (Free Game Assets) | Creature | Low: generic fantasy slimes | Top-down 4-dir | Commercial OK (CraftPix Free) | Low | **Skip** |
| 11 | **Free Sci-Fi 16×16 Aliens & Lab Props** (thedinoset) | Creature / Props | Mid (bio-lab props fit 3337, but **AI-Assisted** tag) | `16×16` top-down | Commercial OK (AI-Assisted) | Low (top-down clashes w/ `2:1` iso) | **Skip** |
| 12 | **Neon City Kit** (Mekai Games) | Environment | Mid-High (retro-futuristic 3337 megacity upper-tier facade) | Isometric pixel art | Commercial OK (no AI/NFT) | Medium (recolor to porcelain/brass) | **Prototype Only** |
| 13 | **Cyberpunk Iso City Pack** (crabcrabcrabs) | Environment | High (3337 megacity industrial-medieval contrast, **No AI**) | Isometric pixel art | Commercial OK (No AI) | Medium | **Adopt Now** (Ruins/props ref) |
| 14 | **Isometric Forest Tileset** (MrPi19) | Environment | High (`Emerald Jungle` / `Mist Shrouds` overgrown facade) | `2:1` Isometric pixel art | MIT (Commercial OK) | Low (recolorable biome tiles) | **Adopt Now** |
| 15 | **Iso Rocks & Minerals** (MrPi19) | Environment | High (`Crystal Mesa` / `Trench` stone & crystal nodes) | `2:1` Isometric pixel art | MIT (Commercial OK) | Low (direct Godot tile/prop drop-in) | **Adopt Now** |
| 16 | **Sprout Lands Asset Pack** (Cup Nooble) | Environment | Low: cozy farm top-down; **Free tier is Non-Commercial** | `16×16` top-down | **Free = Non-Commercial** | Low | **Skip** (License + Top-down) |
| 17 | **Cute Fantasy RPG** (Kenmi) | Environment | Low: medieval cozy top-down; **Free tier Non-Commercial** | `16×16` top-down | **Free = Non-Commercial** | Low | **Skip** (License + Top-down) |
| 18 | **Free Cyberpunk GUI + Research Tree** (FGA) | UI / HUD | **High** (bio-lab/research tree icons & cyber-industrial frames) | Crisp pixel UI & `32×32` icons | Commercial OK (CraftPix Free) | Low (recolor to brass `#C9A255` / slate) | **Adopt Now** |
| 19 | **Free Cyberpunk Resource Icons** (FGA) | UI / HUD | **High** (Coins, Sigils, Echo, Essence, bio-vials) | `32×32` pixel icons | Commercial OK (CraftPix Free) | Low | **Adopt Now** |
| 20 | **Free 16×16 Emote Bubbles** (Northleaf Studio) | UI / Emotes | **High** (dialogue/tame/NPC status bubbles on overworld) | `16×16` pixel art | Commercial OK (no credit req.) | Low | **Adopt Now** |
| 21 | **Free Basic Pixel RPG UI** (FGA) | UI / HUD | Mid (generic fantasy parchment; less 3337 than #18) | Pixel UI | Commercial OK (CraftPix Free) | Low | **Prototype Only** |
| 22 | **Sprout Lands UI Pack** (Cup Nooble) | UI / HUD | Low: cozy wooden farm UI; **Free tier Non-Commercial** | Pixel UI | **Free = Non-Commercial** | Low | **Skip** (License) |
| 23 | **Free Pixel Fire & Elemental Effects** (Mira Forge) | VFX | High (Pyre/Ichor/Spore hit & cast VFX) | Pixel spritesheets | Commercial OK (no credit req.) | Low | **Adopt Now** |
| 24 | **Pixel VFX & Spells** (NogitsuneGurl) | VFX | Mid-High (Choir/Nerve spell bursts) | Pixel spritesheets | Commercial OK (check ZIP LICENSE) | Low | **Prototype Only** |
| 25 | **8-bit / 16-bit SFX x25** (JDWasabi) | Audio | High (crisp 16-bit retro-pet UI & combat SFX) | `.wav` | Commercial OK | Low (pairs w/ `SynthAudio.cs`) | **Adopt Now** |
| 26 | **ChipTone SFX Generator** (SFBGames) | Audio Tool | **High** (generate custom CC0 `.wav` SFX offline) | Tool -> `.wav` | **CC0** (Zero attribution) | Low | **Adopt Now** |

---

## 3. Technical Trade-Offs (Modular Pipeline & Tools)
- **SpriteCast vs. `ModularCreature3D`**: SpriteCast excels at **overworld NPCs, companions, Caravan props, and 3337 ruins** at our exact `2:1` isometric camera angle, but it paints whole full-color sprites with baked shadows — **it cannot replace** our `23`-body / `216`-part Anchor A grayscale trait-graft sheets (`modular_part_spatial.gdshader`).
- **Spell of Mastery Composer & Isometric Monster Generator**: Both conflict with our `Marker3D` 6-slot quadruped bean-loaf rig (`DesignGenRef/`). Using them would throw away Mendelian breeding and class/shiny palette swaps.
- **Projection & Scale**: Top-down `16×16` packs (`Sprout Lands`, `Cute Fantasy`, `thedinoset`, `Free Slime Mobs`) clash with `2:1` isometric terrain and `64×48` creatures. `MrPi19` (`2:1` isometric MIT) and `crabcrabcrabs` (`No AI`) match our projection directly.

---

## 4. Prioritized Top-5 Shortlist (3337 Biopunk Vertical Slice)
1. **Free Pixel Cyberpunk GUI + Resource Icons** (`free-game-assets`) — Research tree, bio-lab HUD, and `32×32` resource icons recolored to Liela's `#151923` slate + `#C9A255` brass palette.
2. **Free 16×16 Emote Bubbles** (`northleafstudio`) — Overworld NPC, taming Bond, and dialogue state feedback bubbles.
3. **MrPi19 Isometric Rocks & Minerals + Forest Tilesets** (`mrpi19`, MIT) — `2:1` isometric terrain/crystal/ruin tiles for Mist Shrouds & Crystal Mesa.
4. **SpriteCast** (`Sunghwan0112/spritecast`, MIT) — Build-time Windows tool for `2:1` isometric overworld protagonist, companions, and Caravan props.
5. **ChipTone** (`sfbgames`, CC0) + **JDWasabi 16-bit SFX** — Crisp 16-bit UI, Bond, and boss SFX complementing `SynthAudio.cs`.

---

## 5. Packs Requiring Manual Browser Download (itch.io)
*(itch.io blocks automated direct ZIP scraping without session cookies; download these into `tmp/asset-eval/` on desktop when ready for P2):*
- `https://free-game-assets.itch.io/free-gui-for-cyberpunk-pixel-art`
- `https://free-game-assets.itch.io/free-cyberpunk-resource-pixel-art-3232-icons`
- `https://northleafstudio.itch.io/free-16x16-emote-bubbles`
- `https://mrpi19.itch.io/isometric-rocks-minerals-free-tileset-props`
- `https://mrpi19.itch.io/isometric-forest-tileset`
- `https://gridwrightstudio.itch.io/virtual-pet-pixel-art-kit-eggs-care-ui-32x32`
- `https://crabcrabcrabs.itch.io/cyberpunk-isometric-city-pack`
- `https://miraforge.itch.io/free-pixel-fire-and-elemental-effects`
- `https://jdwasabi.itch.io/8-bit-16-bit-sound-effects-pack`
- `https://sfbgames.itch.io/chiptone`
