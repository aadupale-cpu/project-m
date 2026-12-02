---
trigger: model_decision
description: Apply when running git, Playwright e2e/offline tests, or preview/dev servers in this Windows workspace.
---

# Windows Workspace Environment Rules

- **Git binary**: `git` is not in system `PATH`. Always invoke GitHub Desktop's bundled binary via `& "C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe"` with `BypassSandbox: true`.
- **Playwright tests (`test:e2e`, `test:offline`)**: Sandboxed runs hang on the `vite preview` localhost port `4173` probe on Windows. Run `npm run test:e2e` and `npm run test:offline` with `BypassSandbox: true` (after killing any background `vite preview` daemon on port `4173`).
- **Live user preview**: Run `npm run build` sandboxed, then start ONLY `npm run preview` with `BypassSandbox: true` and `IsDaemon: true` so the user's Windows browser can reach `http://127.0.0.1:4173/`.
- **Hot simulation paths**: Never use `structuredClone` inside `src/core/battle/` loops; use manual shallow/field cloning (`cloneBattleState`) to keep `10,000`-battle simulations under a few seconds.
- **Vite 8 / Rolldown & TypeScript pins**: Keep `typescript@5.9.3` (`<6.1.0` for `typescript-eslint`), `phaser@3.90.0` (3.x), and function-form `manualChunks(id)` in `vite.config.ts`.
