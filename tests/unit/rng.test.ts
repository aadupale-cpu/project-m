import { describe, expect, it } from 'vitest';
import {
  createRng,
  createRngBank,
  deserializeRng,
  deserializeRngBank,
  serializeRngBank,
} from '../../src/core/rng';

describe('rng streams', () => {
  it('produces identical sequences for the same seed and preserves state across serialization', () => {
    const a = createRng('seed-alpha');
    const b = createRng('seed-alpha');

    for (let i = 0; i < 10; i++) {
      expect(a.next()).toBe(b.next());
    }

    const saved = a.serialize();
    const restored = deserializeRng(saved);
    expect(restored.nextInt(0, 1000)).toBe(b.nextInt(0, 1000));
    expect(restored.chance(0.5)).toBe(b.chance(0.5));
  });

  it('supports pick, shuffle without mutation, and clone', () => {
    const rng = createRng(42);
    const items = ['a', 'b', 'c', 'd'] as const;
    const picked = rng.pick(items);
    expect(items).toContain(picked);

    const shuffled = rng.shuffle(items);
    expect(shuffled).toHaveLength(4);
    expect([...items]).toEqual(['a', 'b', 'c', 'd']);

    const cloned = rng.clone();
    expect(cloned.next()).toBe(rng.next());
  });

  it('creates and restores independent RNG banks', () => {
    const bank = createRngBank('save-1');
    expect(bank.world.next()).not.toBe(bank.battle.next());
    const serialized = serializeRngBank(bank);
    const restored = deserializeRngBank(serialized);
    expect(restored.gacha.next()).toBe(bank.gacha.next());
    expect(restored.loot.next()).toBe(bank.loot.next());
  });
});
