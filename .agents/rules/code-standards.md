---
trigger: glob
globs: "*.ts, *.tsx, *.mjs"
description: TypeScript and tooling conventions for this project.
---

# Code standards

- TypeScript strict. No any without a one-line reason. Prefer discriminated unions to flags.
- src/core is pure and deterministic. An ESLint rule bans Math.random and Date.now there. Side effects live only in src/game, src/ui, src/save, and tools.
- Functions are 60 lines or fewer and files 300 lines or fewer. Extract before exceeding.
- Every public function in src/core has a unit test. Every JSON content file has a schema and a validation test. Every id reference must resolve at load.
- **Node-safe pure modules**: Never import `phaser` at top level in pure math, pixel, or slicing modules imported by Vitest or `tsx` tools (Node throws `window is not defined`); keep pure math in standalone `.ts` modules (`isoMath.ts`, `springPhysics.ts`, `sliceMath.ts`, `pixelDraw.ts`).
- **Phaser 3 WebGL shaders**: Extend `Phaser.Renderer.WebGL.Pipelines.SinglePipeline` when sampling neighbor texel offsets on `uMainSampler` (avoids `MultiPipeline` `%count%`/`%forloop%` limits), and guard pipeline registration/use with `renderer instanceof Phaser.Renderer.WebGL.WebGLRenderer` so Canvas fallback never crashes.
- UI works with keyboard, mouse, and touch. Tap targets are 44 px or larger. Respect prefers-reduced-motion. Never rely on color alone: classes use a shape or icon plus color.
- Comments explain why, not what. Commit messages use conventional commits.
- No new runtime dependency without asking. Pin versions and list them in docs/DECISIONS.md.
