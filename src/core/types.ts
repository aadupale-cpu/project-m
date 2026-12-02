// Reference schema. Copy to src/core/types.ts in Phase 0 and keep validators in sync.
// ClassId values are placeholders; they are renamed in Round 3.

export type Rarity = 'common' | 'uncommon' | 'rare' | 'epic' | 'legendary';
export type Slot = 'crest' | 'eyes' | 'maw' | 'mantle' | 'limbs' | 'tail';
export type ClassId = 'tide' | 'ember' | 'bloom' | 'gale' | 'stone' | 'umbra';
export type StatusId = 'guard' | 'wound' | 'stun' | 'haste' | 'slow' | 'fear' | 'regen';
export type CurrencyId = 'coins' | 'sigils' | 'echo' | 'essence';

export interface Stats {
  hp: number;
  speed: number;
  power: number;
  guard: number;
  focus: number;
}

export type Effect =
  | { kind: 'damage'; value: number }
  | { kind: 'shield'; value: number }
  | { kind: 'heal'; value: number }
  | { kind: 'status'; status: StatusId; duration: number; potency?: number; chance?: number }
  | { kind: 'energy'; value: number }
  | { kind: 'draw'; value: number }
  | { kind: 'cleanse' };

export type Target = 'enemy' | 'all-enemies' | 'ally' | 'all-allies' | 'self' | 'lowest-hp-ally';

export interface CardDef {
  id: string;
  name: string;
  class: ClassId;
  cost: number;
  target: Target;
  reach: 'melee' | 'ranged';
  effects: Effect[];
  retain?: boolean;
  tags?: string[];
  loreKey?: string;
}

export type PassiveTrigger = 'battleStart' | 'roundStart' | 'onHit' | 'onKill' | 'onDamaged' | 'lowHp';

export interface PassiveDef {
  id: string;
  name: string;
  trigger: PassiveTrigger;
  effects: Effect[];
  loreKey?: string;
}

export interface ArtSpec {
  shape: string; // procedural vector shape id
  palette?: string[];
  accent?: string;
}

export interface PartDef {
  id: string;
  name: string;
  slot: Slot;
  class: ClassId;
  rarity: Rarity;
  statMods: Partial<Stats>;
  cardId?: string;
  passiveId?: string;
  art: ArtSpec;
  loreKey?: string;
  placeholder?: boolean;
}

export interface FrameDef {
  id: string;
  name: string;
  class: ClassId;
  rarityFloor: Rarity;
  baseStats: Stats;
  growth: Stats;
  rig: string; // procedural silhouette id
  partPools: Record<Slot, string[]>;
  habitats: string[];
  loreKey?: string;
  placeholder?: boolean;
}

export interface Genome {
  frameId: string;
  parts: Record<Slot, string>;
  palette: string;
  mutation?: string;
}

export interface CreatureInstance {
  uid: string;
  genome: Genome;
  level: number;
  xp: number;
  stars: number;
  nickname?: string;
  bond: number;
  fusedCount: number;
  acquiredFrom: string;
}

export type Condition =
  | { op: 'flag'; key: string; value?: boolean }
  | { op: 'counter'; key: string; gte: number }
  | { op: 'quest'; id: string; state: 'active' | 'done' }
  | { op: 'all' | 'any'; of: Condition[] };

export type StateEffect =
  | { op: 'setFlag'; key: string; value?: boolean }
  | { op: 'addCounter'; key: string; by: number }
  | { op: 'giveItem'; id: string; qty: number }
  | { op: 'giveCurrency'; currency: CurrencyId; qty: number }
  | { op: 'startQuest' | 'completeQuest'; id: string }
  | { op: 'startBattle'; encounterId: string };

export interface PityConfig {
  epicEvery: number;
  softStart: number;
  softStep: number;
  hard: number;
  featuredGuarantee: boolean;
}

export interface BannerDef {
  id: string;
  kind: 'starter' | 'standard' | 'featured' | 'part';
  shrineId: string;
  unlock?: Condition;
  rates: Record<Rarity, number>;
  pity: PityConfig;
  pool: { frames?: string[]; parts?: string[]; featured?: string[] };
  cost: { single: number; ten: number };
  loreKey?: string;
}

export interface PityState {
  bannerKind: BannerDef['kind'];
  sinceEpic: number;
  sinceLegendary: number;
  guaranteedFeatured: boolean;
}

export interface DialogueNode {
  id: string;
  speaker: string;
  textKey: string;
  portrait?: string;
  next?: string;
  choices?: { textKey: string; to: string; if?: Condition; effects?: StateEffect[] }[];
  effects?: StateEffect[];
  if?: Condition;
}

export interface DialogueGraph {
  id: string;
  start: string;
  nodes: DialogueNode[];
}

export type Objective =
  | { type: 'talk'; npcId: string }
  | { type: 'reach'; mapId: string; x: number; y: number }
  | { type: 'defeat'; encounterId: string }
  | { type: 'collect'; itemId: string; qty: number }
  | { type: 'tame'; frameId?: string; qty: number }
  | { type: 'summon'; qty: number }
  | { type: 'deliver'; itemId: string; npcId: string }
  | { type: 'survive'; encounterId: string; rounds: number };

export interface QuestDef {
  id: string;
  titleKey: string;
  chapter?: number;
  kind: 'main' | 'side' | 'bounty' | 'collection';
  requires?: Condition;
  objectives: Objective[];
  onComplete: StateEffect[];
  placeholder?: boolean;
}

export interface SaveFile {
  schemaVersion: number;
  canonVersion: number;
  savedAt: number;
  playtimeSec: number;
  player: { name: string; mapId: string; x: number; y: number; facing: 'up' | 'down' | 'left' | 'right' };
  party: string[];
  box: CreatureInstance[];
  partInventory: Record<string, number>;
  items: Record<string, number>;
  currencies: Record<CurrencyId, number>;
  pity: PityState[];
  rng: Record<'world' | 'battle' | 'gacha' | 'loot', string>;
  flags: Record<string, boolean>;
  counters: Record<string, number>;
  quests: Record<string, 'active' | 'done'>;
  codex: { frames: string[]; parts: string[] };
  clock: { day: number; minute: number };
  settings: Record<string, unknown>;
  summonHistory: { t: number; bannerId: string; result: string }[];
}
