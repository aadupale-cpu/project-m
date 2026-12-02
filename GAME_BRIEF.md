# Project Menagerie: Single-File Bundle

For Google Antigravity (primary) and Google AI Studio Build (alternate). Bundle version 1.0, prepared 2026-12-02.

Project: an offline, single-player creature-collecting game. It combines an open world for exploration and story, a 3v3 turn-based battler where creatures are assembled from swappable parts and cards, and an in-game summoning (gacha) system that runs on earned currency only. The story is co-written with you through interview rounds and research while the game is built.

## 1. Quick start

Requirements: Node.js LTS and Git installed.

### Antigravity
1. Create an empty folder and open it as a workspace.
2. Save this file in the folder as GAME_BRIEF.md.
3. Start a new agent chat, paste Kickoff 2A (below), and send.
4. Answer interview rounds in the compact format the agent asks for (for example: 1B 2A 3E). The agent builds while you answer.
5. In any later chat, type /resume-session.

### Google AI Studio (Build)
1. Open Build and choose the Web platform.
2. Paste Kickoff 2B, then paste this entire file below it, and send.
3. Answer Round 1. Use the GitHub tab in Settings or the ZIP export to keep the project. Continue in Antigravity when you want full offline PWA hardening.

### How the bundle works
Section 5 holds every project file (agent instructions, rules, skills, design docs, templates) as separate blocks. unpack.mjs writes them to disk exactly as written and never overwrites an existing file unless you pass --force. After unpacking, edit the unpacked files, not this one.

Platform notes (checked 2026-12-02):
- Antigravity loads AGENTS.md or GEMINI.md from the workspace root, and rule files from .agents/rules/ (each rule file needs a trigger in its frontmatter; 24 KB per file limit).
- Skills live in .agents/skills/<name>/SKILL.md and run as /<name>. Workflows are deprecated in favor of skills.
- AI Studio Build creates a React web app with an optional server runtime. This project uses the client only.
- Docs: antigravity.google/docs/rules, antigravity.google/docs/migration/workflows-to-skills.md, ai.google.dev/gemini-api/docs/aistudio-build-mode

## 2. Kickoff prompts

### 2A. Antigravity (paste into a new agent chat)

```text
Read GAME_BRIEF.md in full, then set up the project:

1. Create unpack.mjs from the script in section 3 of GAME_BRIEF.md and run: node unpack.mjs GAME_BRIEF.md
2. Read AGENTS.md, docs/BUILD_PLAN.md, and docs/GAME_DESIGN.md.
3. Run git init if this folder is not a repository, then commit the unpacked files.

Then start Phase 0 as docs/BUILD_PLAN.md describes. Show me a short plan first. In the same message, run /interview-round 1 so I can answer while you build.

Follow AGENTS.md at all times. If a file from the bundle already exists, keep mine and tell me how it differs.
```

### 2B. Google AI Studio Build (paste first, then paste this whole file under it)

```text
You are lead engineer, game designer, and narrative director for the project in the brief pasted below.

1. Create every project file defined in section 5 of the brief, at the paths given, with the contents exactly as written (skip unpack.mjs). If this environment does not load .agents/ automatically, treat AGENTS.md as always in force and run .agents/skills/<name>/SKILL.md as the procedure for the matching /command.
2. Constraints for Build: Web platform, client-side game only. Do not use the server runtime, Firebase, secrets, or any Gemini API call in the game. Everything must work with the network off once loaded. Phase 0 is satisfied by the Build scaffold; keep the folder architecture from docs/BUILD_PLAN.md.
3. First reply: confirm the files created in two lines, then send Interview Round 1 only. No game code yet.
4. After I answer, build Phases 1 and 2 as one playable vertical slice (title screen, starter team, 3v3 battle against the AI), then continue phase by phase per docs/BUILD_PLAN.md.
```

## 3. Unpacker

Save as unpack.mjs in the project root. Run: node unpack.mjs GAME_BRIEF.md

```js
// unpack.mjs: writes every project file defined in section 5 of GAME_BRIEF.md.
// Usage: node unpack.mjs [GAME_BRIEF.md] [--force]
import fs from 'node:fs';
import path from 'node:path';

const args = process.argv.slice(2);
const force = args.includes('--force');
const source = args.find((a) => !a.startsWith('--')) ?? 'GAME_BRIEF.md';
const text = fs.readFileSync(source, 'utf8');
const tick = '`'.repeat(4);
const pattern = new RegExp(
  `<!-- FILE: (.+?) -->\\r?\\n${tick}[^\\r\\n]*\\r?\\n([\\s\\S]*?)\\r?\\n${tick}`,
  'g',
);

let written = 0;
let skipped = 0;
for (const match of text.matchAll(pattern)) {
  const rel = match[1].trim();
  if (path.isAbsolute(rel) || rel.split(/[\\/]/).includes('..')) {
    console.error(`refused unsafe path: ${rel}`);
    continue;
  }
  if (fs.existsSync(rel) && !force) {
    console.log(`exists, skipped: ${rel}`);
    skipped++;
    continue;
  }
  fs.mkdirSync(path.dirname(rel), { recursive: true });
  fs.writeFileSync(rel, match[2] + '\n');
  console.log(`wrote: ${rel}`);
  written++;
}
console.log(`done: ${written} written, ${skipped} skipped`);
```

## 4. Commands and prompt library

Slash commands (Antigravity skills; in AI Studio, type the command and the agent runs the matching SKILL.md):

- /resume-session: reload context in a new chat
- /interview-round [n]: run the next (or nth) interview round
- /research-note <question>: research a topic and file a sourced note
- /story-compile: turn locked canon into game data
- /balance-sim: run battle, gacha, and economy simulations and tune
- /playtest: play the build and report issues
- /phase-report: verify exit criteria and report

Reusable prompts:

- Pitch: "Give me three pitches for <element> that fit the locked canon. Recommend one and say why in a line."
- Decide for me: "Decide all open Story Bible questions yourself, tag them [AGENT-CHOICE], and continue."
- Add content: "Add <n> frames and <n> parts for <region> using the creature design language in the Story Bible. Follow the schemas, then run /balance-sim."
- New banner: "Create a Featured banner tied to <shrine>. Follow the economy rules and run sim:gacha."
- Scope cut: "We are behind. Propose a scope cut for the current phase that keeps its exit criteria, and list what moves to the next phase."
- Audit: "Audit the repo against the non-negotiables in AGENTS.md. List violations with file paths, then fix them."
- Performance: "Profile the world scene under 4x CPU throttling at 390x844. Fix the top three bottlenecks and report before and after fps."
- Art pass: "Improve the procedural creature renderer: more silhouette variety per frame, still no external assets. Show 12 sample creatures on one screen."
- Research on demand: "Run /research-note on <topic> and give me five inspiration cards."
- Hide a twist: "Keep <topic> secret from me. Store it in docs/SECRET_CANON.md and refer to it as [SECRET-n]."

## 5. Bundle files

Each block below is one project file. The path is in the heading and in the FILE marker above the block.

### AGENTS.md
<!-- FILE: AGENTS.md -->
````md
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
````

### .agents/rules/offline-and-pwa.md
<!-- FILE: .agents/rules/offline-and-pwa.md -->
````md
---
trigger: model_decision
description: Apply when touching network access, service worker, caching, build config, asset or font loading, or adding any dependency.
---

# Offline and PWA rules

- Runtime network requests are forbidden. Before adding any dependency, confirm it makes no network calls and loads nothing from a CDN. Prefer zero-dependency solutions. Ask the user before adding a runtime dependency.
- No web fonts, remote images, or analytics. Use a system font stack.
- Precache the full app shell and every asset in the service worker (Workbox precache manifest generated by the build). Version the caches and delete old ones on activate.
- Register the service worker in production builds only. Show an "Update available" prompt instead of reloading mid-play.
- Persist saves in IndexedDB. Request persistent storage (navigator.storage.persist()) after the first save. Provide Export and Import of save files.
- Offline check, required for any phase with PWA exit criteria: load once online, block all network, reload, play a battle, save, reload again. npm run test:offline automates this and fails on any non-same-origin request.
- Never use the real clock for gameplay rules (daily rewards, banner rotation). Use the in-game day counter.
````

### .agents/rules/story-canon.md
<!-- FILE: .agents/rules/story-canon.md -->
````md
---
trigger: model_decision
description: Apply when writing or editing story, lore, names, dialogue, quests, NPCs, or region and creature descriptions.
---

# Story canon rules

- Source of truth: docs/STORY_BIBLE.md. Read it before writing any story text. Respect canonVersion and the [LOCKED], [PARKED], [AGENT-CHOICE], and [PLACEHOLDER] tags.
- Never contradict locked canon. If a new idea conflicts, propose a Bible change in the next interview round instead of shipping it.
- Voice: follow each character's voice card. Dialogue boxes are 140 characters or fewer, one idea per box, no exposition dumps. Choices set flags that matter later.
- All player-visible text lives in src/data/strings/<lang>.json under stable keys. No hard-coded strings in scenes.
- Names: run an originality check on every new proper noun. If it is a known franchise term or trademark, rename it.
- The rating and boundaries from Round 1 apply to all text, art, and encounter design.
- Placeholders: set placeholder: true in data and list them in the phase report.
- Cultural sources: when inspired by living traditions, follow the /research-note protocol, ask the user for guidance, and avoid sacred or restricted material.
````

### .agents/rules/economy-and-gacha.md
<!-- FILE: .agents/rules/economy-and-gacha.md -->
````md
---
trigger: model_decision
description: Apply when changing summoning, banners, rates, pity, currencies, drops, rewards, costs, or progression curves.
---

# Economy and summoning rules

- Currencies are earned in play only. Never add a purchasable currency, a real-money prompt, ads, or a countdown tied to the real clock.
- All rates, pity values, costs, and reward tables live in src/data/economy/*.json and are schema-validated. No magic numbers in code.
- The UI must show exact rates per rarity, pity counters, the pool contents, and the last 200 pulls. Confirm before spending. No auto-spend.
- Summoning uses its own PRNG stream. Persist its state after every pull in the same save transaction as the result.
- After any change, run npm run sim:gacha (Monte Carlo, at least 1,000,000 pulls). Observed rates must match configured rates within 0.15 percentage points, hard pity must never be exceeded, and the featured guarantee must hold.
- Targets (tunable in interviews): first Epic or better within about 2 hours of play; first Legendary through pity within about 12 to 15 hours of focused play; no main-story gate that requires a specific summon.
- Wild-tamed creatures are Common or Uncommon only. Rare and above come from summoning, story rewards, and bosses.
````

### .agents/rules/code-standards.md
<!-- FILE: .agents/rules/code-standards.md -->
````md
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
- UI works with keyboard, mouse, and touch. Tap targets are 44 px or larger. Respect prefers-reduced-motion. Never rely on color alone: classes use a shape or icon plus color.
- Comments explain why, not what. Commit messages use conventional commits.
- No new runtime dependency without asking. Pin versions and list them in docs/DECISIONS.md.
````

### .agents/skills/interview-round/SKILL.md
<!-- FILE: .agents/skills/interview-round/SKILL.md -->
````md
---
name: interview-round
description: Runs one story-interview round with the user (multiple-choice questions, a scenario probe, a canon card, lock/edit/park) and updates the Story Bible. Use when a phase calls for an interview, when a story decision is missing, or when the user types /interview-round.
---

# Interview round

Input: a round number. Default is the next unfinished round in docs/INTERVIEW_LOG.md.

1. Read docs/STORY_BIBLE.md, docs/INTERVIEW_LOG.md, the round's section in docs/INTERVIEW_BANK.md, and any research/ notes tagged for this round.
2. Adapt the questions. Drop anything already answered. Rewrite options so they fit the canon so far. Max 5 numbered questions; one must be a scenario probe (from the bank or invented), and the others are direct questions.
3. Send ONE message in this format:

   ROUND n: Title (5 questions, about 3 minutes)
   Inspiration cards: up to 3 items from research/, each 2 lines or fewer, paraphrased, with the note number.
   For each question:
   Rn-Qk. Question text
   A) ...  B) ...  C) ...  D) ...  E) Surprise me  F) Other: ___
   Why it matters: one line on the gameplay or story effect.
   For the probe: a 2 to 3 line situation, 3 or 4 reactions, and one line on what each reaction would imply.
   Close with: Reply like "1B 2A 3E 4F:custom text 5C".

4. When the user replies, restate their choices as a Canon Card (12 lines or fewer). For each probe, state what the reaction implies for tone, theme, or character. Ask: Lock, Edit, or Park.
   - "Surprise me": decide, tag [AGENT-CHOICE], include it in the card.
   - Park: add to Open Questions with the round to revisit.
5. On Lock: update the matching Story Bible sections, bump canonVersion, append the card to docs/INTERVIEW_LOG.md, then run /story-compile for the affected areas.
6. If the user asks to keep something secret, store it in docs/SECRET_CANON.md and refer to it only as [SECRET-n] in chat.
7. Never start the next round in the same message. End with the next round's name and what gets built meanwhile.
````

### .agents/skills/research-note/SKILL.md
<!-- FILE: .agents/skills/research-note/SKILL.md -->
````md
---
name: research-note
description: Researches a question for the game's lore or design, writes a sourced note to research/, and distills inspiration cards. Use after each interview round, when a design question needs evidence, or when the user types /research-note.
---

# Research note

Input: a research question, from the round just locked or from the user.

1. State the question and why it matters to the game in two lines.
2. Search with the available web or browsing tool: at least 3 independent sources, preferring encyclopedias, museum or university pages, primary texts, and developer postmortems. If no search tool is available, say so and mark every finding UNVERIFIED.
3. Write research/NN-slug.md using the template below. Paraphrase. Quote at most 15 words per source. Record the URL and access date for each source. Never invent sources or quotes.
4. For living cultures, religions, or sacred figures: add a Respect check (what to avoid, who to ask) and get the user's guidance before anything enters canon.
5. IP check: list any franchise-specific terms found. They must not appear in the game.
6. Distill at most 5 Inspiration Cards (2 lines each: idea, then how it could map to the game). Offer them in the next interview round. They are not canon until the user picks them.

Template for the note file:

    # NN: Title
    Question and why it matters
    Findings (bullets, paraphrased, each with [source n])
    Sources (n. title, URL, accessed YYYY-MM-DD, reliability note)
    Respect check
    IP check
    Inspiration cards
    Open questions
````

### .agents/skills/story-compile/SKILL.md
<!-- FILE: .agents/skills/story-compile/SKILL.md -->
````md
---
name: story-compile
description: Converts locked Story Bible sections into validated game data (regions, quests, dialogue, lore keys, strings) with placeholders flagged. Use after a canon lock or when the user types /story-compile.
---

# Story compile

1. Read docs/STORY_BIBLE.md. List the sections locked since the last compile (compare canonVersion with src/data/story/.compiled).
2. For each, generate or update data: src/data/story/{regions,factions,cast,quests,dialogue}/*.json, strings in src/data/strings/en.json under stable keys, and lore keys for banners, shrines, creatures, and parts. Follow the schemas in src/core/types.ts.
3. Write within the rating, tone, and voice cards. Dialogue boxes are 140 characters or fewer.
4. Run schema validation and the quest-graph validator: every quest reachable, no dead ends, every flag set before it is read.
5. Emit a Story Build Report: new content, placeholders, [AGENT-CHOICE] items, and anything blocked by missing canon.
6. Add one playable proof (a scene, quest step, or dialogue) and say exactly how to reach it in the build.
````

### .agents/skills/balance-sim/SKILL.md
<!-- FILE: .agents/skills/balance-sim/SKILL.md -->
````md
---
name: balance-sim
description: Runs headless battle, summoning, and economy simulations and tunes data to meet targets. Use after changing cards, parts, stats, rewards, rates, or when the user types /balance-sim.
---

# Balance sim

1. Run npm run sim:battle (default 10,000 seeded battles per matchup), npm run sim:gacha (at least 1,000,000 pulls), and npm run sim:economy (at least 1,000 simulated playthroughs).
2. Compare results with the Balance targets in docs/GAME_DESIGN.md.
3. If out of band, change data only (not code), re-run, and record a before and after table in docs/DECISIONS.md.
4. Flag outliers: any part, frame, or card more than 8 points from the mean contribution; any class outside 45 to 55 percent overall win rate; any team above 60 percent against the field.
5. Report in 15 lines or fewer: the table, what changed, what still needs a decision from the user.
````

### .agents/skills/playtest/SKILL.md
<!-- FILE: .agents/skills/playtest/SKILL.md -->
````md
---
name: playtest
description: Plays the running build (with a browser tool if available) and reports bugs, friction, and feel issues with evidence. Use after a phase build, before a phase report, or when the user types /playtest.
---

# Playtest

1. Start the dev server or a preview build. Open it with the browser tool if you have one; otherwise run the Playwright suite and describe the results.
2. Follow the current phase's playtest script in docs/BUILD_PLAN.md.
3. Test at 1280x720 and at 390x844, in landscape and portrait.
4. For each issue record severity (blocker, major, minor), steps, expected versus actual, and a screenshot if available. Fix blockers and majors now. List minors.
5. Add a regression test for each fixed bug.
6. Report in 20 lines or fewer: what works, what was fixed, what remains.
````

### .agents/skills/phase-report/SKILL.md
<!-- FILE: .agents/skills/phase-report/SKILL.md -->
````md
---
name: phase-report
description: Verifies a phase's exit criteria and produces the phase report and updated project state. Use at the end of every phase or when the user types /phase-report.
---

# Phase report

1. Read the current phase's exit criteria in docs/BUILD_PLAN.md. Run every check. Do not mark an item done unless its check passed in this session.
2. Update docs/PROJECT_STATE.md (phase, done, next, open questions, how to run).
3. Output, 15 lines or fewer: Playable now (and how to run it); What changed; Checks (pass or fail list); Placeholders and [AGENT-CHOICE] items; Risks; Next phase and interview round; YOUR TURN items.
4. Commit with the message chore(phase-N): report.
````

### .agents/skills/resume-session/SKILL.md
<!-- FILE: .agents/skills/resume-session/SKILL.md -->
````md
---
name: resume-session
description: Reloads project context in a fresh chat and continues from the recorded state. Use at the start of any new conversation about this project or when the user types /resume-session.
---

# Resume session

1. Read docs/PROJECT_STATE.md, the last 20 lines of docs/DECISIONS.md, the last round in docs/INTERVIEW_LOG.md, and the headings and locked items of docs/STORY_BIBLE.md.
2. Run git status and git log -5 --oneline. If dependencies are installed, run npm run check.
3. Reply in 6 lines or fewer: where we are, what is playable, what is next, and any drift between docs and code.
4. Continue with the next step of the current phase unless the user redirects.
````

### docs/BUILD_PLAN.md
<!-- FILE: docs/BUILD_PLAN.md -->
````md
# Build Plan

## Scripts (create in Phase 0; names are fixed)
dev, build, preview, validate:data, check (typecheck + lint + unit tests + validate:data), test:e2e, test:offline, sim:battle, sim:gacha, sim:economy.
Validators run in tests and tools (dev dependencies). The game loads data with lightweight type guards.

## Architecture
- src/core: pure logic (rng, battle, summoning, progression, world state, quests, save migrations).
- src/data: JSON content, schemas, strings (src/data/strings/en.json).
- src/game: Phaser scenes (Boot, Title, World, Battle), procedural renderers, input.
- src/ui: DOM/CSS overlays (hand, menus, dialogue, summoning, codex) driven by a typed event bus.
- src/save: IndexedDB access, migrations, export and import.
- tools: simulators, map generator, validators.
- tests: unit, e2e, offline.
RNG streams: world, battle, gacha, loot. Each is seeded and its state is saved.

## Phases
Each phase ends playable. Round numbers refer to docs/INTERVIEW_BANK.md.

### Phase 0: Foundation (Round 1)
Deliver: scaffold, scripts, docs in place, git initialized, installable PWA with a title screen, Story Bible stub with Round 1 canon, types copied to src/core/types.ts.
Exit: check, build, and test:offline pass; the built app loads and runs with the network disabled.

### Phase 1: Core engine (Round 2)
Deliver: seeded RNG streams, data loader and schemas, creature and genome model, headless battle engine, starter content (6 frames, 36 parts, 24 cards, 12 passives), sim:battle.
Exit: the same seed gives identical battle logs (test); sim:battle runs 10,000 battles in under 60 s; class win rates are within 45 to 55 percent.

### Phase 2: Battle slice (Round 3)
Deliver: Battle scene and DOM hand UI, energy, targeting, damage preview, statuses, AI tiers, result screen, team select from a 6-creature starter box, procedural creature renderer.
Exit: three full battles playable on desktop and on a phone viewport; e2e battle test passes; 30+ fps under phone emulation; playtest script A passes.

### Phase 3: Summoning (Rounds 4 and 5)
Deliver: banners (Starter, Standard, Featured, Part), pity, odds and history UI, skippable summon animation, collection codex, duplicates to Echo, stars, pity and RNG state in the save, sim:gacha.
Exit: sim:gacha passes the tolerances in the economy rule; summon, save, reload keeps pity and results; the UI shows rates, pity, pool, and history.

### Phase 4: Open world MVP (Round 6)
Deliver: tile engine, grid movement, region 1 (home village, route, first trial), NPCs with dialogue, roaming wild creatures, battle transitions, taming, an in-world shrine for summoning, 3 save slots plus autosave, map generator and validator.
Exit: a 20-minute path from new game to the first trial boss; validate-maps passes; e2e covers move, battle, tame, summon, save, load; playtest script B passes.

### Phase 5: Story slice (Round 7)
Deliver: quest engine, flags and counters, dialogue graphs, cutscene-lite (camera, text, music cue), Chapter 1 start to finish with a boss, /story-compile pipeline, strings extracted.
Exit: Chapter 1 playable end to end; quest-graph validator passes; placeholder list reported; playtest script C passes.

### Phase 6: Progression and economy (Round 8)
Deliver: leveling, stars, refit bench, fusion and eggs (hatch by steps walked), shops, gathering, camp rest and in-game day loop, sim:economy.
Exit: sim:economy meets the targets in docs/GAME_DESIGN.md; a scripted bot completes Chapter 1 within the time targets.

### Phase 7: Content expansion (Round 9)
Deliver: regions 2 to N, remaining chapters, side quests, codex completion, endgame structure.
Exit: every region passes the region checklist; /balance-sim passes after each region.

### Phase 8: Polish and ship (Round 10)
Deliver: synthesized audio, tutorial, accessibility pass, settings, localization scaffold complete, performance pass, save export and import, credits, release build, player README.
Exit: the release checklist below.

## Region checklist
A shrine tied to a banner; a level band; a wild roster of at least 8 frames; a hub with a shop and 3 or more NPCs; at least 3 side quests; one trial or dungeon with a boss; two secrets; a validated map; ambient audio; all strings keyed; no unflagged placeholders.

## Release checklist
check, test:e2e, and test:offline pass; no non-same-origin request in a full playthrough; first-load size under 5 MB; 30+ fps on a mid-range phone profile; save migration tests pass; save export and import work offline; CREDITS.md complete; every [PLACEHOLDER] resolved or listed with the user's sign-off.

## Content definition of done
Schema valid; ids resolve; strings keyed; lore keys present or placeholder flagged; /balance-sim passed; e2e unaffected.

## Playtest scripts
- A (Phase 2): start, pick a team, win a battle on Easy, lose one on Hard, retry, set speed to 3x, quit to title.
- B (Phase 4): new game, walk to the first NPC, finish the dialogue, fight a wild creature, tame it, visit the shrine, summon once, save, reload, load, continue.
- C (Phase 5 onward): follow the Chapter 1 main quest to its boss; at each step confirm the journal updates and flags persist across save and load.
````

### docs/GAME_DESIGN.md
<!-- FILE: docs/GAME_DESIGN.md -->
````md
# Game Design

Defaults for every system. All numbers are data in src/data and are tunable. The codename is Menagerie; the final title is chosen in Round 10. Terms in [brackets] are placeholders renamed during interviews. Currency names (Coins, Sigils, Echo, Essence) are placeholders too.

## 1. Pillars
1. Collect and compose: creatures are built from swappable parts, so every summon or drop changes your team.
2. Short, readable, tactical battles (2 to 3 minutes), deterministic for a given seed.
3. A world worth walking: exploration yields resources, lore, and surprises.
4. Fair summoning: transparent odds, generous pity, no real-money pressure.
5. Co-authored story: setting, tone, and cast come from the interviews, not from defaults.

## 2. Loops
- Battle (2 to 3 min): queue cards, resolve, loot.
- Session (15 to 30 min): explore, fight or tame, earn Coins and Sigils, summon at a shrine, refit the team, advance a quest.
- Chapter: story beats unlock regions, classes, and features; bosses gate progress.

## 3. Creatures
- Frame (species): class, base stats, growth, rig (procedural silhouette), habitats, part pools.
- Six part slots: Crest, Eyes, Maw, Mantle, Limbs, Tail. Maw, Mantle, Limbs, and Tail each grant one Card (4 cards per creature). Crest and Eyes each grant one Passive.
- Stats: HP, Speed, Power, Guard, Focus (crit and status chance). Part modifiers add to frame stats.
- Rarity: Common, Uncommon, Rare, Epic, Legendary. Power index 1.00, 1.08, 1.17, 1.28, 1.40. Legendary parts also carry a unique effect.
- Level cap 40 at launch. Stars 1 to 5 through duplicates (Echo).
- Rendering: creatures are composed at runtime from vector layers per slot, with palette from class plus a mutation color. The Genome fully determines appearance. No bitmap art is required.
- Classes [Tide, Ember, Bloom, Gale, Stone, Umbra]: two triangles, Tide > Ember > Bloom > Tide and Gale > Stone > Umbra > Gale; across triangles is neutral. Advantage x1.25, disadvantage x0.8. A card of the user's own class gets x1.10.

## 4. Battle
- Formation: one front creature, two back creatures. Melee cards can only target the front creature while it stands; Ranged cards can target any. A defeated creature is removed and the next in order steps forward.
- Deck: the team's 12 cards (4 per creature).
- Round: (1) Start: gain 2 Energy (round 1: 3), cap 10; draw up to a hand of 6. (2) Planning: the player queues cards by spending Energy and choosing targets; the AI queues its own. (3) Resolution: queued cards resolve by owner Speed, highest first; ties by Focus, then a seeded coin flip. (4) End: statuses tick, hand is discarded except Retain cards, victory is checked.
- Combo: a creature that plays 2 or more cards in a round gains +10% damage per extra card (cap +30%) if at least two of them share a class.
- Resolve gauge: each ally defeat fills it. At full, Last Stand: +25% Power and +1 Energy for 2 rounds (once per battle).
- Statuses [placeholder names]: Guard (absorbs damage), Wound (damage over time), Stun (skip next card), Haste and Slow (+/-25% Speed), Fear (-20% Power), Regen. Durations are in rounds; stacking rules are data.
- Damage: raw = card.power x (1 + attacker.Power / 100). mitigated = raw x 100 / (100 + target.Guard). final = floor(mitigated x classMult x sameClassMult x comboMult x critMult). Crit chance = Focus / 200 (cap 40%); crit x1.5.
- Card budget (single target): damage about 40 per Energy; shield about 35 per Energy; area effects x0.6 per target; cost-0 cards 15 power or less; status effects priced by duration and potency in data.
- AI tiers: Easy (random legal play), Normal (greedy by expected damage, kill priority, class advantage), Hard (one-ply lookahead using seeded simulation). The AI follows the same rules as the player.
- Quality of life: battle speed 1x, 2x, 3x; undo during planning; auto-battle unlocked after Chapter 1.

## 5. Summoning
- Currencies: Coins (soft), Sigils (summon currency), Echo (duplicate shards), Essence (upgrade material). None is purchasable.
- Sigil sources: quests, exploration milestones, boss firsts, achievements, camp rest (one per in-game day, capped), and wild-battle fragments (5 fragments = 1 Sigil).
- Shrines: in-world summoning locations, each tied to a banner and its lore (decided in Round 5).
- Banners: Starter (one-time, guaranteed Rare or better, choose a class), Standard (permanent), Featured (rotates with story progress, not real time), Part (parts only).
- Default rates: Common 55%, Uncommon 28%, Rare 12%, Epic 4%, Legendary 1%.
- Pity: Epic or better guaranteed within 10 pulls. Legendary soft pity starts at pull 60 (+5 points per pull); hard pity at pull 80. On Featured banners the first Legendary is the featured one 50% of the time and guaranteed next. Pity carries across banners of the same kind.
- Cost: 1 Sigil per pull, 10 for ten pulls. Duplicates become Echo, which raises stars or buys from the Echo shop.
- Transparency: odds screen, pity counters, pool list, last 200 pulls, spend confirmation, skippable animation.
- RNG: a dedicated stream whose state is saved with each pull.

## 6. Collection, refit, fusion
- Codex records every frame and part seen; silhouettes only until owned.
- Refit Bench: move parts between creatures. A part sits on one creature at a time; upgrades stay with the part.
- Fusion (offline breeding): fuse two creatures into an Egg. For each slot: 45% from parent A, 45% from parent B, 10% mutation roll from a class pool. Costs Coins and Essence. The egg hatches after N steps walked. Each creature can fuse up to 5 times.
- Releasing a creature returns Essence.

## 7. Open world
- Top-down 2D, grid-based movement with smooth tweens, 32 px tiles; keyboard, touch d-pad, or tap-to-move.
- Maps: Tiled-compatible JSON. Regions connect through seamless edges (fade under 400 ms) with chunked loading.
- Default 6 regions (count and biomes set in Round 6). Each has a biome, level band, wild roster, resource nodes, shrine, landmark or dungeon, NPC hub, and story beat.
- Time: in-game day and night cycle and weather affect spawn tables and ambience. They derive from the in-game clock, never the device clock.
- Encounters: visible roaming creatures with temperaments (flee, wander, ambush) plus patch zones. Touching one starts a battle (ambush gives an initiative bonus).
- Taming (Bond): after winning a wild battle, offer a Bond attempt. Chance depends on remaining HP, bait, rarity, and level difference. Only Common and Uncommon frames with low-tier parts can be tamed.
- Gathering: forage, mine, and fish nodes yield Essence, Coins, and crafting materials; they respawn after in-game days.
- Dungeons and trials: instanced maps with a puzzle element, a mini-boss, and a boss.
- Quests: main chapters, side quests, bounties, collections. Objective types: talk, reach, defeat, collect, tame, summon, deliver, survive. State lives in a WorldState of flags and counters. The quest graph is data.
- NPCs: schedules by in-game time; dialogue graphs with nodes, choices, conditions, and effects.
- Fast travel between visited shrines.
- Map pipeline: tools/mapgen.ts generates region maps from Story Bible region cards (seeded noise terrain plus hand-placed anchors). tools/validate-maps.ts checks connectivity, soft-locks, and objective reachability. Output is Tiled JSON. The user approves screenshots before a map is accepted.

## 8. Progression and economy
- XP from battles and quests; level curve and stat growth are data. Level bands per region; diminishing XP against over-leveled foes.
- Sigil income target: 6 to 8 per hour of play early, 4 to 6 late. 80 Sigils is about 12 hours.
- Sinks: summoning, part upgrades (Essence), fusion (Coins and Essence), shops (Coins), fast travel (free), revives (Coins).

## 9. Save system
- IndexedDB via idb: 3 manual slots plus autosave. Each save has schemaVersion, a checksum, and migrations with tests. Writes are atomic (write to a temp key, then swap).
- Autosave on map change, after battle, after a summon, and every 60 s in the world.
- Export and Import of save files as .json (works offline; moves saves between devices). Request persistent storage after the first save.
- Persist all RNG stream states so reloading does not reroll outcomes. See docs/reference/types.ts (SaveFile).

## 10. UX
- Landscape primary; portrait supported for menus; minimum width 360 px.
- Battle layout: creatures at the top, hand at the bottom, Energy pips, a turn-order bar, damage preview on hover or hold.
- Tutorial inside the first quest, 5 minutes or less, skippable.
- Settings: volume, text size, reduced motion, colorblind palette, battle speed, auto-battle, language, skip animations. Pause anywhere.

## 11. Art and audio
- Style from Round 1. Default: flat-vector creature rigs and procedural tiles from palette and shape rules, with per-biome palette swaps.
- Audio: WebAudio-synthesized effects and short seeded loops per region. No audio files unless the user supplies them with licenses recorded in CREDITS.md.
- Fonts: system stack only.
- Any third-party asset must be CC0 or user-made, recorded in CREDITS.md, and approved by the user first.

## 12. Balance targets
- Each class wins 45 to 55 percent in same-rarity mirror pools.
- No frame, part, or card is more than 8 points from the mean contribution.
- Median battle length is 6 rounds (range 4 to 9).
- No team beats the field more than 60 percent of the time.
- An on-level early boss is beaten 55 to 65 percent of the time.
- Sigil income and pity timelines match section 8.
````

### docs/INTERVIEW_BANK.md
<!-- FILE: docs/INTERVIEW_BANK.md -->
````md
# Interview Bank

Rules: at most 5 numbered questions per round, one of them a scenario probe. Options are multiple choice with E) Surprise me and F) Other. Each question carries a "Why it matters" line. The options below are seeds: rewrite them to fit the canon so far. Free-text answers are always allowed.

## Round 1: Vibe and promise (Phase 0)
1. Tone: whimsical and bright / epic and heroic / cozy and gentle / dark fairytale / mysterious and melancholic.
2. Visual style: chunky pixel / clean flat vector / soft painterly / paper-cut collage.
3. Rating and boundaries: all-ages / teen (fantasy violence, no gore) / topics to avoid (free text).
4. Play pattern and platform: short bursts on a phone / long sessions on a desktop / both equally.
5. Probe: The game opens and the screen is quiet for five seconds. What do you expect? Wind and distant bells / an orchestral swell / a lone music box / no pause, straight into play. Implies: tone, pacing, audio direction.

## Round 2: World premise (Phase 1)
1. Setting and scale: high-fantasy continent / island archipelago / overgrown post-collapse world / mythic earth-inspired world / sci-fantasy frontier.
2. Where creatures come from: born of the land / spirits given form / ancient engineered life / dreamt into being.
3. Society and magic: creature bonds are natural and common / magic is regulated / magic is rare and feared / technology and creatures coexist.
4. Inspirations: up to 3 games, books, or myths you love (free text). Only mechanics and themes are borrowed.
5. Probe: You find a hand-drawn map with one region scratched out. Look for who scratched it / ask the elders / go there at night / redraw it. Implies: the central mystery and how the world hides its secrets.

## Round 3: Creatures and classes (Phase 2)
1. Six class themes: elements / seasons / emotions / terrain / celestial bodies / custom.
2. Creature design language: animal-based / spirit-like / plant-and-mineral hybrids / mechanical-organic / mixed.
3. Naming style: plain descriptive / compound words / invented syllables / inspired by a language you name.
4. Legendary tier identity: gods / titans / ancestors / personified forces / the first creatures.
5. Probe: A creature is cornered and wounded. What makes you care first? Its eyes / a heavy armored mantle / a flowing tail / an unusual crest. Implies: which parts and silhouettes carry emotional weight.

## Round 4: Protagonist and companions (Phase 3)
1. Protagonist: fixed named hero / choose from three / custom look with fixed backstory / fully custom.
2. Inciting situation: an inheritance / exile / an apprenticeship / an accident / a calling.
3. Companion archetypes (pick 2 or 3): rival / mentor / scholar-healer / trickster / guardian.
4. Dialogue agency: silent hero / choices that set flags / personality tracks.
5. Probe: Your mentor lied to you for a good reason. Forgive at once / demand the truth / leave and prove yourself / test them. Implies: protagonist temperament and the mentor arc.

## Round 5: Conflict, factions, and summoning lore (Phase 3)
1. Antagonist type: a person / a faction / a force of nature / a system / a tempted ally.
2. Factions (pick 2 to 4): guild of summoners / wardens of nature / scholar order / merchant league / old dynasties.
3. Source and cost of summoning: shrines draw on memory / on the land's energy / on bargains / on starlight.
4. Stakes escalation: local to regional to world / personal to world / world from the start.
5. Probe: A faction offers you power that costs a village. Refuse / accept and fix it later / bargain / expose them. Implies: moral shade and tone of the central conflict.

## Round 6: Regions (Phase 4)
1. Number and biomes: 4 / 6 / 8, with a biome list to pick from.
2. Home base: village / port town / academy / caravan / ruin.
3. Region gating: story badges / abilities (swim, climb) / level bands / a mix.
4. Secrets: hidden regions / a post-game zone / none.
5. Probe: You arrive in a new region at dusk. What do you want to see first? Market lights / a ruin on a ridge / open water / a forest edge. Implies: biome mix and landmark style.

## Round 7: Chapters and set pieces (Phase 5)
1. Chapter count: 5 / 8 / 12.
2. Boss style: guardians / rival duels / titan creatures / moral dilemmas.
3. Twists: a big twist, spoilers fine / a big twist, keep it secret from me / grounded story.
4. Set pieces (pick 2): festival / siege / heist / pilgrimage / storm run.
5. Probe: In a story you loved, which moment hit hardest? A quiet farewell / a rival's turn / a hidden truth / a triumphant return. Implies: the emotional beats to build chapters around.

## Round 8: Side content and texture (Phase 6)
1. NPC voice: dry / warm / quirky / serious.
2. Side quest types (pick 2): bounties / collections / mysteries / relationships / trades.
3. Mini-games: fishing / cooking / a card tavern / racing / none.
4. Festivals and personal touches: seasonal in-game festivals / none; names or places to weave in (free text).
5. Probe: Which NPC would you remember? A gossiping cook / a retired champion / a child collector / a silent ferryman. Implies: the texture and humor of the world.

## Round 9: Endgame and endings (Phase 7)
1. Ending structure: single / two endings / branching by choices.
2. Post-game: a trial tower / a legendary hunt / a secret region / new game plus.
3. Final theme: connection / sacrifice / renewal / freedom.
4. Last-boss feel: a duel / an ordeal / a conversation / a trial of the whole team.
5. Probe: At the end, spare or stop? Spare / stop / it depends / let the player choose. Implies: ending structure and moral framing.

## Round 10: Identity and polish (Phase 8)
1. Title: pick from 8 proposals (generated after research) or custom.
2. Logo and UI motif: choose from 3 directions drawn from the canon.
3. Music mood per region: accept or edit the agent's proposal.
4. Languages and release format: English only / English plus one more / several; installable PWA / static website / Android wrapper later.
5. Probe: Name the game in one word. Short and punchy / long and lyrical / a place name / a creature name. Implies: the title style.
````

### docs/STORY_BIBLE.md
<!-- FILE: docs/STORY_BIBLE.md -->
````md
# Story Bible

canonVersion: 0

Tags: [LOCKED] user-approved. [AGENT-CHOICE] decided by the agent on request. [PARKED] revisit later. [PLACEHOLDER] temporary content.

## Pitch

## Tone and style guide
Voice rules, humor level, taboo list.

## Rating and boundaries

## Inspirations (mechanics and themes only)

## World
Premise. Geography and scale. Society and magic. Central tension. Timeline.

## Regions
One card each: name, biome, mood, landmark, level band, hub, secret, signature creatures.

## Factions
Name, want, method, face, relationship to the player.

## Cast
One voice card each: name, role, want, flaw, speech pattern, arc.

## Creatures
Class set and themes. Design language. Naming rules. Legendary tier. Wild versus summoned lore.

## Summoning lore
Source. Cost. Shrines. Banner names.

## Chapters
Outline per chapter: goal, set piece, boss, reveal, rewards.

## Quests index

## Glossary

## Open questions

## Change log
````

### docs/PROJECT_STATE.md
<!-- FILE: docs/PROJECT_STATE.md -->
````md
# Project State

- Phase: 0 (not started)
- canonVersion: 0
- Last session: none

## Done

## In progress

## Next (max 5)

## Open questions for the user

## How to run

## Known issues
````

### docs/DECISIONS.md
<!-- FILE: docs/DECISIONS.md -->
````md
# Decisions (append-only)

Format: YYYY-MM-DD | decision | reason | user or agent
````

### docs/INTERVIEW_LOG.md
<!-- FILE: docs/INTERVIEW_LOG.md -->
````md
# Interview Log (append-only)

One Canon Card per locked round, with the round number, date, and canonVersion.
````

### docs/reference/types.ts
<!-- FILE: docs/reference/types.ts -->
````ts
// Reference schema. Copy to src/core/types.ts in Phase 0 and keep validators in sync.
// ClassId values are placeholders; they are renamed in Round 3.

export type Rarity = 'common' | 'uncommon' | 'rare' | 'epic' | 'legendary';
export type Slot = 'crest' | 'eyes' | 'maw' | 'mantle' | 'limbs' | 'tail';
export type ClassId = 'tide' | 'ember' | 'bloom' | 'gale' | 'stone' | 'umbra';
export type StatusId = 'guard' | 'wound' | 'stun' | 'haste' | 'slow' | 'fear' | 'regen';
export type CurrencyId = 'coins' | 'sigils' | 'echo' | 'essence';

export interface Stats {
  hp: number;
  speed: number;
  power: number;
  guard: number;
  focus: number;
}

export type Effect =
  | { kind: 'damage'; value: number }
  | { kind: 'shield'; value: number }
  | { kind: 'heal'; value: number }
  | { kind: 'status'; status: StatusId; duration: number; potency?: number; chance?: number }
  | { kind: 'energy'; value: number }
  | { kind: 'draw'; value: number }
  | { kind: 'cleanse' };

export type Target = 'enemy' | 'all-enemies' | 'ally' | 'all-allies' | 'self' | 'lowest-hp-ally';

export interface CardDef {
  id: string;
  name: string;
  class: ClassId;
  cost: number;
  target: Target;
  reach: 'melee' | 'ranged';
  effects: Effect[];
  retain?: boolean;
  tags?: string[];
  loreKey?: string;
}

export type PassiveTrigger = 'battleStart' | 'roundStart' | 'onHit' | 'onKill' | 'onDamaged' | 'lowHp';

export interface PassiveDef {
  id: string;
  name: string;
  trigger: PassiveTrigger;
  effects: Effect[];
  loreKey?: string;
}

export interface ArtSpec {
  shape: string; // procedural vector shape id
  palette?: string[];
  accent?: string;
}

export interface PartDef {
  id: string;
  name: string;
  slot: Slot;
  class: ClassId;
  rarity: Rarity;
  statMods: Partial<Stats>;
  cardId?: string;
  passiveId?: string;
  art: ArtSpec;
  loreKey?: string;
  placeholder?: boolean;
}

export interface FrameDef {
  id: string;
  name: string;
  class: ClassId;
  rarityFloor: Rarity;
  baseStats: Stats;
  growth: Stats;
  rig: string; // procedural silhouette id
  partPools: Record<Slot, string[]>;
  habitats: string[];
  loreKey?: string;
  placeholder?: boolean;
}

export interface Genome {
  frameId: string;
  parts: Record<Slot, string>;
  palette: string;
  mutation?: string;
}

export interface CreatureInstance {
  uid: string;
  genome: Genome;
  level: number;
  xp: number;
  stars: number;
  nickname?: string;
  bond: number;
  fusedCount: number;
  acquiredFrom: string;
}

export type Condition =
  | { op: 'flag'; key: string; value?: boolean }
  | { op: 'counter'; key: string; gte: number }
  | { op: 'quest'; id: string; state: 'active' | 'done' }
  | { op: 'all' | 'any'; of: Condition[] };

export type StateEffect =
  | { op: 'setFlag'; key: string; value?: boolean }
  | { op: 'addCounter'; key: string; by: number }
  | { op: 'giveItem'; id: string; qty: number }
  | { op: 'giveCurrency'; currency: CurrencyId; qty: number }
  | { op: 'startQuest' | 'completeQuest'; id: string }
  | { op: 'startBattle'; encounterId: string };

export interface PityConfig {
  epicEvery: number;
  softStart: number;
  softStep: number;
  hard: number;
  featuredGuarantee: boolean;
}

export interface BannerDef {
  id: string;
  kind: 'starter' | 'standard' | 'featured' | 'part';
  shrineId: string;
  unlock?: Condition;
  rates: Record<Rarity, number>;
  pity: PityConfig;
  pool: { frames?: string[]; parts?: string[]; featured?: string[] };
  cost: { single: number; ten: number };
  loreKey?: string;
}

export interface PityState {
  bannerKind: BannerDef['kind'];
  sinceEpic: number;
  sinceLegendary: number;
  guaranteedFeatured: boolean;
}

export interface DialogueNode {
  id: string;
  speaker: string;
  textKey: string;
  portrait?: string;
  next?: string;
  choices?: { textKey: string; to: string; if?: Condition; effects?: StateEffect[] }[];
  effects?: StateEffect[];
  if?: Condition;
}

export interface DialogueGraph {
  id: string;
  start: string;
  nodes: DialogueNode[];
}

export type Objective =
  | { type: 'talk'; npcId: string }
  | { type: 'reach'; mapId: string; x: number; y: number }
  | { type: 'defeat'; encounterId: string }
  | { type: 'collect'; itemId: string; qty: number }
  | { type: 'tame'; frameId?: string; qty: number }
  | { type: 'summon'; qty: number }
  | { type: 'deliver'; itemId: string; npcId: string }
  | { type: 'survive'; encounterId: string; rounds: number };

export interface QuestDef {
  id: string;
  titleKey: string;
  chapter?: number;
  kind: 'main' | 'side' | 'bounty' | 'collection';
  requires?: Condition;
  objectives: Objective[];
  onComplete: StateEffect[];
  placeholder?: boolean;
}

export interface SaveFile {
  schemaVersion: number;
  canonVersion: number;
  savedAt: number;
  playtimeSec: number;
  player: { name: string; mapId: string; x: number; y: number; facing: 'up' | 'down' | 'left' | 'right' };
  party: string[];
  box: CreatureInstance[];
  partInventory: Record<string, number>;
  items: Record<string, number>;
  currencies: Record<CurrencyId, number>;
  pity: PityState[];
  rng: Record<'world' | 'battle' | 'gacha' | 'loot', string>;
  flags: Record<string, boolean>;
  counters: Record<string, number>;
  quests: Record<string, 'active' | 'done'>;
  codex: { frames: string[]; parts: string[] };
  clock: { day: number; minute: number };
  settings: Record<string, unknown>;
  summonHistory: { t: number; bannerId: string; result: string }[];
}
````
