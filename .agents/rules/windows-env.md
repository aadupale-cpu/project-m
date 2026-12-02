---
trigger: model_decision
description: Apply when running git, Playwright e2e/offline tests, or preview/dev servers in this Windows workspace.
---

# Windows Workspace Environment Rules

- **Git binary**: `git` is not in system `PATH`. Always invoke GitHub Desktop's bundled binary via `& "C:\Users\ASUS\AppData\Local\GitHubDesktop\app-3.7.1\resources\app\git\cmd\git.exe"` with `BypassSandbox: true`.
- **PowerShell 5.1 commands**: Never chain shell commands with `&&` in `run_command` (causes `ParserError`); run separate commands or newline-separated statements.
- **Playwright tests (`test:e2e`, `test:offline`)**: Sandboxed runs hang on the `vite preview` localhost port `4173` probe on Windows. Run `npm run test:e2e` and `npm run test:offline` with `BypassSandbox: true` (after killing any background `vite preview` daemon on port `4173`).
- **Headless WebGL E2E stability**: Keep `workers: 1` in `playwright.config.ts` and `test.setTimeout(120000)` on multi-battle E2E specs to prevent software-WebGL timeouts near 60s.
- **Live User Preview (Local + LAN/iPad)**: Keep `package.json` `preview` bound to `127.0.0.1` for Playwright. For iPad/phone Wi-Fi playtesting, run `npm run build` sandboxed, read IPv4 via `ipconfig`, stop any existing daemon, and run `npx vite preview --host 0.0.0.0 --port 4173 --strictPort` (`BypassSandbox: true`, `IsDaemon: true`). Note that iPad Safari over LAN HTTP supports full gameplay and IndexedDB saves, while Service Worker / PWA install requires HTTPS or `localhost`.
- **Hot simulation paths**: Never use `structuredClone` inside `src/core/battle/` loops; use manual shallow/field cloning (`cloneBattleState`) to keep `10,000`-battle simulations under a few seconds.
- **Vite 8 / Rolldown & TypeScript pins**: Keep `typescript@5.9.3` (`<6.1.0` for `typescript-eslint`), `phaser@3.90.0` (3.x), and function-form `manualChunks(id)` in `vite.config.ts`.
- **Godot 4.7.2 Mono (.NET 10 / C#)**: Installed at `C:\Godot\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe` (headless/console) and `Godot_v4.7.2-stable_mono_win64.exe` (GUI). Always run Godot commands (`--headless --import`, `--headless --quit-after 3`, or live desktop launch) with `BypassSandbox: true` so Godot Mono can read `GodotSharp` assemblies outside the workspace.
- **Offline `.NET` CLI inside sandbox**: Point `DOTNET_CLI_HOME`, `NUGET_PACKAGES`, `APPDATA`, and `LOCALAPPDATA` to `$PWD\godot\.godot\{dotnet,nuget,appdata,localappdata}` so `dotnet build godot/ProjectMenagerie.csproj` and `dotnet run --project godot/Tests/MenagerieTests.csproj -c Release` succeed 100% sandboxed and 100% offline via `godot/nuget.config`.
