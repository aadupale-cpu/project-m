import type { ContentRegistry } from '../contentLoader';
import type { RngStream } from '../rng';
import type { CardDef, ClassId } from '../types';
import {
  COMBO_CAP,
  COMBO_STEP,
  CRIT_CAP,
  CRIT_DIVISOR,
  CRIT_MULT,
  LAST_STAND_POWER_BONUS,
} from './constants';
import type { BattleCombatant, TeamState } from './state';

export interface DamageRollResult {
  amount: number;
  crit: boolean;
  classMult: number;
}

export function getClassMultiplier(
  cardClass: ClassId,
  defenderClass: ClassId,
  registry: ContentRegistry,
): number {
  const def = registry.classesById.get(cardClass);
  if (!def) return 1.0;
  if (def.beats === defenderClass) {
    return registry.classTable.advantageMult;
  }
  if (def.weakTo === defenderClass) {
    return registry.classTable.disadvantageMult;
  }
  return 1.0;
}

export function getEffectiveSpeed(unit: BattleCombatant): number {
  const hasHaste = unit.statuses.some((s) => s.id === 'haste');
  const hasSlow = unit.statuses.some((s) => s.id === 'slow');
  let mult = 1.0;
  if (hasHaste) mult += 0.25;
  if (hasSlow) mult -= 0.25;
  return Math.max(1, Math.round(unit.stats.speed * mult));
}

export function getEffectivePower(
  unit: BattleCombatant,
  team: TeamState,
): number {
  let mult = 1.0;
  if (team.lastStandRounds > 0) {
    mult += LAST_STAND_POWER_BONUS;
  }
  if (unit.statuses.some((s) => s.id === 'fear')) {
    mult -= 0.2;
  }
  return Math.max(0, Math.round(unit.stats.power * mult));
}

export function computeComboMultiplier(cardsForOwner: readonly CardDef[]): number {
  if (cardsForOwner.length < 2) return 1.0;
  const counts = new Map<ClassId, number>();
  let hasPair = false;
  for (const card of cardsForOwner) {
    const next = (counts.get(card.class) ?? 0) + 1;
    counts.set(card.class, next);
    if (next >= 2) hasPair = true;
  }
  if (!hasPair) return 1.0;
  const bonus = Math.min(COMBO_CAP, (cardsForOwner.length - 1) * COMBO_STEP);
  return 1.0 + bonus;
}

export function computeDamagePreview(
  attacker: BattleCombatant,
  defender: BattleCombatant,
  cardPower: number,
  cardClass: ClassId,
  attackerTeam: TeamState,
  comboMult: number,
  registry: ContentRegistry,
  isCrit = false,
): { finalDamage: number; classMult: number } {
  const effPower = getEffectivePower(attacker, attackerTeam);
  const raw = cardPower * (1 + effPower / 100);
  const mitigated = raw * (100 / (100 + defender.stats.guard));
  const classMult = getClassMultiplier(cardClass, defender.class, registry);
  const sameClassMult =
    cardClass === attacker.class ? registry.classTable.sameClassMult : 1.0;
  const critMult = isCrit ? CRIT_MULT : 1.0;
  const finalDamage = Math.max(
    1,
    Math.floor(mitigated * classMult * sameClassMult * comboMult * critMult),
  );
  return { finalDamage, classMult };
}

export function rollDamage(
  attacker: BattleCombatant,
  defender: BattleCombatant,
  cardPower: number,
  cardClass: ClassId,
  attackerTeam: TeamState,
  comboMult: number,
  registry: ContentRegistry,
  rng: RngStream,
): DamageRollResult {
  const critChance = Math.min(CRIT_CAP, attacker.stats.focus / CRIT_DIVISOR);
  const crit = rng.chance(critChance);
  const preview = computeDamagePreview(
    attacker,
    defender,
    cardPower,
    cardClass,
    attackerTeam,
    comboMult,
    registry,
    crit,
  );
  return {
    amount: preview.finalDamage,
    crit,
    classMult: preview.classMult,
  };
}

export function applyDamageToUnit(
  target: BattleCombatant,
  amount: number,
): { shieldBlocked: number; hpDamage: number; defeated: boolean } {
  const blocked = Math.min(target.shield, amount);
  target.shield -= blocked;
  const remaining = amount - blocked;
  const hpBefore = target.hp;
  target.hp = Math.max(0, target.hp - remaining);
  return {
    shieldBlocked: blocked,
    hpDamage: hpBefore - target.hp,
    defeated: hpBefore > 0 && target.hp === 0,
  };
}
