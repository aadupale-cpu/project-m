---
name: hd2d-asset-pack
description: Generates, packs, recolors, and visually verifies 2.5D HD-2D NeoPixel 4-pose creature sprite sheets and empty diorama arenas for offline PWA use. Use when adding or redesigning creatures, tiles, or arenas.
---

# HD-2D Asset Packing Runbook

1. **Generate source art**:
   - Creatures: request a single `1x4` horizontal row (`idle`, `ready`, `attack`, `cast`) facing right in 3/4 isometric view on flat `#1C1E24` dark charcoal with NO floor shadows, ground planes, text, or borders, matching the locked quadruped bean-loaf silhouette.
   - Arenas: request a `16:9` empty courtyard diorama with ZERO creatures, grid lines, UI, or text.
2. **Inspect & normalize raw output (`read_file`)**:
   - Inspect every generated image via `read_file`. If a sprite sheet has 2 rows, crop the clean row first using PowerShell `System.Drawing`.
   - Convert arenas to `assets/raw/<id>.png` and resize to `1280x720` `.jpg` (quality `86`) under `public/assets/processed/arenas/`.
3. **Pack 4-pose creature strips (`512x128`)**:
   - Run `npm run pack:creature -- assets/raw/creature_<id>.png public/assets/processed/creatures/<id>.png --tolerance=28 --frame-size=128`.
   - Use `--tolerance=22` for dark-slate / large dark-eyed creatures so enclosed-pocket cleanup (`rgbDist <= 8`) preserves glossy pupils while clearing haloed loops.
   - Inspect the packed `512x128` PNG via `read_file` to confirm zero charcoal ovals, zero dark halo, and all detached attack/cast sparks preserved cleanly inside their quarter frame.
4. **Quota exhaustion fallback (`HTTP 429`)**:
   - Do not leave bipedal or placeholder silhouettes. Produce crisp temporary quadruped variants from an approved master sheet with `node tools/recolor-quadruped.mjs <in.png> <out.png> --hue=<deg> [--sat=<mult>]`, inspect via `read_file`, and log them in `docs/PROJECT_STATE.md` and `docs/HANDOVER.md` for regeneration after quota reset.
5. **Verify**:
   - Run `npm run generate:manifest`, `npm run check`, `npm run build` (confirm precache `< 5 MB`), then stop any preview daemon before running `npm run test:e2e` and `npm run test:offline`.
