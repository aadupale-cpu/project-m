---
name: hd2d-asset-pack
description: Generates, slices, quantizes, and visually verifies Godot 4.7.2 2x3 modular creature/part sprite sheets (Anchor A) and legacy 4-pose HD-2D sheets/arenas. Use when adding or redesigning creatures, modular parts, tiles, or arenas.
---

# HD-2D Asset Packing Runbook

## Godot 4.7.2 Modular 2×3 Sheets (Active)

1. **Pilot & Concurrency**:
   - For large runs (`DesignGenRef/Master-prompt.md`), start with a small pilot (e.g., 1 body sheet + 1 class) before running all 40 sheets.
   - Launch at most **2 concurrent** `image-generator` subagents (`HTTP 503` spikes at 4+). Include Anchor A verbatim, 3-col × 2-row layout, generous `#1C1E24` padding, NO grid lines/borders/text/shadows, and 3/4 isometric right orientation.
2. **Post-Process (`tools/process-design-gen.py`)**:
   - Run `python3 tools/process-design-gen.py`. It auto-ingests newest `<sheet_stem>_*.jpg` files from the conversation artifact directory into `assets/generated/design-gen-ref/*.png`, removes `#1C1E24` via border flood-fill (preserving interior outlines), slices 2×3 cells, filters dust, quantizes to the 7-color Anchor A palette, and overwrites both `256×192` (`godot/Assets/pixel_style/`) and `64×48` (`godot/Assets/`).
3. **Visual Verification**:
   - Inspect generated `contact_*.png` sheets via `read_file` for slicing bleed, orientation, `#1C1E24` halos, and `#E128D2` FX masks.
4. **Quota / Capacity Fallback (`HTTP 429` / `503`)**:
   - Retry a transient `HTTP 503` at most once. On `HTTP 429` (`RESOURCE_EXHAUSTED`), stop launching `image-generator` calls immediately, run `python3 tools/process-design-gen.py` on completed sheets, and log remaining sheets in `docs/PROJECT_STATE.md` / handoff docs.

## Legacy Phaser PWA (Archived)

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
