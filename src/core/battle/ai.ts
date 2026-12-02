import type { ContentRegistry } from '../contentLoader';
import { deserializeRng, type RngStream } from '../rng';
import type { CardDef } from '../types';
import {
  computeComboMultiplier,
  computeDamagePreview,
  getEffectivePower,
} from './damage';
import { createBattleState, queueCard, resolveRound } from './engine';
import {
  findCombatant,
  getLivingCombatants,
  getOpponentSide,
  getTeam,
  getValidTargets,
  type BattleCombatant,
  type BattleState,
  type CardInstance,
  type QueuedAction,
  type TeamSide,
} from './state';

export type AiTier = 'easy' | 'normal' | 'hard';

function collectLegalMoves(
  state: BattleState,
  side: TeamSide,
  registry: ContentRegistry,
): { cardInst: CardInstance; card: CardDef; target: BattleCombatant }[] {
  const team = getTeam(state, side);
  const moves: { cardInst: CardInstance; card: CardDef; target: BattleCombatant }[] = [];

  for (const cardInst of team.hand) {
    const card = registry.cardsById.get(cardInst.cardId);
    const owner = findCombatant(state, cardInst.ownerUid);
    if (!card || !owner || owner.hp <= 0 || team.energy < card.cost) continue;
    const targets = getValidTargets(state, side, cardInst, registry);
    for (const target of targets) {
      moves.push({ cardInst, card, target });
    }
  }
  return moves;
}

function chooseEasy(
  state: BattleState,
  side: TeamSide,
  registry: ContentRegistry,
  rng: RngStream,
): BattleState {
  let current = state;
  for (let step = 0; step < 12; step++) {
    const moves = collectLegalMoves(current, side, registry);
    if (moves.length === 0) break;
    const pick = rng.pick(moves);
    current = queueCard(current, side, pick.cardInst.instanceId, pick.target.uid, registry);
  }
  return current;
}

function scoreDamageTargets(
  actor: BattleCombatant,
  targets: readonly BattleCombatant[],
  value: number,
  card: CardDef,
  team: ReturnType<typeof getTeam>,
  comboMult: number,
  registry: ContentRegistry,
): number {
  const spreadWeight = targets.length > 1 ? 0.8 : 1.0;
  let total = 0;
  for (const foe of targets) {
    const dmg = computeDamagePreview(actor, foe, value, card.class, team, comboMult, registry).finalDamage;
    const focusBonus = (1 - foe.hp / foe.maxHp) * 32;
    const killBonus = dmg >= foe.hp + foe.shield ? 95 : 0;
    total += dmg * spreadWeight + focusBonus + killBonus;
  }
  return total;
}

function scoreMove(
  state: BattleState,
  side: TeamSide,
  cardInst: CardInstance,
  card: CardDef,
  target: BattleCombatant,
  registry: ContentRegistry,
): number {
  const team = getTeam(state, side);
  const actor = findCombatant(state, cardInst.ownerUid);
  if (!actor) return -1;

  const ownerCards = team.queued
    .filter((q) => q.cardInstance.ownerUid === actor.uid)
    .map((q) => registry.cardsById.get(q.cardInstance.cardId))
    .filter((c): c is CardDef => c !== undefined);
  const comboMult = computeComboMultiplier([...ownerCards, card]);
  const targets = getValidTargets(state, side, cardInst, registry);
  const frontAlly = getLivingCombatants(team)[0];
  const applied = card.target === 'all-enemies' || card.target === 'all-allies' ? targets : [target];

  let score = 0;
  for (const eff of card.effects) {
    if (eff.kind === 'damage') {
      score += scoreDamageTargets(actor, applied, eff.value, card, team, comboMult, registry);
    } else if (eff.kind === 'shield') {
      for (const ally of applied) {
        const isFront = frontAlly?.uid === ally.uid;
        const urgency = ally.hp / ally.maxHp < 0.55 || isFront ? 1.15 : 0.45;
        score += eff.value * urgency;
      }
    } else if (eff.kind === 'heal') {
      for (const ally of applied) {
        score += Math.min(ally.maxHp - ally.hp, eff.value) * 1.2;
      }
    } else if (eff.kind === 'status') {
      score += 18 * (eff.chance ?? 1);
    } else if (eff.kind === 'draw') {
      score += 14 * eff.value;
    } else if (eff.kind === 'cleanse') {
      const debuffs = target.statuses.filter((s) => registry.statusesById.get(s.id)?.kind === 'debuff');
      score += debuffs.length * 16;
    }
  }
  return score / Math.max(0.5, card.cost);
}

function chooseNormal(
  state: BattleState,
  side: TeamSide,
  registry: ContentRegistry,
): BattleState {
  let current = state;
  for (let step = 0; step < 12; step++) {
    const moves = collectLegalMoves(current, side, registry);
    if (moves.length === 0) break;
    let best = moves[0];
    let bestScore = -Infinity;
    for (const move of moves) {
      const s = scoreMove(current, side, move.cardInst, move.card, move.target, registry);
      if (s > bestScore) {
        bestScore = s;
        best = move;
      }
    }
    if (!best || bestScore <= 0) break;
    current = queueCard(current, side, best.cardInst.instanceId, best.target.uid, registry);
  }
  return current;
}

function evaluateBoard(state: BattleState, side: TeamSide): number {
  const own = getTeam(state, side);
  const foe = getTeam(state, getOpponentSide(side));
  if (state.winner === side) return 10000;
  if (state.winner !== null) return -10000;

  const ownLiving = getLivingCombatants(own);
  const foeLiving = getLivingCombatants(foe);
  const ownHp = ownLiving.reduce((s, u) => s + u.hp / u.maxHp, 0);
  const foeHp = foeLiving.reduce((s, u) => s + u.hp / u.maxHp, 0);
  const ownPower = ownLiving.reduce((s, u) => s + getEffectivePower(u, own), 0);

  return (ownLiving.length - foeLiving.length) * 120 + (ownHp - foeHp) * 100 + ownPower * 0.1;
}

function chooseHard(
  state: BattleState,
  side: TeamSide,
  registry: ContentRegistry,
  rng: RngStream,
): BattleState {
  const greedyState = chooseNormal(state, side, registry);
  const moves = collectLegalMoves(state, side, registry);
  if (moves.length === 0) return greedyState;

  const candidates: BattleState[] = [greedyState];
  const scoredTop = moves
    .map((m) => ({ m, s: scoreMove(state, side, m.cardInst, m.card, m.target, registry) }))
    .sort((a, b) => b.s - a.s)
    .slice(0, 3);

  for (const entry of scoredTop) {
    const seeded = queueCard(state, side, entry.m.cardInst.instanceId, entry.m.target.uid, registry);
    candidates.push(chooseNormal(seeded, side, registry));
  }

  let bestPlan = greedyState;
  let bestVal = -Infinity;
  const foeSide = getOpponentSide(side);
  for (const candidate of candidates) {
    const withFoe = chooseNormal(candidate, foeSide, registry);
    const resolved = resolveRound(withFoe, registry);
    const val = evaluateBoard(resolved, side) + rng.next() * 0.001;
    if (val > bestVal) {
      bestVal = val;
      bestPlan = candidate;
    }
  }
  return bestPlan;
}

export function chooseAiActions(
  state: BattleState,
  side: TeamSide,
  tier: AiTier,
  registry: ContentRegistry,
  rng: RngStream,
): QueuedAction[] {
  const planned =
    tier === 'easy'
      ? chooseEasy(state, side, registry, rng)
      : tier === 'hard'
        ? chooseHard(state, side, registry, rng)
        : chooseNormal(state, side, registry);
  return getTeam(planned, side).queued;
}

export function applyAiTurn(
  state: BattleState,
  side: TeamSide,
  tier: AiTier,
  registry: ContentRegistry,
  rng: RngStream,
): BattleState {
  return tier === 'easy'
    ? chooseEasy(state, side, registry, rng)
    : tier === 'hard'
      ? chooseHard(state, side, registry, rng)
      : chooseNormal(state, side, registry);
}

export function runAutoBattle(
  playerCreatures: readonly import('../types').CreatureInstance[],
  enemyCreatures: readonly import('../types').CreatureInstance[],
  registry: ContentRegistry,
  seed: string | number,
  playerAi: AiTier = 'normal',
  enemyAi: AiTier = 'normal',
): BattleState {
  let state = createBattleState(playerCreatures, enemyCreatures, registry, seed);
  while (state.phase === 'planning') {
    const rng = deserializeRng(state.rngState);
    state = applyAiTurn(state, 'player', playerAi, registry, rng);
    state = applyAiTurn(state, 'enemy', enemyAi, registry, rng);
    state.rngState = rng.serialize();
    state = resolveRound(state, registry);
  }
  return state;
}
