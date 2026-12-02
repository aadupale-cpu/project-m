import type { ContentRegistry } from '../contentLoader';
import { createRng, deserializeRng } from '../rng';
import type { CardDef, CreatureInstance } from '../types';
import {
  buildTeamState,
  discardAndAdvanceTeam,
  executeAction,
  handleDefeat,
} from './actions';
import { MAX_ENERGY, MAX_HAND_SIZE, MAX_ROUNDS } from './constants';
import { computeComboMultiplier, getEffectiveSpeed } from './damage';
import { triggerPassives } from './passives';
import { tickRoundStatuses } from './status';
import {
  cloneBattleState,
  drawCards,
  findCombatant,
  getFrontCombatant,
  getLivingCombatants,
  getTeam,
  getValidTargets,
  type BattleState,
  type QueuedAction,
  type TeamSide,
} from './state';

function buildComboMap(
  actions: readonly QueuedAction[],
  registry: ContentRegistry,
): Map<string, number> {
  const byOwner = new Map<string, CardDef[]>();
  for (const action of actions) {
    const card = registry.cardsById.get(action.cardInstance.cardId);
    if (!card) continue;
    const list = byOwner.get(action.cardInstance.ownerUid) ?? [];
    list.push(card);
    byOwner.set(action.cardInstance.ownerUid, list);
  }
  const result = new Map<string, number>();
  for (const [uid, cards] of byOwner.entries()) {
    result.set(uid, computeComboMultiplier(cards));
  }
  return result;
}

function checkWinner(state: BattleState): TeamSide | null {
  const pAlive = getLivingCombatants(state.player).length;
  const eAlive = getLivingCombatants(state.enemy).length;
  if (eAlive === 0 && pAlive > 0) return 'player';
  if (pAlive === 0 && eAlive > 0) return 'enemy';
  if (pAlive === 0 && eAlive === 0) return 'enemy';
  if (state.round >= MAX_ROUNDS) {
    const pHp = state.player.combatants.reduce((acc, u) => acc + u.hp, 0);
    const eHp = state.enemy.combatants.reduce((acc, u) => acc + u.hp, 0);
    return pHp >= eHp ? 'player' : 'enemy';
  }
  return null;
}

export function createBattleState(
  playerCreatures: readonly CreatureInstance[],
  enemyCreatures: readonly CreatureInstance[],
  registry: ContentRegistry,
  seed: string | number,
): BattleState {
  if (playerCreatures.length === 0 || enemyCreatures.length === 0) {
    throw new Error('Both teams require at least one creature.');
  }
  const rng = createRng(seed);
  const state: BattleState = {
    round: 1,
    phase: 'planning',
    winner: null,
    rngState: rng.serialize(),
    player: buildTeamState(playerCreatures, 'player', registry, rng),
    enemy: buildTeamState(enemyCreatures, 'enemy', registry, rng),
    log: [],
  };

  drawCards(state.player, MAX_HAND_SIZE, rng);
  drawCards(state.enemy, MAX_HAND_SIZE, rng);

  const eFront = getFrontCombatant(state.enemy);
  const pFront = getFrontCombatant(state.player);
  for (const u of state.player.combatants) {
    triggerPassives(state, 'battleStart', 'player', u, eFront, registry, rng);
    triggerPassives(state, 'roundStart', 'player', u, eFront, registry, rng);
  }
  for (const u of state.enemy.combatants) {
    triggerPassives(state, 'battleStart', 'enemy', u, pFront, registry, rng);
    triggerPassives(state, 'roundStart', 'enemy', u, pFront, registry, rng);
  }

  state.log.push({ round: 1, kind: 'roundStart', side: 'player', energy: state.player.energy });
  state.log.push({ round: 1, kind: 'roundStart', side: 'enemy', energy: state.enemy.energy });
  state.rngState = rng.serialize();
  return state;
}

export function queueCard(
  state: BattleState,
  side: TeamSide,
  cardInstanceId: string,
  targetUid: string,
  registry: ContentRegistry,
): BattleState {
  if (state.phase !== 'planning') return state;
  const next = cloneBattleState(state);
  const team = getTeam(next, side);
  const handIdx = team.hand.findIndex((c) => c.instanceId === cardInstanceId);
  if (handIdx === -1) return state;

  const cardInst = team.hand[handIdx];
  if (!cardInst) return state;
  const card = registry.cardsById.get(cardInst.cardId);
  const owner = findCombatant(next, cardInst.ownerUid);
  if (!card || !owner || owner.hp <= 0 || team.energy < card.cost) {
    return state;
  }

  const validTargets = getValidTargets(next, side, cardInst, registry);
  if (!validTargets.some((t) => t.uid === targetUid)) {
    return state;
  }

  team.energy -= card.cost;
  team.hand.splice(handIdx, 1);
  team.queued.push({ side, cardInstance: cardInst, targetUid });
  return next;
}

export function undoLastQueued(
  state: BattleState,
  side: TeamSide,
  registry: ContentRegistry,
): BattleState {
  if (state.phase !== 'planning') return state;
  const team = getTeam(state, side);
  if (team.queued.length === 0) return state;
  const next = cloneBattleState(state);
  const nextTeam = getTeam(next, side);
  const popped = nextTeam.queued.pop();
  if (!popped) return state;
  const card = registry.cardsById.get(popped.cardInstance.cardId);
  if (card) {
    nextTeam.energy = Math.min(MAX_ENERGY, nextTeam.energy + card.cost);
  }
  nextTeam.hand.push(popped.cardInstance);
  return next;
}

export function resolveRound(
  state: BattleState,
  registry: ContentRegistry,
): BattleState {
  if (state.phase !== 'planning') return state;
  const next = cloneBattleState(state);
  const rng = deserializeRng(next.rngState);

  const allActions = [...next.player.queued, ...next.enemy.queued];
  const comboMap = buildComboMap(allActions, registry);

  const sortable = allActions.map((action) => {
    const actor = findCombatant(next, action.cardInstance.ownerUid);
    return {
      action,
      speed: actor ? getEffectiveSpeed(actor) : 0,
      focus: actor ? actor.stats.focus : 0,
      tie: rng.next(),
    };
  });

  sortable.sort((a, b) => {
    if (b.speed !== a.speed) return b.speed - a.speed;
    if (b.focus !== a.focus) return b.focus - a.focus;
    return b.tie - a.tie;
  });

  for (const item of sortable) {
    executeAction(next, item.action, comboMap, registry, rng);
    if (checkWinner(next) !== null) break;
  }

  for (const side of ['player', 'enemy'] as const) {
    const defeated = tickRoundStatuses(next, side);
    for (const unit of defeated) {
      handleDefeat(next, unit, undefined, registry, rng);
    }
  }

  const winner = checkWinner(next);
  if (winner !== null) {
    next.phase = 'ended';
    next.winner = winner;
    next.log.push({ round: next.round, kind: 'victory', winner });
    next.rngState = rng.serialize();
    return next;
  }

  next.round += 1;
  discardAndAdvanceTeam(next, next.player, registry, rng);
  discardAndAdvanceTeam(next, next.enemy, registry, rng);
  next.rngState = rng.serialize();
  return next;
}
