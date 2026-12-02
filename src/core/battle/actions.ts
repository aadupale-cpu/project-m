import type { ContentRegistry } from '../contentLoader';
import { computeCreatureStats, getCreatureCards, getCreaturePassives } from '../genome';
import type { RngStream } from '../rng';
import type { CardDef, CreatureInstance, Effect } from '../types';
import {
  ENERGY_PER_ROUND,
  LAST_STAND_DURATION,
  LAST_STAND_ENERGY_BONUS,
  LOW_HP_THRESHOLD,
  MAX_ENERGY,
  MAX_HAND_SIZE,
  RESOLVE_MAX,
  RESOLVE_PER_DEFEAT,
  STARTING_ENERGY,
} from './constants';
import { applyDamageToUnit, rollDamage } from './damage';
import { triggerPassives } from './passives';
import { applyStatus, cleanseDebuffs, consumeStun } from './status';
import {
  drawCards,
  findCombatant,
  getFrontCombatant,
  getLivingCombatants,
  getOpponentSide,
  getTeam,
  getValidTargets,
  type BattleCombatant,
  type BattleState,
  type CardInstance,
  type QueuedAction,
  type TeamSide,
  type TeamState,
} from './state';

export function buildTeamState(
  creatures: readonly CreatureInstance[],
  side: TeamSide,
  registry: ContentRegistry,
  rng: RngStream,
): TeamState {
  const combatants: BattleCombatant[] = [];
  const deck: CardInstance[] = [];

  for (let i = 0; i < creatures.length; i++) {
    const c = creatures[i];
    if (!c) continue;
    const frame = registry.framesById.get(c.genome.frameId);
    const stats = computeCreatureStats(c, registry);
    const cards = getCreatureCards(c, registry);
    const passives = getCreaturePassives(c, registry);

    combatants.push({
      uid: c.uid,
      frameId: c.genome.frameId,
      name: c.nickname ?? frame?.name ?? c.genome.frameId,
      class: frame?.class ?? 'tide',
      side,
      position: i,
      maxHp: stats.hp,
      hp: stats.hp,
      shield: 0,
      stats,
      cardIds: cards.map((card) => card.id),
      passiveIds: passives.map((p) => p.id),
      statuses: [],
      lowHpTriggered: false,
    });

    cards.forEach((card, slotIdx) => {
      deck.push({
        instanceId: `${side}:${c.uid}:${slotIdx}:${card.id}`,
        cardId: card.id,
        ownerUid: c.uid,
      });
    });
  }

  return {
    side,
    energy: STARTING_ENERGY,
    resolveGauge: 0,
    lastStandUsed: false,
    lastStandRounds: 0,
    combatants,
    drawPile: rng.shuffle(deck),
    hand: [],
    discardPile: [],
    queued: [],
  };
}

export function handleDefeat(
  state: BattleState,
  defeatedUnit: BattleCombatant,
  killer: BattleCombatant | undefined,
  registry: ContentRegistry,
  rng: RngStream,
): void {
  state.log.push({ round: state.round, kind: 'defeated', unitUid: defeatedUnit.uid });
  const defeatedTeam = getTeam(state, defeatedUnit.side);
  defeatedTeam.resolveGauge = Math.min(
    RESOLVE_MAX,
    defeatedTeam.resolveGauge + RESOLVE_PER_DEFEAT,
  );
  if (
    !defeatedTeam.lastStandUsed &&
    defeatedTeam.resolveGauge >= RESOLVE_MAX &&
    getLivingCombatants(defeatedTeam).length > 0
  ) {
    defeatedTeam.lastStandUsed = true;
    defeatedTeam.lastStandRounds = LAST_STAND_DURATION;
    state.log.push({ round: state.round, kind: 'lastStand', side: defeatedUnit.side });
  }
  if (killer) {
    triggerPassives(state, 'onKill', killer.side, killer, defeatedUnit, registry, rng);
  }
}

function resolveTargetList(
  state: BattleState,
  action: QueuedAction,
  card: CardDef,
  registry: ContentRegistry,
): BattleCombatant[] {
  const valid = getValidTargets(state, action.side, action.cardInstance, registry);
  if (valid.length === 0) return [];
  if (card.target === 'all-enemies' || card.target === 'all-allies') {
    return valid;
  }
  const chosen = valid.find((u) => u.uid === action.targetUid);
  return chosen ? [chosen] : [valid[0] as BattleCombatant];
}

function applyDamageEffect(
  state: BattleState,
  actor: BattleCombatant,
  target: BattleCombatant,
  card: CardDef,
  power: number,
  comboMult: number,
  registry: ContentRegistry,
  rng: RngStream,
): void {
  const actorTeam = getTeam(state, actor.side);
  const dmg = rollDamage(actor, target, power, card.class, actorTeam, comboMult, registry, rng);
  const hit = applyDamageToUnit(target, dmg.amount);
  state.log.push({
    round: state.round,
    kind: 'damage',
    actorUid: actor.uid,
    targetUid: target.uid,
    amount: hit.hpDamage,
    blocked: hit.shieldBlocked,
    crit: dmg.crit,
  });
  triggerPassives(state, 'onHit', actor.side, actor, target, registry, rng);
  if (hit.defeated) {
    handleDefeat(state, target, actor, registry, rng);
    return;
  }
  triggerPassives(state, 'onDamaged', target.side, target, actor, registry, rng);
  if (!target.lowHpTriggered && target.hp / target.maxHp <= LOW_HP_THRESHOLD) {
    target.lowHpTriggered = true;
    triggerPassives(state, 'lowHp', target.side, target, actor, registry, rng);
  }
}

function applyCardEffectToTarget(
  state: BattleState,
  actor: BattleCombatant,
  target: BattleCombatant,
  card: CardDef,
  effect: Effect,
  comboMult: number,
  registry: ContentRegistry,
  rng: RngStream,
): void {
  if (effect.kind === 'damage') {
    applyDamageEffect(state, actor, target, card, effect.value, comboMult, registry, rng);
    return;
  }
  if (effect.kind === 'shield') {
    target.shield += effect.value;
    state.log.push({ round: state.round, kind: 'shield', actorUid: actor.uid, targetUid: target.uid, amount: effect.value });
    return;
  }
  if (effect.kind === 'heal') {
    const healed = Math.min(target.maxHp - target.hp, effect.value);
    if (healed > 0) {
      target.hp += healed;
      state.log.push({ round: state.round, kind: 'heal', actorUid: actor.uid, targetUid: target.uid, amount: healed });
    }
    return;
  }
  if (effect.kind === 'status') {
    if (effect.chance !== undefined && !rng.chance(effect.chance)) return;
    applyStatus(target, effect.status, effect.duration, effect.potency, registry);
    state.log.push({ round: state.round, kind: 'status', targetUid: target.uid, status: effect.status, duration: effect.duration });
    return;
  }
  if (effect.kind === 'cleanse') {
    cleanseDebuffs(target, registry);
  }
}

export function executeAction(
  state: BattleState,
  action: QueuedAction,
  comboByOwner: ReadonlyMap<string, number>,
  registry: ContentRegistry,
  rng: RngStream,
): void {
  const actor = findCombatant(state, action.cardInstance.ownerUid);
  const card = registry.cardsById.get(action.cardInstance.cardId);
  if (!actor || actor.hp <= 0 || !card) return;

  if (consumeStun(actor)) {
    state.log.push({ round: state.round, kind: 'stunned', actorUid: actor.uid, cardId: card.id });
    return;
  }
  const targets = resolveTargetList(state, action, card, registry);
  if (targets.length === 0) return;

  state.log.push({
    round: state.round,
    kind: 'cardPlayed',
    side: action.side,
    actorUid: actor.uid,
    cardId: card.id,
    targetUid: targets[0]?.uid ?? action.targetUid,
  });

  const comboMult = comboByOwner.get(actor.uid) ?? 1.0;
  const actorTeam = getTeam(state, action.side);

  for (const effect of card.effects) {
    if (effect.kind === 'energy') {
      actorTeam.energy = Math.min(MAX_ENERGY, actorTeam.energy + effect.value);
      continue;
    }
    if (effect.kind === 'draw') {
      drawCards(actorTeam, effect.value, rng);
      continue;
    }
    for (const target of targets) {
      if (target.hp > 0) {
        applyCardEffectToTarget(state, actor, target, card, effect, comboMult, registry, rng);
      }
    }
  }
}

export function discardAndAdvanceTeam(
  state: BattleState,
  team: TeamState,
  registry: ContentRegistry,
  rng: RngStream,
): void {
  for (const action of team.queued) {
    team.discardPile.push(action.cardInstance);
  }
  team.queued = [];

  const retained: CardInstance[] = [];
  for (const cardInst of team.hand) {
    const def = registry.cardsById.get(cardInst.cardId);
    if (def?.retain) {
      retained.push(cardInst);
    } else {
      team.discardPile.push(cardInst);
    }
  }
  team.hand = retained;

  const bonusEnergy = team.lastStandRounds > 0 ? LAST_STAND_ENERGY_BONUS : 0;
  if (team.lastStandRounds > 0) {
    team.lastStandRounds -= 1;
  }
  team.energy = Math.min(MAX_ENERGY, team.energy + ENERGY_PER_ROUND + bonusEnergy);
  drawCards(team, MAX_HAND_SIZE - team.hand.length, rng);
  state.log.push({ round: state.round, kind: 'roundStart', side: team.side, energy: team.energy });

  const foeFront = getFrontCombatant(getTeam(state, getOpponentSide(team.side)));
  for (const unit of team.combatants) {
    triggerPassives(state, 'roundStart', team.side, unit, foeFront, registry, rng);
  }
}
