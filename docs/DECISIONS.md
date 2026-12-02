# Decisions (append-only)

Format: YYYY-MM-DD | decision | reason | user or agent

2026-12-02 | Pinned Phase 0 runtime dependencies: phaser@3.90.0, idb@8.0.4 | User approved default Antigravity stack; Phaser 3.90.0 chosen over 4.x per AGENTS.md | user + agent
2026-12-02 | Pinned Phase 0 dev dependencies: vite@8.4.1, vite-plugin-pwa@2.0.0, typescript@5.9.3, vitest@5.1.2, @playwright/test@1.65.2, eslint@10.16.0, @eslint/js@10.0.1, typescript-eslint@8.74.0, globals@17.15.0, tsx@4.23.15, zod@4.6.7 | Compatible peer versions verified for Vite 8, Vitest 5, and typescript-eslint 8 | agent
2026-12-02 | Git invoked via GitHub Desktop bundled git.exe | System PATH lacks git; bundled binary initialized main branch cleanly | agent
2026-12-02 | Added devDependency @types/node@26.6.11 | Required for Node built-in types in tools/ and unit tests, and matches Vitest peer requirement | agent
2026-12-02 | Replaced structuredClone in src/core/battle/state.ts with manual cloneBattleState | Cut 10,000-battle sim:battle runtime from 64.62s to 2.71s while preserving immutability | agent
2026-12-02 | Tuned Phase 1 starter combat data (frames, cards, passives) via sim:battle | Initial run: tide 49.54%, ember 55.18%, bloom 44.50%, gale 59.02%, stone 37.71%, umbra 53.88% (part_umbra_tail 63.25%). Final run (10,000 battles, 2.71s, median 8 rounds): tide 53.98%, ember 52.19%, bloom 48.36%, gale 49.04%, stone 48.38%, umbra 48.50%; max part/card delta +7.68 pts (card_bloom_mantle 57.68%) | agent
2026-12-02 | Round 2 Probe 5C [AGENT-CHOICE]: descend straight into the excised catacomb sector after dark | User replied "5E (Surprise me)"; bold survival-horror descent hooks directly into the megacity-catacombs & once-human conversion mystery | agent
2026-12-02 | Updated art direction to 2.5D HD-2D neo-pixel isometric arenas + 3/4 chibi modular bodies (canonVersion 3) | User provided 2.5D HD-2D Asset & Prompt Bible PDF; Phaser 3 stack kept with pixelArt: true, Node asset processor, and procedural modular pixel creature layers | user + agent
2026-12-02 | Round 3 [AGENT-CHOICE] Creatures & classes locked at canonVersion 4 (Ichor/Pyre/Spore/Nerve/Marrow/Choir castes; clinical-folk names Brine-Tot/Fever-Pup/Moss-Kin/Twitch-Pip/Marrow-Cub/Hymn-Doll; porcelain-plush chibi + human vestiges; Splinters of the Returned legendaries; Eyes emotional anchor) | User replied "1. surprise me" while requesting preview server first; all choices tagged [AGENT-CHOICE] so user can overturn any time | agent
