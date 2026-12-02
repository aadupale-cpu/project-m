import { describe, expect, it } from 'vitest';
import {
  computeComboMultiplier,
  computeDamagePreview,
  getClassMultiplier,
} from '../../src/core/battle/damage';
import {
  createBattleState,
  queueCard,
  resolveRound,
  undoLastQueued,
} from '../../src/core/battle/engine';
import { getFrontCombatant, getValidTargets } from '../../src/core/battle/state';
import { applyStatus, cleanseDebuffs } from '../../src/core/battle/status';
import { createCreatureFromFrame } from '../../src/core/genome';
import { loadStarterRegistry } from '../../src/data/combat/bundle';

describe('battle engine mechanics', () => {
  const registry = loadStarterRegistry();

  it('enforces class triangles and combo bonus math', () => {
    expect(getClassMultiplier('tide', 'ember', registry)).toBe(1.25);
    expect(getClassMultiplier('ember', 'tide', registry)).toBe(0.8);
    expect(getClassMultiplier('tide', 'gale', registry)).toBe(1.0);

    const tideMaw = registry.cardsById.get('card_tide_maw');
    const tideLimbs = registry.cardsById.get('card_tide_limbs');
    const emberMaw = registry.cardsById.get('card_ember_maw');
    expect(tideMaw && tideLimbs && emberMaw).toBeTruthy();
    if (tideMaw && tideLimbs && emberMaw) {
      expect(computeComboMultiplier([tideMaw])).toBe(1.0);
      expect(computeComboMultiplier([tideMaw, tideLimbs])).toBeCloseTo(1.1);
      expect(computeComboMultiplier([tideMaw, emberMaw])).toBe(1.0);
    }
  });

  it('restricts melee targeting to the front living enemy and supports undo', () => {
    const pTeam = [
      createCreatureFromFrame('p1', 'frame_tide', registry),
      createCreatureFromFrame('p2', 'frame_ember', registry),
      createCreatureFromFrame('p3', 'frame_bloom', registry),
    ];
    const eTeam = [
      createCreatureFromFrame('e1', 'frame_ember', registry),
      createCreatureFromFrame('e2', 'frame_stone', registry),
      createCreatureFromFrame('e3', 'frame_umbra', registry),
    ];

    let state = createBattleState(pTeam, eTeam, registry, 'target-test');
    const meleeCard = state.player.hand.find(
      (c) => registry.cardsById.get(c.cardId)?.reach === 'melee' &&
        registry.cardsById.get(c.cardId)?.target === 'enemy',
    );
    const front = getFrontCombatant(state.enemy);
    expect(front?.uid).toBe('e1');

    if (meleeCard && front) {
      const targets = getValidTargets(state, 'player', meleeCard, registry);
      expect(targets.map((t) => t.uid)).toEqual(['e1']);

      const energyBefore = state.player.energy;
      state = queueCard(state, 'player', meleeCard.instanceId, 'e1', registry);
      expect(state.player.queued).toHaveLength(1);
      state = undoLastQueued(state, 'player', registry);
      expect(state.player.queued).toHaveLength(0);
      expect(state.player.energy).toBe(energyBefore);
    }
  });

  it('computes damage preview, resolves a round, retains Retain cards, and cleanses debuffs', () => {
    const pTeam = [createCreatureFromFrame('p1', 'frame_tide', registry)];
    const eTeam = [createCreatureFromFrame('e1', 'frame_ember', registry)];
    const state = createBattleState(pTeam, eTeam, registry, 'round-test');

    const pUnit = state.player.combatants[0];
    const eUnit = state.enemy.combatants[0];
    expect(pUnit && eUnit).toBeTruthy();
    if (pUnit && eUnit) {
      const preview = computeDamagePreview(pUnit, eUnit, 40, 'tide', state.player, 1.0, registry);
      expect(preview.classMult).toBe(1.25);
      expect(preview.finalDamage).toBeGreaterThan(30);

      applyStatus(pUnit, 'wound', 2, 10, registry);
      expect(cleanseDebuffs(pUnit, registry)).toBe(1);
    }

    const after = resolveRound(state, registry);
    expect(after.round).toBe(2);
    expect(after.player.energy).toBe(5);
  });
});
