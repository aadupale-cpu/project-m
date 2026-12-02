import type { ContentRegistry } from '../contentLoader';
import type { RngStream } from '../rng';
import type { ClassId, Stats, StatusId } from '../types';
import { MAX_HAND_SIZE } from './constants';

export type TeamSide = 'player' | 'enemy';

export interface StatusInstance {
  id: StatusId;
  duration: number;
  potency: number;
}

export interface BattleCombatant {
  uid: string;
  frameId: string;
  name: string;
  class: ClassId;
  side: TeamSide;
  position: number;
  maxHp: number;
  hp: number;
  shield: number;
  stats: Stats;
  cardIds: string[];
  passiveIds: string[];
  statuses: StatusInstance[];
  lowHpTriggered: boolean;
}

export interface CardInstance {
  instanceId: string;
  cardId: string;
  ownerUid: string;
}

export interface QueuedAction {
  side: TeamSide;
  cardInstance: CardInstance;
  targetUid: string;
}

export interface TeamState {
  side: TeamSide;
  energy: number;
  resolveGauge: number;
  lastStandUsed: boolean;
  lastStandRounds: number;
  combatants: BattleCombatant[];
  drawPile: CardInstance[];
  hand: CardInstance[];
  discardPile: CardInstance[];
  queued: QueuedAction[];
}

export type BattleLogEntry =
  | { round: number; kind: 'roundStart'; side: TeamSide; energy: number }
  | { round: number; kind: 'cardPlayed'; side: TeamSide; actorUid: string; cardId: string; targetUid: string }
  | { round: number; kind: 'damage'; actorUid: string; targetUid: string; amount: number; blocked: number; crit: boolean }
  | { round: number; kind: 'shield'; actorUid: string; targetUid: string; amount: number }
  | { round: number; kind: 'heal'; actorUid: string; targetUid: string; amount: number }
  | { round: number; kind: 'status'; targetUid: string; status: StatusId; duration: number }
  | { round: number; kind: 'stunned'; actorUid: string; cardId: string }
  | { round: number; kind: 'passive'; actorUid: string; passiveId: string }
  | { round: number; kind: 'defeated'; unitUid: string }
  | { round: number; kind: 'lastStand'; side: TeamSide }
  | { round: number; kind: 'victory'; winner: TeamSide };

export interface BattleState {
  round: number;
  phase: 'planning' | 'ended';
  winner: TeamSide | null;
  rngState: string;
  player: TeamState;
  enemy: TeamState;
  log: BattleLogEntry[];
}

export function getOpponentSide(side: TeamSide): TeamSide {
  return side === 'player' ? 'enemy' : 'player';
}

export function getTeam(state: BattleState, side: TeamSide): TeamState {
  return side === 'player' ? state.player : state.enemy;
}

export function getLivingCombatants(team: TeamState): BattleCombatant[] {
  return team.combatants.filter((u) => u.hp > 0);
}

export function getFrontCombatant(team: TeamState): BattleCombatant | undefined {
  return team.combatants.find((u) => u.hp > 0);
}

export function findCombatant(
  state: BattleState,
  uid: string,
): BattleCombatant | undefined {
  return (
    state.player.combatants.find((u) => u.uid === uid) ??
    state.enemy.combatants.find((u) => u.uid === uid)
  );
}

function cloneCombatant(u: BattleCombatant): BattleCombatant {
  return {
    ...u,
    stats: { ...u.stats },
    cardIds: [...u.cardIds],
    passiveIds: [...u.passiveIds],
    statuses: u.statuses.map((s) => ({ ...s })),
  };
}

function cloneTeam(t: TeamState): TeamState {
  return {
    ...t,
    combatants: t.combatants.map(cloneCombatant),
    drawPile: [...t.drawPile],
    hand: [...t.hand],
    discardPile: [...t.discardPile],
    queued: [...t.queued],
  };
}

export function cloneBattleState(state: BattleState): BattleState {
  return {
    round: state.round,
    phase: state.phase,
    winner: state.winner,
    rngState: state.rngState,
    player: cloneTeam(state.player),
    enemy: cloneTeam(state.enemy),
    log: [...state.log],
  };
}

export function getValidTargets(
  state: BattleState,
  side: TeamSide,
  cardInstance: CardInstance,
  registry: ContentRegistry,
): BattleCombatant[] {
  const card = registry.cardsById.get(cardInstance.cardId);
  if (!card) return [];

  const ownTeam = getTeam(state, side);
  const foeTeam = getTeam(state, getOpponentSide(side));
  const livingAllies = getLivingCombatants(ownTeam);
  const livingFoes = getLivingCombatants(foeTeam);

  if (card.target === 'self') {
    const owner = livingAllies.find((u) => u.uid === cardInstance.ownerUid);
    return owner ? [owner] : [];
  }
  if (card.target === 'ally' || card.target === 'all-allies') {
    return livingAllies;
  }
  if (card.target === 'lowest-hp-ally') {
    if (livingAllies.length === 0) return [];
    const sorted = [...livingAllies].sort((a, b) => a.hp / a.maxHp - b.hp / b.maxHp);
    return sorted[0] ? [sorted[0]] : [];
  }
  if (card.target === 'all-enemies') {
    return livingFoes;
  }
  if (card.reach === 'melee') {
    const front = getFrontCombatant(foeTeam);
    return front ? [front] : [];
  }
  return livingFoes;
}

export function drawCards(
  team: TeamState,
  count: number,
  rng: RngStream,
): number {
  let drawn = 0;
  while (drawn < count && team.hand.length < MAX_HAND_SIZE) {
    if (team.drawPile.length === 0) {
      if (team.discardPile.length === 0) break;
      team.drawPile = rng.shuffle(team.discardPile);
      team.discardPile = [];
    }
    const nextCard = team.drawPile.shift();
    if (!nextCard) break;
    team.hand.push(nextCard);
    drawn++;
  }
  return drawn;
}
