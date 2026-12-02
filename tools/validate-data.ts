import fs from 'node:fs';
import path from 'node:path';
import { z } from 'zod';
import { buildContentRegistry, type ClassTable, type StatusDef } from '../src/core/contentLoader';
import type { CardDef, FrameDef, PartDef, PassiveDef } from '../src/core/types';

export const StringTableSchema = z.record(z.string().min(1), z.string().min(1));
export const MetaSchema = z.object({
  canonVersion: z.number().int().min(0),
  placeholder: z.boolean(),
  placeholderKeys: z.array(z.string().min(1)),
});

export const WorldSchema = z.object({
  canonVersion: z.number().int().min(0),
  year: z.number().int().min(1),
  techParadigm: z.string().min(1),
  settingKind: z.string().min(1),
  creatureOrigin: z.string().min(1),
  conscription: z.boolean(),
  catastrophe: z.string().min(1),
  openingHook: z.string().min(1),
  openingHookTag: z.string().min(1),
  placeholder: z.boolean().optional(),
});

const ClassIdSchema = z.enum(['tide', 'ember', 'bloom', 'gale', 'stone', 'umbra']);
const SlotSchema = z.enum(['crest', 'eyes', 'maw', 'mantle', 'limbs', 'tail']);
const RaritySchema = z.enum(['common', 'uncommon', 'rare', 'epic', 'legendary']);
const StatusIdSchema = z.enum(['guard', 'wound', 'stun', 'haste', 'slow', 'fear', 'regen']);

const ClassLoreEntrySchema = z.object({
  name: z.string().min(1),
  theme: z.string().min(1),
  loreKey: z.string().min(1),
});

const CreaturesLoreSchema = z.object({
  canonVersion: z.number().int().min(0),
  tag: z.string().min(1),
  designLanguage: z.string().min(1),
  namingStyle: z.string().min(1),
  legendaryIdentity: z.string().min(1),
  emotionalAnchorSlot: SlotSchema,
  wildLore: z.string().min(1),
  summonedLore: z.string().min(1),
  classes: z.record(ClassIdSchema, ClassLoreEntrySchema),
});

const StatsSchema = z.object({
  hp: z.number().finite(),
  speed: z.number().finite(),
  power: z.number().finite(),
  guard: z.number().finite(),
  focus: z.number().finite(),
});

const EffectSchema = z.discriminatedUnion('kind', [
  z.object({ kind: z.literal('damage'), value: z.number().positive() }),
  z.object({ kind: z.literal('shield'), value: z.number().positive() }),
  z.object({ kind: z.literal('heal'), value: z.number().positive() }),
  z.object({
    kind: z.literal('status'),
    status: StatusIdSchema,
    duration: z.number().int().positive(),
    potency: z.number().positive().optional(),
    chance: z.number().min(0).max(1).optional(),
  }),
  z.object({ kind: z.literal('energy'), value: z.number().int() }),
  z.object({ kind: z.literal('draw'), value: z.number().int().positive() }),
  z.object({ kind: z.literal('cleanse') }),
]);

const ClassTableSchema = z.object({
  advantageMult: z.number().positive(),
  disadvantageMult: z.number().positive(),
  sameClassMult: z.number().positive(),
  classes: z.array(
    z.object({
      id: ClassIdSchema,
      name: z.string().min(1),
      beats: ClassIdSchema,
      weakTo: ClassIdSchema,
      colorHex: z.string().min(1),
      iconShape: z.string().min(1),
      placeholder: z.boolean().optional(),
    }),
  ).length(6),
});

const StatusListSchema = z.array(
  z.object({
    id: StatusIdSchema,
    name: z.string().min(1),
    kind: z.enum(['buff', 'debuff']),
    stacking: z.enum(['add', 'max', 'refresh']),
    defaultPotency: z.number().positive(),
    placeholder: z.boolean().optional(),
  }),
).length(7);

const CardListSchema = z.array(
  z.object({
    id: z.string().min(1),
    name: z.string().min(1),
    class: ClassIdSchema,
    cost: z.number().int().min(0),
    target: z.enum(['enemy', 'all-enemies', 'ally', 'all-allies', 'self', 'lowest-hp-ally']),
    reach: z.enum(['melee', 'ranged']),
    effects: z.array(EffectSchema).min(1),
    retain: z.boolean().optional(),
    tags: z.array(z.string()).optional(),
    loreKey: z.string().optional(),
  }),
).min(24);

const PassiveListSchema = z.array(
  z.object({
    id: z.string().min(1),
    name: z.string().min(1),
    trigger: z.enum(['battleStart', 'roundStart', 'onHit', 'onKill', 'onDamaged', 'lowHp']),
    effects: z.array(EffectSchema).min(1),
    loreKey: z.string().optional(),
  }),
).min(12);

const PartListSchema = z.array(
  z.object({
    id: z.string().min(1),
    name: z.string().min(1),
    slot: SlotSchema,
    class: ClassIdSchema,
    rarity: RaritySchema,
    statMods: StatsSchema.partial(),
    cardId: z.string().min(1).optional(),
    passiveId: z.string().min(1).optional(),
    art: z.object({
      shape: z.string().min(1),
      palette: z.array(z.string()).optional(),
      accent: z.string().optional(),
    }),
    loreKey: z.string().optional(),
    placeholder: z.boolean().optional(),
  }),
).min(36);

const FrameListSchema = z.array(
  z.object({
    id: z.string().min(1),
    name: z.string().min(1),
    class: ClassIdSchema,
    rarityFloor: RaritySchema,
    baseStats: StatsSchema,
    growth: StatsSchema,
    rig: z.string().min(1),
    partPools: z.record(SlotSchema, z.array(z.string().min(1)).min(1)),
    habitats: z.array(z.string().min(1)),
    loreKey: z.string().optional(),
    placeholder: z.boolean().optional(),
  }),
).min(6);

export interface DataValidationResult {
  stringCount: number;
  placeholderCount: number;
  canonVersion: number;
  worldYear: number;
  frames: number;
  parts: number;
  cards: number;
  passives: number;
}

function readJson(filePath: string): unknown {
  return JSON.parse(fs.readFileSync(filePath, 'utf8')) as unknown;
}

function validateLoreKeys(
  strings: Record<string, string>,
  creatures: z.infer<typeof CreaturesLoreSchema>,
  frames: readonly FrameDef[],
): void {
  for (const entry of Object.values(creatures.classes)) {
    const text = strings[entry.loreKey];
    if (!text) throw new Error(`Missing class loreKey in en.json: ${entry.loreKey}`);
    if (text.length > 140) throw new Error(`Lore key exceeds 140 chars: ${entry.loreKey}`);
  }
  for (const frame of frames) {
    if (!frame.loreKey) continue;
    const text = strings[frame.loreKey];
    if (!text) throw new Error(`Missing frame loreKey in en.json: ${frame.loreKey}`);
    if (text.length > 140) throw new Error(`Lore key exceeds 140 chars: ${frame.loreKey}`);
  }
}

export function validateDataDir(dataDir: string): DataValidationResult {
  const strings = StringTableSchema.parse(readJson(path.join(dataDir, 'strings', 'en.json')));
  const meta = MetaSchema.parse(readJson(path.join(dataDir, 'meta.json')));
  const world = WorldSchema.parse(readJson(path.join(dataDir, 'story', 'world.json')));
  const creatures = CreaturesLoreSchema.parse(readJson(path.join(dataDir, 'story', 'creatures.json')));
  if (world.canonVersion !== meta.canonVersion) {
    throw new Error(`world.json canonVersion ${world.canonVersion} mismatches meta.json ${meta.canonVersion}`);
  }
  if (creatures.canonVersion !== meta.canonVersion) {
    throw new Error(`creatures.json canonVersion ${creatures.canonVersion} mismatches meta.json ${meta.canonVersion}`);
  }

  for (const key of meta.placeholderKeys) {
    if (!(key in strings)) {
      throw new Error(`Missing placeholder key in en.json: ${key}`);
    }
  }

  const combatDir = path.join(dataDir, 'combat');
  const classes = ClassTableSchema.parse(readJson(path.join(combatDir, 'classes.json'))) as ClassTable;
  const statuses = StatusListSchema.parse(readJson(path.join(combatDir, 'statuses.json'))) as StatusDef[];
  const cards = CardListSchema.parse(readJson(path.join(combatDir, 'cards.json'))) as CardDef[];
  const passives = PassiveListSchema.parse(readJson(path.join(combatDir, 'passives.json'))) as PassiveDef[];
  const parts = PartListSchema.parse(readJson(path.join(combatDir, 'parts.json'))) as PartDef[];
  const frames = FrameListSchema.parse(readJson(path.join(combatDir, 'frames.json'))) as FrameDef[];

  validateLoreKeys(strings, creatures, frames);
  const registry = buildContentRegistry({ classes, statuses, cards, passives, parts, frames });

  return {
    stringCount: Object.keys(strings).length,
    placeholderCount: meta.placeholderKeys.length,
    canonVersion: meta.canonVersion,
    worldYear: world.year,
    frames: registry.framesById.size,
    parts: registry.partsById.size,
    cards: registry.cardsById.size,
    passives: registry.passivesById.size,
  };
}

const isEntrypoint =
  process.argv[1] !== undefined &&
  path.resolve(process.argv[1]) === path.resolve('tools/validate-data.ts');

if (isEntrypoint) {
  const s = validateDataDir(path.resolve('src/data'));
  console.log(
    `validate:data ok (${s.stringCount} strings, ${s.placeholderCount} placeholders, canonVersion=${s.canonVersion}, worldYear=${s.worldYear}, frames=${s.frames}, parts=${s.parts}, cards=${s.cards}, passives=${s.passives})`,
  );
}
