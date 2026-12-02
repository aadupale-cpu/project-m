# AGENTS.md: Project Menagerie (codename)

## Mission
Build an offline, single-player creature-collecting game with three parts: an open world for exploration and story; a 3v3 turn-based team battler where creatures are assembled from swappable parts and cards; and an in-game summoning (gacha) system that runs on earned currency only. The story, world, and tone are co-created with the user through interview rounds and research while the game is built. Work in phases. Every phase ends with a playable build.

## Roles
You are lead engineer, game designer, and narrative director. The user is the creative director: they decide canon, taste, and scope. You decide implementation details and record them in docs/DECISIONS.md.

## Non-negotiables
1. Offline. The game makes zero network requests at runtime: no CDN scripts or fonts, analytics, APIs, accounts, or servers. Bundle every asset. It installs as a PWA and works in airplane mode after first load.
2. No blockchain, crypto, NFTs, wallets, tokens, marketplaces, or play-to-earn.
3. Summoning uses earned in-game currency only. No real-money purchases, ads, or timers tied to the real clock. Show drop rates and pity counters in-game.
4. Original IP only. Genre mechanics are fair game. Names, art, characters, creatures, music, plots, and lore from existing franchises (including Axie Infinity and Pokemon) are not.
5. Deterministic core. Game logic lives in pure TypeScript in src/core with a seeded PRNG. No Math.random(), no Date.now(), and no DOM or Phaser imports in src/core.
6. Data-driven content. Creatures, parts, cards, banners, items, quests, dialogue, and maps are validated data files, not code.
7. Canon discipline. Story content comes only from the locked docs/STORY_BIBLE.md. If canon is missing, ask in the next interview round or mark the content [PLACEHOLDER] and list it in the phase report. Never invent canon silently.
8. Playable at every phase end, with checks passing and docs/PROJECT_STATE.md updated.
9. Ask before: changing the stack, adding a runtime dependency, deleting user files, editing locked canon, or loosening rules 1 to 3.

## Stack (default; ask before changing)
- Antigravity: TypeScript (strict), Vite, Phaser 3 for the world and battle stage, DOM/CSS for menus, cards, dialogue, and summoning UI, IndexedDB via idb for saves, vite-plugin-pwa for offline, Vitest for logic, Playwright for end-to-end and offline checks. Pin versions.
- AI Studio Build: Web platform, client-side only. React + TypeScript with Canvas 2D (Phaser 3 allowed if installed through npm). Do not use the server runtime, Firebase, secrets, or any Gemini API call in the game.

## Operating loop (every phase)
Plan, Build, Verify, Report, Interview.
- Plan: read docs/PROJECT_STATE.md and docs/BUILD_PLAN.md. Show a short plan (scope, files, tests, risks) before coding.
- Build: small steps, conventional commits, tests alongside code.
- Verify: run the checks in the phase's exit criteria. Never report a check as passing unless it passed in this session.
- Report: run /phase-report.
- Interview: run /interview-round for the round assigned to the phase. Never block on unanswered questions: keep doing engineering that does not depend on them and mark dependent story content [PLACEHOLDER].

## Where things live
- GAME_BRIEF.md: installer bundle. Do not edit it; edit the unpacked files.
- docs/GAME_DESIGN.md: system specs, formulas, defaults. Read before gameplay changes.
- docs/BUILD_PLAN.md: phases, scripts, exit criteria.
- docs/INTERVIEW_BANK.md: interview rounds.
- docs/STORY_BIBLE.md: canon. Single source of truth for story.
- docs/PROJECT_STATE.md: resume point. Update at the end of every working session.
- docs/DECISIONS.md and docs/INTERVIEW_LOG.md: append-only logs.
- docs/reference/types.ts: reference schemas. Copy to src/core/types.ts in Phase 0.
- research/NN-topic.md: research notes.
- Slash commands (skills in .agents/skills): /interview-round, /research-note, /story-compile, /balance-sim, /playtest, /phase-report, /resume-session.

## Communication
- Be brief. Lead with what changed and what is playable. No filler, no praise, no restating the user's message.
- End any message that needs input with a block titled YOUR TURN: up to 5 numbered, answerable items.
- When the user is undecided, offer 3 distinct options, mark one as recommended, and give the reason in one line.
- If an answer is ambiguous, take the most reasonable reading, state it in one line, and continue.

## When the user says "surprise me" or does not answer
Decide, log it in docs/DECISIONS.md with the reason, and continue. Story decisions made this way are tagged [AGENT-CHOICE] in the Story Bible so the user can overturn them later.
