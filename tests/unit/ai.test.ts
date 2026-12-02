import { describe, expect, it } from 'vitest';
import { chooseAiActions, runAutoBattle } from '../../src/core/battle/ai';
import { createBattleState } from '../../src/core/battle/engine';
import { createCreatureFromFrame } from '../../src/core/genome';
import { createRng } from '../../src/core/rng';
import { loadStarterRegistry } from '../../src/data/combat/bundle';

describe('battle AI tiers', () => {
  const registry = loadStarterRegistry();

  it('chooses legal moves for easy, normal, and hard tiers', () => {
    const pTeam = [
      createCreatureFromFrame('p1', 'frame_tide', registry),
      createCreatureFromFrame('p2', 'frame_ember', registry),
      createCreatureFromFrame('p3', 'frame_bloom', registry),
    ];
    const eTeam = [
      createCreatureFromFrame('e1', 'frame_gale', registry),
      createCreatureFromFrame('e2', 'frame_stone', registry),
      createCreatureFromFrame('e3', 'frame_umbra', registry),
    ];

    const state = createBattleState(pTeam, eTeam, registry, 'ai-moves');
    for (const tier of ['easy', 'normal', 'hard'] as const) {
      const queued = chooseAiActions(state, 'player', tier, registry, createRng(`tier:${tier}`));
      expect(queued.length).toBeGreaterThan(0);
    }
  });

  it('normal and hard AI consistently outperform easy AI', () => {
    const pTeam = [
      createCreatureFromFrame('p1', 'frame_tide', registry),
      createCreatureFromFrame('p2', 'frame_ember', registry),
      createCreatureFromFrame('p3', 'frame_stone', registry),
    ];
    const eTeam = [
      createCreatureFromFrame('e1', 'frame_tide', registry),
      createCreatureFromFrame('e2', 'frame_ember', registry),
      createCreatureFromFrame('e3', 'frame_stone', registry),
    ];

    let normalWins = 0;
    let hardWins = 0;
    const samples = 40;
    for (let i = 0; i < samples; i++) {
      if (runAutoBattle(pTeam, eTeam, registry, `nvse:${i}`, 'normal', 'easy').winner === 'player') {
        normalWins++;
      }
      if (runAutoBattle(pTeam, eTeam, registry, `hvse:${i}`, 'hard', 'easy').winner === 'player') {
        hardWins++;
      }
    }
    expect(normalWins / samples).toBeGreaterThan(0.6);
    expect(hardWins / samples).toBeGreaterThan(0.6);
  });
});
