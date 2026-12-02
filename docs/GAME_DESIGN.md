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
