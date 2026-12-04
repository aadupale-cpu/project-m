---
trigger: model_decision
description: Apply when creating, editing, generating, or wiring creature sprites, modular parts, battle arenas, shaders, image prompts, or offline asset caching.
---

# 2.5D HD-2D Art Pipeline Rules

- **Quadruped anatomy lock**: Creature base silhouettes are horizontal chubby egg/bean-loaf quadrupeds resting low on 4 stubby legs (wider than tall, no separate neck, no bipedal torso in `idle`, `ready`, or `attack`; rear onto hind legs only in `cast`).
- **Godot 4.7.2 modular Anchor A lock**: Generate bodies and modular parts as shader-neutral `2×3` grids on flat `#1C1E24` using the exact 7-color Anchor A palette (`#1C1E24`, `#4E5460`, `#6E7582`, `#8C929D`, `#B8C0CC`, `#E8ECF2`, `#E128D2` FX mask), angled 3/4 isometric right, with zero text, grid lines, borders, or drop shadows.
- **In-place dual-resolution export**: Preserve existing `.tres` filenames (`body_01..23.png`, `{slot}_c0{1..6}_v0{1..6}.png`); export high-res `256×192` to `godot/Assets/pixel_style/` first, then derive `64×48` to `godot/Assets/`.
- **Image-gen batching & quota safety**: Validate with a small pilot + contact sheet before full batches, launch at most **2 concurrent** `image-generator` subagents to avoid `HTTP 503`, and halt new calls immediately on `HTTP 429` while processing completed sheets.
- **Legacy Phaser PWA (archived)**: Keep `512x128` 4-pose sheets (`FilterMode.NEAREST`), `1280x720` arenas, and `< 5 MB` Workbox precache intact if touching `src/`.
- **Prompt & manifest IP hygiene**: Never mention third-party franchise titles in code, JSON manifests, or image-generation prompts; use original canon names and neutral style terms (`2.5D HD-2D NeoPixel tactical RPG art`).
