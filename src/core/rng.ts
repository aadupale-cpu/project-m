export type RngStreamName = 'world' | 'battle' | 'gacha' | 'loot';

export interface RngStream {
  next(): number;
  nextInt(min: number, maxExclusive: number): number;
  chance(prob: number): boolean;
  pick<T>(items: readonly T[]): T;
  shuffle<T>(items: readonly T[]): T[];
  serialize(): string;
  clone(): RngStream;
}

export type RngBank = Record<RngStreamName, RngStream>;

const STREAM_NAMES: readonly RngStreamName[] = ['world', 'battle', 'gacha', 'loot'];

function hashSeed(seed: string | number): number {
  const text = typeof seed === 'number' ? `n:${seed}` : seed;
  let h = 0x811c9dc5;
  for (let i = 0; i < text.length; i++) {
    h ^= text.charCodeAt(i);
    h = Math.imul(h, 0x01000193);
  }
  return h >>> 0;
}

function splitMix32(state: { s: number }): number {
  state.s = (state.s + 0x9e3779b9) >>> 0;
  let z = state.s;
  z = Math.imul(z ^ (z >>> 16), 0x85ebca6b) >>> 0;
  z = Math.imul(z ^ (z >>> 13), 0xc2b2ae35) >>> 0;
  return (z ^ (z >>> 16)) >>> 0;
}

function rotl(x: number, k: number): number {
  return ((x << k) | (x >>> (32 - k))) >>> 0;
}

function stepXoshiro(st: Uint32Array): number {
  const s0 = st[0] ?? 0;
  const s1 = st[1] ?? 0;
  const s2 = st[2] ?? 0;
  const s3 = st[3] ?? 0;
  const result = Math.imul(rotl(Math.imul(s1, 5) >>> 0, 7), 9) >>> 0;
  const t = (s1 << 9) >>> 0;
  const next2 = (s2 ^ s0) >>> 0;
  const next3 = (s3 ^ s1) >>> 0;
  st[1] = (s1 ^ next2) >>> 0;
  st[0] = (s0 ^ next3) >>> 0;
  st[2] = (next2 ^ t) >>> 0;
  st[3] = rotl(next3, 11);
  return result;
}

function buildStream(s0: number, s1: number, s2: number, s3: number): RngStream {
  const st = new Uint32Array([s0, s1, s2, s3]);
  if (((st[0] ?? 0) | (st[1] ?? 0) | (st[2] ?? 0) | (st[3] ?? 0)) === 0) {
    st[0] = 0x9e3779b9;
  }

  const next = (): number => stepXoshiro(st) / 4294967296;

  const nextInt = (min: number, maxExclusive: number): number => {
    if (!Number.isInteger(min) || !Number.isInteger(maxExclusive) || maxExclusive <= min) {
      throw new Error(`Invalid nextInt bounds: [${min}, ${maxExclusive})`);
    }
    return min + Math.floor(next() * (maxExclusive - min));
  };

  const chance = (prob: number): boolean => (prob <= 0 ? false : prob >= 1 ? true : next() < prob);

  const pick = <T>(items: readonly T[]): T => {
    if (items.length === 0) throw new Error('Cannot pick from an empty array.');
    return items[nextInt(0, items.length)] as T;
  };

  const shuffle = <T>(items: readonly T[]): T[] => {
    const copy = [...items];
    for (let i = copy.length - 1; i > 0; i--) {
      const j = nextInt(0, i + 1);
      const tmp = copy[i] as T;
      copy[i] = copy[j] as T;
      copy[j] = tmp;
    }
    return copy;
  };

  const serialize = (): string => {
    const parts = [st[0] ?? 0, st[1] ?? 0, st[2] ?? 0, st[3] ?? 0].map((n) =>
      n.toString(16).padStart(8, '0'),
    );
    return `x128:${parts.join(':')}`;
  };

  const clone = (): RngStream =>
    buildStream(st[0] ?? 0, st[1] ?? 0, st[2] ?? 0, st[3] ?? 0);

  return { next, nextInt, chance, pick, shuffle, serialize, clone };
}

export function createRng(seed: string | number): RngStream {
  const sm = { s: hashSeed(seed) };
  return buildStream(
    splitMix32(sm),
    splitMix32(sm),
    splitMix32(sm),
    splitMix32(sm),
  );
}

export function deserializeRng(state: string): RngStream {
  const match = /^x128:([0-9a-f]{8}):([0-9a-f]{8}):([0-9a-f]{8}):([0-9a-f]{8})$/.exec(
    state,
  );
  if (!match) {
    return createRng(state);
  }
  return buildStream(
    parseInt(match[1] ?? '0', 16) >>> 0,
    parseInt(match[2] ?? '0', 16) >>> 0,
    parseInt(match[3] ?? '0', 16) >>> 0,
    parseInt(match[4] ?? '0', 16) >>> 0,
  );
}

export function createRngBank(masterSeed: string | number): RngBank {
  return {
    world: createRng(`${masterSeed}:world`),
    battle: createRng(`${masterSeed}:battle`),
    gacha: createRng(`${masterSeed}:gacha`),
    loot: createRng(`${masterSeed}:loot`),
  };
}

export function serializeRngBank(bank: RngBank): Record<RngStreamName, string> {
  return {
    world: bank.world.serialize(),
    battle: bank.battle.serialize(),
    gacha: bank.gacha.serialize(),
    loot: bank.loot.serialize(),
  };
}

export function deserializeRngBank(states: Record<RngStreamName, string>): RngBank {
  const bank = {} as RngBank;
  for (const name of STREAM_NAMES) {
    bank[name] = deserializeRng(states[name]);
  }
  return bank;
}
