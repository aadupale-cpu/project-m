import type { ContentRegistry } from '../contentLoader';
import type { StatusId } from '../types';
import { applyDamageToUnit } from './damage';
import {
  getTeam,
  type BattleCombatant,
  type BattleState,
  type TeamSide,
} from './state';

export function applyStatus(
  unit: BattleCombatant,
  statusId: StatusId,
  duration: number,
  potency: number | undefined,
  registry: ContentRegistry,
): void {
  if (unit.hp <= 0 || duration <= 0) return;
  const def = registry.statusesById.get(statusId);
  if (!def) return;
  const effPotency = potency ?? def.defaultPotency;
  const existing = unit.statuses.find((s) => s.id === statusId);

  if (statusId === 'guard') {
    unit.shield += effPotency;
  }

  if (!existing) {
    unit.statuses.push({ id: statusId, duration, potency: effPotency });
    return;
  }

  if (def.stacking === 'add') {
    existing.duration = Math.max(existing.duration, duration);
    existing.potency += effPotency;
  } else if (def.stacking === 'max') {
    existing.duration = Math.max(existing.duration, duration);
    existing.potency = Math.max(existing.potency, effPotency);
  } else {
    existing.duration = Math.max(existing.duration, duration);
    existing.potency = effPotency;
  }
}

export function consumeStun(unit: BattleCombatant): boolean {
  const idx = unit.statuses.findIndex((s) => s.id === 'stun');
  if (idx === -1) return false;
  unit.statuses.splice(idx, 1);
  return true;
}

export function cleanseDebuffs(
  unit: BattleCombatant,
  registry: ContentRegistry,
): number {
  const before = unit.statuses.length;
  unit.statuses = unit.statuses.filter((s) => {
    const def = registry.statusesById.get(s.id);
    return def?.kind !== 'debuff';
  });
  return before - unit.statuses.length;
}

export function tickRoundStatuses(
  state: BattleState,
  side: TeamSide,
): BattleCombatant[] {
  const team = getTeam(state, side);
  const newlyDefeated: BattleCombatant[] = [];

  for (const unit of team.combatants) {
    if (unit.hp <= 0) continue;
    unit.shield = 0;

    for (const status of unit.statuses) {
      if (status.id === 'wound') {
        const res = applyDamageToUnit(unit, status.potency);
        state.log.push({
          round: state.round,
          kind: 'damage',
          actorUid: unit.uid,
          targetUid: unit.uid,
          amount: res.hpDamage,
          blocked: res.shieldBlocked,
          crit: false,
        });
        if (res.defeated) {
          newlyDefeated.push(unit);
          break;
        }
      } else if (status.id === 'regen') {
        const healed = Math.min(unit.maxHp - unit.hp, status.potency);
        if (healed > 0) {
          unit.hp += healed;
          state.log.push({
            round: state.round,
            kind: 'heal',
            actorUid: unit.uid,
            targetUid: unit.uid,
            amount: healed,
          });
        }
      }
    }

    unit.statuses = unit.statuses
      .map((s) => ({ ...s, duration: s.duration - 1 }))
      .filter((s) => s.duration > 0);
  }

  return newlyDefeated;
}
