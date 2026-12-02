# Art Bible: 2.5D HD-2D Neo-Pixel Standard

## 1. Visual Identity
- **Projection**: True `2:1` isometric orthographic for terrain tiles, dioramas, and props (`128x64` base footprint); `3/4` isometric view for creatures.
- **Pixel Density & Outlines**: Crisp HD neo-pixel art (`64x64` to `128x128` logical grid, Phaser `pixelArt: true`, `FilterMode.NEAREST`), using dark colored outlines (sel-out) and zero blurry anti-aliasing.
- **Lighting & Atmosphere**: Top-left warm golden key light with cool slate/indigo shadow bounce, warm volumetric sunbeams, floating atmospheric particles, soft oval drop shadows beneath creatures, and a subtle dark vignette.
- **Tactical Clarity**: Toggleable translucent glowing tactical grid overlay on arena tiles (glowing blue for ally/movement range, glowing amber for valid attack targets).

## 2. Creature Design Grammar (Chibi + Body Horror)
- **Body Types**: Quadruped horizontal chubby egg/bean-loaf silhouettes resting low on 4 stubby legs (wider than tall, NO bipedal standing torsos — rearing onto hind legs only in `cast` poses) with 6 swappable modular part slots (`Crest`, `Eyes`, `Maw`, `Mantle`, `Limbs`, `Tail`).
- **Tonal Contrast**: Candy-bright, high-contrast palettes and adorable proportions paired with grotesque, unmistakable biotech/body-horror modular traits (surgical stitches, cracked halos, crimson third eyes, bone cleavers, marrow spikes).
- **Four Tactical States**: Every creature renders cleanly in `idle`, `stance`, `attack` (leaping lunge + pixel VFX), and `cast` (glowing aura motes).

## 3. World Facade & Swap-In Palettes
- **Upper Facade**: Sunlit overgrown stone/moss/water/crystal dioramas act as the deceptive bright surface over Year 3337's biotech megacity-catacombs.
- **Swap-In Palettes**:
  - *Verdant Ruins*: Mossy stone, amber crystal, emerald/ochre/slate, golden sunbeams.
  - *Sunken Sanctum*: Wet stone, glowing teal crystal, cerulean/seafoam/indigo caustics.
  - *Cinder Caldera*: Charred basalt, glowing magma vents, crimson/molten amber/ash.
  - *Aether Spire*: Pale alabaster tiles, floating runes, lavender/gold/moonlight.

## 4. Antigravity Asset Pipeline
- `assets/raw/`: Raw isolated sprite/tile sheets on solid dark charcoal (`#1E2229`), no text labels or grid lines.
- `tools/process-assets.mjs`: Border flood-fill chroma-key (`0`/`255` alpha, preserving interior dark outlines), connected-component slicing, uniform anchor-bottom padding, and atlas JSON export.
- `public/assets/processed/{sprites,tiles}/`: Compact bundled PNGs + `atlas.json` precached for 100% offline PWA play (`dist/` total `< 5 MB`).
