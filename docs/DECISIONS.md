# Decisions (append-only)

Format: YYYY-MM-DD | decision | reason | user or agent

2026-12-02 | Pinned Phase 0 runtime dependencies: phaser@3.90.0, idb@8.0.4 | User approved default Antigravity stack; Phaser 3.90.0 chosen over 4.x per AGENTS.md | user + agent
2026-12-02 | Pinned Phase 0 dev dependencies: vite@8.4.1, vite-plugin-pwa@2.0.0, typescript@5.9.3, vitest@5.1.2, @playwright/test@1.65.2, eslint@10.16.0, @eslint/js@10.0.1, typescript-eslint@8.74.0, globals@17.15.0, tsx@4.23.15, zod@4.6.7 | Compatible peer versions verified for Vite 8, Vitest 5, and typescript-eslint 8 | agent
2026-12-02 | Git invoked via GitHub Desktop bundled git.exe | System PATH lacks git; bundled binary initialized main branch cleanly | agent
2026-12-02 | Added devDependency @types/node@26.6.11 | Required for Node built-in types in tools/ and unit tests, and matches Vitest peer requirement | agent
