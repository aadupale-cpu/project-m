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
