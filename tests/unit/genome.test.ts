import { describe, expect, it } from 'vitest';
import {
  computeCreatureStats,
  createCreatureFromFrame,
  getCreatureCards,
  getCreaturePassives,
  validateGenome,
} from '../../src/core/genome';
import { loadStarterRegistry } from '../../src/data/combat/bundle';

describe('genome & creature model', () => {
  const registry = loadStarterRegistry();

  it('builds a valid starter creature with 4 cards and 2 passives', () => {
    const creature = createCreatureFromFrame('c1', 'frame_tide', registry, 1);
    expect(validateGenome(creature.genome, registry)).toEqual([]);
    expect(getCreatureCards(creature, registry)).toHaveLength(4);
    expect(getCreaturePassives(creature, registry)).toHaveLength(2);

    const stats = computeCreatureStats(creature, registry);
    expect(stats.hp).toBe(165); // 145 base + 20 from starter parts
    expect(stats.speed).toBe(37); // 31 base + 6 from starter parts
  });

  it('scales stats with level and stars', () => {
    const base = createCreatureFromFrame('c1', 'frame_ember', registry, 1);
    const leveled = { ...base, level: 5, stars: 3 };
    const sBase = computeCreatureStats(base, registry);
    const sLeveled = computeCreatureStats(leveled, registry);
    expect(sLeveled.hp).toBeGreaterThan(sBase.hp);
    expect(sLeveled.power).toBeGreaterThan(sBase.power);
  });

  it('reports invalid frame and mismatched slot parts', () => {
    const c = createCreatureFromFrame('c1', 'frame_bloom', registry);
    const bad = {
      ...c.genome,
      frameId: 'missing_frame',
      parts: { ...c.genome.parts, crest: 'part_tide_tail' },
    };
    const errors = validateGenome(bad, registry);
    expect(errors.length).toBeGreaterThanOrEqual(2);
  });
});
