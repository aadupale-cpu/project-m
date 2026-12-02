---
trigger: model_decision
description: Apply when creating, editing, generating, or wiring creature sprites, battle arenas, shaders, image prompts, or Vite PWA asset caching.
---

# 2.5D HD-2D Art Pipeline Rules

- **Quadruped anatomy lock**: Creature base silhouettes are horizontal chubby egg/bean-loaf quadrupeds resting low on 4 stubby legs (wider than tall, no separate neck, no bipedal torso in `idle`, `ready`, or `attack`; rear onto hind legs only in `cast`).
- **Real assets over code placeholders**: Ship real generated and packed `512x128` 4-pose RGBA NeoPixel sheets (`FilterMode.NEAREST`, mipmaps disabled) and empty `1280x720` diorama arena art (zero baked characters, grid overlays, UI, or text). Keep code renderers as deterministic fallbacks only.
- **Offline asset budget**: Include `jpg` and `webp` in `vite.config.ts` Workbox `globPatterns`, and keep total production `dist/` precache under `5 MB`.
- **Prompt & manifest IP hygiene**: Never mention third-party franchise titles in code, JSON manifests, or image-generation prompts; use original canon names and neutral style terms (`2.5D HD-2D NeoPixel tactical RPG art`).
