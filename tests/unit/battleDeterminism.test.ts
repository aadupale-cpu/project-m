import { describe, expect, it } from 'vitest';
import { runAutoBattle } from '../../src/core/battle/ai';
import { createCreatureFromFrame } from '../../src/core/genome';
import { loadStarterRegistry } from '../../src/data/combat/bundle';

describe('battle determinism', () => {
  const registry = loadStarterRegistry();

  it('produces identical BattleState and logs for identical seeds', () => {
    const pTeam = [
      createCreatureFromFrame('p1', 'frame_tide', registry),
      createCreatureFromFrame('p2', 'frame_gale', registry),
      createCreatureFromFrame('p3', 'frame_stone', registry),
    ];
    const eTeam = [
      createCreatureFromFrame('e1', 'frame_ember', registry),
      createCreatureFromFrame('e2', 'frame_bloom', registry),
      createCreatureFromFrame('e3', 'frame_umbra', registry),
    ];

    const runA = runAutoBattle(pTeam, eTeam, registry, 'det-seed-77', 'normal', 'normal');
    const runB = runAutoBattle(pTeam, eTeam, registry, 'det-seed-77', 'normal', 'normal');
    const runOther = runAutoBattle(pTeam, eTeam, registry, 'det-seed-99', 'normal', 'normal');

    expect(runA).toEqual(runB);
    expect(runA.winner).not.toBeNull();
    expect(JSON.stringify(runA.log)).toBe(JSON.stringify(runB.log));
    expect(JSON.stringify(runA.log)).not.toBe(JSON.stringify(runOther.log));
  });
});
