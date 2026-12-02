import type { ContentRegistry } from './contentLoader';
import type {
  CardDef,
  CreatureInstance,
  Genome,
  PassiveDef,
  Rarity,
  Slot,
  Stats,
} from './types';

export const ALL_SLOTS: readonly Slot[] = ['crest', 'eyes', 'maw', 'mantle', 'limbs', 'tail'];
export const CARD_SLOTS: readonly Slot[] = ['maw', 'mantle', 'limbs', 'tail'];
export const PASSIVE_SLOTS: readonly Slot[] = ['crest', 'eyes'];

export const RARITY_POWER_INDEX: Readonly<Record<Rarity, number>> = {
  common: 1.0,
  uncommon: 1.08,
  rare: 1.17,
  epic: 1.28,
  legendary: 1.4,
};

export const STAR_MULTIPLIERS: readonly number[] = [1.0, 1.06, 1.12, 1.19, 1.26];

export function validateGenome(genome: Genome, registry: ContentRegistry): string[] {
  const errors: string[] = [];
  if (!registry.framesById.has(genome.frameId)) {
    errors.push(`Unknown frameId: ${genome.frameId}`);
  }
  for (const slot of ALL_SLOTS) {
    const partId = genome.parts[slot];
    const part = registry.partsById.get(partId);
    if (!part) {
      errors.push(`Unknown partId for ${slot}: ${partId}`);
    } else if (part.slot !== slot) {
      errors.push(`Part ${partId} is slot ${part.slot}, expected ${slot}`);
    }
  }
  return errors;
}

function getStarMultiplier(stars: number): number {
  const clamped = Math.max(1, Math.min(STAR_MULTIPLIERS.length, Math.floor(stars)));
  return STAR_MULTIPLIERS[clamped - 1] ?? 1.0;
}

export function computeCreatureStats(
  creature: CreatureInstance,
  registry: ContentRegistry,
): Stats {
  const frame = registry.framesById.get(creature.genome.frameId);
  if (!frame) {
    throw new Error(`Unknown frameId: ${creature.genome.frameId}`);
  }
  const lvlSteps = Math.max(0, creature.level - 1);
  const starMult = getStarMultiplier(creature.stars);

  let hp = frame.baseStats.hp + frame.growth.hp * lvlSteps;
  let speed = frame.baseStats.speed + frame.growth.speed * lvlSteps;
  let power = frame.baseStats.power + frame.growth.power * lvlSteps;
  let guard = frame.baseStats.guard + frame.growth.guard * lvlSteps;
  let focus = frame.baseStats.focus + frame.growth.focus * lvlSteps;

  for (const slot of ALL_SLOTS) {
    const part = registry.partsById.get(creature.genome.parts[slot]);
    if (!part) continue;
    const rarityMult = RARITY_POWER_INDEX[part.rarity];
    hp += (part.statMods.hp ?? 0) * rarityMult;
    speed += (part.statMods.speed ?? 0) * rarityMult;
    power += (part.statMods.power ?? 0) * rarityMult;
    guard += (part.statMods.guard ?? 0) * rarityMult;
    focus += (part.statMods.focus ?? 0) * rarityMult;
  }

  return {
    hp: Math.max(1, Math.round(hp * starMult)),
    speed: Math.max(1, Math.round(speed * starMult)),
    power: Math.max(0, Math.round(power * starMult)),
    guard: Math.max(0, Math.round(guard * starMult)),
    focus: Math.max(0, Math.round(focus * starMult)),
  };
}

export function getCreatureCards(
  creature: CreatureInstance,
  registry: ContentRegistry,
): CardDef[] {
  const cards: CardDef[] = [];
  for (const slot of CARD_SLOTS) {
    const part = registry.partsById.get(creature.genome.parts[slot]);
    const card = part?.cardId ? registry.cardsById.get(part.cardId) : undefined;
    if (!card) {
      throw new Error(`Missing card for creature ${creature.uid} slot ${slot}`);
    }
    cards.push(card);
  }
  return cards;
}

export function getCreaturePassives(
  creature: CreatureInstance,
  registry: ContentRegistry,
): PassiveDef[] {
  const passives: PassiveDef[] = [];
  for (const slot of PASSIVE_SLOTS) {
    const part = registry.partsById.get(creature.genome.parts[slot]);
    const passive = part?.passiveId
      ? registry.passivesById.get(part.passiveId)
      : undefined;
    if (!passive) {
      throw new Error(`Missing passive for creature ${creature.uid} slot ${slot}`);
    }
    passives.push(passive);
  }
  return passives;
}

export function createCreatureFromFrame(
  uid: string,
  frameId: string,
  registry: ContentRegistry,
  level = 1,
): CreatureInstance {
  const frame = registry.framesById.get(frameId);
  if (!frame) {
    throw new Error(`Unknown frameId: ${frameId}`);
  }
  const classDef = registry.classesById.get(frame.class);
  const parts = {} as Record<Slot, string>;
  for (const slot of ALL_SLOTS) {
    const firstPart = frame.partPools[slot][0];
    if (!firstPart) {
      throw new Error(`Empty partPool on ${frameId} slot ${slot}`);
    }
    parts[slot] = firstPart;
  }

  return {
    uid,
    genome: {
      frameId,
      parts,
      palette: classDef?.colorHex ?? '#7dcfa6',
    },
    level,
    xp: 0,
    stars: 1,
    bond: 0,
    fusedCount: 0,
    acquiredFrom: 'starter',
  };
}
