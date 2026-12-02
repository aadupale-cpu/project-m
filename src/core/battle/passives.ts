import type { ContentRegistry } from '../contentLoader';
import type { RngStream } from '../rng';
import type { Effect, PassiveTrigger } from '../types';
import { MAX_ENERGY } from './constants';
import { applyStatus, cleanseDebuffs } from './status';
import {
  drawCards,
  getTeam,
  type BattleCombatant,
  type BattleState,
  type TeamSide,
} from './state';

function applyPassiveEffect(
  state: BattleState,
  side: TeamSide,
  actor: BattleCombatant,
  target: BattleCombatant | undefined,
  effect: Effect,
  registry: ContentRegistry,
  rng: RngStream,
): void {
  const team = getTeam(state, side);
  if (effect.kind === 'shield') {
    actor.shield += effect.value;
    state.log.push({ round: state.round, kind: 'shield', actorUid: actor.uid, targetUid: actor.uid, amount: effect.value });
    return;
  }
  if (effect.kind === 'heal') {
    const healed = Math.min(actor.maxHp - actor.hp, effect.value);
    if (healed > 0) {
      actor.hp += healed;
      state.log.push({ round: state.round, kind: 'heal', actorUid: actor.uid, targetUid: actor.uid, amount: healed });
    }
    return;
  }
  if (effect.kind === 'energy') {
    team.energy = Math.min(MAX_ENERGY, team.energy + effect.value);
    return;
  }
  if (effect.kind === 'draw') {
    drawCards(team, effect.value, rng);
    return;
  }
  if (effect.kind === 'cleanse') {
    cleanseDebuffs(actor, registry);
    return;
  }
  if (effect.kind === 'status') {
    if (effect.chance !== undefined && !rng.chance(effect.chance)) return;
    const isDebuff = registry.statusesById.get(effect.status)?.kind === 'debuff';
    const recipient = isDebuff ? target : actor;
    if (!recipient || recipient.hp <= 0) return;
    applyStatus(recipient, effect.status, effect.duration, effect.potency, registry);
    state.log.push({ round: state.round, kind: 'status', targetUid: recipient.uid, status: effect.status, duration: effect.duration });
  }
}

export function triggerPassives(
  state: BattleState,
  trigger: PassiveTrigger,
  side: TeamSide,
  actor: BattleCombatant,
  opponent: BattleCombatant | undefined,
  registry: ContentRegistry,
  rng: RngStream,
): void {
  if (actor.hp <= 0 && trigger !== 'onKill') return;
  for (const passiveId of actor.passiveIds) {
    const passive = registry.passivesById.get(passiveId);
    if (!passive || passive.trigger !== trigger) continue;
    state.log.push({ round: state.round, kind: 'passive', actorUid: actor.uid, passiveId });
    for (const effect of passive.effects) {
      applyPassiveEffect(state, side, actor, opponent, effect, registry, rng);
    }
  }
}
