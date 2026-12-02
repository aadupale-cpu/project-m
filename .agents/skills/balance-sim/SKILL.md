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
