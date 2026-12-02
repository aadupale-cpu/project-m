import type {
  CardDef,
  ClassId,
  FrameDef,
  PartDef,
  PassiveDef,
  Slot,
  StatusId,
} from './types';

export interface ClassDef {
  id: ClassId;
  name: string;
  beats: ClassId;
  weakTo: ClassId;
  colorHex: string;
  iconShape: string;
  placeholder?: boolean;
}

export interface ClassTable {
  advantageMult: number;
  disadvantageMult: number;
  sameClassMult: number;
  classes: ClassDef[];
}

export interface StatusDef {
  id: StatusId;
  name: string;
  kind: 'buff' | 'debuff';
  stacking: 'add' | 'max' | 'refresh';
  defaultPotency: number;
  placeholder?: boolean;
}

export interface RawCombatBundle {
  classes: ClassTable;
  statuses: StatusDef[];
  cards: CardDef[];
  passives: PassiveDef[];
  parts: PartDef[];
  frames: FrameDef[];
}

export interface ContentRegistry {
  classTable: ClassTable;
  classesById: ReadonlyMap<ClassId, ClassDef>;
  statusesById: ReadonlyMap<StatusId, StatusDef>;
  cardsById: ReadonlyMap<string, CardDef>;
  passivesById: ReadonlyMap<string, PassiveDef>;
  partsById: ReadonlyMap<string, PartDef>;
  framesById: ReadonlyMap<string, FrameDef>;
}

const SLOTS: readonly Slot[] = ['crest', 'eyes', 'maw', 'mantle', 'limbs', 'tail'];

function indexById<T extends { id: string }>(
  items: readonly T[],
  label: string,
): Map<string, T> {
  const map = new Map<string, T>();
  for (const item of items) {
    if (!item.id) {
      throw new Error(`Missing id in ${label}`);
    }
    if (map.has(item.id)) {
      throw new Error(`Duplicate id in ${label}: ${item.id}`);
    }
    map.set(item.id, item);
  }
  return map;
}

function validatePartsRefs(
  parts: readonly PartDef[],
  cardsById: ReadonlyMap<string, CardDef>,
  passivesById: ReadonlyMap<string, PassiveDef>,
): void {
  for (const part of parts) {
    if (part.cardId && !cardsById.has(part.cardId)) {
      throw new Error(`Part ${part.id} references unknown card ${part.cardId}`);
    }
    if (part.passiveId && !passivesById.has(part.passiveId)) {
      throw new Error(`Part ${part.id} references unknown passive ${part.passiveId}`);
    }
    if ((part.slot === 'crest' || part.slot === 'eyes') && !part.passiveId) {
      throw new Error(`Passive slot part ${part.id} missing passiveId`);
    }
    if (part.slot !== 'crest' && part.slot !== 'eyes' && !part.cardId) {
      throw new Error(`Card slot part ${part.id} missing cardId`);
    }
  }
}

function validateFrameRefs(
  frames: readonly FrameDef[],
  partsById: ReadonlyMap<string, PartDef>,
  classesById: ReadonlyMap<ClassId, ClassDef>,
): void {
  for (const frame of frames) {
    if (!classesById.has(frame.class)) {
      throw new Error(`Frame ${frame.id} has unknown class ${frame.class}`);
    }
    for (const slot of SLOTS) {
      const pool = frame.partPools[slot];
      if (!Array.isArray(pool) || pool.length === 0) {
        throw new Error(`Frame ${frame.id} missing partPool for slot ${slot}`);
      }
      for (const partId of pool) {
        const part = partsById.get(partId);
        if (!part) {
          throw new Error(`Frame ${frame.id} references unknown part ${partId}`);
        }
        if (part.slot !== slot) {
          throw new Error(`Part ${partId} slot ${part.slot} mismatches ${slot}`);
        }
      }
    }
  }
}

export function buildContentRegistry(raw: RawCombatBundle): ContentRegistry {
  if (!Array.isArray(raw.classes?.classes) || raw.classes.classes.length === 0) {
    throw new Error('Invalid classes table.');
  }
  const classesById = indexById(raw.classes.classes, 'classes') as Map<ClassId, ClassDef>;
  const statusesById = indexById(raw.statuses, 'statuses') as Map<StatusId, StatusDef>;
  const cardsById = indexById(raw.cards, 'cards');
  const passivesById = indexById(raw.passives, 'passives');
  const partsById = indexById(raw.parts, 'parts');
  const framesById = indexById(raw.frames, 'frames');

  validatePartsRefs(raw.parts, cardsById, passivesById);
  validateFrameRefs(raw.frames, partsById, classesById);

  return {
    classTable: raw.classes,
    classesById,
    statusesById,
    cardsById,
    passivesById,
    partsById,
    framesById,
  };
}
